// 
// AuthResponder.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Handles communication with the client
// 
// Author: kgoodier 6/2007
//

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web;

using xonline.common.service;
using xonline.server.activeauth.common;

namespace xonline.server.activeauth.module
{

// -----------------------------------------------------------------------------------
// AuthResponder class 
//
// Any responses the module returns to the client should come from this class. Just call 
// one of the helper methods and complete the request.
// -----------------------------------------------------------------------------------
internal static class AuthResponder 
{

    internal static void SetAuthorizationRequired(HttpContext httpCtx, ApiPolicy policy)
    {
        SetAuthorizationRequired(httpCtx, policy, 0);
    }

    internal static void SetAuthorizationRequired(HttpContext httpCtx, ApiPolicy policy, HResult hr)
    {
        SetAuthorizationRequired(httpCtx, policy, hr.ToString());
    }

    internal static void SetAuthorizationRequired(HttpContext httpCtx, ApiPolicy policy, string fault)
    {
        // Sample response header:
        //
        // WWW-Authenticate: WLID1.0 realm="WindowsLive", fault="BadContextToken", 
        // policy="MBI", ver="4.0.1532.0"
        //
        // "fault" is optional. Do we want to include a reason?

        if (fault == null || fault == "")
        {
            fault = "";
        }
        else
        {
            fault = String.Format(", fault=\"{0}\"", fault);
        }

        string version = "0";
        if (ActiveAuthModule.RpsSession != null)
        {
            version = ActiveAuthModule.RpsSession.Version;
        }
        const string realm = "WindowsLive";
        
        string hdrVal = String.Format(
            "{0} realm=\"{1}\"{2}, policy=\"{3}\", ver=\"{4}\"",
            AuthUtils.PASSPORT_AUTH_SCHEME_TOKEN,
            realm,
            fault,
            policy.AuthenticationPolicy,
            version);

        SetAuthorizationRequired(httpCtx, hdrVal);
    }

    internal static void SetAuthorizationRequired(HttpContext httpCtx, string authenticateHeaderValue)
    {
        // 401: Unauthorized
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.Unauthorized;
        httpCtx.Response.AddHeader("WWW-Authenticate", authenticateHeaderValue);

        Trace.Normal("AuthResponder.SetAuthorizationRequired[{0}]: StatusCode {1}, WWW-Authenticate: {2}", 
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode,
                     authenticateHeaderValue);
    } 

    internal static void SetInvalidRequest(HttpContext httpCtx)
    {
        // 400: Bad Request
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.BadRequest;
        Trace.Normal("AuthResponder.SetInvalidRequest[{0}]: StatusCode {1}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode);
    }

    internal static void SetSslRequired(HttpContext httpCtx)
    {
        string message = "ssl required";

        // 403: Forbidden
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.Forbidden;
        httpCtx.Response.Write(message);
        Trace.Normal("AuthResponder.SetSslRequired[{0}]: StatusCode {1}, {2}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode, message);
    }

    internal static void SetClientCertRequired(HttpContext httpCtx)
    {
        string message = "ssl client cert required";

        // 403.7: Forbidden
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.Forbidden;
        httpCtx.Response.SubStatusCode = 7;
        httpCtx.Response.Write(message);
        Trace.Normal("AuthResponder.SetClientCertRequired[{0}]: StatusCode {1}, {2}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode, message);
    }

    internal static void SetClientCertUntrusted(HttpContext httpCtx)
    {
        string message = "ssl client cert untrusted";

        // 403.16: Forbidden
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.Forbidden;
        httpCtx.Response.SubStatusCode = 16;
        httpCtx.Response.Write(message);
        Trace.Normal("AuthResponder.SetClientCertUntrusted[{0}]: StatusCode {1}, {2}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode, message);
    }

    internal static void SetUnknownUrl(HttpContext httpCtx, string parsedUrlKey)
    {
        // 404: Not Found
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.NotFound;
        Trace.Normal("AuthResponder.SetUnknownUrl[{0}]: StatusCode {1}, ParsedUrlKey {2}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode, parsedUrlKey);
    }

    internal static void SetServerError(HttpContext httpCtx, HResult hr, string message)
    {
        // 500: Internal Server Error
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.InternalServerError;
        Trace.Normal("AuthResponder.SetServerError[{0}]: StatusCode {1}, hr = {2}, {3}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode, hr, message);

        // @@@ test only. 
        if (message != null)
        {
            httpCtx.Response.Write(message);
        }
    }

    internal static void SetServerUnavailable(HttpContext httpCtx)
    {
        // 503: Service Unavailable
        httpCtx.Response.ClearHeaders();
        httpCtx.Response.StatusCode = (int) HttpStatusCode.ServiceUnavailable;
        Trace.Normal("AuthResponder.SetServerUnavailable[{0}]: StatusCode {1}",
                     httpCtx.Request.UserHostAddress,
                     httpCtx.Response.StatusCode);
    }

}

}

