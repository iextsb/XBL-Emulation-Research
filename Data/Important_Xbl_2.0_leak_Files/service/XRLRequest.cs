
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.diagnostics;

#if MOCK_NET
using xonline.test.mock.system.net;
#else 
using System.Net;
#endif

#if MOCK_WEB
using xonline.test.mock.system.web;
#else
using System.Web;
#endif


namespace xonline.common.service
{
    [ComVisible(false)]
    public class XrlRequest
    {
        
        // Interface to send request to
        public string TargetInterface
        {
            get { return _targetInterface; }
            set 
            { 
                _targetInterface = value;
                _targetVirtualInterface = VirtualInterface.None; 
                _targetInterfaceInfo = null;
            }
        }
        
        // Virutal interface to send request to
        public string TargetVirtualInterface
        {
            get { return _targetVirtualInterface; }
            set 
            { 
                _targetVirtualInterface = value;
                _targetInterface = Interface.None; 
                _targetInterfaceInfo = null;
            }
        }

        public IInterfaceInfo TargetInterfaceInfo
        {
            get { return _targetInterfaceInfo; }
            set 
            { 
                _targetInterfaceInfo = value;
                _targetInterface = Interface.None; 
                _targetVirtualInterface = VirtualInterface.None; 
            }
        }

        public Uri TargetUrl
        {
            get { return _targetUrl; }
            set
            {
                _targetUrl = value;
                
                _targetVirtualInterface = VirtualInterface.None; 
                _targetInterface = Interface.None; 
                _targetInterfaceInfo = null;
            }
        }    
        
        
        // Path of request
        public string Path = null;
        
        
        public Uri Url
        {
            get 
            {
                UriBuilder uribldr = new UriBuilder();
                
                if (_targetVirtualInterface != VirtualInterface.None)
                {
                    uribldr = new UriBuilder();
                    IVirtualInterfaceInfo interfaceInfo = Config.GetVirtualInterface(_targetVirtualInterface, Site.main);
                    uribldr.Host = interfaceInfo.IPAddressString;
                    uribldr.Port = interfaceInfo.Port;
                    uribldr.Scheme = interfaceInfo.Protocol;
                }
                else if (_targetInterface != Interface.None)
                {
                    uribldr = new UriBuilder();
                    IInterfaceInfo interfaceInfo = Config.GetSingleInterface(_targetInterface);
                    uribldr.Host = interfaceInfo.IPAddressString;
                    uribldr.Port = interfaceInfo.Port;
                    uribldr.Scheme = interfaceInfo.Protocol;
                }
                else if (_targetInterfaceInfo != null)
                {
                    uribldr = new UriBuilder();
                    uribldr.Host = _targetInterfaceInfo.IPAddressString;
                    uribldr.Port = _targetInterfaceInfo.Port;
                    uribldr.Scheme = _targetInterfaceInfo.Protocol;
                }
                else
                {
                    Assert.IsTrue(_targetUrl != null, "TargetVirtualInterface, TargetInterface, or TargetInterfaceInfo must be set!");
                    
                    uribldr = new UriBuilder(_targetUrl);
                }
                            
                uribldr.Path = Path;
                
                return uribldr.Uri;
            }    
        }    

        public int ServiceId
        {
            get 
            {
                if (_targetVirtualInterface != VirtualInterface.None)
                {
                    IVirtualInterfaceInfo interfaceInfo = Config.GetVirtualInterface(_targetVirtualInterface, Site.main);
                    return interfaceInfo.ServiceId;
                }
                else if (_targetInterface != Interface.None)
                {
                    IInterfaceInfo interfaceInfo = Config.GetSingleInterface(_targetInterface);
                    return interfaceInfo.ServiceId;
                }
                else if (_targetInterfaceInfo != null)
                {
                    return _targetInterfaceInfo.ServiceId;
                }
                else
                {
                    // the caller may have set TargetUrl, return 0 which is the old behavior
                    return 0;
                }
            }    
        }

        // auth data to include HttpAuthData header of the
        // http request.
        // 
        // defaults to the auth data included in the existing
        // request.  If none exists, the current SG Auth data
        // is used for the header value.   If no SG Auth is 
        // availble, the header is null.   
        //
        public string AuthData = null;

        private bool _IsBundleAuth = false;// this tells whether the AuthData is a Bundle Auth or a plain AuthData

        public bool IsBundleAuth
        {
            get
            {
                return _IsBundleAuth;
            }

            set
            {
                _IsBundleAuth = value;
            }
        }

        // Platform type of the source of this request. optional
        //
        public byte? PlatformType
        {
            get 
            { 
                return _PlatformType; 
            }
            set
            {
                _PlatformType = value;
            }
        }

        private byte? _PlatformType;



        // binary post data to send.
        // 
        // This value can also be set via PostXrlObject.
        //
        public byte[] PostData = null;
        
