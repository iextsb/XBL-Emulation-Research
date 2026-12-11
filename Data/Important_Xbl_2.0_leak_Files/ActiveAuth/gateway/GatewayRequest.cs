//
// Gateway Request
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Gateway Service
// Xbox Online Service
//
// Author: kgoodier June 2007
//

using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using System.Web;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;

using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth;

using xonline.server.activeauth.common;

namespace xonline.server.activeauth.gateway
{

public class GatewayRequest : IHttpAsyncHandler
{
    public bool IsReusable
    {
        // Why not? We don't store state across invocations.
        get { return true; }
    }

    public GatewayRequest()
    {
        Trace.High("------------------------------------------------------------------------");
        Trace.High("AuthSG GatewayRequest Constructor");
        Trace.High("------------------------------------------------------------------------");

        if (AuthConfig.MaxConcurrentConnections > 0)
        {
            ServicePointManager.DefaultConnectionLimit = AuthConfig.MaxConcurrentConnections;
        }
    }

    public void ProcessRequest(HttpContext context)
    {
        Trace.Error("ProcessRequest called");
        throw new InvalidOperationException();
    }

    public IAsyncResult BeginProcessRequest(
        HttpContext ctx,
        AsyncCallback cb,
        object extraData)
    {
        AsyncOperation asyncOp          = new AsyncOperation(ctx, cb, extraData);
        string         routingKey   = "";
        string         httpMethod       = "";
        bool isRoutedByHostName = false;
        // Verify some stuffs.
        //
        // Probably need to parse the url. Decide on a destination.
        try {

            // get the routing key from the URL
            routingKey = ctx.Request.Url.AbsolutePath.ToLower();
            if ( routingKey == null)
            {

                // Bad Request from Client
                ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400

                // log the request and throw an error
                throw new ExceptionWithEventId(
                    XEvent.Id.AAGW_HACK_URL,
                    "AuthSg: No URL was specified in the request header. " +
                    "This could be a hacker. Please Monitor."
                    );
            }

            // Get the VERB that was used for this request
            httpMethod = ctx.Request.HttpMethod.ToUpper();

            // lookup the services host name
            if ( GatewayApp.Services == null)
            {

                // Server Config Error
                ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError; // 500

                // log the request and throw an error
                throw new ExceptionWithEventId(
                    XEvent.Id.AAGW_CONFIG_SERVICE_TABLE,
                    "AuthSg: No Service Table Exists. AuthSg should have " +
                    "services for request forwarding."
                    );
            }

            //Gateway has to build its own dictionary of policies
            //and to look them up it also has to build its own key
            //from the request.
            //Incoming and outgoing allow lists are now per activeauth policy
            //so we have to lookup the individual policy and check in its
            //incoming list to see if all is good. 
            string policyKey = ctx.Items[AuthCommon.ACTIVEAUTH_POLICY_IDKEY].ToString();

            ApiPolicy apPolicy = null;
            string toAddress = null;

            if (!String.IsNullOrEmpty(policyKey))
            {
                apPolicy = GatewayApp.GatewayPolicyManager.LookupPolicy(policyKey);
            }

            if ((apPolicy == null) || (!apPolicy.IsValid))
            {
                Trace.Low(
                        "GateWay LookupPolicy found nothing Policy:{0} Verb:{1} URL:{2} Dest:{3}",
                        policyKey,
                        httpMethod,
                        routingKey,
                        toAddress
                        );

                // Bad Request from Client
                ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400

                // Log the request and throw an error
                throw new ExceptionWithEventId(
                    XEvent.Id.AAGW_HACK_URL,
                    "AuthSg: The policy [" + policyKey +
                    "] is not found in policy lookup. Please Monitor."
                    );
            }

            IRouteInfo route;

            // the first content length  check  is  against  the
            // overall maximum defined by the HTTP runtime (IIS)

            int contentLength = ctx.Request.ContentLength;

            if (contentLength > GatewayApp.GatewayMaximumRequestLength)
            {
                ctx.Response.StatusCode = (int) HttpStatusCode.RequestEntityTooLarge;
                throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Request exceeds maximum length, {0}", GatewayApp.GatewayMaximumRequestLength);
            }

            // now look up the route so we can check against
            // the specific policy configured for it

            if (GatewayApp.TryLookupRoutingPolicy(apPolicy, routingKey, out route))
            {
                // We know the URL and recognize it as valid at this point. 
                if (route.IsXRLMapping)
                {
                    asyncOp.Xrl = routingKey;
                }

                // Check the length of the URL is acceptable

                if (routingKey.Length > route.MaxUrlLength)
                {
                    ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400
                    throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "URL exceeds maximum length for service {0}, {1}", routingKey, route.MaxUrlLength);
                }

                // Check the query string is acceptable

                if (ctx.Request.Url.Query.Length > route.MaxQueryStringLength)
                {
                    ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400
                    throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Query string exceeds maximum length for service {0}, {1}", routingKey, route.MaxQueryStringLength);
                }

                // This second content length is against the limit
                // defined within t_xrl_virtual_interface_mappings

                if (route.MaxContentLength != -1 && contentLength > route.MaxContentLength)
                {
                    ctx.Response.StatusCode = (int)HttpStatusCode.RequestEntityTooLarge; // 413
                    throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Request exceeds maximum length for service {0}, {1}", routingKey, route.MaxContentLength);
                }

                if (route.IsXRLMapping)
                {
                    ServiceNode service = route as ServiceNode;

                    GatewayGlobalCounters.Counters.BytesRecvPerSec.IncrementBy(contentLength);

                    // Grab the virtual interface
                    IVirtualInterfaceInfo serviceVInterface = Config.GetVirtualInterface(
                        service._viface,
                        service._siteid
                        );

                    // Send request through to front door
                    toAddress = "http://" +
                                serviceVInterface.IPAddressString +
                                ":" +
                                serviceVInterface.Port.ToString() +
                                ctx.Request.Url.AbsolutePath +
                                ctx.Request.Url.Query;

                }
                else
                {
                    // Send request through to remapped host, don't touch path.
                    toAddress = "http://" +
                                ((ApiPolicyRouteInfo) route).HostNameMapping +
                                ctx.Request.Url.AbsolutePath +
                                ctx.Request.Url.Query;

                    isRoutedByHostName = true;
                }
            }
            else
            {
                // Bad Request from Client
                ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400

                // Log the request and throw an error
                throw new ExceptionWithEventId(
                    XEvent.Id.AAGW_HACK_UNKNOWN_SERVICE,
                    "AuthSg: The routeing key " + routingKey.ToString() +
                    " is unknown to AuthSg. This could be a hacker. " +
                    "Please Monitor."
                    );
            }

