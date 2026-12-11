//
// ModuleMain.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Provides authentication, DOS protection, and more for interested HTTP handlers.
//
// Author: kgoodier 6/2007
//

using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.ServiceModel.Security;
using System.Collections.Generic;

using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.passport;
using xonline.common.utilities2;
using xonline.common.exceptions;

using xonline.config.sts.interfaces;

using Microsoft.IdentityModel.Web;
using Microsoft.IdentityModel.Web.Configuration;
using Microsoft.IdentityModel.Tokens;
using xonline.server.activeauth.common;

namespace xonline.server.activeauth.module
{

// "a reference to a volatile field will not be treated as volatile"
#pragma warning disable 420

// -----------------------------------------------------------------------------------
// ActiveAuthModule class - the main http module class
// -----------------------------------------------------------------------------------
public class ActiveAuthModule : IHttpModule
{

    public ActiveAuthModule()
    {
        StaticInit();

        Trace.Normal("----------------------------------------");
        Trace.Normal("ActiveAuthModule instantiated");
        Trace.Normal("----------------------------------------");

        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].TotalInstances.RawValue = _RefCount;
    }

    public String ModuleName
    {
        get { return "ActiveAuthModule"; }
    }

    public void Dispose()
    {
        Trace.Normal("----------------------------------------");
        Trace.Normal("ActiveAuthModule disposed");
        Trace.Normal("----------------------------------------");

        InstanceDispose();

    }

    // -------------------------------------------------------------------------------
    // Init - called by ASP.NET upon init time. We should register for callbacks here if
    // we want to do real work.  Seems to be called when this object is instantiated,
    // which is not for every call.
    // -------------------------------------------------------------------------------
    public void Init(HttpApplication application)
    {
        Trace.Normal("ActiveAuthModule.Init called");

        // Event hooks always need to be added to the application state
        application.AuthenticateRequest += new EventHandler(this.Application_AuthenticateRequest);
        application.EndRequest += new EventHandler(this.Application_EndRequest);
    }

    public static string ReloadPartners()
    {
        IIEBBusinessPartnerConfigurationProvider configProvider = (IIEBBusinessPartnerConfigurationProvider)new xonline.config.sts.databaseconfig.DatabaseConfigurationProvider();

        if (null != configProvider)
        {
            try
            {
                configProvider.Load();
            }
            catch (Exception e)
            {
                throw new XRLException(HResult.XONLINE_E_XSTS_CONFIGURATIONPROVIDER_LOAD, XEvent.Id.XSTS_FD_CONFIGURATIONPROVIDER_LOAD_ERROR, e, "Error calling ISTSConfigurationProvider::Load");
            }
            _Partners = configProvider.IEBBusinessPartners;
            return String.Format("Loaded {0} partners.\r\n", ActiveAuthModule._Partners.Count);
        }
        else
        {
            return "";
        }
    }

