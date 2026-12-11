// 
// AuthHandlers.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Handlers for various Active Auth Module functions, like Passport ticket verification.
// 
// Author: kgoodier 6/2007
//

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IdentityModel.Tokens;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web;
using System.Xml;
using System.Linq;

using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.passport;
using xonline.common.exceptions;
using xonline.config.sts.databaseconfig;
using xonline.config.sts.interfaces;

using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Configuration;
using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth.Claims;

using Microsoft.Passport.RPS;
using xonline.server.activeauth.common;

namespace xonline.server.activeauth.module
{

// -----------------------------------------------------------------------------------
// AuthHandlers class 
// -----------------------------------------------------------------------------------
internal class AuthHandlers
{

    //
    // Global members (shortcuts)
    //

    /// <summary>When true, we will look at the headers sent to use by the load balancer which should be terminating the SSL connection.</summary>
    internal static bool UseLoadBalancerSslHeaders { get; set; }

    private readonly HttpApplication httpApp;
    private readonly HttpContext     httpCtx;
  

    //
    // State members
    //
    // Many of these will be set along the way of calling the various handlers.
    //

    private string                      _handlerStatus = "";
    private HResult                     _hr            = HResult.S_OK;
    private ApiPolicy                   _apiPolicy     = null;
    private ulong                       _passportCId   = 0;
    private ulong                       _passportPuid  = 0;
    private ulong                       _liveXuid      = 0;
    private DateTime                    _notAfterDateTime;
    private DateTime                    _issueInstantDateTime;
    private string                      _tokenString   = "";
    private string                      _certDeviceId  = String.Empty;
    private Floken                      _flowToken     = Floken.None;
    private ulong                       _tpsHistory    = 0;
    private RequestTracker.ClientState  _antidosStatus = RequestTracker.ClientState.Ok;
    private ulong?                      _passportAppId = null;

    // SSL related values
    private bool                        _connectionIsSsl;
    private string                      _certSubject;
    private string                      _certThumbprint;
    private Guid?                       _partnerId;
    private bool                        _certIsValidWP;
    private bool                        _hasClientCert;

    private ActiveAuthMethod            _clientAuthMethod = ActiveAuthMethod.NOTSPECIFIED;

    // Constructor
    internal AuthHandlers(HttpApplication application)
    {
        httpApp = application;
        httpCtx = application.Context;
    }

    // -------------------------------------------------------------------------------
    // Accessors
    // -------------------------------------------------------------------------------

    internal string HandlerStatus
    {
        get { return _handlerStatus; }
    }

    internal HResult HandlerHResult
    {
        get { return _hr; }
    }

    internal ulong PassportPuid
    {
        get { return _passportPuid; }
    }

    internal ulong LiveXuid 
    {
        get { return _liveXuid; }
    }

    internal Floken FlowToken
    {
        get { return _flowToken; }
    }

    internal ulong TpsHistory
    {
        get { return _tpsHistory; }
    }

    internal ApiPolicy Policy
    {
        get { return _apiPolicy; }
    }

    internal RequestTracker.ClientState AntidosStatus
    {
        get { return _antidosStatus; }
    }

    internal ulong? PassportAppId
    {
        get { return _passportAppId; }
    }

    internal string CertSubject
    {
        get { return _certSubject; }
    }

    internal bool IsSSL
    {
        get { return _connectionIsSsl; }
    }

    // Xbanc stuff

    public static readonly byte[] ThrottleValueXBancKeyPrefix = new byte[] {
        (byte)'A', (byte)'A', (byte)'T', (byte)'V'
    };

    public byte[] MakeXBancKey(string api)
    {
        MemoryStream ms = new MemoryStream(128);
        BinaryWriter bw = new BinaryWriter(ms);
        bw.Write(ThrottleValueXBancKeyPrefix);
        bw.Write("|");
        bw.Write(api);
        bw.Write("|");
        if (PassportPuid != 0)
        {
            bw.Write(PassportPuid);
        }
        else
        {
            bw.Write(httpCtx.Request.UserHostAddress);
        }
        return ms.ToArray();
    }

    // -------------------------------------------------------------------------------
    // HandleRequest - Entry point for this class to handle a request start to end.
    //
    // Returns
    // - true if everything is okay and request should be allowed through.
    // - false if an error occurred and the request should be aborted. The response will 
    // have been built for you.
    // - An exception will be thrown for the unexpected errors.
    // -------------------------------------------------------------------------------
    internal bool HandleRequest()
    {
        // Sequence of events:
        //
        // parse url
        // lookup policy
        // verify ssl, if required
        // do anti-dos, if required
        // do passport, if required
        // do throttling, if required
        // build AAInfo to provide to application
        //

        // oh sweet macros, where have you gone?

        _handlerStatus = "ClassifyMethod";
        if (!HandleClassifyMethod())
            return false;

        _handlerStatus = "PolicyLookup";
        if (!HandlePolicyLookup())
            return false;

        _handlerStatus = "Connection";
        if (!HandleConnection())
            return false;

        _handlerStatus = "Ssl";
        if (!HandleSsl())
            return false;

        _handlerStatus = "AntiDos";
        if (!HandleAntiDos())
            return false;

        _handlerStatus = "Authorization";
        if (!HandleAuthorization())
            return false;

        _handlerStatus = "Throttle";
        if (!HandleThrottle())
            return false;

        _handlerStatus = "BuildAuthInfo";
        if (!HandleBuildAuthInfo())
            return false;

        _handlerStatus = "Ok";
        return true;
    }


    // -------------------------------------------------------------------------------
    // HandleClassifyMethod
    //
    // Classify the authentication method the client is trying to use
    // -------------------------------------------------------------------------------
    private bool HandleClassifyMethod()
    {
        // Authentication type determination
        string authType = null;
        string authValue = httpCtx.Request.Headers["Authorization"];
        if (null == authValue)
        {
            authValue = httpCtx.Request.Headers["X-Authorization"];
        }
        string[] authTokens;
        if (ParseAuthorizationHeader(authValue, out authTokens) &&
            authTokens != null &&
            authTokens.Length >= 1)
        {
            authType = authTokens[0];
        }

        // SSL determination
        GetSslInfo(httpCtx.Request);

        // Now classify methods
        _clientAuthMethod = ActiveAuthMethod.NOTSPECIFIED;

        if (Thread.CurrentPrincipal is ClaimsPrincipal)
        {
            // Don't actually care if they did this via the XBL2.0 schema or what. Just
            // care that they were able to give us a valid token with claims.
            _clientAuthMethod |= ActiveAuthMethod.XBL20;
        }
        
        if (authType == AuthUtils.PASSPORT_AUTH_SCHEME_TOKEN)
        {
            _clientAuthMethod |= ActiveAuthMethod.WLID10;
        }
        else if (authType == AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN)
        {
            _clientAuthMethod |= ActiveAuthMethod.XBL10;
        }

        if (_hasClientCert)
        {
            _clientAuthMethod |= ActiveAuthMethod.X509MUTUAL;
            if (_certIsValidWP)
            {
                _clientAuthMethod |= ActiveAuthMethod.X509WP;
            }
            else if (_partnerId.HasValue)
            {
                _clientAuthMethod |= ActiveAuthMethod.X509TRUSTEDMUTUAL;
            }
        }
        // Anything set?
        if (_clientAuthMethod == ActiveAuthMethod.NOTSPECIFIED)
        {
            _clientAuthMethod |= ActiveAuthMethod.NONE;
        }

        return true;
    }

