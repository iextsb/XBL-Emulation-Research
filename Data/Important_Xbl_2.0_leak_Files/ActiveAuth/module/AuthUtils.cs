// 
// AuthUtils.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// ActiveAuth utilities and constants
//
// Author: kgoodier 6/2007
//

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;

using xonline.common.service;
using xonline.server.activeauth.common;

namespace xonline.server.activeauth.module
{

// -----------------------------------------------------------------------------------
// ActiveAuthUtls class, for holding constants, static utility functions, etc.
// -----------------------------------------------------------------------------------
public class AuthUtils
{
    // Used in HttpContext items for the app-parsed url token from the app
    public const string ACTIVEAUTH_POLICY_ID_KEY       = "ActiveAuthPolicyId";

    // Used in HTTP headers
    internal const string PASSPORT_AUTH_SCHEME_TOKEN   = "WLID1.0";
    internal const string XBL1_0_AUTH_SCHEME_TOKEN     = "XBL1.0";
    internal const string XBL2_0_AUTH_SCHEME_TOKEN     = "XBL2.0";

    // ApiPolicy instance for this request.
    internal const string ACTIVEAUTH_POLICY_KEY        = "ActiveAuthApiPolicy";

    // ClientRecord instance for this request.
    internal const string ACTIVEAUTH_CLIENTRECORD_KEY  = "ActiveAuthClientRecord";

    // Default policies
    internal const string DEFAULTPOLICY_ANONYMOUS      = "/default/anonymous";
    internal const string DEFAULTPOLICY_WLID10         = "/default/wlid10";
    internal const string DEFAULTPOLICY_XBL10          = "/default/xbl10";
    internal const string DEFAULTPOLICY_XBL20          = "/default/xbl20";

    // AA claims
    public const string AACLAIM_CLIENTCERT_SUBJECTNAME = "http://schemas.microsoft.com/xbox/2011/07/claims/partner/certsubject";
    public const string AACLAIM_PARTNERID              = "http://schemas.microsoft.com/xbox/2011/07/claims/partner/id";

    // -------------------------------------------------------------------------
    // MarshallAAInfoToContext
    // 
    // Pass up the AAInfo (but actually only the fields we know about) to the 
    // HttpApplication. This is closely tied to the marshalling code in AAInfo.
    // -------------------------------------------------------------------------
    public static void MarshallAAInfoToContext(
        HttpContext ctx, 
        ulong       passportPuid, 
        string      ipAddressInternet,
        ulong       xuid,
        ulong       passportCId,
        DateTime    notAfterDateTime,
        DateTime    issueInstantDateTime,
        string      certDeviceId,
        string      samlToken,
        string      flowTokenString)
    {
        ctx.Items[AAInfo.c_CtxKey_PassportPuid]      = passportPuid;
        ctx.Items[AAInfo.c_CtxKey_IpAddressInternet] = ipAddressInternet;
        if (xuid != 0)
        {
            ctx.Items[AAInfo.c_CtxKey_LiveXuid]      = xuid;
        }
        ctx.Items[AAInfo.c_CtxKey_PassportCId]       = passportCId;
        ctx.Items[AAInfo.c_CtxKey_NotAfterDateTime]  = notAfterDateTime;
        ctx.Items[AAInfo.c_CtxKey_IssueInstantDateTime] = issueInstantDateTime;
        ctx.Items[AAInfo.c_CtxKey_certDeviceId]      = certDeviceId;
        ctx.Items[AAInfo.c_CtxKey_samlToken]         = samlToken;
        ctx.Items[AAInfo.c_CtxKey_flowToken]         = flowTokenString;
    }

    // -------------------------------------------------------------------------
    // SetPolicy - stores the ApiPolicy in the HttpContext
    // -------------------------------------------------------------------------
    internal static void SetPolicy(HttpContext ctx, ApiPolicy policy, string policyKey)
    {
        ctx.Items[ACTIVEAUTH_POLICY_KEY] = policy;
        ctx.Items[AuthCommon.ACTIVEAUTH_POLICY_IDKEY] = policyKey;
    }
    
    // -------------------------------------------------------------------------
    // GetPolicy - retrieves the ApiPolicy hanging off the HttpContext
    // -------------------------------------------------------------------------
    internal static ApiPolicy GetPolicy(HttpContext ctx)
    {
        return (ApiPolicy)ctx.Items[ACTIVEAUTH_POLICY_KEY];
    }

    // -------------------------------------------------------------------------
    // SetClientRecord - stores the ClientRecord in the HttpContext
    // -------------------------------------------------------------------------
    internal static void SetClientRecord(HttpContext ctx, ClientRecord rec)
    {
        ctx.Items[ACTIVEAUTH_CLIENTRECORD_KEY] = rec;
    }

    // -------------------------------------------------------------------------
    // GetClientRecord - retrieves the ClientRecord hanging off the HttpContext
    // -------------------------------------------------------------------------
    internal static ClientRecord GetClientRecord(HttpContext ctx)
    {
        return (ClientRecord)ctx.Items[ACTIVEAUTH_CLIENTRECORD_KEY];
    }

}

// -----------------------------------------------------------------------------------
//
// Exceptions
//
// -----------------------------------------------------------------------------------

internal class HandlerException : Exception
{
    internal HandlerException(string message) 
        : base(message) 
    { 
    }

    internal HandlerException(string format, params object[] args) 
        : base(String.Format(format, args)) 
    { 
    }

    internal new HResult HResult 
    { 
        get { HResult hr = (uint) base.HResult; return hr; }
        set { base.HResult = (int)(uint) value; } 
    }
}



}

