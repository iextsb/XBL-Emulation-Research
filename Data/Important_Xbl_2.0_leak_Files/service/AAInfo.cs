//
// AAInfo.cs aka ActiveAuthInfo
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// This is a class that exposes the ActiveAuth related client data from the 
// ActiveAuthModule / ActiveAuthGateway.  This is only the base class, which holds all the 
// data and has handy accessors.  There are 2 child classes that actually implement the 
// functionality to populate this class. This class can be used in more of a "read-only" 
// context, but cannot populate the LiveXuid, UserInfo, or UserPrivileges fields.
//
// To use this class directly from a standard front door (has Webstore dependency)
//  
//   #using xonline.common.service;
//   ...
//   AAInfo aainfo = AAInfoMiddleTier.Current;
//   ulong puid = aainfo.LiveXuid;
//   ... 
//
// To use this class if your component lives on the internet tier and runns the 
// aamodule.dll in-process:
//
//   #using xonline.common.service;
//   ...
//   AAInfo aainfo = AAInfoInternetTier.Current;
//   ulong puid = aainfo.LiveXuid;
//   ...
//
// To use this class in the "read-only" context:
//
//   #using xonline.common.service;
//   ...
//   AAInfo aainfo = AAInfo.Current;
//   Floken flowToken = aainfo.FlowToken;
//   ...
// 
// To use it indirectly via SGInfo (sorry for the extra step):
//
//   if (SGInfo.IsActiveAuth)
//   {
//       // This check is only necessary if your code doesn't know what tier it is being 
//       // called from, but is still capable of linking against xblsecurity.dll and
//       // Webstore libraries.
//       
//       AAInfo aainfo;
//       if (AAInfo.IsInternetTier)
//       {
//           aainfo = AAInfoInternetTier.Current;
//       }
//       else if (AAInfo.IsMiddleTier)
//       {
//           aainfo = AAInfoMiddleTier.Current;
//       }
//
//       // OR, just do AAInfo.Current for the simpler instance.
//       ...
//   }
//   else
//   {
//       SGInfo sginfo = SGInfo.Current;
//       ...
//   }
//
// You can also do the check
//
//   if (AAInfo.IsActiveAuthAvailable)
//   ...
//
// If your code can run on either the Internet tier or Middle tier, that's odd and should 
// be thought about at length. But if you insist, check the AAInfo.IsInternetTier and 
// AAInfo.IsMiddleTier properties. If you are still in doubt, just use the 
// AAInfoInternetTier class - it will work securely from any tier but incur a perf hit.
//
// Author: kgoodier 6/2007
// Updated: kgoodier 1/2009
//

using System;
using System.Web;
using System.IO;
using System.Net;
using System.Collections;
using System.Collections.Specialized;
using System.Text;
using System.Diagnostics;
using System.ServiceModel;

using xonline.common.mgmt;
using xonline.common.config;

[assembly: XomAreaDefinition(XomAreaName.aainfo)]

namespace xonline.common.service
{

public class AAInfo 
{
    // -------------------------------------------------------------------------
    // Current - this is how a consumer, like a front-door, can retrieve a  
    // previously created/found ActiveAuthInfo for a request.
    // NOTE: This only retrieves the value form the Context, and never creates
    // a new AAInfo
    // -------------------------------------------------------------------------
    public static AAInfo Current
    {
        get
        {
            HttpContextAdapter ctx = HttpContextAdapter.Current;
            AAInfo aa = (AAInfo)null;

            if (ctx != null)
            {
                // @@@ we should probably remove these 3 separate caches and collapse them 
                // to one. There are a few edge cases that still need to be worked out, 
                // namely removing AAInfoMiddleTier and AAInfoInternetTier. Until then, 
                // we'll grab from their caches, but won't put it back there.

                // Location 1/3: MiddleTier cache. It has the most hoops to jump through.
                if (aa == null)
                {
                    aa = (AAInfo)ctx.Items[c_CtxKey_AAInfoCacheMTier];
                }

                // Location 2/3: InternetTier cache.
                if (aa == null)
                {
                    aa = (AAInfo)ctx.Items[c_CtxKey_AAInfoCacheITier];
                }

                // Last chance: the "read-only" version. 
                if (aa == null)
                {
                    aa = (AAInfo)ctx.Items[c_CtxKey_AAInfoCache];
                }

                if (aa != null)
                {
                    return aa;
                }

                // Ok. Not cached. We'll deserialize from the appropriate place, but it 
                // will only be an "AAInfo" instance, so you lose some functionality.  
                // Don't call any of those "Populatexxx" functions.

                aa = new AAInfo();

                if (AAInfo.IsMiddleTier)
                {
                    // In the http headers, which would have come from the 
                    // ActiveAuthGateway.
                    if (!TryMarshallFromHeaders(ctx.Request.Headers, ref aa))
                    {
                        aa = null;
                    }
                }
                else if (AAInfo.IsInternetTier)
                {
                    // In the local context, which would have come from the 
                    // ActiveAuthModule running in our process.
                    if (!TryMarshallFromContext(ctx, ref aa))
                    {
                        aa = null;
                    }
                }

                // Put back in our cache for later use. Note our children won't grab from 
                // here.
                if (aa != null)
                {
                    ctx.Items[c_CtxKey_AAInfoCache] = aa;
                }
            }

            return aa;
        }
    }

    // -------------------------------------------------------------------------
    //
    // Public properties and accessors
    //
    // -------------------------------------------------------------------------