            // Store information for future logging
            asyncOp.ToAddress     = toAddress;
            Trace.Normal(
                "BPR - Verb:{0} Host: {1} URL:{2} Dest:{3} Length:{4}",
                httpMethod,
                ctx.Request.Url.Host,
                routingKey,
                toAddress,
                contentLength
                );

            // Create our request object with the url
            HttpWebRequest webReq = (HttpWebRequest)WebRequest.Create(toAddress);
            
            // Useful inside the callbacks
            asyncOp.Request = webReq;

            // Don't let IIS blow away failure bodies on routed calls
            if (isRoutedByHostName)
            {
                ctx.Response.TrySkipIisCustomErrors = true;
            }
            
            if (!AuthConfig.EnableRequestPipelining)
            {
                //Pipelineing is enabled by default
                webReq.Pipelined = false;
            }

            // Forward headers. Only do ones in the allowlist.
            //
            // Important note: make sure we strip out any AAInfo-related headers
            // from the client's request, particularly the "Authz" header that
            // is used by us to pass the AAInfo to the front door. The allowlist
            // does this now, but if we move to a denylist in the future, watch
            // out.

            if (apPolicy.IsValid)
            {
                foreach (string hdrKey in ctx.Request.Headers)
                {
                  if ((apPolicy.AllowListHeaderSetIncoming != null) && apPolicy.AllowListHeaderSetIncoming.Contains(hdrKey))
                    {
                        Trace.Low(
                            "BPR - Verb:{0} URL:{1} Dest:{2} Header[{3}]:{4}",
                            httpMethod,
                            routingKey,
                            toAddress,
                            hdrKey,
                            ctx.Request.Headers[hdrKey]
                            );

                        // use special copy function that knows how to deal
                        // with setters and getters for the special headers

                        RequestHeaderHandler.Copy(hdrKey, ctx.Request, webReq);
                    }
                }
            }