        //
        // XRLObject2 to send.
        // 
        // Setting this also sets the value of Path.
        //
        public XRLObject2 RequestOb
        {
            get { return _postOb; }
            set 
            { 
                _postOb = value; 
                //Path = (Path != null ? Path : _postOb.GetXRL());
                SchemaVersion = _postOb.SchemaVersion;
            }    
        }

        // Default if RequestOb isn't used
        public uint SchemaVersion = WireData.CurrentSchemaVersion;

        // Override setting for the default "xon/xx" value.  If the default is specified, it
        // will be computed from the other parameters, so the value will be set to null.
        private string _contentType = null;
        public string ContentTypeOverride
        {
            get { return _contentType; }
            set { _contentType = (value == null || value.StartsWith("xon/")) ? null : value; }
        }
        
        // Other headers to include in the request.
        //
        public WebHeaderCollection RequestHeaders = new WebHeaderCollection();
        
        
        // Raw bytes received from posting the request
        //
        public byte[] ResponseData = null;

        // XRLObject2 to translate the response to. 
        // 
        // Set this before calling one of the Send*() 
        // methods to have the response automatically
        // converted to this type.
        //
        public XRLObject2 ResponseOb = null;

        public WebHeaderCollection ResponseHeaders = null;


        
        // HResult received from sending the request
        // 
        public HResult Hr = HResult.S_FALSE;
        
        
        // Exception thrown during async posting of the request
        // 
        public Exception AsyncException = null;
        
        // WaitHandle for async requests.  Handle is set when 
        // request is complete.  Valid only after calling
        // SendAsync()
        // 
        public ManualResetEvent AsyncWaitHandle = null;
        
        // True when an asynchrnous send request is completed.
        //
        public bool IsCompleted = false;
    

                
                
        //-----------------------------------------------------
        // Send
        //      
        //      Sends an http POST request to another server
        //      with xrl-compliant header information.
        //
        //      The HRESULT returned in the server response is
        //      returned. 
        //
        //      If the status code is 500, but no X-Err header is
        //      present in the response, an exception is thrown. 
        //      If the status code is anything else but 200, an
        //      exception is thrown. 
        //
        public HResult Send()
        {
            HResult hr;
            string xErr;
            string contentTypeOverride = _contentType;
            
            if (AuthData == null)
            {
                AuthData = SGInfo.ToBase64String();
            }

            if (_postOb != null)
            {
                PostData = (byte[])_postOb;
                
                // Override based on the xrl, since if specified will know the proper value
                contentTypeOverride = _postOb.ContentType;
            }    
            
            if (PostData == null)
            {
                PostData = new byte[0];
            }
            
            WebClient myWebClient = new WebClient();

            if (IsBundleAuth)
            {
                myWebClient.Headers.Add(XHttpHdr.BUNDLEDAUTHDATA, AuthData);
            }
            else
            {
                myWebClient.Headers.Add(XHttpHdr.HTTPAUTHDATA, AuthData);                
            }
            
            //
            // XRLScan looks at these two headers
            //
            string serviceId = ServiceId.ToString("x");
            
            if (_PlatformType != null)
            {
                myWebClient.Headers.Add(XHttpHdr.XPLT, _PlatformType.ToString());
            }
            myWebClient.Headers.Add("Content-Type", contentTypeOverride ?? "xon/"+serviceId);
            myWebClient.Headers.Add("User-Agent", (serviceId+"/1.0.4325"));
            myWebClient.Headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(SchemaVersion));                
            
            myWebClient.Headers.Add(RequestHeaders);
            
            try
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "POSTing " + PostData.Length + " bytes to " + this.Url + "...");
                
                ResponseData = myWebClient.UploadData(Url.ToString(), "POST", PostData);
                ResponseHeaders = myWebClient.ResponseHeaders;

                // if we have a response that contains an error and/or  an
                // event header, then get that info to make some decisions

                hr = HResult.S_OK;
                xErr = ResponseHeaders["X-Err"];
                string xEvent = ResponseHeaders["X-Event"];

                if (! string.IsNullOrEmpty(xErr))
                {
                    hr = HResult.Parse(xErr);
                }

                // if we have HttpContext and we get back  an  X-Event
                // header,  then propagate the value  between  servers