    // -------------------------------------------------------------------------------
    // HandlePolicyLookup
    //
    // Uses the parsed url key, which should represent an api, to look up the policy. Also 
    // determines the default policy to use, if needed.
    //
    // Sets _apiPolicy
    // -------------------------------------------------------------------------------
    private bool HandlePolicyLookup()
    {
        Trace.Low("AuthHandlers.HandlePolicyLookup called");

        // List of potential policy id lookup keys. We'll start looking them up from the
        // beginning of the list and work our way through until a policy is found.
        List<string> policyIdKeys = new List<string>();

        // Extract the flow token from the http headers at this point (early).
        string flowTokenString = httpCtx.Request.Headers[Floken.XHTTPHDR_FLOWTOKEN];
        _flowToken = new Floken(flowTokenString);

        // First see if application has set the policy id key in the HttpContext. This is 
        // the top priority lookup.
        if (!String.IsNullOrEmpty(ActiveAuthModule.PolicyIdKey))
        {
            policyIdKeys.Add(PolicyManager.GetUrlPrefixedPolicyIdKey(ActiveAuthModule.PolicyIdKey));
        }

        // If this is a Soap request then we also need to append the API to the AbsolutePath for the Policy lookup
        string soapAction = httpCtx.Request.Headers["SOAPAction"];
        if (!string.IsNullOrEmpty(soapAction))
        {
            // Need to parse the API name of the urn
            int iStart = soapAction.LastIndexOf('/');
            if (-1 < iStart)
            {
                policyIdKeys.Add(httpCtx.Request.Url.AbsolutePath + soapAction.Substring(iStart, soapAction.Length - iStart - 1));
            }
            else
            {
                Trace.Low("  Couldn't parse SOAPAction header! [{0}]", soapAction);
            }
        }

        // Add the url as a possible key. Secondary lookup.
        policyIdKeys.Add(httpCtx.Request.Url.AbsolutePath);

        // And finally, we support a default policy. Whether we actually have a default policy
        // defined or not is dependent on the t_activeauth_policies configuration. The 
        // determination of which default policy to apply depends on what we can detect in 
        // the request:
        //   default/anonymous - no authentication information present
        //   default/xbl20 - claims ticket present ("XBL2.0" auth header)
        //   default/xbl10 - stsv1 ticket present ("XBL1.0" auth header)
        //   default/wlid10 - passport rps ticket present ("WLID1.0" auth header)

        if ((_clientAuthMethod & ActiveAuthMethod.XBL20) > 0)
        {
            // Don't actually care if they did this via the XBL2.0 schema or what. Just
            // care that they were able to give us a valid token with claims.
            policyIdKeys.Add(AuthUtils.DEFAULTPOLICY_XBL20);
        }
        else if ((_clientAuthMethod & ActiveAuthMethod.WLID10) > 0)
        {
            policyIdKeys.Add(AuthUtils.DEFAULTPOLICY_WLID10);
        }
        else if ((_clientAuthMethod & ActiveAuthMethod.XBL10) > 0)
        {
            policyIdKeys.Add(AuthUtils.DEFAULTPOLICY_XBL10);
        }
        else
        {
            policyIdKeys.Add(AuthUtils.DEFAULTPOLICY_ANONYMOUS);
        }

        //
        // Done with policy keys. Now actually look up the policy.
        //
        //we need to know which key we found for the policy as
        //the apipolicy object does not in itself know what the key
        //to find itself, only the dictionary knows that so we have to
        //save it.
        string foundPolicykey = null;

        foreach (string key in policyIdKeys)
        {
            _apiPolicy = ActiveAuthModule.PolicyMgr.LookupPolicy(key);
            if (_apiPolicy != null)
            {
                foundPolicykey = key;
                break;
            }
        }

        AuthUtils.SetPolicy(httpCtx, _apiPolicy, foundPolicykey);

        if (_apiPolicy == null)
        {
            Debug.Assert(policyIdKeys.Count > 0);
            AuthResponder.SetUnknownUrl(httpCtx, policyIdKeys[0]);
            return false;
        }

        // Augment the ClaimsPrincipal with new findings from passport
        ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
        if (identity != null)
        {
            Claim claim = AuthClaimTypes.Create(
                AuthClaimTypes.FlowToken,
                (_flowToken.IsValid) ? _flowToken.FlowToken.ToString("X") : Floken.NewFloken().FlowToken.ToString("X"),
                AuthClaimTypes.ValueTypes[AuthClaimTypes.FlowToken],
                "aamodule");
            identity.Claims.Add(claim);
        }

        // Increment requests-in-progress perf counter now. This is as early as we can 
        // possibly do it, since we need to know the policy name. AuthUtils.GetPolicy() 
        // will always return a valid ApiPolicy object if we incremented this counter, by 
        // the way.

        ModulePerPolicyCounters.Counters.RequestsInProgress.Increment();
        ModulePerPolicyCounters.Counters[_apiPolicy.PolicyIdKeyForPerf].RequestsInProgress.Increment();

        // Moved ReqTracker global counter management here to tightly couple to the SetPolicy call
        // This solves the cleanup problem in Application_EndRequest which keys off of policy.
        ActiveAuthModule.ReqTracker.Increment();

        Trace.Normal("  {0}", _apiPolicy.ToString());
        return true;
    }

    /// <summary>
    /// Process connection information.  Add available information to claims.
    /// </summary>
    private bool HandleConnection()
    {
        Trace.Low("AuthHandlers.HandleConnection called");
        ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();

        if (identity != null)
        {
            string ip = httpCtx.Request.UserHostAddress;
            identity.Claims.Add(AuthClaimTypes.Create(AuthInternalClaimTypes.Ip, ip, ClaimValueTypes.String, "aamodule"));

            if (_hasClientCert)
            {
                identity.Claims.Add(AuthClaimTypes.Create(AuthUtils.AACLAIM_CLIENTCERT_SUBJECTNAME, _certSubject, ClaimValueTypes.String, "aamodule"));
                if (_partnerId.HasValue) identity.Claims.Add(AuthClaimTypes.Create(AuthUtils.AACLAIM_PARTNERID, _partnerId.Value.ToString(), ClaimValueTypes.String, "aamodule"));
                if (_certIsValidWP) identity.Claims.Add(AuthClaimTypes.Create(AuthClaimTypes.DeviceType, AuthDeviceTypes.WindowsPhone, ClaimValueTypes.String, "aamodule"));
            }
        }

        return true;
    }