            // Insert ActiveAuthInfo stuff here by retrieving from HttpContext
            // and inserting into the headers of the request we're about to
            // forward.
            AAInfo aa = AAInfoInternetTier.Current;
            if (aa == null)
            {
                // We'll pass this through for now, especially since we may want
                // to test the gateway without having the ActiveAuthModule
                // configured. But we should consider making it a fatal error in
                // the future.
                Trace.Error(
                    "ActiveAuthModule did not provide AAInfo in the HttpContext"
                    );
            }
            else
            {
                AAInfo.MarshallToHeaders(webReq.Headers, aa);
            }

            // Take the current IClaimsPrincipal -- from XblAuthProtocolModule or WIF
            // or other -- and serialize it in a custom small format (XAuthdata). Put
            // that in the "Authorization" header for the caller.
            webReq.SetXAuthdata(Thread.CurrentPrincipal as IClaimsPrincipal);

            // Start real work here.

            try
            {
                if ((httpMethod == "GET") || (httpMethod == "DELETE"))
                {
                    webReq.Method = httpMethod;
                    BeginGetResponse(asyncOp);
                }
                else if ((httpMethod == "POST") || (httpMethod == "PUT"))
                {
                    webReq.Method = httpMethod;

                    if (contentLength > 0)
                        BeginGetRequestStream(asyncOp);
                    else
                    {
                        BeginGetResponse(asyncOp);
                    }
                }
                else
                {
                    // Unrecognized verb
                    Trace.Error(
                        "BPR - Bad Verb - Verb:{0} URL:{1} Dest:{2}",
                        httpMethod,
                        routingKey,
                        toAddress
                        );

                    Xom.NtEvent(XEvent.Id.AAGW_HACK_UNKNOWN_SERVICE,
                        "AuthSg: The HttpMethod Verb " + httpMethod.ToString() +
                        " is unknown to AuthSg. This could be a hacker. " +
                        "Please Monitor."
                    );
                    
                    ctx.Response.StatusCode = (int)HttpStatusCode.MethodNotAllowed; // 405
                    asyncOp.CompleteRequest();
                }
            }
            catch (Exception e)
            {
                // This will call asyncOp.CompleteRequest
                HandleException(e, asyncOp);
            }
        }
        catch (Exception e)
        {
            Trace.Error(
                "BPR - Error - Verb:{0} URL:{1} Error:{2}",
                httpMethod,
                routingKey,
                e.Message
                );

            // if we did not set the status code up above, then
            // make it 500.  this assumes we never set  to  200

            if (ctx.Response.StatusCode == (int) HttpStatusCode.OK)
            {
                // Server Error
                ctx.Response.StatusCode = (int) HttpStatusCode.InternalServerError; // 500
            }

            // Call into FEAPP to log the exception
            FrontEndApp.LogException(ctx,e,false);

            asyncOp.CompleteRequest();
        }
        finally
        {
            if (asyncOp.Xrl != null)
                FrontEndApp.XrlCounters(ctx).RequestsInProgress.Increment();
            else
                FrontEndApp.XrlCounters("_unknown_").RequestsInProgress.Increment();
        }
        
        return asyncOp;
    }