    // -------------------------------------------------------------------------------
    // StaticInit - the once-per-module init routine
    // -------------------------------------------------------------------------------
    private static void StaticInit()
    {
        if (_RefCount > 0)
        {
            // Add ourself and get out, someone else has already done the initialization
            Interlocked.Increment(ref _RefCount);
            return;
        }

        // We may be one of the first people to come in. Whether we are or not, we want to
        // block until initialization is done.

        lock(_ConfigLock)
        {
            if (_RefCount > 0)
            {
                // Someone else snuck in
                Interlocked.Increment(ref _RefCount);
                return;
            }

            try
            {

                // Our events should not retrieve SGInfo. Duh.
                EventBuilder.ShowSGInfo = false;

                // Partner setting to not use connection server for partner (LIVEn) deployments of Active Auth Module
                XomControl.ConnectToXmgmt = !Config.GetBoolSetting(Setting.aamodule_suppress_xmgmt_connection);
                
                // FEAPP normally does these
                XomLoggingControl.Init();
                XomPerformanceCounterCategory.InitPerfCtrs();

                Trace.Normal("----------------------------------------");
                Trace.Normal("ActiveAuthModule.StaticInit running");
                Trace.Normal("----------------------------------------");

                // Tell XMgmt that we want our handler called for control requests
                XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler( ModuleXomCallback.OnControlRequest );
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    "Error initializing the ActiveAuthModule base components."
                );

                throw;
            }

            try
            {
                string eventMsg = "";

                // Policies
                if (ActiveAuthModule._PolicyMgr != null)
                {
                    Trace.High("  PolicyMgr is not null. This is unexpected.");
                }
                ActiveAuthModule._PolicyMgr = new PolicyManager();
                eventMsg += String.Format("Loaded {0} policies.\r\n", ActiveAuthModule._PolicyMgr.Count);

                eventMsg += ReloadPartners();

                //
                // AntiDos config
                //

                // Request tracking, for antidos
                _ReqTracker = new RequestTracker(
                    Config.GetSetting(Setting.aamodule_antidosTrackingThreshold),
                    Config.GetSetting(Setting.aamodule_antidosThrottlingThreshold),
                    Config.GetSetting(Setting.aamodule_antidosBlockingThreshold),
                    int.Parse(Config.GetSetting(Setting.aamodule_antidosMaxRecordsToTrack)),
                    int.Parse(Config.GetSetting(Setting.aamodule_antidosBanTimeInSeconds)));
                eventMsg += String.Format("Loaded RequestTracker:\r\n{0}\r\n", _ReqTracker.ToString());

                // IP overrides for counts & ranges
                _IpRanges = new IpRangeList<IpRecord>(Config.GetMultiSetting(MultiSetting.aamodule_antidosIpOverrides));
                eventMsg += String.Format("Loaded IP range overrides:\r\n{0}\r\n", _IpRanges.ToString());

                XBanc.Init();

                // XBL1.0 - certificates
                string certSubject = Config.GetSetting(Setting.sts_cert_subject);

                try
                {
                    _XblCertificates = XblSamlToken.GetCertificateBySubjectName(certSubject, false, false);
                }
                catch (XblException e)
                {
                    if ( HResult.XONLINE_E_XBOXLIVETOKEN_CERT_CONFIG == e.HResult )
                        Xom.NtEvent(XEvent.Id.AAM_CONFIG_WARNING, e, "AAModule not configured for XBL1.0 support.");
                    else
                        throw;
                }

                // XBL1.0 - EKU multi settings
                _XblEnhancedKeyUsages = Config.GetMultiSetting(MultiSetting.aamodule_XblEnhancedKeyUsages);
                if (null == _XblEnhancedKeyUsages || 0 == _XblEnhancedKeyUsages.Length)
                    _XblEnhancedKeyUsages = new string[] {"1.3.6.1.4.1.311.71.1.1"};

                // RPS Site Names
                _RpsSiteNames = TrimAll(Config.GetMultiSetting(MultiSetting.aamodule_rpsSiteNames));

                // RPS Delegation Site Names
                _RpsDelegationSiteNames = TrimAll(Config.GetMultiSetting(MultiSetting.aamodule_rpsDelegationSiteNames));

                // RPS Delegation Offer Actions
                _RpsDelegationOfferActions = TrimAll(Config.GetMultiSetting(MultiSetting.aamodule_rpsDelegationOfferActions));

                // RPS Delegation AppIds Allowed 
                _RpsDelegationAppIdsAllowed = HashSetFromStringArray(TrimAll(Config.GetMultiSetting(MultiSetting.aamodule_rpsDelegationAppIdAllowList)), MultiSetting.aamodule_rpsDelegationAppIdAllowList);

                // SSL settings
                AuthHandlers.UseLoadBalancerSslHeaders = Config.GetBoolSetting(Setting.aamodule_useLoadBalancerSslHeaders);

                // Register for setting changes
                Config.MultiSettingChange += new MultiSettingChangeEventHandler(OnMultiSettingsChanged);
                Config.SettingChange += new SettingChangeEventHandler(OnSettingsChanged);

                FederatedAuthentication.ServiceConfigurationCreated += new EventHandler<Microsoft.IdentityModel.Web.Configuration.ServiceConfigurationCreatedEventArgs>(OnServiceConfigurationCreated);

                Microsoft.XboxLive.Auth.Protocol.XblAuthProtocolModule.TraceOutput += (sender, args) =>
                {
                    Trace.Normal("XblAuthProtocolModule: {0}", args.Message);
                };

                Microsoft.XboxLive.Auth.Protocol.XblAuthProtocolModule.AuthenticateError += (sender, args) =>
                {                    
                    // Could be spammy...
                    if (Config.EnvironmentType == "development")
                    {
                        // Also does a trace in addition to the NT event
                        LogException(HttpContext.Current, args.Exception);
                    }
                    else
                    {
                        Trace.Error("XblAuthProtocolModule: {0}", args.Exception.ToString());
                    }
                };

                // Done!
                Interlocked.Increment(ref _RefCount);

                Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO, "Successfully initialized the ActiveAuth module.\r\n" + eventMsg);
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    "Error initializing the ActiveAuthModule specific components."
                );