    // -------------------------------------------------------------------------------
    // HandleSsl
    //
    // If policy requires SSL, ensure the client is using it. Pretty simple unless we 
    // decide to use an SSL accelerator.
    //
    // Sets _certDeviceId
    // -------------------------------------------------------------------------------
    private bool HandleSsl()
    {
        Debug.Assert(_apiPolicy != null);

        Trace.Low("AuthHandlers.HandleSsl called");

        // Perf counters
        if (_connectionIsSsl)
        {
            ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].RequestsPerSecSSL.Increment();
        }
        else
        {
            ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].RequestsPerSecNonSSL.Increment();
        }

        // Does this api even require ssl? If it doesn't, but the client is using SSL, 
        // that's ok.
        if (_apiPolicy.RequiresSsl && !_connectionIsSsl)
        {
            Trace.High("  SSL is required for {0} but client isn't using it", _apiPolicy.PolicyIdKey);
            AuthResponder.SetSslRequired(httpCtx);
            return false;
        }

        // Is the cert DeviceId needed? This is ONLY FOR WINDOWS PHONE 7 CALLERS.
        if (_apiPolicy.RequiresWPClientCert)
        {
            if (!_hasClientCert)
            {
                Trace.High("  Client certificate is required for {0} but client isn't using it", _apiPolicy.PolicyIdKey);
                AuthResponder.SetClientCertRequired(httpCtx);
                return false;
            }

            if (!_certIsValidWP)
            {
                Trace.High("  Client certificate is untrusted for {0}", _apiPolicy.PolicyIdKey);
                AuthResponder.SetClientCertUntrusted(httpCtx);
                return false;
            }
        }

        // Get it if we have the certDeviceId from this object
        if (_certIsValidWP)
        {
            GetWindowsPhoneInfo();
        }