    // ------------------------------------------------------------------------
    // EndProcessRequest - callback from IIS/ASP.NET when request has been completed.
    // ------------------------------------------------------------------------
    public void EndProcessRequest(IAsyncResult ar)
    {
        // Let's do some logging. As long as we didn't forget to complete the
        // request (and don't throw an exception here), we should always get a
        // logline. This is good.
        AsyncOperation asyncOp = ar as AsyncOperation;
        if (asyncOp != null)
        {
            HttpContext ctx              = asyncOp.Context;

            // FEAPP perf counters
            IFrontEndAppCounters xrlCounters;
            if (asyncOp.Xrl != null)
                xrlCounters = FrontEndApp.XrlCounters(ctx);
            else
                xrlCounters = FrontEndApp.XrlCounters("_unknown_");

            xrlCounters.TotalRequests.Increment();
            xrlCounters.RequestsPerSec.Increment();
            xrlCounters.RequestsInProgress.Decrement();

            XomRequestTimeElapsed requestTimeElapsed = (XomRequestTimeElapsed)(ctx.Items["FeAppElapsedTime"]);
            long elapsed = requestTimeElapsed != null ? requestTimeElapsed.TimeElapsed : 0;
            xrlCounters.AverageExecutionTime.IncrementBy(elapsed);
            xrlCounters.AverageExecutionTimeBase.Increment();


            // Indicate success or not, who it came from, what URL we were
            // handling, maybe exception details, status code, etc
            // 
            // Log fields:
            // AAGWREQ | HResult | clientip | rawurl | toaddress | requestContentLength | clientStatusCode | serverContentLength | serverStatusCode | timeInMs

            HResult hr = HResult.S_OK;
            if (asyncOp.Error != null) hr = XblException.GetHResult(asyncOp.Error);

            string[] fields = new string[]
            {
                "AAGWREQ",
                hr.ToString(),
                ctx.Request.UserHostAddress,
                (ctx.Request.Url.AbsolutePath + ctx.Request.Url.Query ),
                asyncOp.ToAddress,
                ctx.Request.ContentLength.ToString(),
                ctx.Response.StatusCode.ToString(),
                (asyncOp.Response != null) ? asyncOp.Response.ContentLength.ToString() : string.Empty,
                asyncOp.ServerStatusCode.HasValue ? ((int)asyncOp.ServerStatusCode).ToString() : string.Empty,
                requestTimeElapsed != null ? requestTimeElapsed.MillisecondsElapsed.ToString() : "0",
            };

            string szLog = String.Join("|", fields);
            Xom.Log(XomAreaName.authsglog, szLog);
            Trace.Normal("EPR - {0}",szLog);

            // Perf counter for bytes needs to go here
            GatewayGlobalCounters.Counters.BytesSentPerSec.IncrementBy(asyncOp.Response != null ?
                                                                       asyncOp.Response.ContentLength : 
                                                                       0);

        }
    }


    // ------------------------------------------------------------------------
    // BeginGetRequestStream - calls BeginGetRequestStream and schedules a timer to handle 
    // the timeout.
    // ------------------------------------------------------------------------
    private static IAsyncResult BeginGetRequestStream(AsyncOperation asyncOp)
    {
        Trace.Low("BeginGetRequestStream");
        asyncOp.SetTimeout(GatewayApp.RequestTimeoutMilliseconds, HttpStatusCode.RequestTimeout, HandleException);
        return asyncOp.Request.BeginGetRequestStream(new AsyncCallback(RequestCallback), asyncOp);
    }

    // ------------------------------------------------------------------------                  -
    // BeginGetResponse - calls BeginGetResponse and schedules a timer to handle the 
    // timeout.
    // ------------------------------------------------------------------------
    private static IAsyncResult BeginGetResponse(AsyncOperation asyncOp)
    {
        Trace.Low("BeginGetResponse");
        asyncOp.SetTimeout(GatewayApp.GatewayTimeoutMilliseconds, HttpStatusCode.GatewayTimeout, HandleException);
        return asyncOp.Request.BeginGetResponse(new AsyncCallback(ResponseCallback), asyncOp);
    }

