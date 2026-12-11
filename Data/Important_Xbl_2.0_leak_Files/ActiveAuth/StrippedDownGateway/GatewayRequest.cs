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
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;

namespace xonline.server.activeauth.gateway
{
    //*** Added to reduce code changes needed
    public class ExceptionWithEventId: System.Exception
    {
        public ExceptionWithEventId()
        {}

        public ExceptionWithEventId(HResult id, params object []message)
        {}

        public ExceptionWithEventId(XEvent.Id id, params object []message)
        {}
    }

    //*** Added to reduce code changes needed
    public class XRLExceptionWithoutEvent: ExceptionWithEventId
    {
        public XRLExceptionWithoutEvent()
        {}

        public XRLExceptionWithoutEvent(HResult id, params object []message)
        {}

        public XRLExceptionWithoutEvent(XEvent.Id id, params object []message)
        {}
    }

    //*** Added to reduce code changes needed
    public class XEvent
    {
        public enum Id
        {
            AAGW_HACK_URL,
            AAGW_CONFIG_SERVICE_TABLE,
            AAGW_HACK_UNKNOWN_SERVICE
        }
    }

    //*** Added to reduce code changes needed
    public enum HResult
    {
        E_FAIL
    }

    public class GatewayRequest : IHttpAsyncHandler
    {
        public bool IsReusable
        {
            // Why not? We don't store state across invocations.
            get { return true; }
        }

        public GatewayRequest()
        {
        }

        public void ProcessRequest(HttpContext context)
        {
            throw new InvalidOperationException();
        }

        public IAsyncResult BeginProcessRequest(
            HttpContext ctx,
            AsyncCallback cb,
            object extraData)
        {
            AsyncOperation asyncOp = new AsyncOperation(ctx, cb, extraData);
            string desiredservice = "";
            string httpMethod = "";
            bool isRoutedService = false;
            // Verify some stuffs.
            //
            // Probably need to parse the url. Decide on a destination.
            try
            {

                // get the desired service from the URL
                desiredservice = ctx.Request.Url.AbsolutePath.ToLower();
                if (desiredservice == null)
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
                if (GatewayApp.Services == null)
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

                string toAddress = null;
                string newHost = null;
                ServiceNode service;

                // the first content length  check  is  against  the
                // overall maximum defined by the HTTP runtime (IIS)

                int contentLength = ctx.Request.ContentLength;

                if (contentLength > GatewayApp.GatewayMaximumRequestLength)
                {
                    ctx.Response.StatusCode = (int)HttpStatusCode.RequestEntityTooLarge;
                    throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Request exceeds maximum length, {0}", GatewayApp.GatewayMaximumRequestLength);
                }

                
                // now look up the service so we can  check  against
                // the specific policy configured for  that  service

                if (GatewayApp.TryLookupService(desiredservice, out service))
                {
                    // We know the URL and recognize it as valid at this point. 
                    asyncOp.Xrl = desiredservice;

                    // Check the length of the URL is acceptable

                    if (desiredservice.Length > service._maxUrlLength)
                    {
                        ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400
                        throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "URL exceeds maximum length for service {0}, {1}", desiredservice, service._maxUrlLength);
                    }

                    // Check the query string is acceptable

                    if (ctx.Request.Url.Query.Length > service._maxQueryStringLength)
                    {
                        ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400
                        throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Query string exceeds maximum length for service {0}, {1}", desiredservice, service._maxQueryStringLength);
                    }

                    // This second content length is against the limit
                    // defined within t_xrl_virtual_interface_mappings

                    if (service._maxContentLength != -1 &&
                        contentLength > service._maxContentLength)
                    {
                        ctx.Response.StatusCode = (int) HttpStatusCode.RequestEntityTooLarge; // 413
                        throw new XRLExceptionWithoutEvent(HResult.E_FAIL, "Request exceeds maximum length for service {0}, {1}", desiredservice, service._maxContentLength);
                    }


                    // Grab the virtual interface
                    // Send request through to front door
                    throw new System.NotImplementedException(); //*** Added since this path doesn't apply and it depends on config

                }
                else if (GatewayApp.TryLookupHost(ctx.Request.Url.Host, out newHost))
                {
                    // Note: do not set asyncOp.Xrl here, since that will cause a per-api perf 
                    // counter to tick, and given we don't recognize the Xrl it could mean a 
                    // potential flood of instances.

                    // Send request through to remapped host, don't touch path.
                    toAddress = "http://" +
                                newHost +
                                ctx.Request.Url.AbsolutePath +
                                ctx.Request.Url.Query;

                    isRoutedService = true;
                }
                else
                {
                    // Bad Request from Client
                    ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest; // 400

                    // Log the request and throw an error
                    throw new ExceptionWithEventId(
                        XEvent.Id.AAGW_HACK_UNKNOWN_SERVICE,
                        "AuthSg: The desired service " + desiredservice.ToString() +
                        " is unknown to AuthSg. This could be a hacker. " +
                        "Please Monitor."
                        );
                }

                // Store information for future logging
                asyncOp.ToAddress = toAddress;

                // Create our request object with the url
                HttpWebRequest webReq = (HttpWebRequest)WebRequest.Create(toAddress);

                // Useful inside the callbacks
                asyncOp.Request = webReq;