        return true;
    }

    // -------------------------------------------------------------------------------
    // HandleAuthorization
    //
    // Examines request headers for passport ticket or XBL1.0 SAML token and cracks it
    //
    // -------------------------------------------------------------------------------
    private bool HandleAuthorization()
    {
        Debug.Assert(_apiPolicy != null);

        // Does this api even require a ticket?
        if (!_apiPolicy.RequiresAuthentication && _apiPolicy.AllowedAuthMethods == ActiveAuthMethod.NOTSPECIFIED)
        {
            ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].RequestsPerSecUnauthenticated.Increment();
            return true;
        }

        Trace.Low("AuthHandlers.HandleAuthorization called");
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].RequestsPerSecAuthenticated.Increment();

        // At this point, we've completely determined the client's various authentication
        // methods. Enforce.

        _handlerStatus = "ClientAllowed";
        if (!_apiPolicy.IsClientAllowed(_clientAuthMethod))
        {
            string headerVal = "methods=" + _apiPolicy.AllowedAuthMethods.ToString();
            AuthResponder.SetAuthorizationRequired(httpCtx, headerVal);
            return false;
        }

        if ((_clientAuthMethod & ActiveAuthMethod.X509TRUSTEDMUTUAL) != 0)
        {
            // If the request is from a trusted partner cert using mutual auth
            // ensure they are allowed to call the API.
            if (!_apiPolicy.IsPartnerAllowed(_partnerId.Value))
            {
                Trace.High("  Client certificate is untrusted for {0}", _apiPolicy.PolicyIdKey);
                AuthResponder.SetClientCertUntrusted(httpCtx);
                return false;
            }
        }

        // The XblAuthProtocolModule in Microsoft.XboxLive.Auth.dll is expected to handle
        // "XBL2.0" authorization headers. Since it does its work in AuthenticateRequest
        // callback, it will have completed by now. We'll assume any Thread.CurrentPrincipal
        // that is present means some other component -- WIF, XblAuthProtocolModule, etc --
        // has already authenticated the user.

        // Additional authentication
        ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
        if (identity != null)
        {
            // Add some claims only we know about
            System.Net.IPAddress srcIP = new System.Net.IPAddress(0);
            ushort srcPort = 0;
            SGAddressValidator.GetSourceAddress(httpCtx, ref srcIP, ref srcPort);
            string srcIpPort = srcIP + ":" + srcPort;

            // Add to the device identity, but with us as issuer
            Claim claimClientIp = AuthClaimTypes.Create(AuthClaimTypes.ClientIpPort, srcIpPort, AuthClaimValueTypes.IpAddress, "aamodule");
            identity.Claims.Add(claimClientIp);
        }

        if (AuthUtils.XBL2_0_AUTH_SCHEME_TOKEN == _apiPolicy.AuthorizationHeader ||
            (_clientAuthMethod & ActiveAuthMethod.XBL20) > 0)
        {
            IClaimsPrincipal claimsPrincipal = Thread.CurrentPrincipal as IClaimsPrincipal;
            if (claimsPrincipal != null)
            {
                // @@@ AUTHORIZE AUTHORIZE AUTHORIZE!!!
                // AudienceUri? RP stuff?

                // No more authorization required, this is the new code path and we're 
                // done here.
                return true;
            }
            else
            {
                // An XBL2.0 authorization is required. Let client know this.
                AuthResponder.SetAuthorizationRequired(httpCtx, AuthUtils.XBL2_0_AUTH_SCHEME_TOKEN);
                return false;
            }
        }

        // Go old-school AAModule style

        // Sample client header:
        //
        // Authorization: WLID1.0 t=<base64 ticket data>
        // 
        // Let's get parsing!

        string authValue = httpCtx.Request.Headers["Authorization"];

        if (null == authValue)
        {
            if (AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN == _apiPolicy.AuthorizationHeader)
            {   // try alternate location for header
                authValue = httpCtx.Request.Headers["X-Authorization"];
            }
        }

        string[] authTokens = null;
        bool isParsedHeader = false;
        if (authValue != null)
        {
            isParsedHeader = ParseAuthorizationHeader(authValue, out authTokens);
        }

        if (_apiPolicy.AllowedAuthMethods != ActiveAuthMethod.NOTSPECIFIED)
        {
            // New code path. We've alread validated the client is allowed to do whatever
            // he is trying to do :), so we just need to actually do that.
            // Note: This is the path when vc_allowed_auth_methods is set!

            if (isParsedHeader && 0 == String.Compare(authTokens[0], AuthUtils.PASSPORT_AUTH_SCHEME_TOKEN, true))
            {
                return ValidateAuthorizationWLID10(authValue, authTokens);
            }
            else if (isParsedHeader && 0 == String.Compare(authTokens[0], AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN, true))
            {
                return ValidateAuthorizationXBL10(authValue, authTokens);
            }

            // Else it was XBL2.0 or X509, which has already been processed.
            return true;
        }
        else
        {
            // Old path
            if (!isParsedHeader)
            {
                Trace.High("  Incorrect tokens in header value: {0}", authValue);
                AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
                return false;
            }

            if (AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN != _apiPolicy.AuthorizationHeader)
            {
                if (0 == String.Compare(authTokens[0], AuthUtils.PASSPORT_AUTH_SCHEME_TOKEN, true))
                {
                    return ValidateAuthorizationWLID10(authValue, authTokens);
                }
            }
            else
            {
                if (0 == String.Compare(authTokens[0], AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN, true))
                {
                    return ValidateAuthorizationXBL10(authValue, authTokens);
                }
            }
        }

        // Bad Auth Token
        Trace.High("  Authorization token \"{0}\" should be \"{1}\" or \"{2}\"",
                   authTokens[0], AuthUtils.PASSPORT_AUTH_SCHEME_TOKEN, AuthUtils.XBL1_0_AUTH_SCHEME_TOKEN);
        AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
        return false;
    }

    // -------------------------------------------------------------------------------
    // HandleAntiDos
    //
    // -------------------------------------------------------------------------------
    private bool HandleAntiDos()
    {
        Debug.Assert(_apiPolicy != null);

        if (!_apiPolicy.AntiDosEnabled)
        {
            return true;
        }

        Trace.Low("AuthHandlers.HandleAntiDos called");

        _antidosStatus = ActiveAuthModule.ReqTracker.HandleRequest(httpCtx.Request.UserHostAddress);

        // Take action. RequestTracker will trace and log events as necessary.
        switch (_antidosStatus)
        {
        case RequestTracker.ClientState.Ok:
            return true;

        case RequestTracker.ClientState.LimitExceeded:
        case RequestTracker.ClientState.TempBanned:
            AuthResponder.SetServerUnavailable(httpCtx);
            ModulePerPolicyCounters.Counters.TotalBlockedRequests.Increment();
            ModulePerPolicyCounters.Counters[_apiPolicy.PolicyIdKeyForPerf].TotalBlockedRequests.Increment();
            ModulePerPolicyCounters.Counters.BlockedRequestsPerSec.Increment();
            ModulePerPolicyCounters.Counters[_apiPolicy.PolicyIdKeyForPerf].BlockedRequestsPerSec.Increment();
            return false;
        }
        
        return true;
    }

    // -------------------------------------------------------------------------------
    // HandleThrottle
    //
    // Takes care of throttling a given xrl keyed by number of requests from a puid/xuid.  
    // Falls back to IP address if policy is unauthenticated.
    // -------------------------------------------------------------------------------
    private bool HandleThrottle()
    {
        Debug.Assert(_apiPolicy != null);
       
        if (!_apiPolicy.ThrottleEnabled)
        {
            return true;
        }

        Trace.Low("AuthHandlers.HandleThrottle called");

        // Ideally we use passport puid to track the user. If this is not available, then 
        // we'll use the ip address.
        _tpsHistory = 0;
        byte[] xbancKey = MakeXBancKey(_apiPolicy.PolicyIdKeyForXbanc);
        HResult hr = HResult.E_FAIL;
        try
        {
            XBanc xb = new XBanc();
            hr = xb.Increment(
                xbancKey,                                   // key
                1,                                          // 1 request, 1 increment
                (uint)_apiPolicy.ThrottleHalfLifeSeconds,   // halflife
                0,                                          // absolute expiry
                0,                                          // sliding expiry
                out _tpsHistory);                           // the value
        }
        catch (Exception e)
        {
            Trace.Error("HandleThrottle: XBanc threw exception: {0}", e.ToString());
        }

        if (HResult.Failed(hr))
        {
            // Not fatal. No event spam.
            Trace.Error("HandleThrottle: XBanc.Increment failed. hr = {0}, puid=0x{1:X}, ip={2}, api={3} [pass]",
                        hr, PassportPuid, httpCtx.Request.UserHostAddress, _apiPolicy.PolicyIdKeyForXbanc);
            return true;
        }

        // Verify threshold
        if (_tpsHistory >= (ulong)_apiPolicy.ThrottleThreshold)
        {
            AuthResponder.SetServerUnavailable(httpCtx);
            ModulePerPolicyCounters.Counters.TotalThrottledRequests.Increment();
            ModulePerPolicyCounters.Counters[_apiPolicy.PolicyIdKeyForPerf].TotalThrottledRequests.Increment();
            ModulePerPolicyCounters.Counters.ThrottledRequestsPerSec.Increment();
            ModulePerPolicyCounters.Counters[_apiPolicy.PolicyIdKeyForPerf].ThrottledRequestsPerSec.Increment();
            Trace.Normal("HandleThrottle: puid=0x{0:X}, ip={1}, value={2}, threshold={3} [blocked]",
                         PassportPuid, httpCtx.Request.UserHostAddress, _tpsHistory, _apiPolicy.ThrottleThreshold);
            return false;
        }
        else 
        {
            Trace.Low("HandleThrottle: puid=0x{0:X}, ip={1}, value={2}, threshold={3} [ok]",
                      PassportPuid, httpCtx.Request.UserHostAddress, _tpsHistory, _apiPolicy.ThrottleThreshold);
            return true;
        }
    }

    // -------------------------------------------------------------------------------
    // HandleBuildAuthInfo
    //
    // Constructs the appropriate auth info to attach to the HttpContext. For now, we'll 
    // just set some items directly, but in the future we will use an object.
    //
    // Set _liveXuid if policy requires it.
    // -------------------------------------------------------------------------------
    private bool HandleBuildAuthInfo()
    {
        Debug.Assert(_apiPolicy != null);

        Trace.Low("AuthHandlers.HandleBuildAuthInfo called");

        // Gather up all the info we need. Some is stored as a member, some is not.
        string ipAddressInternet = httpCtx.Request.UserHostAddress;

        // For old-school APIs, still push along the AAInfo in the AuthZ header. XBL2.0 
        // apis will have their Thread.CurrentPrincipal set, and the AuthSG will marshall 
        // this into the XAuth header.
        if (_apiPolicy.AuthorizationHeader != AuthUtils.XBL2_0_AUTH_SCHEME_TOKEN &&
            _apiPolicy.AllowedAuthMethods == ActiveAuthMethod.NOTSPECIFIED)
        {
            // Stick the info needed by AAInfo into the context. If policy doesn't require 
            // authentication, the passport puid will be 0.
            // If this was a WLID2.0 request the DateTime values will be populated otherwise they will be null
            AuthUtils.MarshallAAInfoToContext(
                httpCtx,
                PassportPuid,
                ipAddressInternet,
                _liveXuid,
                _passportCId,
                _notAfterDateTime,
                _issueInstantDateTime,
                _certDeviceId,
                _tokenString,
                _flowToken.ToString()
                );
        }

        return true;
    }

    // -------------------------------------------------------------------------------
    // ParseAuthorizationHeader 
    //
    // Parse the Authorization Header.
    // Parses into 2 tokens:
    //  - Authorization Scheme Token - WLID1.0 or XBL1.0
    //  - (WLID1.0) Passport compact ticket prefixed by t=...
    //  - (XBL1.0) XBox Live SAML Token x=<xml SAML token>
    // -------------------------------------------------------------------------------
    private bool ParseAuthorizationHeader( string authValue, out string[] authTokens )
    {
        if (String.IsNullOrEmpty(authValue))
        {
            authTokens = null;
            return false;
        }

        // Parameter validation
        int iIndex = authValue.IndexOf( ' ' );
        if ( 1 > iIndex )
        {
            authTokens = null;
            return false;
        }
        
        string value = authValue;
        List<string> listTokens = new List<string>();

        // 1 - Authorization Token, expecting WLID1.0 or XBL1.0
        listTokens.Add( value.Substring( 0, iIndex ));

        // 2 - Rest of header
        // WLID1.0 - Should always be the compact RPS Ticker t=...
        // XBL1.0 - Should always be the STS generated SAML Token x=...
        listTokens.Add( value.Substring( iIndex+1 ));

        // return tokens
        authTokens = listTokens.ToArray();
        
        return true;
    }

    // -------------------------------------------------------------------------------
    // ValidateAuthorization1_0 
    //
    // Validates AuthTokens and requests passport token validation
    // -------------------------------------------------------------------------------
    private bool ValidateAuthorizationWLID10( string authValue, string[] authTokens )
    {
        bool isAuthorized = true;
        
        if (2 != authTokens.Length)
        {
            Trace.High("  Incorrect tokens in header value: {0}", authValue);
            AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
            isAuthorized = false;
        }

        if (isAuthorized)
        {
            string rpsToken = authTokens[1];

            if (rpsToken.StartsWith("t="))
            {   // RPS compact ticket
                isAuthorized = ValidatePassportToken(authTokens[1]);
            }
            else
            {   // RPS delegation ticket
                isAuthorized = ValidatePassportDelegationToken(authTokens[1]);
            }
        }

        return isAuthorized;
    }

    // -------------------------------------------------------------------------------
    // ValidateAuthorization2_0 
    //
    // Validates AuthTokens:
    //  requests passport token validation
    //  performs XBox Live SAML Token validation
    // -------------------------------------------------------------------------------
    private bool ValidateAuthorizationXBL10( string authValue, string[] authTokens )
    {
        bool isAuthorized = true;
        
        // Parameter validation
        if (2 != authTokens.Length)
        {
            Trace.High("  Incorrect tokens in header value: {0}", authValue);
            AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
            isAuthorized = false;
        }

        if ( isAuthorized )
            isAuthorized = ValidateXBoxLiveToken( authTokens[1] );
        
        return isAuthorized;
    }

    // -------------------------------------------------------------------------------
    // IsValidWPCertificate 
    //
    // Validates Enhanced Key Usage (EKU) extension per Windows Phone 7 spec.
    //
    // Note: An enhanced key usage (EKU) extension is a collection of object identifiers 
    // (OIDs) that indicate the applications that use the key.
    // -------------------------------------------------------------------------------
    private bool IsValidWPCertificate(X509Certificate2 cert)
    {
        const string XCN_OID_ENHANCED_KEY_USAGE = "2.5.29.37";
        bool isValid = false;

        foreach (X509Extension ext in cert.Extensions)
        {
            if (XCN_OID_ENHANCED_KEY_USAGE == ext.Oid.Value)
            {
                X509EnhancedKeyUsageExtension ekuExt = (X509EnhancedKeyUsageExtension) ext;

                foreach (System.Security.Cryptography.Oid oid in ekuExt.EnhancedKeyUsages)
                {
                    if (-1 < Array.IndexOf(ActiveAuthModule.XblEnhancedKeyUsages, oid.Value))
                    {
                        isValid = true;
                        break;
                    }
                }
            }
        }
        
        return isValid;
    }

    private bool IsValidWPCertificate(string[] ekuOidList)
    {
        if (ekuOidList != null)
        {
            foreach (string oid in ekuOidList)
            {
                if (-1 < Array.IndexOf(ActiveAuthModule.XblEnhancedKeyUsages, oid))
                {
                    return true;
                }
            }
        }
        return false;
    }
    
    // -------------------------------------------------------------------------------
    // ValidatePassportToken 
    //
    // Validates passport token t=...
    //
    // Sets _passportPuid
    //      _notAfterDateTime 
    //      _issueInstantDateTime 
    // -------------------------------------------------------------------------------
    private bool ValidatePassportToken( string ticketStr )
    {
        // Sanity check our global
        PassportRpsWrapper rps = ActiveAuthModule.RpsSession;
        if (rps == null)
        {
            throw new HandlerException("ValidatePassportToken: No PassportRpsWrapper found in the HTTP Application state. Was RPS successfully initialized?");
        }

        if (!ticketStr.StartsWith("t="))
        {
            Trace.High("ValidatePassportToken: Ticket token does not start with \"t=\"");
            AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
            return false;
        }

        //
        // Ready to crack the ticket. May throw XRLException.
        //
        try
        {
            Trace.Low("ValidatePassportToken: Cracking ticket using policy \"{0}\"", _apiPolicy.AuthenticationPolicy);

            HResult hr = HResult.E_FAIL;
            Exception validateException = null;
            RPSTicket rpsTicket = null;

            foreach (string siteName in ActiveAuthModule.RpsSiteNames)
            {
                try
                {
                    rpsTicket = rps.GetRpsTicketFromToken(
                        siteName,
                        ticketStr,
                        _apiPolicy.AuthenticationPolicy);

                    // Got it, break out of loop
                    hr = HResult.S_OK;
                    break;
                }
                catch (Exception e)
                {
                    hr = XblException.GetHResult(e);
                    if (hr.IsSuccess())
                    {
                        hr = HResult.E_FAIL;
                    }
                    validateException = e;
                }
            }

            if (hr.IsFailure())
            {
                throw new XRLException(
                    hr,
                    XEvent.Id.COMMON_CODE_146,
                    "ValidatePassportToken: GetRpsTicketFromToken failed for all sites; only last failure included.",
                    validateException);
            }

            _passportPuid = PassportRpsWrapper.GetPuidFromTicket(rpsTicket);
            _notAfterDateTime = PassportRpsWrapper.GetNotAfterDateTimeFromTicket(rpsTicket);
            _issueInstantDateTime = PassportRpsWrapper.GetIssueInstantDateTimeFromTicket(rpsTicket);
            _passportCId = PassportRpsWrapper.GetHexCIdFromTicket(rpsTicket);

            // If xuid is required, let's retrieve it now
            if (_apiPolicy.RequiresXuid)
            {
                try
                {
                    _liveXuid = XCache.LookupPUID(PassportPuid);
                }
                catch (Exception e)
                {
                    // @@@ event here?
                    Trace.Error("ValidatePassportToken: XCache failed for puid=0x{0}. Unable to enforce XUID requirement.\nException: {1}", PassportPuid, e.ToString());
                }

                // failures of any kind block the request. we're mean.
                if (_liveXuid == 0)
                {
                    Trace.High("ValidatePassportToken: xuid required but not found for puid={0}", (Puid)PassportPuid);
                    AuthResponder.SetInvalidRequest(httpCtx);
                    return false;
                }
            }

            // Augment the ClaimsPrincipal with new findings from passport
            ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
            if (identity != null)
            {
                Claim claim = AuthClaimTypes.Create(
                    AuthClaimTypes.Puid,  _passportPuid.ToString(),
                    AuthClaimTypes.ValueTypes[AuthClaimTypes.Puid],
                    "aamodule");
                identity.Claims.Add(claim);

                if (0 != _liveXuid)
                {
                    claim = AuthClaimTypes.Create(
                        AuthClaimTypes.Xuid, _liveXuid.ToString(),
                        AuthClaimTypes.ValueTypes[AuthClaimTypes.Xuid],
                        "aamodule");
                    identity.Claims.Add(claim);
                }
            }
        }
        catch (XRLException xrle)
        {
            _hr = xrle.HResult;
            if ( xrle.HResult == HResult.XONLINE_E_RPS_REASON_INVALID_AUTHMETHOD 
              || xrle.HResult == HResult.XONLINE_E_RPS_REASON_TIMEWINDOW_EXPIRED 
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_TIMEWINDOW 
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_SITEID 
              || xrle.HResult == HResult.XONLINE_E_RPS_CERT_NOT_FOUND
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_DATATYPE
               )
            {

                // @@@ correct response? do it for ANY exception? or none? others?
                AuthResponder.SetAuthorizationRequired(
                    httpCtx, 
                    _apiPolicy, 
                    xrle.HResult);
            }
            else
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_RPS_ERROR, xrle, "Exception while cracking Passport ticket.");

                AuthResponder.SetServerError(
                    httpCtx, 
                    xrle.HResult,
                    xrle.Message);
            }
            return false;
        }
        return true;
    }

    // -------------------------------------------------------------------------------
    // ValidatePassportDelegationToken 
    //
    // Validates passport token t=...
    //
    // Sets _passportPuid
    //      _notAfterDateTime 
    //      _issueInstantDateTime 
    // -------------------------------------------------------------------------------
    private bool ValidatePassportDelegationToken(string ticketStr)
    {
        // Sanity check our global
        PassportRpsWrapper rps = ActiveAuthModule.RpsSession;
        if (rps == null)
        {
            throw new HandlerException("ValidatePassportDelegationToken: No PassportRpsWrapper found in the HTTP Application state. Was RPS successfully initialized?");
        }

        if (!ticketStr.StartsWith("d="))
        {
            Trace.High("ValidatePassportDelegationToken: Ticket token does not start with \"d=\"");
            AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
            return false;
        }

        // Drop "d="
        ticketStr = ticketStr.Substring(2); 

        //
        // Ready to crack the ticket. May throw XRLException.
        //
        try
        {
            HResult hr = HResult.E_FAIL;
            Exception validateException = null;
            RPSTicket rpsTicket = null;

            foreach (string siteName in ActiveAuthModule.RpsDelegationSiteNames)
            {
                try
                {
                    rpsTicket = rps.GetRpsTicketFromDelegationToken(
                        siteName,
                        ticketStr,
                        ActiveAuthModule.RpsDelegationOfferActions);

                    // Got it, break out of loop
                    hr = HResult.S_OK;
                    break;
                }
                catch (Exception e)
                {
                    hr = XblException.GetHResult(e);
                    if (hr.IsSuccess())
                    {
                        hr = HResult.E_FAIL;
                    }
                    validateException = e;
                }
            }

            if (hr.IsFailure())
            {
                throw new XRLException(
                    hr,
                    XEvent.Id.COMMON_CODE_146,
                    "ValidatePassportToken: GetRpsTicketFromToken failed for all sites; only last failure included.",
                    validateException);
            }

            _passportPuid = PassportRpsWrapper.GetPuidFromTicket(rpsTicket);
            _notAfterDateTime = PassportRpsWrapper.GetExpiryTimeDateTimeFromTicket(rpsTicket);
            _issueInstantDateTime = PassportRpsWrapper.GetIssueInstantDateTimeFromTicket(rpsTicket);
            _passportCId = PassportRpsWrapper.GetHexCIdFromTicket(rpsTicket);

            _passportAppId = PassportRpsWrapper.GetAppIdFromTicket(rpsTicket);

            ValidatePassportDelegationAppId((ulong)_passportAppId);

            // If xuid is required, let's retrieve it now
            if (_apiPolicy.RequiresXuid)
            {
                try
                {
                    _liveXuid = XCache.LookupPUID(PassportPuid);
                }
                catch (Exception e)
                {
                    // @@@ event here?
                    Trace.Error("ValidatePassportToken: XCache failed for puid=0x{0}. Unable to enforce XUID requirement.\nException: {1}", PassportPuid, e.ToString());
                }

                // failures of any kind block the request. we're mean.
                if (_liveXuid == 0)
                {
                    Trace.High("ValidatePassportToken: xuid required but not found for puid=0x{0}", PassportPuid);
                    AuthResponder.SetInvalidRequest(httpCtx);
                    return false;
                }
            }

            // Augment the ClaimsPrincipal with new findings from passport
            ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
            if (identity != null)
            {
                Claim claim = AuthClaimTypes.Create(
                    AuthClaimTypes.Puid, _passportPuid.ToString(),
                    AuthClaimTypes.ValueTypes[AuthClaimTypes.Puid],
                    "aamodule");
                identity.Claims.Add(claim);

                if (0 != _liveXuid)
                {
                    claim = AuthClaimTypes.Create(
                        AuthClaimTypes.Xuid, _liveXuid.ToString(),
                        AuthClaimTypes.ValueTypes[AuthClaimTypes.Xuid],
                        "aamodule");
                    identity.Claims.Add(claim);
                }
            }
        }
        catch (XRLException xrle)
        {
            _hr = xrle.HResult;
            if ( xrle.HResult == HResult.XONLINE_E_RPS_REASON_INVALID_AUTHMETHOD
              || xrle.HResult == HResult.XONLINE_E_RPS_REASON_TIMEWINDOW_EXPIRED
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_TIMEWINDOW
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_SITEID
              || xrle.HResult == HResult.XONLINE_E_RPS_CERT_NOT_FOUND
              || xrle.HResult == HResult.XONLINE_E_PP_E_RPS_NOT_ALL_OFFER_ACTIONS_CONSENTED
              || xrle.HResult == HResult.XONLINE_E_PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS
              || xrle.HResult == HResult.XONLINE_E_PP_E_RPS_REASON_OFFERACTIONS_INVALID
              || xrle.HResult == HResult.XONLINE_E_PP_E_RPS_REASON_APPID_NOT_IN_ALLOWLIST
              || xrle.HResult == HResult.XONLINE_E_RPS_INVALID_DATATYPE
               )
            {

                // @@@ correct response? do it for ANY exception? or none? others?
                AuthResponder.SetAuthorizationRequired(
                    httpCtx,
                    _apiPolicy,
                    xrle.HResult);
            }
            else
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_RPS_ERROR, xrle, "Exception while cracking Passport ticket.");

                AuthResponder.SetServerError(
                    httpCtx,
                    xrle.HResult,
                    xrle.Message);
            }
            return false;
        }
        return true;
    }

    // -------------------------------------------------------------------------------
    // ValidatePassportDelegationAppId 
    //
    // Validates passportAppId retrieved from the Delegation token is included in the
    // RpsDelegationAppIdsAllowed list
    // -------------------------------------------------------------------------------
    bool ValidatePassportDelegationAppId(ulong passportAppId)
    {
        if (ActiveAuthModule.RpsDelegationAppIdsAllowed.Contains(passportAppId))
        {
            return true;
        }
        else
        {
            throw new XRLException
                ( HResult.XONLINE_E_PP_E_RPS_REASON_APPID_NOT_IN_ALLOWLIST
                , XEvent.Id.COMMON_CODE_146
                , "ValidatePassportDelegationAppId appId {0} is not in RpsDelegationAppIdsAllowed list."
                , passportAppId
                );
        }
    }

    // -------------------------------------------------------------------------------
    // ValidateXBoxLiveToken 
    //
    // Validates XBox Live SAML token x=...
    //
    // Sets _passportPuid
    //      _notAfterDateTime 
    //      _issueInstantDateTime 
    // -------------------------------------------------------------------------------
    private bool ValidateXBoxLiveToken( string ticketStr )
    {
        // Parameter validation
        if (!ticketStr.StartsWith("x="))
        {
            Trace.High("  XBox Live SAML token does not start with \"x=\"");
            AuthResponder.SetAuthorizationRequired(httpCtx, _apiPolicy);
            return false;
        }

        //
        // Ready to crack the token
        //
        Trace.Low("  Cracking XBox Live SAML token");
        string tokenString = HttpUtility.HtmlDecode(ticketStr.Substring(2));

        XblSamlToken xblSamlToken;

        try
        {
            xblSamlToken = new XblSamlToken(tokenString);
        }
        catch (Exception e)
        {
            _hr = XblException.GetHResult(e);
            AuthResponder.SetAuthorizationRequired(
                httpCtx,
                _apiPolicy,
                _hr);
            return false;
        }
        
        try
        {
            xblSamlToken.Validate(ActiveAuthModule.XblCertificates, _certDeviceId);
        }
        catch (XblException e)
        {
            _hr = e.HResult;
            AuthResponder.SetAuthorizationRequired(
                httpCtx,
                _apiPolicy,
                e.HResult);
            return false;
        }
        catch (SecurityTokenException e)
        {
            _hr = XblException.GetHResult(e);
            AuthResponder.SetAuthorizationRequired(
                httpCtx,
                _apiPolicy,
                _hr);
            return false;
        }

        // Todo: Additional certificate chain verification or certificate Owner Id verification, to guarantee this is a Window Mobile device only?
        
        _passportPuid = ulong.Parse(xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_puid0));
        _passportCId = ulong.Parse(xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_cid0));

        // Validate XUID if required
        string value;
        if (xblSamlToken.TryGetAttributeValue(XblSamlToken.name_attribute_xuid0, out value))
        {
            _liveXuid = ulong.Parse(value);
        }
        else if (_apiPolicy.RequiresXuid)
        {
            Trace.High("ValidateXBoxLiveToken:  xuid required but not in token");
            AuthResponder.SetInvalidRequest(httpCtx);
            return false;
        }
        _notAfterDateTime = xblSamlToken.ValidTo;
        _issueInstantDateTime = xblSamlToken.NotBefore;

        _tokenString = tokenString;

        // Augment the ClaimsPrincipal with new findings from passport
        ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
        if (identity != null)
        {
            Claim claim = AuthClaimTypes.Create(
                AuthClaimTypes.Puid, _passportPuid.ToString(),
                AuthClaimTypes.ValueTypes[AuthClaimTypes.Puid],
                "aamodule");
            identity.Claims.Add(claim);

            if (0 != _liveXuid)
            {
                claim = AuthClaimTypes.Create(
                    AuthClaimTypes.Xuid, _liveXuid.ToString(),
                    AuthClaimTypes.ValueTypes[AuthClaimTypes.Xuid],
                    "aamodule");
                identity.Claims.Add(claim);
            }
        }

        return true;
    }

    private Guid? GetPartnerIdForThumbprint(string certThumbprint)
    {
        foreach (KeyValuePair<string, IIEBBusinessPartner> kvp in ActiveAuthModule.BuisnessPartners)
        {
            foreach (IIEBPartnerConnectionInfo connInfo in kvp.Value.IEBPartnerConnectionInfoes)
            {
                if (certThumbprint.Equals(connInfo.SecurityGatewayCertificate.Thumbprint, StringComparison.OrdinalIgnoreCase))
                {
                    IEBBusinessPartner partner = (IEBBusinessPartner)kvp.Value;
                    return new Guid?(partner.Id);
                }
            }
        }
        return null;
    }

    // -------------------------------------------------------------------------------
    // GetSslInfo - retrieves certificate information from the connection.  
    // Supports both SSL connections as well as hardware-terminated connections, which 
    // will proxy certificate information to us in headers.
    // -------------------------------------------------------------------------------
    private void GetSslInfo (HttpRequest httpReq)
    {
        _connectionIsSsl = false;
        _certSubject = null;
        _certThumbprint = null;
        _certIsValidWP = false;
        _hasClientCert = false;
        _partnerId = null;

        if (httpReq.IsSecureConnection)
        {
            _connectionIsSsl = true;

            if (httpReq.ClientCertificate.IsPresent)
            {
                X509Certificate2 cert = new X509Certificate2(httpReq.ClientCertificate.Certificate);

                _hasClientCert = true;
                _certSubject = cert.SubjectName.Name;
                _certThumbprint = cert.Thumbprint;
                _certIsValidWP = IsValidWPCertificate(cert);
                _partnerId = GetPartnerIdForThumbprint(_certThumbprint);
            }
        }
        else if (UseLoadBalancerSslHeaders)
        {
            string lbIsSsl = httpReq.Headers[XHttpHdr.LOADBALANCER_ISSSL];
            if (!String.IsNullOrEmpty(lbIsSsl))
            {
                lbIsSsl = lbIsSsl.ToLower();
                _connectionIsSsl = (lbIsSsl == "true");
            }

            if (_connectionIsSsl)
            {
                _certSubject = httpReq.Headers[XHttpHdr.CERT_SUBJECT];
                _certThumbprint = httpReq.Headers[XHttpHdr.CERT_THUMBPRINT];

                // do we actually have a client cert? [check _connectionIsSsl again for maintainability]
                _hasClientCert = _connectionIsSsl && !(String.IsNullOrEmpty(_certSubject) || String.IsNullOrEmpty(_certThumbprint));

                if (_hasClientCert)
                {
                    // check the EKU OIDs to make sure it has a WP one
                    string oidListStr = httpReq.Headers[XHttpHdr.CERT_EKULIST];
                    if (!String.IsNullOrEmpty(oidListStr))
                    {
                        string[] oidList = oidListStr.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        _certIsValidWP = IsValidWPCertificate(oidList);
                    }

                    // check for a business partner
                    if (_certThumbprint != null)
                    {
                        _partnerId = GetPartnerIdForThumbprint(_certThumbprint);
                    }
                }
            }
        }
    }

    // -------------------------------------------------------------------------------
    // GetWindowsPhoneInfo - Currently support WP7 or WP8
    // The Windows Phone DeviceId information is all we are after today
    // -------------------------------------------------------------------------------
    private void GetWindowsPhoneInfo()
    {
        X500DistinguishedName name = new X500DistinguishedName(_certSubject);
        string[] distinguishedNameParts = name.Decode(X500DistinguishedNameFlags.UseCommas | X500DistinguishedNameFlags.DoNotUseQuotes).Split(',');

        GetWindowsPhone8Info(distinguishedNameParts);

        if (string.IsNullOrEmpty(_certDeviceId))
        {
            GetWindowsPhone7Info(distinguishedNameParts);
        }

        if (string.IsNullOrEmpty(_certDeviceId))
            _certDeviceId = _certThumbprint;

        if (!string.IsNullOrEmpty(_certDeviceId))
        {
            // Augment the ClaimsPrincipal with new findings from the certificate
            ClaimsIdentity identity = GetOrCreateActiveAuthIdentity();
            if (identity != null)
            {
                Claim claimDeviceId = AuthClaimTypes.Create(
                    AuthClaimTypes.DeviceId,
                    _certDeviceId,
                    ClaimValueTypes.String,
                    "aamodule");
                identity.Claims.Add(claimDeviceId);
            }
        }
    }

    private void GetWindowsPhone7Info(string[] distinguishedNameParts)
    {
        string prefix = "CN=" + Config.GetSetting(Setting.aamodule_wp7_deviceId_cert_subject_prefix);

        if (3 == prefix.Length)
        {
            Xom.NtEvent
                (XEvent.Id.AAGW_CONFIG_INVALID_SETTING
                , "aamodule_wp7_deviceId_cert_subject_prefix empty or not present"
                );
            return;
        }

        _certDeviceId = GetDistingushedNamePart(prefix, distinguishedNameParts);
    }

    private void GetWindowsPhone8Info(string[] distinguishedNameParts)
    {
        string prefix = "CN=" + Config.GetSetting(Setting.aamodule_wp8_deviceId_cert_subject_prefix);
        string prefix2 = "OU=";
        string identifier = string.Empty;
        string identifier2 = string.Empty;

        if (3 == prefix.Length)
        {
            Xom.NtEvent
                ( XEvent.Id.AAGW_CONFIG_INVALID_SETTING
                , "aamodule_wp8_deviceId_cert_subject_prefix empty or not present"
                );
            return;
        }

        identifier = GetDistingushedNamePart(prefix, distinguishedNameParts);
        if (!string.IsNullOrEmpty(identifier))
        {
            identifier2 = GetDistingushedNamePart(prefix2, distinguishedNameParts);
        }
        if (!string.IsNullOrEmpty(identifier2))
        {
            _certDeviceId = identifier + identifier2;
        }
    }

    private string GetDistingushedNamePart(string prefix, string[] distinguishedNameParts)
    {
        string namePart;

        foreach (string distinguishedNamePart in distinguishedNameParts)
        {
            namePart = distinguishedNamePart.Trim();
            if (namePart.StartsWith(prefix) && prefix.Length < namePart.Length)
            {
                return namePart.Substring(prefix.Length);
            }
        }

        return string.Empty;
    }

    // -------------------------------------------------------------------------------
    // GetOrCreateActiveAuthIdentity - finds or creates the requested identity in the  
    // ClaimsPrincipal in Thread.CurrentPrincipal.
    // -------------------------------------------------------------------------------
    private ClaimsIdentity GetOrCreateActiveAuthIdentity()
    {
        ClaimsIdentity identity = null;
        IClaimsPrincipal claimsPrincipal = GetOrCreatePrincipal();

        if (claimsPrincipal != null)
        {
            // @@@ Use AuthenticationType or Name?
            identity = (ClaimsIdentity)claimsPrincipal.Identities
                .SingleOrDefault(i => i.AuthenticationType == AuthIdentityTypes.ActiveAuth);
        }

        if (identity == null)
        {
            identity = new ClaimsIdentity(AuthIdentityTypes.ActiveAuth);
            claimsPrincipal.Identities.Add(identity);
        }

        return identity;
    }

    // -------------------------------------------------------------------------------
    // GetOrCreatePrincipal - finds or creates a ClaimsPrincipal in Thread.CurrentPrincipal.
    // -------------------------------------------------------------------------------
    private IClaimsPrincipal GetOrCreatePrincipal()
    {
        IClaimsPrincipal claimsPrincipal = Thread.CurrentPrincipal as IClaimsPrincipal;

        if (null == claimsPrincipal)
        {
            claimsPrincipal = new ClaimsPrincipal();

            // Set on current thread and in ASP.NET context
            Thread.CurrentPrincipal = claimsPrincipal;
            httpCtx.User = claimsPrincipal;
        }

        return claimsPrincipal;
    }

}

}