    // ------------------------------------------------------------------------
    // RequestCallback - async callback for when we try to get the request stream from the 
    // client's request. This function will send the request to the server, and will 
    // trigger the next callback, ResponseCallback, to handle the server's response.
    //
    // Do not throw any unhandled exceptions. We are outside the protection of 
    // HttpApplication here.
    // ------------------------------------------------------------------------
    private static void RequestCallback(IAsyncResult asyncResult)
    {
        // Names are confusing. Sorry. AsyncOperation is ours, from the IIS/ASP.NET async 
        // stuff, and is being 'reused' here. Holds everything we need, like a purse.

        Trace.Low("RequestCallback - Start");
        AsyncOperation asyncOp = (AsyncOperation)asyncResult.AsyncState;

        lock (asyncOp)
        {
            if (asyncOp.IsCompleted || asyncOp.Error != null)
            {
                Trace.Low("RequestCallback - End due to prior error or completion");
                return;
            }
        }

        try
        {
            HttpContext    ctx           = asyncOp.Context;
            HttpWebRequest webRequest    = asyncOp.Request;
            int            contentLength = ctx.Request.ContentLength;

            // Don't read 0 bytes, throws exception
            if (contentLength > 0)
            {
                byte[] data = ctx.Request.BinaryRead(contentLength);

                using (Stream postStream  = webRequest.EndGetRequestStream(asyncResult))
                {
                    Trace.Low("RequestCallback - Proxying {0} bytes to {1}", 
                                ctx.Request.ContentLength, asyncOp.ToAddress);

                    if (data == null || data.Length != contentLength)
                    {
                        String msg = String.Format("RequestCallback - ContentLength[{0}] from client doesn't match data length [{1}]",
                                                    contentLength, data != null ? data.Length : 0);
                        Trace.Error(msg);
                        // @@@ no throw!
                        throw new Exception("Content-length header doesn't match data length: " + msg);
                    }

                    Trace.Low("RequestCallback - writing actual {0} bytes", data.Length);
                    postStream.Write(data, 0, contentLength);
                }
            }

            // Retrieve the response now. This should fire off the request to the 
            // server, right? It will keep the chain of async events going.
            BeginGetResponse(asyncOp);
        }
        catch (Exception e)
        {
            HandleException(e, asyncOp);
        }

        Trace.Low("RequestCallback - End");
    }

    // ------------------------------------------------------------------------
    // ResponseCallback - async callback for when we try to get the response stream from 
    // the server we sent the request to. 
    // 
    // Do not throw any unhandled exceptions. We are outside the protection of 
    // HttpApplication here.
    // ------------------------------------------------------------------------
    private static void ResponseCallback(IAsyncResult asyncResult)
    {
        Trace.Low("ResponseCallback - Start");

        AsyncOperation  asyncOp = (AsyncOperation) asyncResult.AsyncState;

        if (asyncOp.Error != null || asyncOp.IsCompleted)
        {
            Trace.Low("ResponseCallback - End due to prior error or completion");
            return;
        }

        try
        {
            asyncOp.Response = (HttpWebResponse) asyncOp.Request.EndGetResponse(asyncResult);
            ProxyWebResponse(asyncOp);

            // All done. Complete the original request. Don't forget this step. Ever.
            asyncOp.CompleteRequest();
        }
        catch (Exception e)
        {
            HandleException(e, asyncOp);
        }
        
        Trace.Low("ResponseCallback - End");
    }