    public string CertDeviceId
    {
        get { return _certDeviceId; }
    }
    
    public string GamerTag
    {
        get { 
            if (null != _xblSamlToken)
                return _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_gamertag0);
            throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AAINFO_TOKEN_DATA_NOTFOUND, "GamerTag");
        }
    }
    
    public ulong PassportCId
    {
        get { 
            if (0 == _passportCId && null != _xblSamlToken)
                _passportCId = ulong.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_cid0));
            return _passportCId;
        }
    }
    
    public ulong PassportPuid
    {
        get { 
            if (0 == _passportPuid && null != _xblSamlToken)
                _passportPuid = ulong.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_puid0));
            return _passportPuid;
        }
    }

    public byte PlatformType
    {
        get { 
            if (null != _xblSamlToken)
                return byte.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_platformtype));
            throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AAINFO_TOKEN_DATA_NOTFOUND, "PlatformType");
        }
    }
    
    public string IpAddressInternet 
    {
        get { 
            return _ipAddressInternet; 
        }
    }

    public DateTime IssueInstant
    {
        get {
            if (null != _xblSamlToken)
            {
                return _xblSamlToken.NotBefore;
            }
            else
                return _issueInstantDateTime;
        }
    }

    public DateTime NotAfter
    {
        get {
            if (null != _xblSamlToken)
                return _xblSamlToken.ValidTo;
            else
                return _notAfterDateTime; 
        }
    }

    public IPAddress OriginatingIP
    {
        get
        {
            if(_originatingIP == null)
            {
                ushort srcPort = 0;
                SGAddressValidator.GetSourceAddress(HttpContextAdapter.Current, ref _originatingIP, ref srcPort);
            }

            return _originatingIP;
        }
    }

    public ulong LiveXuid
    {
        get 
        { 
            if (_liveXuid == null)
            {
                if (null == _xblSamlToken)
                {
                    XomRequestTimeElapsed startTime = new XomRequestTimeElapsed();
                    PopulateLiveXuidFromXCache();
                    if (!IsUserValid)
                    {
                        PopulateLiveXuid(); 
                    }
                    AAInfoCounters.IncLoadXuid(startTime.TimeElapsed * 1000);
                }
                else
                {
                    string value;
                    if ( _xblSamlToken.TryGetAttributeValue(XblSamlToken.name_attribute_xuid0, out value))
                    {
                        _liveXuid = ulong.Parse(value);
                    }
                    else
                    {
                        throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AAINFO_TOKEN_FIELD_NOTVALID, "LiveXuid");
                    }
                }
            }
            return (ulong)_liveXuid; 
        }
    }

    // Lighter-weight property that only looks at XCache -- currently used in common logging code
    public ulong LiveXuidFromXCache
    {
        get 
        {
            string value;
            ulong xuid = _liveXuid ?? 0;

            if (_liveXuid == null)
            {
                if (null != _xblSamlToken)
                {
                    if (_xblSamlToken.TryGetAttributeValue(XblSamlToken.name_attribute_xuid0, out value))
                    {
                        _liveXuid = xuid = ulong.Parse(value);
                    }
                }
                else
                {
                    XomRequestTimeElapsed startTime = new XomRequestTimeElapsed();
                    PopulateLiveXuidFromXCache();
                    xuid = (ulong) _liveXuid;

                    // reset in edge case where we didn't find the XUID
                    if (_liveXuid == 0)
                        _liveXuid = null;

                    AAInfoCounters.IncLoadXuid(startTime.TimeElapsed * 1000);
                }
            }

            return xuid; 
        }
    }

    // Note: This is one of many user-related fields we can expose for free, but we aren't 
    // now because no one has requested them.  Please keep this in mind.
 
    public byte CountryId
    {
        get 
        {
            if (_countryId == null)
            {
                if (null != _xblSamlToken)  // Did you mean VerifyUserCountryId? Datatypes for CountryId don't match from different AAInfo sources!
                    throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_AAINFO_TOKEN_FIELD_NOTVALID, "CountryId");

                XomRequestTimeElapsed startTime = new XomRequestTimeElapsed();
                PopulateUserInfo();
                AAInfoCounters.IncLoadUserInfo(startTime.TimeElapsed * 1000);
            }
            return (byte)_countryId;
        }
    }

    public BitArray UserPrivileges
    {
        get
        {
            if (_userPrivileges == null)
            {
                if (null == _xblSamlToken)
                {
                    XomRequestTimeElapsed startTime = new XomRequestTimeElapsed();
                    PopulateUserPrivileges();
                    AAInfoCounters.IncLoadPrivileges(startTime.TimeElapsed * 1000);
                }
                else
                {
                    PopulateUserPrivilegesFromToken();
                }
            }
            return _userPrivileges;
        }
    }

    public bool HasPrivilege(int privilege)
    {
        return UserPrivileges[privilege];
    }

    public bool IsUserValid
    {
        get { return LiveXuid > 0; }
    }

    public XblSamlToken XblSamlToken
    {
        get { return _xblSamlToken; }
    }

    public Floken FlowToken
    {
        get 
        { 
            return _flowToken; 
        }
    }

    // -------------------------------------------------------------------------
    // IsCached - returns true if AAInfo is available in the local cache, or false if not.
    // -------------------------------------------------------------------------
    public static bool IsCached
    {
        get
        {
            try
            {
                HttpContextAdapter ctx = HttpContextAdapter.Current;

                if (ctx == null)
                    return false;

                if (null != ctx.Items[c_CtxKey_AAInfoCache])
                    return true;

                if (null != ctx.Items[c_CtxKey_AAInfoCacheITier])
                    return true;

                if (null != ctx.Items[c_CtxKey_AAInfoCacheMTier])
                    return true;

                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // -------------------------------------------------------------------------
    // ClearCache - clears the AAInfo.Current AAInfo object from the HttpContext cache.  
    // Bit of a hack to work around an issue with auto-floken-grabbing code.
    // -------------------------------------------------------------------------
    public static void ClearCache()
    {
        HttpContextAdapter.Current.Items[c_CtxKey_AAInfoCache] = null;
    }

    // -------------------------------------------------------------------------
    // IsActiveAuthAvailable - returns true if AAInfo is available somewhere, either in 
    // the httpcontext (from aamodule directly) or in the http headers (from authsg 
    // forwarder).
    // @@@ DOES NOT LOOK AT THE LOCAL CACHE (it should, and we should change that once we 
    // clean up the AAInfoMiddleTier and AAInfoInternetTier mess)
    // -------------------------------------------------------------------------
    public static bool IsActiveAuthAvailable
    {
        get
        {
            return IsInternetTier || IsMiddleTier;
        }
    }

    // -------------------------------------------------------------------------
    // IsInternetTier - returns true if it appears the AAInfo is coming from the Internet 
    // tier, implying you should use AAInfoInternetTier.Current. This is not 100% reliable 
    // but is pretty good.
    // -------------------------------------------------------------------------
    public static bool IsInternetTier
    {
        get
        {
            HttpContextAdapter ctx = HttpContextAdapter.Current;

            // In context? Implies local aamodule --> Internet tier
            if (ctx != null &&
                ctx.Items[c_CtxKey_PassportPuid] != null &&
                ctx.Items[c_CtxKey_IpAddressInternet] != null)
            {
                return true;
            }

            return false;
        }
    }


    // -------------------------------------------------------------------------
    // IsMiddleTier - returns true if it appears the AAInfo is coming from the middle 
    // tier, implying you should use AAInfoMiddleTier.Current. This is not 100% reliable 
    // but is pretty good.
    // -------------------------------------------------------------------------
    public static bool IsMiddleTier
    {
        get
        {
            // In context? Implies local aamodule --> Internet tier. It's possible the 
            // sender could have included an "Authz" http header, so we need to lock this 
            // check down a bit by making sure there is also nothing in the context and 
            // the request didn't come from a real SG.
            try
            {
                HttpContextAdapter ctx = HttpContextAdapter.Current;

                if (ctx != null &&
                    ctx.Request != null &&
                    ctx.Request.Headers[XHttpHdr.AUTHZ] != null &&
                    !IsInternetTier)
                {
                    IPAddress srcIP = null;
                    ushort    srcPort  = 0;
                    SGAddressValidator.GetSourceAddress(ctx, ref srcIP, ref srcPort);

                    if (SGAddressValidator.Check(srcIP, srcPort) == SGAddressValidator.Answer.Yes)
                    {
                        Xom.NtEvent(XEvent.Id.AAINFO_INVALID_REQUEST, 
                            "IsMiddleTier: \"{0}\" header found, but request came from a real SG ({1}:{2}). XRL: {3}",
                            XHttpHdr.AUTHZ, srcIP.ToString(), srcPort, ctx.Request.Url.LocalPath
                    );

                        return false;
                    }

                    // If not from SG, or unknown (xblob case), then we're ok 
                    return true;
                }

                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // -------------------------------------------------------------------------
    //
    // Public validators (SGInfo like)
    //
    // -------------------------------------------------------------------------

    public void VerifyAttribute( string name, Object value )
    {
        bool isValid = false;
        
        if (value is byte)
            isValid = ((byte)value == byte.Parse(_xblSamlToken.GetAttributeValue(name)));
        if (value is ulong)
            isValid = ((ulong)value == ulong.Parse(_xblSamlToken.GetAttributeValue(name)));
        if (value is uint)
        {
            if (XblSamlToken.name_attribute_titleid == name)
                isValid = ((uint)value == uint.Parse(_xblSamlToken.GetAttributeValue(name), System.Globalization.NumberStyles.AllowHexSpecifier));
            else
                isValid = ((uint)value == uint.Parse(_xblSamlToken.GetAttributeValue(name)));
        }
        if (value is int)
            isValid = ((int)value == int.Parse(_xblSamlToken.GetAttributeValue(name)));
        if (value is ushort)
            isValid = ((ushort)value == ushort.Parse(_xblSamlToken.GetAttributeValue(name)));
        if (value is string)
            isValid = ((string)value == _xblSamlToken.GetAttributeValue(name));
        if (!isValid)
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyAttribute value:" + value.ToString() + " " + name + ":" + _xblSamlToken.GetAttributeValue(name)
                );
        }
    }

    public void VerifyCertDeviceId( string value )
    {
        if (value != _certDeviceId)
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyCertDeviceId value:" + value.ToString() + " CertDeviceId:" + _certDeviceId
                );
        }
    }

    public void VerifyMachineId( ulong value )
    {
        if (value != ulong.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_machineid)))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyMachineId value:" + value.ToString() + " " + XblSamlToken.name_attribute_machineid + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_machineid)
                );
        }
    }

    public void VerifyPassportId( ulong value )
    {
        if (value != PassportPuid)
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyPassportId value:" + value.ToString() + " PassportPuid:" + ((Puid)PassportPuid).ToString()
                );
        }
    }

    public void VerifyPlatformType( byte value )
    {
        if (value != byte.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_platformtype)))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyPlatformType value:" + value.ToString() + " " + XblSamlToken.name_attribute_platformtype + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_platformtype)
                );
        }
    }

    public void VerifyTitleId( uint value )
    {
        if (value != uint.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_titleid), System.Globalization.NumberStyles.AllowHexSpecifier))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyTitleId value:" + value.ToString() + " " + XblSamlToken.name_attribute_titleid + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_titleid)
                );
        }
    }

    public void VerifyTitleVersion( uint value )
    {
        if (value != uint.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_titleversion)))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyTitleVersion value:" + value.ToString() + " " + XblSamlToken.name_attribute_titleversion + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_titleversion)
                );
        }
    }

    public void VerifyUserCountryId( int value )
    {
        if (value != int.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_country0)))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyUserCountryId value:" + value.ToString() + " " + XblSamlToken.name_attribute_country0 + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_country0)
                );
        }
    }

    public void VerifyUserId( ulong value )
    {
        if (value != LiveXuid)
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyUserId value:" + value.ToString() + " LiveXuid:" + LiveXuid.ToString()
                );
        }
    }

    public void VerifyUserTier( int value )
    {
        if (value != int.Parse(_xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_tier0)))
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyUserTier value:" + value.ToString() + " " + XblSamlToken.name_attribute_tier0 + ":" + _xblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_tier0)
                );
        }
    }

    public void VerifyXblSamlToken()
    {
        if ( null == _xblSamlToken )
        {
            throw new XRLException( HResult.XONLINE_E_AUTHDATA_MISMATCH, XEvent.Id.AAINFO_DATA_VERIFICATION_ERROR, 
                "VerifyXblSamlToken value: NULL"
                );
        }
    }

    static readonly byte[] AAInfoXBancKeyPrefix = new byte[] {
        (byte)'A', (byte)'A', (byte)'I', (byte)'n', (byte)'f', (byte)'o'
    };

    public byte[] AAInfoXBancKey
    {
        get
        {
            MemoryStream ms = new MemoryStream(18);
            BinaryWriter bw = new BinaryWriter(ms);
            bw.Write(AAInfo.AAInfoXBancKeyPrefix);
            bw.Write(ProtocolVersion);  // no collisions for ZDT
            bw.Write(LiveXuid);
            return ms.ToArray();
        }
    }


    // -------------------------------------------------------------------------
    //
    // Private members below here, nothing to see, move along.
    //
    // -------------------------------------------------------------------------

    
    protected UInt32 ProtocolVersion
    {
        // Increment when wire protocol changes!
        get { return WireData.MakeSchemaVersion(2, 1); }
    }

    public bool UseXBanc
    {
        get { return _fUseXBanc; }
        set { _fUseXBanc = value; }
    }

    // -------------------------------------------------------------------------
    // MarshallToHeaders
    //
    // Input for 'headers' should come from WebClient.Headers or HttpRequest.Headers 
    // (HttpContext.Current.Request.Headers). Only used by ActiveAuthGateway.
    // -------------------------------------------------------------------------
    public static void MarshallToHeaders(
        NameValueCollection headers, 
        AAInfo              aa)
    {
        string base64string = aa.ConvertToHttpHeaderValue();
        headers[XHttpHdr.AUTHZ] = base64string;
    }

    // -------------------------------------------------------------------------
    // TryMarshallFromContext
    // -------------------------------------------------------------------------
    public static bool TryMarshallFromContext(
        HttpContext ctx, 
        ref AAInfo  aa)
    {
        return TryMarshallFromContext(new HttpContextAdapter(ctx), ref aa);
    }

    public static bool TryMarshallFromContext(
        HttpContextAdapter ctx,
        ref AAInfo aa)
    {
        ulong?      passportPuid;
        string      ipAddressInternet;
        ulong?      xuid;
        ulong?      passportCId;
        DateTime?   issueInstant;
        DateTime?   notAfter;
        string      certDeviceId;
        string      samlToken;
        string      flowTokenString;
       
        passportPuid      = (ulong?)(ctx.Items[c_CtxKey_PassportPuid]);
        ipAddressInternet = (string)(ctx.Items[c_CtxKey_IpAddressInternet]);
        xuid              = (ulong?)(ctx.Items[c_CtxKey_LiveXuid]);
        passportCId       = (ulong?)(ctx.Items[c_CtxKey_PassportCId]);
        issueInstant      = (DateTime?)(ctx.Items[c_CtxKey_IssueInstantDateTime]);
        notAfter          = (DateTime?)(ctx.Items[c_CtxKey_NotAfterDateTime]);
        certDeviceId      = (string)(ctx.Items[c_CtxKey_certDeviceId]);
        samlToken         = (string)(ctx.Items[c_CtxKey_samlToken]);
        flowTokenString   = (string)(ctx.Items[c_CtxKey_flowToken]);
        
       
        // Passport puid and ip address are required. xuid is optional.
        if (passportPuid == null ||
            ipAddressInternet == null)
        {
            return false;
        }

        aa._passportPuid = (ulong)passportPuid;
        aa._ipAddressInternet = ipAddressInternet;
        if (xuid != null)
        {
            aa._liveXuid = xuid;
        }
        aa._passportCId = (ulong)passportCId;
        aa._issueInstantDateTime = (DateTime)issueInstant;
        aa._notAfterDateTime = (DateTime)notAfter;
        aa._certDeviceId = certDeviceId;
        aa._samlToken = samlToken;
        aa._flowToken = new Floken(flowTokenString);
        if ( 0 < aa._samlToken.Length )
        {
            aa._xblSamlToken = new XblSamlToken( aa._samlToken );
        }
        
        return true;
    }

    // -------------------------------------------------------------------------
    // TryMarshallFromHeaders
    // -------------------------------------------------------------------------
    public static bool TryMarshallFromHeaders(
        NameValueCollection headers, 
        ref AAInfo          aa)
    {
        string base64string = headers[XHttpHdr.AUTHZ];
        if (base64string == null)
        {
            return false;
        }

        aa.ReadFromHttpHeaderValue(base64string);
        return true;
    }

    // -------------------------------------------------------------------------
    // CreateFromAuthZHeader
    // -------------------------------------------------------------------------
    public static AAInfo CreateFromAuthZHeader(
        string              authzHdr)
    {
        AAInfo aa = new AAInfo();
        aa.ReadFromHttpHeaderValue(authzHdr);
        return aa;
    }

    // -------------------------------------------------------------------------
    // BitArrayToIntArray - convert the user privileges from a BitArray to an int[] array. 
    // Useful for serialization and such.
    // -------------------------------------------------------------------------
    public static int[] BitArrayToIntArray(BitArray userPrivileges)
    {
        if (userPrivileges == null)
            return null;

        // I hate using int instead of uint, but the BitArray constructor takes in an int 
        // array, so we're kinda stuck using it.
        int[] privs = new int[(userPrivileges.Length+31) / 32]; // round up
        for (int bit = 0; bit < userPrivileges.Length; bit++)
        {
            if (userPrivileges[bit])
            {
                privs[bit / 32] |= (1 << (bit % 32));
            }
        }
        return privs;
    }


    // -------------------------------------------------------------------------
    // AAInfo default constructor 
    // 
    // Doesn't do much, unlike SGInfo.  
    // -------------------------------------------------------------------------
    protected AAInfo()
    {
        _fUseXBanc = true;

        _passportPuid = 0;
        _ipAddressInternet = null;
        _liveXuid = null;
        _countryId = null;
        _userPrivileges = null;
        _originatingIP = null;
    }

    // -------------------------------------------------------------------------
    // AAInfo marshalling constructor
    //
    // Used by the marshalling code
    // -------------------------------------------------------------------------
    protected AAInfo(ulong passportPuid, string ipAddressInternet)
        : this()
    {
        _passportPuid = passportPuid;
        _ipAddressInternet = ipAddressInternet;
    }


    // -------------------------------------------------------------------------
    // ConvertToHttpHeaderValue - serializes object into a base64 encoded string for use 
    // in an HTTP header.
    // -------------------------------------------------------------------------
    protected string ConvertToHttpHeaderValue()
    {
        MemoryStream ms = new MemoryStream(500); // very rough guess of size
        BinaryWriter bw = new BinaryWriter(ms);

        bw.Write(FullQualifiedName); 
        bw.Write(ProtocolVersion); 
        bw.Write(_passportPuid);
        bw.Write(_ipAddressInternet);
        if (_liveXuid != null)
        {
            bw.Write((ulong)_liveXuid);
        }
        else
        {
            bw.Write((ulong)0);
        }
        bw.Write(_passportCId);
        bw.Write(_issueInstantDateTime.ToBinary());
        bw.Write(_notAfterDateTime.ToBinary());
        bw.Write(_certDeviceId);
        bw.Write(_samlToken);
        _flowToken.Write(bw);

        // we don't write the extra fields. at the moment, the only time we need to 
        // serialize this object is for the authsg to send it to a front door, and in that 
        // case, only the passportPuid and ipAddressInternet are available to the authsg.
        
        return Convert.ToBase64String(ms.ToArray());  // .net call
    }
    
    // -------------------------------------------------------------------------
    // ReadFromHttpHeaderValue - populates object from base64 encoded string that comes 
    // from a HTTP header.
    // -------------------------------------------------------------------------
    protected void ReadFromHttpHeaderValue(string base64string)
    {
        byte[] bytes = Convert.FromBase64String(base64string);
        MemoryStream ms = new MemoryStream(bytes);
        BinaryReader br = new BinaryReader(ms);

        string fullQualifiedName = br.ReadString();  // interesting, but ignored for now
        uint protocolVersion     = br.ReadUInt32();
        //if (protocolVersion > ProtocolVersion)
        //{
        //    throw new Exception(String.Format(
        //        "Version mismatch: Expected name {0}, ver {1}. Got name {2}, ver {3}.",
        //        FullQualifiedName,
        //        ProtocolVersion,
        //        fullQualifiedName,
        //        protocolVersion));
        //}

        _passportPuid            = br.ReadUInt64();
        _ipAddressInternet       = br.ReadString();

        if (protocolVersion >= WireData.MakeSchemaVersion(1, 1))
        {
            ulong xuid           = br.ReadUInt64();
            if (xuid > 0)
            {
                _liveXuid = xuid;
            }

            _passportCId            = br.ReadUInt64();
            _issueInstantDateTime   = DateTime.FromBinary(br.ReadInt64());
            _notAfterDateTime       = DateTime.FromBinary(br.ReadInt64());
            _certDeviceId           = br.ReadString();
            _samlToken              = br.ReadString();

            if ( 0 < _samlToken.Length )
            {
                _xblSamlToken = new XblSamlToken( _samlToken );
            }
        }
        if (protocolVersion >= WireData.MakeSchemaVersion(2, 1))
        {
            _flowToken              = new Floken(br);
        }
        
    }

    // -------------------------------------------------------------------------
    // PopulateLiveXuidFromXCache - look up passport puid in xcache and map to a live 
    // xuid.  
    //
    // Inputs  : _passportPuid
    // Outputs : _liveXuid (will be 0 if lookup failed)
    // -------------------------------------------------------------------------
    protected void PopulateLiveXuidFromXCache()
    {
        _liveXuid = 0;  // never null

        if (PassportPuid == 0)
        {
            Xom.Trace(XomAreaName.aainfo, LogLevel.L_WARNING, "PopulateLiveXuidFromXCache: passportpuid is 0, can't look up user");
            return;
        }

        // if this code appears to be running in a server context, try using
        // XCache to lookup the user puid rather than making a separate stored
        // procedure call to UODB.
        if (HttpContextAdapter.Current != null)
        {
            try
            {
                _liveXuid = XCache.LookupPUID(PassportPuid);
            }
            catch (Exception e)
            {
                // @@@ event here?
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_ERROR, "XCache: XCache exception: " + e.Message);
            }
        }
        if (_liveXuid > 0)
        {
            AAInfoCounters.IncXCacheHits();
            Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW, 
                     String.Format("XCache: ppuid 0x{0:X} mapped to xuid 0x{1:X}", 
                     PassportPuid, _liveXuid));
        }
        else
        {
            AAInfoCounters.IncXCacheMisses();
            Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL, 
                     String.Format("XCache: ppuid 0x{0:X} not found", 
                     PassportPuid));
        }
    }

    protected void PopulateUserPrivilegesFromToken()
    {
        _userPrivileges = new BitArray(XOn.XONLINE_MAX_PRIVILEGE_ID);
        string userPrivileges;

        if (_xblSamlToken.TryGetAttributeValue(XblSamlToken.name_attribute_privileges0, out userPrivileges))
        {
            string[] privileges = userPrivileges.Split(',');

            foreach (string privilege in privileges)
            {
                _userPrivileges[int.Parse(privilege)] = true;
            }
        }
    }
    
    // -------------------------------------------------------------------------
    // TryGetFromXBanc - try to populate class from the XBanc cache
    //
    // Returns true if succeeded, or false if entry wasn't found in XBanc.
    // -------------------------------------------------------------------------
    protected bool TryGetFromXBanc()
    {
        if (!UseXBanc || !IsUserValid)
        {
            return false;
        }

        XBanc xb = new XBanc();
        byte[] xbancValue;
        HResult hr = xb.Query(AAInfoXBancKey, out xbancValue);

        if (! hr.IsOk())
        {
            // xbanc will log an event for most codes, but not S_FALSE (not found) or 
            // E_INVALIDARG.
            if (hr == HResult.S_FALSE)
            {
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL,
                         String.Format("XBanc.Query: LiveXuid 0x{0:X} not found", LiveXuid));
            }
            else if (hr == HResult.E_INVALIDARG)
            {
                // @@@ log event instead of trace
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_ERROR, "XBanc.Query: invalid args!");
            }
            else
            {
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_ERROR, 
                         String.Format("XBanc.Query: failed with hr = {0}", hr));
            }
            AAInfoCounters.IncXBancMisses();
            return false;
        }
        
        Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW,
                 String.Format("XBanc: found entry for xuid 0x{0:X}.",
                 LiveXuid));

        // Deserialize from xbanc value

        MemoryStream ms = new MemoryStream(xbancValue);
        BinaryReader br = new BinaryReader(ms);

        _countryId = br.ReadByte();
        byte[] privs = br.ReadBytes(XOn.XONLINE_NUM_PRIVILEGE_DWORDS * 4);
        _userPrivileges = new BitArray(privs);
        Debug.Assert(_userPrivileges.Length == XOn.XONLINE_MAX_PRIVILEGE_ID);

        AAInfoCounters.IncXBancHits();
        return true;
    }

    // -------------------------------------------------------------------------
    // PutToXBanc - cache ourself to XBanc
    //
    // Returns true if successfully inserted into XBanc, or false if an error occurred.
    // -------------------------------------------------------------------------
    protected bool PutToXBanc()
    {
        if (!UseXBanc)
        {
            return false;
        }

        // Serialize to xbanc value

        MemoryStream ms = new MemoryStream(50);
        BinaryWriter bw = new BinaryWriter(ms);

        bw.Write(CountryId);
        int[] privs = BitArrayToIntArray(UserPrivileges);
        Debug.Assert(privs.Length == XOn.XONLINE_NUM_PRIVILEGE_DWORDS);
        for (int i = 0; i < privs.Length; i++)
        {
            bw.Write(privs[i]);
        }
        
        byte[] xbancValue = ms.ToArray();
       
        XBanc xb = new XBanc();
        uint expirationTimeInSeconds = Config.GetUIntSetting(Setting.aainfo_xbancExpirationInSeconds);
        HResult hr = xb.Insert(
            AAInfoXBancKey,
            xbancValue,
            expirationTimeInSeconds,    // absolute time
            0);                         // sliding time

        if (hr != HResult.S_OK)
        {
            if (hr == HResult.S_FALSE || hr == HResult.E_ACCESSDENIED)
            {
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL,
                         String.Format("Xbanc.SetData: data already existed for LiveXuid 0x{0:X}", LiveXuid));
                // entry IS there, we just didn't put it there.
                return true;
            }
            else if (hr == HResult.E_INVALIDARG)
            {
                // @@@ log event instead of trace
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_ERROR, "XBanc.SetData: invalid args!");
            }
            else
            {
                Xom.Trace(XomAreaName.aainfo, LogLevel.L_ERROR,
                         String.Format("XBanc.SetData: failed with hr = {0}", hr));
            }
            return false;
        }

        return true;
    }


    // -------------------------------------------------------------------------
    //
    // Constants used internally. Don't reference them unless your name is 
    // ActiveAuthModule.
    //
    // -------------------------------------------------------------------------

    public const string c_CtxKey_PassportPuid         = "AAInfo_PassportPuid";
    public const string c_CtxKey_IpAddressInternet    = "AAInfo_IpAddressInternet";
    public const string c_CtxKey_LiveXuid             = "AAInfo_LiveXuid";
    public const string c_CtxKey_PassportCId          = "AAInfo_PassportCId";
    public const string c_CtxKey_NotAfterDateTime     = "AAInfo_NotAfterDateTime";
    public const string c_CtxKey_IssueInstantDateTime = "AAInfo_IssueInstantDateTime";
    public const string c_CtxKey_certDeviceId         = "AAInfo_certDeviceId";
    public const string c_CtxKey_samlToken            = "AAInfo_samlToken";
    public const string c_CtxKey_flowToken            = "AAInfo_flowToken";
    public const string c_CtxKey_AAInfoCacheITier     = "AAInfo_CacheCurrentInternetTier";
    public const string c_CtxKey_AAInfoCacheMTier     = "AAInfo_CacheCurrentMiddleTier";
    public const string c_CtxKey_AAInfoCache          = "AAInfo_CacheCurrent";

    protected string FullQualifiedName
    {
        get { return this.GetType().AssemblyQualifiedName; } 
    }


    // -------------------------------------------------------------------------
    //
    // Private members for holding state
    //
    // -------------------------------------------------------------------------

    protected bool          _fUseXBanc;

    // Native properties
    //
    // These come from ActiveAuthModule

    protected ulong         _passportPuid;
    protected string        _ipAddressInternet;
    protected ulong         _passportCId;
    protected DateTime      _notAfterDateTime;
    protected DateTime      _issueInstantDateTime;
    protected string        _certDeviceId;
    protected string        _samlToken;
    protected XblSamlToken  _xblSamlToken;
    protected Floken        _flowToken = Floken.None;

    // AuthSG ip when MiddleTier, otherwise an External IP
    protected IPAddress     _originatingIP;

    // Extended properties
    //
    // We have to look these up. We do it on-demand.

    protected ulong?        _liveXuid;
    protected int?          _countryId;
    protected BitArray      _userPrivileges;

    // -------------------------------------------------------------------------
    //
    // Virtual methods, to be implemented by the children.
    //
    // We'll provide no implementation so that we can still use AAInfo in a "read-only" 
    // manner, but you can't call these methods.
    //
    // -------------------------------------------------------------------------

    virtual protected void PopulateLiveXuid()
    {
        throw new NotImplementedException("Not implemented in AAInfo. Please use AAInfoMiddlerTier or AAInfoInternetTier.");
    }

    virtual protected void PopulateUserInfo()
    {
        throw new NotImplementedException("Not implemented in AAInfo. Please use AAInfoMiddlerTier or AAInfoInternetTier.");
    }

    virtual protected void PopulateUserPrivileges()
    {
        throw new NotImplementedException("Not implemented in AAInfo. Please use AAInfoMiddlerTier or AAInfoInternetTier.");
    }

    // -------------------------------------------------------------------------
    //
    // Override(s).
    //
    // -------------------------------------------------------------------------

    public override string ToString()
    {
        try
        {
            StringBuilder bldr = new StringBuilder();

            bldr.Append("InternetIP:  ");
            bldr.Append(IpAddressInternet.ToString());
            bldr.Append("\r\nOriginatingIP:    ");
            bldr.Append(OriginatingIP.ToString());
            bldr.Append("\r\nPassportPuid:   0x");
            bldr.Append(PassportPuid.ToString("X"));
            bldr.Append("\r\nLiveXuid:  0x");
            bldr.Append(LiveXuidFromXCache.ToString("X"));

            if(_countryId != null)
            {
                bldr.Append("\r\nCountryId:   ");
                bldr.Append(((int)_countryId).ToString());
            }

            return bldr.ToString();
        }
        catch(Exception e)
        {
            return "Error building AAInfo.ToString(): " + e.ToString();
        }
    }

}