                // Don't let IIS blow away failure bodies on routed calls
                if (isRoutedService)
                {
                    ctx.Response.TrySkipIisCustomErrors = true;
                }
            
                //if (!AuthConfig.EnableRequestPipelining)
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

                //if (apPolicy.IsValid)
                {
                    foreach (string hdrKey in ctx.Request.Headers)
                    {
                        //if ((apPolicy.AllowListHeaderSetIncoming != null) && apPolicy.AllowListHeaderSetIncoming.Contains(hdrKey))
                        {
                            // use special copy function that knows how to deal
                            // with setters and getters for the special headers

                            //*** Replaced with a simple copy that ignores errors
                            try
                            {
                                webReq.Headers.Add(hdrKey, ctx.Request.Headers[hdrKey]);
                            }
                            catch {}
                        }
                    }
                }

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
            catch (Exception)
            {

                // if we did not set the status code up above, then
                // make it 500.  this assumes we never set  to  200

                if (ctx.Response.StatusCode == (int)HttpStatusCode.OK)
                {
                    // Server Error
                    ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError; // 500
                }

                asyncOp.CompleteRequest();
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
                HttpContext ctx = asyncOp.Context;

            }
        }

        // ------------------------------------------------------------------------
        // BeginGetRequestStream - calls BeginGetRequestStream and schedules a timer to handle 
        // the timeout.
        // ------------------------------------------------------------------------
        private static IAsyncResult BeginGetRequestStream(AsyncOperation asyncOp)
        {
            asyncOp.SetTimeout(GatewayApp.RequestTimeoutMilliseconds, HttpStatusCode.RequestTimeout, HandleException);
            return asyncOp.Request.BeginGetRequestStream(new AsyncCallback(RequestCallback), asyncOp);
        }

        // ------------------------------------------------------------------------                  -
        // BeginGetResponse - calls BeginGetResponse and schedules a timer to handle the 
        // timeout.
        // ------------------------------------------------------------------------
        private static IAsyncResult BeginGetResponse(AsyncOperation asyncOp)
        {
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

            AsyncOperation asyncOp = (AsyncOperation)asyncResult.AsyncState;

            lock (asyncOp)
            {
                if (asyncOp.IsCompleted || asyncOp.Error != null)
                {
                    return;
                }
            }

            try
            {
                HttpContext ctx = asyncOp.Context;
                HttpWebRequest webRequest = asyncOp.Request;
                int contentLength = ctx.Request.ContentLength;

                // Don't read 0 bytes, throws exception
                if (contentLength > 0)
                {
                    byte[] data = ctx.Request.BinaryRead(contentLength);

                    using (Stream postStream = webRequest.EndGetRequestStream(asyncResult))
                    {

                        if (data == null || data.Length != contentLength)
                        {
                            throw new Exception("Content-length header doesn't match data length");
                        }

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
            AsyncOperation asyncOp = (AsyncOperation)asyncResult.AsyncState;

            if (asyncOp.Error != null || asyncOp.IsCompleted)
            {
                return;
            }

            try
            {
                asyncOp.Response = (HttpWebResponse)asyncOp.Request.EndGetResponse(asyncResult);
                ProxyWebResponse(asyncOp);

                // All done. Complete the original request. Don't forget this step. Ever.
                asyncOp.CompleteRequest();
            }
            catch (Exception e)
            {
                HandleException(e, asyncOp);
            }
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
            ctx.Response.StatusCode = (int)(asyncOp.ServerStatusCode = webResponse.StatusCode);
            ctx.Response.StatusDescription = webResponse.StatusDescription;

            // copy the response headers if available.
            //if (webResponse.Headers != null && apPolicy.IsValid)
            {
                foreach (string hdrKey in webResponse.Headers)
                {
                    //if ((apPolicy.AllowListHeaderSetOutgoing != null) && apPolicy.AllowListHeaderSetOutgoing.Contains(hdrKey))
                    {
                        ctx.Response.AppendHeader(
                            hdrKey,
                            webResponse.Headers[hdrKey]
                            );
                    }
                }
            }

            // Read and write chunks until no data left. Trying to read the whole thing in at 
            // once doesn't work, you aren't guaranteed to have all the data available. Size 
            // is arbitrarily chosen.
            byte[] buffer = new byte[32768];
            int dataRead = 0;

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
            Exception exception,
            AsyncOperation asyncOp
            )
        {
            // if the operation is completed or we have already
            // processed another error, then we can just return

            lock (asyncOp)
            {
                if (asyncOp.IsCompleted)
                {
                    return;
                }

                if (asyncOp.Error != null)
                {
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
                    if (e.Response == null)
                    {
                        // WebException without a response. Something bad happened.
                        // Should return 500 with no body (?).
                        ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    }
                    else
                    {
                        // If we got a response, then we will proxy it just like the valid
                        // case.
                        asyncOp.Response = (HttpWebResponse)e.Response;
                        ProxyWebResponse(asyncOp);
                    }
                }
                else
                {
                    // Unknown/unhandled exception type.
                    // Should return 500 with no body (?).
                    ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                }

            }
            catch (System.Web.HttpException)
            {
            }
            catch (Exception)
            {
            }
            finally
            {
                // Finish request gracefully, we're done. This may fail, especially if an 
                // IOException or HttpException was thrown. We can swallow errors.
                try
                {
                    asyncOp.CompleteRequest();
                }
                catch (Exception)
                {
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