    // ------------------------------------------------------------------------
    // ProxyWebResponse - takes the HttpWebResponse from the server and proxies it to the 
    // HttpContext to return it to the client.
    // ------------------------------------------------------------------------
    private static void ProxyWebResponse(AsyncOperation asyncOp)
    {
        HttpContext ctx = asyncOp.Context;
        HttpWebResponse webResponse = asyncOp.Response;

        // save status code for logging, and copy into response
        ctx.Response.StatusCode = (int) (asyncOp.ServerStatusCode = webResponse.StatusCode);
        ctx.Response.StatusDescription = webResponse.StatusDescription;

        //Gateway has to build its own dictionary of policies
        //and to look them up it also has to build its own key
        //from the request.
        //Incoming and outgoing allow lists are now per activeauth policy
        //so we have to lookup the individual policy and check in its
        //outgoing list to see if all is good.
        string policyKey = ctx.Items[AuthCommon.ACTIVEAUTH_POLICY_IDKEY].ToString();

        ApiPolicy apPolicy = null;

        if (!String.IsNullOrEmpty(policyKey))
        {
            apPolicy = GatewayApp.GatewayPolicyManager.LookupPolicy(policyKey);
        }

        if ((apPolicy != null) || (!apPolicy.IsValid))
        {
            Trace.Low(
                    "GateWay LookupPolicy found nothing Policy:{0}, Uri[{1}]",
                    policyKey,
                    webResponse.ResponseUri
                    );
        }

        // copy the response headers if available.
        if ( webResponse.Headers != null && apPolicy.IsValid)
        {
            foreach( string hdrKey in webResponse.Headers )
            {
                if ((apPolicy.AllowListHeaderSetOutgoing != null) && apPolicy.AllowListHeaderSetOutgoing.Contains(hdrKey))
                {
                    ctx.Response.AppendHeader(
                        hdrKey,
                        webResponse.Headers[hdrKey]
                        );
                }
            }
        }

        Trace.Normal("ProxyWebResponse - Status[{0}], Bytes[{1}], Uri[{2}]", 
                     (int)webResponse.StatusCode,
                     webResponse.ContentLength,
                     webResponse.ResponseUri);

        // Read and write chunks until no data left. Trying to read the whole thing in at 
        // once doesn't work, you aren't guaranteed to have all the data available. Size 
        // is arbitrarily chosen.
        byte[]  buffer          = new byte[32768];
        int     dataRead        = 0;
        
        using (Stream inputStream = webResponse.GetResponseStream())
        {
            using (Stream outputStream = ctx.Response.OutputStream)
            {
                while (0 != (dataRead = inputStream.Read(buffer, 0, buffer.Length)))
                {
                    outputStream.Write(buffer, 0, dataRead);
                }
            }
        }
    }