                if (HttpContext.Current != null)
                {
                    HttpContext context = HttpContext.Current;
                    if (! string.IsNullOrEmpty(xEvent)) context.Items["X-Event"] = xEvent;
                }
                
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, Url.ToString() + " returned hr = " + hr);
            }
            catch (WebException e)
            {
                xErr = null;

                if (e.Response != null && e.Response.Headers != null)
                {
                    xErr = e.Response.Headers["X-Err"];
                    string xEvent = e.Response.Headers["X-Event"];

                    // if we have HttpContext and we get back  an  X-Event
                    // header,  then propagate the value  between  servers

                    if (HttpContext.Current != null)
                    {
                        HttpContext context = HttpContext.Current;
                        if (!string.IsNullOrEmpty(xEvent)) context.Items["XEvent"] = xEvent;
                    }
                }
                
                if (xErr == null)
                {
                    // not a normal failure, so throw
                    // default to BadRequest if no response is available. 
                    HttpStatusCode status = (e.Response == null ? HttpStatusCode.BadRequest : ((HttpWebResponse)e.Response).StatusCode); 
                    
                    throw new XrlRequestException(Url.ToString(), e.Message, (System.Net.HttpStatusCode)status, PostData, e);
                }

                hr = HResult.Parse(xErr);
                ResponseData = null;
                
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, Url.ToString() + " returned hr = " + hr);
            }
            
            if (ResponseData != null && ResponseOb != null)
            {
                ResponseOb.ReadBytes(ResponseData);
            }    
            
            Hr = hr;
            return hr;
        }
        
        //-----------------------------------------------------
        // SendAsync
        //      
        //      Posts the XRL request asynchronously
        //      
        //
        
        public void SendAsync()
        {
            string contentTypeOverride = _contentType;
            
            if (AuthData == null)
            {
                AuthData = SGInfo.ToBase64String();
            }

            if (_postOb != null)
            {
                PostData = (byte[])_postOb;
                contentTypeOverride = _postOb.ContentType;
            }    
            
            
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Getting request stream to post to " + Url.ToString() + "...");
            
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Url);
            req.UnsafeAuthenticatedConnectionSharing = true;
            if (_PlatformType != null)
            {
                req.Headers.Add(XHttpHdr.XPLT, _PlatformType.ToString());
            }
            req.Headers.Add(XHttpHdr.HTTPAUTHDATA, AuthData);
            req.Headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(SchemaVersion));                
            req.Method = "POST";
            req.ContentLength = PostData.Length;
            
            //
            // XRLScan looks at these two headers
            //
            string serviceId = ServiceId.ToString("x");

            req.ContentType = contentTypeOverride ?? "xon/" + serviceId;
            req.UserAgent = serviceId+"/1.0.4325";
            
            req.Headers.Add(RequestHeaders);
            
            _httpRequest = req;
            AsyncWaitHandle = new ManualResetEvent(false);
            IsCompleted = false;

            
            req.BeginGetRequestStream(new AsyncCallback(this.SendAsyncStreamCallback), null);
        }

        private void SendAsyncStreamCallback(IAsyncResult asyncResult)
        {
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Writing " + PostData.Length + " bytes to " + _httpRequest.RequestUri.ToString() + "...");
            
            Stream s = _httpRequest.EndGetRequestStream(asyncResult);
            s.Write(PostData, 0, PostData.Length);
            s.Close();
            
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "POSTing  to " + _httpRequest.RequestUri.ToString() + "...");
            _httpRequest.BeginGetResponse(new AsyncCallback(this.SendAsyncCallback), null);
        }
            
            
        
        private void SendAsyncCallback(IAsyncResult asyncResult)
        {
            HttpWebResponse httpResponse = null;
            
            try
            {
                httpResponse = (HttpWebResponse)_httpRequest.EndGetResponse(asyncResult);
                HttpStatusCode status = (httpResponse == null ? HttpStatusCode.BadRequest : httpResponse.StatusCode); 
    
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Async POST to " + _httpRequest.RequestUri.ToString() + " completed!   Status " + status);
                Hr = HResult.S_OK;
                
                string xErr = httpResponse.Headers["X-Err"];
                if (xErr != null)
                {
                    Hr = HResult.Parse(xErr);
                }
                    
                if (status != HttpStatusCode.OK && Hr.IsOk())
                {
                    // not a normal failure, so throw
                    // default to BadRequest if no response is available. 
                    throw new XrlRequestException(_httpRequest.RequestUri.ToString(), "The asynchronous POST failed!", status,
                                null, null);
                }
                
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, _httpRequest.RequestUri.ToString() + " returned " + Hr + " (" + httpResponse.ContentLength + " bytes)");
                
                
                if (httpResponse.ContentLength > 0)
                {
                    BinaryReader reader = new BinaryReader(httpResponse.GetResponseStream());
                    ResponseData = reader.ReadBytes((int)httpResponse.ContentLength);
                    
                    if (ResponseOb != null)
                    {
                        ResponseOb.ReadBytes(ResponseData);
                    }    
                }        
                
                ResponseHeaders = httpResponse.Headers;
                
            }
            catch(Exception e)
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_ERROR, "PostAsyncXrlRequestCallback encountered an error! " + e.ToString());
                AsyncException = e;
                Hr = HResult.XONLINE_E_RESPONSE_ERROR;
            }
            finally
            {
                if (httpResponse != null) httpResponse.Close();

                IsCompleted = true;    
                AsyncWaitHandle.Set();
            }
                
        }
        
        
        private string _targetInterface = Interface.None; 
        private string _targetVirtualInterface = VirtualInterface.None;
        private IInterfaceInfo _targetInterfaceInfo = null; 
        private Uri _targetUrl;

        private XRLObject2 _postOb = null;
   

        private HttpWebRequest _httpRequest;
        
    }
    
    
}
    