[XomPerformanceCounterCategoryAttr( "AAInfo", "Xbox Live Active Auth Info", true )]
public class AAInfoCounters : XomPerformanceCounterCategory
{
    // Rate: Load Privileges
    // Rate: Load UserInfo
    // Rate: Load Xuid
    // Rate: XBanc AAInfo hits
    // Rate: XBanc AAInfo misses
    // Rate: XCache Xuid hits
    // Rate: XCache Xuid misses
    // Time: Avg Load Privileges (ms)
    // Time: Avg Load UserInfo (ms)
    // Time: Avg Load Xuid (ms)
    // Total: Load Privileges
    // Total: Load UserInfo
    // Total: Load Xuid
    // Total: XBanc AAInfo hits
    // Total: XBanc AAInfo misses
    // Total: XCache Xuid hits
    // Total: XCache Xuid misses
    
    [XomPerformanceCounterAttr(
        "Rate: Load Privileges",
        "Load Privileges calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateLoadPrivileges;

    [XomPerformanceCounterAttr(
        "Rate: Load UserInfo",
        "Load UserInfo calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateLoadUserInfo;

    [XomPerformanceCounterAttr(
        "Rate: Load Xuid",
        "Load Xuid calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateLoadXuid;

    [XomPerformanceCounterAttr(
        "Rate: XBanc AAInfo hits",
        "XBanc AAInfo hits calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateXBancHits;

    [XomPerformanceCounterAttr(
        "Rate: XBanc AAInfo misses",
        "XBanc AAInfo misses calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateXBancMisses;

    [XomPerformanceCounterAttr(
        "Rate: XCache Xuid hits",
        "XCache Xuid hits calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateXCacheHits;

    [XomPerformanceCounterAttr(
        "Rate: XCache Xuid misses",
        "XCache Xuid misses calls per second",
         PerformanceCounterType.RateOfCountsPerSecond32)]
    public PerformanceCounter RateXCacheMisses;


    [XomPerformanceCounterAttr(
        "Time: Avg Load Privileges (ms)",
        "Average time to load privileges, in milliseconds",
         PerformanceCounterType.AverageTimer32)]
    public PerformanceCounter TimeLoadPrivileges;

    [XomPerformanceCounterAttr(
        "Time: Avg Load Privileges (base)",
        "Avg Load Privileges (base)",
         PerformanceCounterType.AverageBase)]
    public PerformanceCounter TimeLoadPrivilegesBase;

    [XomPerformanceCounterAttr(
        "Time: Avg Load UserInfo (ms)",
        "Average time to load userinfo, in milliseconds",
         PerformanceCounterType.AverageTimer32)]
    public PerformanceCounter TimeLoadUserInfo;

    [XomPerformanceCounterAttr(
        "Time: Avg Load UserInfo (base)",
        "Avg Load UserInfo (base)",
         PerformanceCounterType.AverageBase)]
    public PerformanceCounter TimeLoadUserInfoBase;

    [XomPerformanceCounterAttr(
        "Time: Avg Load Xuid (ms)",
        "Average time to load xuid, in milliseconds",
         PerformanceCounterType.AverageTimer32)]
    public PerformanceCounter TimeLoadXuid;
    
    [XomPerformanceCounterAttr(
        "Time: Avg Load Xuid (base)",
        "Avg Load Xuid (base)",
         PerformanceCounterType.AverageBase)]
    public PerformanceCounter TimeLoadXuidBase;


    [XomPerformanceCounterAttr(
        "Total: Load Privileges",
        "Load Privileges total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalLoadPrivileges;

    [XomPerformanceCounterAttr(
        "Total: Load UserInfo",
        "Load UserInfo total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalLoadUserInfo;

    [XomPerformanceCounterAttr(
        "Total: Load Xuid",
        "Load Xuid total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalLoadXuid;

    [XomPerformanceCounterAttr(
        "Total: XBanc AAInfo hits",
        "XBanc AAInfo hits total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalXBancHits;

    [XomPerformanceCounterAttr(
        "Total: XBanc AAInfo misses",
        "XBanc AAInfo misses total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalXBancMisses;

    [XomPerformanceCounterAttr(
        "Total: XCache Xuid hits",
        "XCache Xuid hits total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalXCacheHits;

    [XomPerformanceCounterAttr(
        "Total: XCache Xuid misses",
        "XCache Xuid misses total calls",
         PerformanceCounterType.NumberOfItems64)]
    public PerformanceCounter TotalXCacheMisses;

    static public AAInfoCounters Counters = new AAInfoCounters();

    static public void IncLoadPrivileges(long elapsedTime)
    {
        Counters.RateLoadPrivileges.Increment();
        Counters.TotalLoadPrivileges.Increment();
        Counters.TimeLoadPrivileges.IncrementBy(elapsedTime);
        Counters.TimeLoadPrivilegesBase.Increment();
    }

    static public void IncLoadUserInfo(long elapsedTime)
    {
        Counters.RateLoadUserInfo.Increment();
        Counters.TotalLoadUserInfo.Increment();
        Counters.TimeLoadUserInfo.IncrementBy(elapsedTime);
        Counters.TimeLoadUserInfoBase.Increment();
    }

    static public void IncLoadXuid(long elapsedTime)
    {
        Counters.RateLoadXuid.Increment();
        Counters.TotalLoadXuid.Increment();
        Counters.TimeLoadXuid.IncrementBy(elapsedTime);
        Counters.TimeLoadXuidBase.Increment();
    }

    static public void IncXBancHits()
    {
        Counters.RateXBancHits.Increment();
        Counters.TotalXBancHits.Increment();
    }

    static public void IncXBancMisses()
    {
        Counters.RateXBancMisses.Increment();
        Counters.TotalXBancMisses.Increment();
    }

    static public void IncXCacheHits()
    {
        Counters.RateXCacheHits.Increment();
        Counters.TotalXCacheHits.Increment();
    }

    static public void IncXCacheMisses()
    {
        Counters.RateXCacheMisses.Increment();
        Counters.TotalXCacheMisses.Increment();
    }


}


}