    // ------------------------------------------------------------------------
    // HandleException - handles any exception, though it is expected to handle only 
    // WebExceptions. Those are special and let us possibly extract a response from the 
    // server.
    //
    // This will complete the async operation and return an error code to the client. No 
    // further processing should occur after HandleException() is called.
    // ------------------------------------------------------------------------
    protected static void HandleException(
        Exception       exception,
        AsyncOperation  asyncOp
        )
    {
        Trace.Error("HandleException - Start\n{0}", exception.ToString());

        // if the operation is completed or we have already
        // processed another error, then we can just return

        lock (asyncOp)
        {
            if (asyncOp.IsCompleted)
            {
                Trace.Low("HandleException: operation is already completed, ignoring error");
                return;
            }

            if (asyncOp.Error != null)
            {
                Trace.Low("HandleException: already encountered a previous error, aborting error handling.");
                return;
            }

            // Store exception so we can check it later
            asyncOp.Error = exception;
        }
        
        try
        {
            // we are not on the original thread, so our http
            // context is gone.  restore it so the  event log
            // code can include  useful  request  information

            HttpContext ctx = HttpContext.Current = asyncOp.Context;

            if (exception is WebException)
            {
                // WebExceptions are special. They tell us stuff. And maybe give us data.
                WebException e = (WebException)exception;
                if ( e.Response == null )
                {
                    // log event
                    Xom.NtEvent(XEvent.Id.AAGW_EXCEPTION_WITH_NO_RESPONSE, e,
                        "A WebException without a Response has occurred in the AuthSG."
                    );

                    Trace.Error("HandleException - WebException without a Response");
                    
                    // WebException without a response. Something bad happened.
                    // Should return 500 with no body (?).
                    ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                }
                else 
                {
                    // If we got a response, then we will proxy it just like the valid
                    // case. 
                    asyncOp.Response = (HttpWebResponse) e.Response;
                    ProxyWebResponse(asyncOp);
                }
            }
            else
            {
                // log event
                Xom.NtEvent( XEvent.Id.AAGW_EXCEPTION_WITH_NO_RESPONSE, exception,
                    "An unexpected Exception has occurred in the AuthSG." 
                );

                Trace.Error("HandleException - Unknown exception, aborting with 500");
                
                // Unknown/unhandled exception type.
                // Should return 500 with no body (?).
                ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            }

        }
        catch (System.Web.HttpException e)
        {
            Trace.Error("HandleException: caught HttpException. Client connection {0} likely went away. Exception:\n{1}",
                        asyncOp.Context.Request.UserHostAddress, e.ToString());
        }
        catch (Exception e)
        {
            Trace.Error("HandleException: Unhandled exception:\n{0}", e.ToString());

            Xom.NtEvent(XEvent.Id.AAGW_INTERNAL_ERROR, e,
                "Unhandled exception caught in the HandleException function. " +
                "This is unexpected. Please report to the dev team."
            );
        }
        finally
        {
            // Finish request gracefully, we're done. This may fail, especially if an 
            // IOException or HttpException was thrown. We can swallow errors.
            try
            {
                asyncOp.CompleteRequest();
            }
            catch (Exception e)
            {
                Trace.High("HandleException: CompleteRequest() threw:\n{0}", e.ToString());
            }
        }
    }

}

    public delegate void ExceptionDelegate(Exception e, AsyncOperation asyncOperation);

    public class AsyncOperation : IAsyncResult
    {
        public AsyncOperation(
            HttpContext   ctx,
            AsyncCallback cb,
            object        extraData
            )
        {
            _ctx = ctx;
            _cb = cb;
            _extraData = extraData;
            ToAddress = "";
            Request = null;
            Response = null;
            Error = null;
            Xrl = null;
        }

        private HttpContext       _ctx;
        private AsyncCallback     _cb;
        private object            _extraData;
        private bool              _isCompleted = false;

        public HttpContext Context
        {
            get { return(_ctx); }
        }

        //
        // IAsyncResult interface property implementations
        //

        public object AsyncState
        {
            get { return(_extraData); }

        }

        public bool CompletedSynchronously
        {
            get { return(false); }
        }

        public bool IsCompleted
        {
            get { return(_isCompleted); }
        }

        public WaitHandle AsyncWaitHandle
        {
            get { return null; }
        }

        //
        // Unique to this GatewayRequest api. Mostly used to shove handy data around.
        //

        internal HttpWebRequest         Request;
        internal HttpWebResponse        Response;
        internal string                 ToAddress;
        internal Exception              Error;
        internal string                 Xrl;

        // record the status code returned by the server  which
        // can be different from what we return to  the  client

        internal HttpStatusCode?        ServerStatusCode;

        // timer handles and code to return on timeout
        
        private HttpStatusCode          timeoutStatusCode;
        private ManualResetEvent        timeoutHandle = new ManualResetEvent(false);
        private RegisteredWaitHandle    registeredTimeoutHandle = null;
        private ExceptionDelegate       timeoutExceptionHandler = null;

        public void CompleteRequest()
        {
            lock (this) {
                CancelTimeout();

                if (_isCompleted) return;
                _isCompleted = true;
            }

            // if a callback was registered, invoke it now
            if (_cb != null)
            {
                _cb(this);
            }
        }

        internal void SetTimeout(long milliseconds, HttpStatusCode statusCode, ExceptionDelegate exceptionHandler)
        {
            lock (this)
            {
                CancelTimeout();
                timeoutStatusCode = statusCode;
                timeoutExceptionHandler = exceptionHandler;

                registeredTimeoutHandle = ThreadPool.RegisterWaitForSingleObject(
                    timeoutHandle, OnTimeout, this, milliseconds, true
                );
            }
        }

        internal void CancelTimeout()
        {
            lock (this)
            {
                if (registeredTimeoutHandle != null)
                {
                    registeredTimeoutHandle.Unregister(timeoutHandle);
                    registeredTimeoutHandle = null;
                }

                timeoutHandle.Reset();
            }
        }

        private void OnTimeout(object asyncState, bool timedOut)
        {
            lock (this)
            {
                if (Error != null) return;
                if (_isCompleted) return;

                // if we get here but have not timed  out  then
                // someone cancelled the timeout and we're done

                if (! timedOut) return;

                try
                {
                    try
                    {
                        Context.Response.StatusCode = (int) timeoutStatusCode;
                        CompleteRequest();
                    }
                    finally 
                    {
                        Request.Abort();
                    }
                }

                catch (Exception e)
                {
                    timeoutExceptionHandler(e, this);
                }
            }
        }
    }
}