                // Import to release resources, unsubscribe from xmgmt callbacks and clean
                // up anything we did above. I really hate xmgmt.
                XomLoggingControl.Close();
                PerformanceCounter.CloseSharedResources();
                XomControl.ControlRequestEvent -= new XomControl.ControlRequestEventHandler( ModuleXomCallback.OnControlRequest );

                throw;
            }
        }
    }

    // -------------------------------------------------------------------------------
    // InstanceDispose - the once-per-object-instance dispose routine
    // -------------------------------------------------------------------------------
    private void InstanceDispose()
    {
        if (_IsDisposed)
            return;

        lock (_InstanceDisposeLock)
        {
            if (_IsDisposed)
                return;


            int refcount = Interlocked.Decrement(ref _RefCount);
            ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].TotalInstances.RawValue = _RefCount;

            if (refcount == 0)
            {
                XomLoggingControl.Close();
                PerformanceCounter.CloseSharedResources();
            }

            _IsDisposed = true;
        }
    }

    // -------------------------------------------------------------------------------
    // StaticInitPassport - allows for lazy initialization of Passport RPS library
    // -------------------------------------------------------------------------------
    private static void StaticInitPassport()
    {
        if (_RpsSession != null)
            return;

        lock (_RpsSessionLock)
        {
            if (_RpsSession != null)
                return;

            // RPS object
            try
            {
                ActiveAuthModule._RpsSession = new PassportRpsWrapper();
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                    "Sucessfully initialized Passport RPS."
                );
            }
            catch (Exception e)
            {
                Trace.Error("Unable to initialize PassportRpsWrapper: {0}", e.Message);

                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    "Unable to initialize Passport RPS"
                );

                _RpsSession = null;
            }
        }
    }



    // -------------------------------------------------------------------------------
    // Application_AuthenticateRequest - called after BeginRequest but before
    // ProcessRequest.
    // -------------------------------------------------------------------------------
    private void Application_AuthenticateRequest( object source, EventArgs e )
    {
        bool                    fOk = false;
        AuthHandlers            handlers = null;
        XomRequestTimeElapsed   elapsedTime = new XomRequestTimeElapsed();

        HttpApplication application = (HttpApplication)source;
        HttpContext     ctx = application.Context;

        Trace.Normal("ActiveAuthModule.Application_AuthenticateRequest({0}) called", ctx.Request.Url.AbsolutePath);

        // Is module initialized?
        if (_RefCount == 0)
        {
            Trace.High("Module not initialized yet, aborting request for {0}", ctx.Request.Url.AbsolutePath);
            AuthResponder.SetServerUnavailable(ctx);
            CompleteRequest(application);
            return;
        }

        try
        {
            handlers = new AuthHandlers(application);
            if (!handlers.HandleRequest())
            {
                Trace.High("HandleAuthenticateRequest failed, aborting request for {0}", ctx.Request.Url.AbsolutePath);
                CompleteRequest(application);
                return;
            }
            Debug.Assert(handlers.Policy == AuthUtils.GetPolicy(ctx));
            fOk = true;
        }
        catch (Exception ex)
        {
            // Expected to catch XRLException and HandlerException, and of course any
            // random .Net exceptions.
            LogException(ctx, ex);
            CompleteRequest(application);
            return;
        }
        finally
        {
            // Logfile
            string[] fields = new string[]
            {
                // Log fields:
                // AAMREQ | clientip | url | parsedurl | passportpuid | xuid |
                // antidosstatus (antidos only) | tpshistory (throttle only) | statuscode
                // | handlerstatus | handlerHResult | ok | PassportAppId | elapsedms

                "AAMREQ",
                ctx.Request.UserHostAddress,
                ctx.Request.Url.AbsolutePath,
                handlers != null && handlers.Policy != null ? handlers.Policy.PolicyIdKey : "",
                handlers != null ? (handlers.IsSSL ? "SSL" : string.Empty) : string.Empty,
                handlers != null ? (handlers.CertSubject ?? string.Empty) : string.Empty,
                handlers != null ? handlers.PassportPuid.ToString("X") : "0",
                handlers != null ? handlers.LiveXuid.ToString("X") : "0",
                handlers != null ? handlers.AntidosStatus.ToString() : "",
                handlers != null ? handlers.TpsHistory.ToString() : "",
                0 == ctx.Response.SubStatusCode ? ctx.Response.StatusCode.ToString() : ctx.Response.StatusCode.ToString() + "." + ctx.Response.SubStatusCode.ToString(),
                handlers != null ? handlers.HandlerStatus : "",
                handlers != null ? handlers.HandlerHResult.ToString() : "",
                fOk ? "1" : "0",
                handlers != null ? handlers.PassportAppId != null ? handlers.PassportAppId.ToString() : "" : "",
                elapsedTime.MillisecondsElapsed.ToString()
            };
            string szLog = String.Join("|", fields);
            Xom.Log(XomAreaName.log, szLog);

            // Perfcounters
            string perfKey = "_unknown_";
            ApiPolicy policy = AuthUtils.GetPolicy(ctx);
            if (policy != null)
            {
                perfKey = policy.PolicyIdKeyForPerf;
            }

            if (fOk)
            {
                // Success
                ModulePerPolicyCounters.Counters.TotalRequests.Increment();
                ModulePerPolicyCounters.Counters.RequestsPerSec.Increment();
                ModulePerPolicyCounters.Counters[perfKey].TotalRequests.Increment();
                ModulePerPolicyCounters.Counters[perfKey].RequestsPerSec.Increment();
            }
            else
            {
                // Failure
                ModulePerPolicyCounters.Counters.TotalFailedRequests.Increment();
                ModulePerPolicyCounters.Counters.FailedRequestsPerSec.Increment();
                ModulePerPolicyCounters.Counters[perfKey].TotalFailedRequests.Increment();
                ModulePerPolicyCounters.Counters[perfKey].FailedRequestsPerSec.Increment();
            }

            // Since aamodule.dll includes xblcore.dll code, rather than referencing the 
            // assemblye, we can't leave any object behind in the HttpContext cache, or 
            // else the types will be different (despite looking identical). The automatic 
            // flow-token grabbing code in Xom.X automatically caches the AAInfo object in 
            // the cache. We need to prevent that.
            //
            // @@@ There are better ways. Having Floken manage its own backing store is 
            // one way. Calling the floken-explicit Xom.X functions is another.

            AAInfo.ClearCache();

        }

    }


    // -------------------------------------------------------------------------------
    // Application_EndRequest - called at the very end of the request. This will always
    // get called.. but AuthenticateRequest may not (if FEAPP throws an exception, for
    // instance). Keep this in mind.
    // -------------------------------------------------------------------------------
    private void Application_EndRequest( object source, EventArgs e )
    {
        HttpApplication application = (HttpApplication)source;
        HttpContext     ctx         = application.Context;

        // Remove the parent application's AAInfo object, if found, to avoid casting 
        // exceptions. See comments above for more info.
        AAInfo.ClearCache();

        if (ctx == null)
        {
            Trace.High("Application_EndRequest: HttpContext is null, aborting");
            return;
        }

        // Only decrement counter if we incremented it originally
        ApiPolicy policy = AuthUtils.GetPolicy(ctx);
        if (policy == null)
        {
            Trace.Normal("Application_EndRequest: No ApiPolicy found in HttpContext");
            return;
        }
        ModulePerPolicyCounters.Counters.RequestsInProgress.Decrement();
        ModulePerPolicyCounters.Counters[policy.PolicyIdKeyForPerf].RequestsInProgress.Decrement();

        // Policy is non-null which means we incremented the anti-dos counter so decrement it now
        // GetClientRecord may return null, and that's ok. Decrement handles that.
        ActiveAuthModule.ReqTracker.Decrement(AuthUtils.GetClientRecord(ctx));

    }

    // -------------------------------------------------------------------------------
    // LogException - called to log exceptions generated by us
    // -------------------------------------------------------------------------------
    private static void LogException(HttpContext ctx, Exception ex)
    {
        if (ctx == null || ex == null)
        {
            return;
        }

        StringBuilder eventText = new StringBuilder();
        bool          fireEvent = true;
        HResult       hr        = HResult.XONLINE_E_ACTIVE_AUTH_ERROR;
        XEvent.Id     eventId   = XEvent.Id.MC_APPLICATION_ERROR;
        string        msg       = null;

        try
        {
            if (ex is ExceptionWithoutEvent)
            {
                fireEvent = false;
            }
            else
            {
                // grab an event id and message
                msg = ex.Message;

                if (ex is ExceptionWithEvent)
                {
                    eventId = ((ExceptionWithEvent) ex).EventId;

                    // grab the hr
                    if (ex is XRLException)
                    {
                        hr = ((XRLException)ex).HResult;
                    }
                }
                else if (ex is HandlerException)
                {
                    eventId = XEvent.Id.AAM_HANDLEREQUEST_ERROR;
                    hr = XRLException.ToHResult(ex, HResult.XONLINE_E_ACTIVE_AUTH_ERROR);
                }
            }

            // We could respond with the exception text.. but we're not for security
            // reasons.
            AuthResponder.SetServerError(ctx, hr, null);
        }
        catch (Exception ex2)
        {
            eventText.Append("\r\n*********\r\n");
            eventText.Append("A new exception was thrown in the global event handler!\r\n");
            eventText.Append(ex2.ToString());

            // Just add or set this to the event that will get fired below
            msg = (fireEvent ? msg + eventText.ToString() : eventText.ToString());
            fireEvent = true;
        }
        finally
        {
            Trace.Error("ActiveAuthModule: Unhandled exception: {0}", msg);
            if (fireEvent)
            {
                Xom.NtDataDynEvent(eventId, ex, null, msg);
            }
        }
    }

    // -------------------------------------------------------------------------
    // OnMultiSettingsChanged - handles change notifications from Config. We need to build
    // our new list of ip overrides.
    // -------------------------------------------------------------------------
    public static void OnMultiSettingsChanged(object sender, MultiSettingChangeEventArgs eventArgs)
    {
        switch(eventArgs.MultiSetting)
        {
        case MultiSetting.aamodule_antidosIpOverrides:
            _IpRanges.Reload(eventArgs.ValueNew);
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the anti-dos IP overrides:\r\n" +
                       _IpRanges.ToString());
            break;
        
        case MultiSetting.aamodule_XblEnhancedKeyUsages:
            _XblEnhancedKeyUsages = eventArgs.ValueNew;
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the Xbl Enhanced Key Usages:\r\n" +
                       _XblEnhancedKeyUsages.ToString());
            break;

        case MultiSetting.aamodule_rpsSiteNames:
            _RpsSiteNames = TrimAll(eventArgs.ValueNew);
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the Rps Site Names:\r\n" +
                       _RpsSiteNames.ToString());
            break;

        case MultiSetting.aamodule_rpsDelegationSiteNames:
            _RpsDelegationSiteNames = TrimAll(eventArgs.ValueNew);
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the Rps Delegation Site Names:\r\n" +
                       _RpsDelegationSiteNames.ToString());
            break;

        case MultiSetting.aamodule_rpsDelegationOfferActions:
            _RpsDelegationOfferActions = TrimAll(eventArgs.ValueNew);
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the Rps Delegation Offer Actions:\r\n" +
                       _RpsDelegationOfferActions.ToString());
            break;

        case MultiSetting.aamodule_rpsDelegationAppIdAllowList:
            _RpsDelegationAppIdsAllowed = HashSetFromStringArray(TrimAll(eventArgs.ValueNew), MultiSetting.aamodule_rpsDelegationAppIdAllowList);
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_INFO,
                       "Successfully reloaded the Rps Delegation Allowed AppIds:\r\n" +
                       _RpsDelegationAppIdsAllowed.ToString());
            break;
 
        }
    }

    /// <summary>
    /// Trims all of the strings in a given array.
    /// </summary>
    private static string[] TrimAll (string[] toTrim)
    {
        for (int i = 0; i < toTrim.Length; ++i)
        {
            toTrim[i] = toTrim[i].Trim();
        }

        return toTrim;
    }

    /// <summary>
    /// Return a ulong HashSet from the strings in a given array.
    /// </summary>
    private static HashSet<ulong> HashSetFromStringArray(string[] values, string settingname)
    {
        HashSet<ulong> set = new HashSet<ulong>();
        ulong value;
        StringBuilder badValues = new StringBuilder();

        for (int i = 0; i < values.Length; ++i)
        {
            if (ulong.TryParse(values[i], out value))
            {
                set.Add(value);
            }
            else
            {
                badValues.Append("\n\t" + values[i]);
            }
        }
        if (0 < badValues.Length)
        {
            Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, "Error loading {0}. Invalid values:{1}", settingname, badValues.ToString());
        }

        return set;
    }

    // -------------------------------------------------------------------------
    // OnSettingsChanged - handles changes to npdb settings
    // -------------------------------------------------------------------------
    public static void OnSettingsChanged (object sender, SettingChangeEventArgs eventArgs)
    {
        // If we fail to parse, we'll throw an exception, which is how we tell Config we
        // rejected the setting. Great.
        switch(eventArgs.Setting)
        {
        case Setting.aamodule_antidosTrackingThreshold:
            _ReqTracker.SetTrackingThreshold(eventArgs.ValueNew);
            break;
        case Setting.aamodule_antidosThrottlingThreshold:
            _ReqTracker.SetThrottlingThreshold(eventArgs.ValueNew);
            break;
        case Setting.aamodule_antidosBlockingThreshold:
            _ReqTracker.SetBlockingThreshold(eventArgs.ValueNew);
            break;
        case Setting.aamodule_antidosMaxRecordsToTrack:
            _ReqTracker.MaxRecordsToTrack = int.Parse(eventArgs.ValueNew);
            break;
        case Setting.aamodule_antidosBanTimeInSeconds:
            _ReqTracker.BanTimeInSeconds = int.Parse(eventArgs.ValueNew);
            break;
        case Setting.sts_cert_subject:
            try
            {
                _XblCertificates = XblSamlToken.GetCertificateBySubjectName(eventArgs.ValueNew, false, false);
            }
            catch (XblException e)
            {
                throw new XRLExceptionWithoutEvent(e.HResult, e, e.Message);
            }
            break;
        case Setting.aamodule_useLoadBalancerSslHeaders:
            AuthHandlers.UseLoadBalancerSslHeaders = Config.ConvertBoolSetting(eventArgs.ValueNew);
            break;
        }

    }

    // -------------------------------------------------------------------------------
    // OnServiceConfigurationCreated - callback from WIF once the web.config has been 
    // loaded, but before the configuration has been handed off to the caller. We
    // can make modifications here.
    // -------------------------------------------------------------------------------
    public static void OnServiceConfigurationCreated(object sender, ServiceConfigurationCreatedEventArgs eventArgs)
    {
        string[] audienceUris = Config.GetMultiSetting(MultiSetting.aamodule_audienceUris);
        string[] trustedIssuers = Config.GetMultiSetting(MultiSetting.aamodule_trustedIssuersSubject);
        string[] serviceCertsSubject = Config.GetMultiSetting(MultiSetting.aamodule_serviceCertsSubject);

        AudienceUriMode audienceMode = (AudienceUriMode)Enum.Parse(
            typeof(AudienceUriMode), 
            Config.GetSetting(Setting.aamodule_audienceUriMode));

        X509CertificateValidationMode certValidationMode = (X509CertificateValidationMode)Enum.Parse(
            typeof(X509CertificateValidationMode),
            Config.GetSetting(Setting.aamodule_certificateValidationMode));

        X509RevocationMode certRevocationMode = (X509RevocationMode)Enum.Parse(
            typeof(X509RevocationMode),
            Config.GetSetting(Setting.aamodule_certificateRevocationMode));

        var config = eventArgs.ServiceConfiguration;

        // ------------------------------------------------------------------------------
        //<audienceUris mode="Always">
        //    <add value="https://xboxlive.com/"/>
        //</audienceUris>
        // ------------------------------------------------------------------------------
        config.AudienceRestriction.AudienceMode = audienceMode;
        foreach (string audienceStr in audienceUris)
        {
            Uri audienceUri = new Uri(audienceStr);
            if (!config.AudienceRestriction.AllowedAudienceUris.Contains(audienceUri))
            {
                config.AudienceRestriction.AllowedAudienceUris.Add(audienceUri);
            }
        }

        // ------------------------------------------------------------------------------
        //<issuerNameRegistry type="Microsoft.IdentityModel.Tokens.ConfigurationBasedIssuerNameRegistry, Microsoft.IdentityModel, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35"> 
        //    <trustedIssuers> 
        //        <add name="xsts.xboxlive.com" thumbprint="6D5764137FD74DE7BDCCB965DDB414583AC29929"/> 
        //    </trustedIssuers> 
        //</issuerNameRegistry> 
        //
        // We're going to use a custom issuer name registry, so we can use subjects instead
        // of thumbprints.
        // ------------------------------------------------------------------------------
        config.IssuerNameRegistry = new TrustedIssuerNameRegistry(trustedIssuers);

        // ------------------------------------------------------------------------------
        //<certificateValidation certificateValidationMode="PeerOrChainTrust" revocationMode="Online" />
        // ------------------------------------------------------------------------------

        config.CertificateValidationMode = certValidationMode;
        config.RevocationMode = certRevocationMode;

        // ------------------------------------------------------------------------------
        // (don't know xml, worked this out in code)
        // ------------------------------------------------------------------------------

        List<SecurityToken> serviceTokens = new List<SecurityToken>();
        for (int i = 0; i < serviceCertsSubject.Length; i++)
        {
            // Slightly odd choice of helper function, but it's used elsewhere in the aamodule.
            try
            {
                var certCollection = XblSamlToken.GetCertificateBySubjectName(serviceCertsSubject[i], true, true);
                if (certCollection != null && certCollection.Count == 1)
                {
                    X509Certificate2 certificate = certCollection[0];
                    serviceTokens.Add(new X509SecurityToken(certificate));
                }
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    String.Format("Error loading certificate {0} of {1} with subject name {2}",
                    i + 1, serviceCertsSubject.Length, serviceCertsSubject[i]));

                // Throw if no certificates could be found
                if (i == serviceCertsSubject.Length - 1 && serviceTokens.Count == 0)
                    throw;
            }
        }
        SecurityTokenResolver tokenResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(
            serviceTokens.AsReadOnly(),
            false);
        config.ServiceTokenResolver = tokenResolver;

        List<SecurityToken> issuerTokens = new List<SecurityToken>();
        for (int i = 0; i < trustedIssuers.Length; i++)
        {
            string[] tokens = trustedIssuers[i].Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string subject = tokens[0];

            // Slightly odd choice of helper function, but it's used elsewhere in the aamodule.
            try
            {
                var certCollection = XblSamlToken.GetCertificateBySubjectName(subject, false, true);
                issuerTokens.Add(new X509SecurityToken(certCollection[0]));
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    String.Format("Error loading certificate {0} of {1} with subject name {2}",
                    i + 1, trustedIssuers.Length, subject));

                // Throw if no certificates could be found
                if (i == trustedIssuers.Length - 1 && issuerTokens.Count == 0)
                    throw;
            }
        }
        SecurityTokenResolver issuerResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(
            issuerTokens.AsReadOnly(),
            false);
        config.IssuerTokenResolver = issuerResolver;

    }

    // -------------------------------------------------------------------------------
    // TrustedIssuerNameRegistry - resolves trusted issuers based on certificate
    // subject name (versus the built-in ConfigurationBasedIssuerNameRegsitry which
    // uses thumbprints).
    // -------------------------------------------------------------------------------
    public class TrustedIssuerNameRegistry : IssuerNameRegistry
    {
        private Dictionary<string, string> _TrustedSubjectNamesToIssuer;

        public TrustedIssuerNameRegistry(string[] trustedSubjectNamesAndIssuers)
        {
            _TrustedSubjectNamesToIssuer = new Dictionary<string, string>();
            foreach (string nameAndIssuer in trustedSubjectNamesAndIssuers)
            {
                if (String.IsNullOrEmpty(nameAndIssuer))
                    continue;
                string[] tokens = nameAndIssuer.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string subject = tokens[0];
                string issuer = tokens.Length >= 2 ? tokens[1] : "xsts.xboxlive.com";
                _TrustedSubjectNamesToIssuer[subject] = issuer;
            }
        }

        public override string GetIssuerName(SecurityToken securityToken)
        {
            X509SecurityToken x509Token = securityToken as X509SecurityToken;
            if (x509Token != null)
            {
                string subjectName = x509Token.Certificate.Subject;

                // Extract the "CN" portion of the name
                int i = subjectName.IndexOf("CN=");
                if (i > -1)
                {
                    i += 3;
                    int j = subjectName.IndexOf(",", i);
                    int len = (j == -1) ? subjectName.Length - i : j - i;
                    subjectName = subjectName.Substring(i, len);
                }

                string issuerName;
                if (_TrustedSubjectNamesToIssuer.TryGetValue(subjectName, out issuerName))
                {
                    return issuerName;
                }
            }
            throw new SecurityTokenException("Token signature is not trusted by the issuer name registry. SubjectName is " + 
                x509Token != null 
                ? x509Token.Certificate.SubjectName.Name
                : "<none>");
        }
    }


    // -------------------------------------------------------------------------------
    // CompleteRequest - aborts a request and returns a result to the client.
    // -------------------------------------------------------------------------------
    private static void CompleteRequest(HttpApplication application)
    {
        application.CompleteRequest();
    }


    // -------------------------------------------------------------------------------
    // HealthCheck - are we in a good state? Returns a human-readable string.
    // -------------------------------------------------------------------------------
    internal static string HealthCheck()
    {
        StringBuilder sb = new StringBuilder();

        sb.Append("\r\n");
        sb.AppendFormat("RpsSession valid     : {0}\r\n",
            ActiveAuthModule.RpsSession != null);
        sb.AppendFormat("PolicyMgr valid      : {0}\r\n",
            ActiveAuthModule.PolicyMgr != null);
        sb.AppendFormat("NumPolicies          : {0}\r\n",
            ActiveAuthModule.PolicyMgr != null ? ActiveAuthModule.PolicyMgr.Count : 0);
        sb.AppendFormat("RequestTracker state : {0}\r\n",
            ActiveAuthModule.ReqTracker != null ? ActiveAuthModule.ReqTracker.CurrentState.ToString() : "n/a");
        sb.AppendFormat("Requests in progress : {0}\r\n",
            ActiveAuthModule.ReqTracker != null ? ActiveAuthModule.ReqTracker.GlobalRequestsInProgress : 0);
        sb.AppendFormat("Active clients       : {0}\r\n",
            ActiveAuthModule.ReqTracker != null ? ActiveAuthModule.ReqTracker.GlobalActiveClients : 0);

        return sb.ToString();
    }


    // -------------------------------------------------------------------------------
    // Static properties to access HttpApplication, HttpContext, etc items
    // -------------------------------------------------------------------------------

    internal static PassportRpsWrapper RpsSession
    {
        get
        {
            if (_RpsSession == null)
                StaticInitPassport();
            return _RpsSession;
        }
    }

    internal static PolicyManager PolicyMgr
    {
        get { return _PolicyMgr; }
    }

    internal static IDictionary<string, IIEBBusinessPartner> BuisnessPartners
    {
        get { return _Partners; }
    }

    internal static RequestTracker ReqTracker
    {
        get { return _ReqTracker; }
    }

    internal static IpRangeList<IpRecord> IpRanges
    {
        get { return _IpRanges; }
    }

    internal static string PolicyIdKey
    {
        get { return (string)HttpContext.Current.Items[AuthUtils.ACTIVEAUTH_POLICY_ID_KEY]; }
        set { HttpContext.Current.Items[AuthUtils.ACTIVEAUTH_POLICY_ID_KEY] = value; }
    }

    internal static string AppPoolId
    {
        get
        {
            if (_AppPoolId == null)
            {
                // Get name of app pool to use as instance name in global counters. No
                // need to worry about multi-threaded problems here, we can stomp this all
                // we want. We have to use the env variable because the httprequest isn't
                // available when we are initializing some perf counters.
                _AppPoolId = Environment.GetEnvironmentVariable("APP_POOL_ID");
            }
            return _AppPoolId;
        }
    }

    internal static X509Certificate2Collection XblCertificates
    {
        get { return _XblCertificates; }
    }
    
    internal static string[] XblEnhancedKeyUsages
    {
        get { return _XblEnhancedKeyUsages; }
    }

    internal static string[] RpsSiteNames
    {
        get { return _RpsSiteNames; }
    }

    internal static string[] RpsDelegationSiteNames
    {
        get { return _RpsDelegationSiteNames; }
    }

    internal static string[] RpsDelegationOfferActions
    {
        get { return _RpsDelegationOfferActions; }
    }

    internal static HashSet<ulong> RpsDelegationAppIdsAllowed
    {
        get { return _RpsDelegationAppIdsAllowed; }
    }

    // Static vars

    private static object                       _ConfigLock     = new object();
    private static volatile int                 _RefCount       = 0;
    private static volatile PassportRpsWrapper  _RpsSession     = null;
    private static object                       _RpsSessionLock = new object();
    private static PolicyManager                _PolicyMgr      = null;    
    private static RequestTracker               _ReqTracker     = null;
    private static IpRangeList<IpRecord>        _IpRanges       = null;
    private static string                       _AppPoolId      = null;
    private static X509Certificate2Collection   _XblCertificates = null;
    private static string[]                     _XblEnhancedKeyUsages = null;
    private static string[]                     _RpsSiteNames   = null;
    private static string[]                     _RpsDelegationSiteNames = null;
    private static string[]                     _RpsDelegationOfferActions = null;
    private static HashSet<ulong>               _RpsDelegationAppIdsAllowed = null;

    private static IDictionary<string, IIEBBusinessPartner> _Partners = null;

    // Instance vars

    private object              _InstanceDisposeLock = new object();
    private volatile bool       _IsDisposed          = false;

}

}

