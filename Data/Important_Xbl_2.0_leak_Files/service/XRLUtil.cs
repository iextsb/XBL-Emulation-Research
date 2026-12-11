using System;
using System.Net;
using System.IO;
using System.Web;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Diagnostics;

using xonline.common.config;
using xonline.common.mgmt;


namespace xonline.common.service
{
    [ComVisible(false)]
    public class XRLUtil
    {

        //-----------------------------------------------------
        // SetXRLResponse
        //
        //      Sets up the response header and (optionally)
        //      the body in accordace with the XRL spec.
        //
        public static void SetXRLResponse(HttpResponse resp, XOService svc, HResult hr)
        {

            SetXRLResponse(resp, svc, GetCurrentTitleId(), hr);
        }


        //-----------------------------------------------------
        // SetXRLResponse
        //
        //      Sets up the response header and (optionally)
        //      the body in accordace with the XRL spec.
        //
        //      use this version if you don't want to load SGInfo to get titleId.
        //
        public static void SetXRLResponse(HttpResponse resp, XOService svc, uint titleId, HResult hr)
        {
            SetXRLResponse(HttpContext.Current, resp, svc, titleId, hr);
        }

        public static void SetXRLResponse(HttpContext ctx, HttpResponse resp, XOService svc, uint titleId, HResult hr)
        {
            resp.ClearContent();
            resp.ClearHeaders();

            resp.ContentType = "xon/" + ((int)svc).ToString("x");
            resp.StatusCode = (HResult.Succeeded(hr) ? 200 : 500);

//          The following line has been commented out due to a change in behavior in Win2k3 SP1, which no
//          longer updates Content-Length if it is ever explicitly set
//
//          resp.AppendHeader("Content-Length", "0");

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLUtil.SetXRLResponse: Returning hr = " + hr);

            // add the X-Err header only if there's a non S_OK
            // result.
            //
            if (hr != HResult.S_OK)
            {
                // the xerr header is hex but the client is not expecting a
                // leading 0x, so we convert to uint and then do a ToString

                resp.AppendHeader("X-Err", ((uint) hr).ToString("x08"));
                resp.AppendToLog("X-Err(" + hr + ")");

                // this shouldn't fail, but if it does oh well
                try
                {
                    ctx.Items["XErr"] = hr;
                }
                catch {}

                // If this is a Xbox 360 console, also include the X-Server
                // header in the response.

                if (SGInfo.IsAvailableInContext(ctx) && SGInfo.Current._IsXbox360())
                {
                    resp.AppendHeader("X-Server", Environment.MachineName);
                }

                // if it is not an Xbox1, and there was an event logged
                // under this context, then include an  X-Event  header

                if (!SGInfo.IsAvailableInContext(ctx) || !SGInfo.Current._IsXbox())
                {
                    if ((ctx.Items["XEvent"] != null) && (ctx.Response.Headers["X-Event"] == null))
                    {
                        resp.AppendHeader("X-Event", (string)ctx.Items["XEvent"]);
                    }
                }
            }

            XDelay.AddDelayHeader(resp, titleId, GetCurrentPageName(ctx.Request));
        }


        //-----------------------------------------------------
        // SetXRLResponse
        //
        //      Sets up the response header and (optionally)
        //      the body in accordace with the XRL spec.
        //
        public static void SetXRLResponse(HttpResponse resp, XOService svc, HResult hr, XRLObject2 data)
        {
            SetXRLResponse(resp, svc, GetCurrentTitleId(), hr, data);
        }

        //-----------------------------------------------------
        // SetXRLResponse
        //
        //      Sets up the response header and (optionally)
        //      the body in accordace with the XRL spec.
        //
        public static void SetXRLResponse(HttpResponse resp, XOService svc, uint titleId, HResult hr, XRLObject2 data)
        {
            SetXRLResponse(resp, svc, titleId, hr);

            if (data != null)
            {
                data.WriteToResponse(resp);

                // this shouldn't fail, but if it does oh well
                try
                {
                    HttpContext.Current.Items["XRLResponse"] = data;
                }
                catch {}


                //Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLUtil.SetXRLResponse: Returning hr = " + hr + ", response:" + LogBinary(data));
            }
        }

        public static void SetXRLResponse(HttpResponse resp, XOService svc, HResult hr, byte[] response)
        {
            SetXRLResponse(resp, svc, hr);

            if (response != null)
            {
                BinaryWriter writer = new BinaryWriter(resp.OutputStream);
                writer.Write(response);

                //Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLUtil.SetXRLResponse: Returning hr = " + hr + ", response:" + LogBinary(response));
            }
        }

        public static void SetXRLResponse(HttpResponse resp, XOService svc, uint titleId, HResult hr, byte[] response)
        {
            SetXRLResponse(HttpContext.Current, resp, svc, titleId, hr, response);
        }

        public static void SetXRLResponse(HttpContext ctx, HttpResponse resp, XOService svc, uint titleId, HResult hr, byte[] response)
        {
            SetXRLResponse(ctx, resp, svc, titleId, hr);

            if (response != null)
            {
                BinaryWriter writer = new BinaryWriter(resp.OutputStream);
                writer.Write(response);

                //Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLUtil.SetXRLResponse: Returning hr = " + hr + ", response:" + LogBinary(response));
            }
        }

        public static uint GetCurrentTitleId()
        {
            // this should create an sginfo if it doesn't exist
            // in the case that the interface requires "real" sg, it will make the request
            // in the case where the httpauthdata header is sent, it will use the titleid from there
            // in the case where no authdata was sent at all, it will return 0

            if (AuthToggle.Off)
                return 0;

            return SGInfo.Current.TitleId;
        }

        public static string GetCurrentPageName(HttpRequest req)
        {
            return Path.GetFileNameWithoutExtension(req.FilePath);
        }


        //-----------------------------------------------------
        // SetNoPostBufferInErrorLog
        //
        //      Call this at the start of any ProcessRequest
        //      calls, for requests that contain sensitive
        //      information that shouldn't be shown in the
        //      event log in the case of an error.
        //
        public static void SetNoPostBufferInErrorLog()
        {
            HttpContext.Current.Items["NoPostBufferLog"] = true;
        }

        public static void AddErrorPerfCounters(params PerformanceCounter[] ctrs)
        {
            AddErrorPerfCounters(ctrs, XOn.ERROR_PERF_COUNTERS);
        }

        public static void AddErrorPerfCounters(PerformanceCounter[] ctrs, string ctrsName)
        {
            PerformanceCounter[] newPerfCtrs = ctrs;
            PerformanceCounter[] curPerfCtrs = (PerformanceCounter[])HttpContext.Current.Items[ctrsName];
            if (curPerfCtrs != null)
            {
                newPerfCtrs = new PerformanceCounter[curPerfCtrs.Length + ctrs.Length];
                curPerfCtrs.CopyTo(newPerfCtrs, 0);
                ctrs.CopyTo(newPerfCtrs, curPerfCtrs.Length);
            }

            HttpContext.Current.Items[ctrsName] = newPerfCtrs;
        }


        public static bool IsFromBrowser()
        {
            if (HttpContext.Current==null)
                return false;

            if (HttpContext.Current.Request.UserAgent == null)
                return false;

            return (HttpContext.Current.Request.UserAgent.IndexOf("MSIE") != -1);

        }

        //------------------------------------------------------
        // GetServiceID
        //
        //      Retrieve the XOnline Service ID from the HTTP
        //      request.  The Content-Type header is in the form
        //      xon/<service ID>.
        //
        public static XOService GetServiceID(HttpRequest request)
        {
            // If the Content-Type header doesn't start with 'xon/' it is not
            // a valid XOnline request.
            //
            if (0 != System.String.Compare(request.ContentType, 0, "xon/", 0, 4, true))
            {
                return XOService.InvalidService;
            }

            return (XOService)System.UInt32.Parse(request.ContentType.Substring(4), NumberStyles.AllowHexSpecifier);
        }

        //------------------------------------------------------
        // ParseUserAgent
        //
        //      Break a user agent string into substrings.
        //
        public static string[] ParseUserAgent(HttpRequest request)
        {
            if (request.UserAgent == null)
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.USER_AGENT_MISSING, "User-Agent header not found!");

            string[] strings = request.UserAgent.Split(new char[] { '/', '.' });

            // 3 or 4 part user agent strings accepted. The Build Number is optional.
            if ((strings.Length < 3) || (strings.Length > 5))
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.USER_AGENT_INVALID, "Invalid format for user agent! (not like 6/1.0.4567) '" + request.UserAgent + "'");

            return(strings);
        }

        //------------------------------------------------------
        // GetMajorVersion
        //
        //      Retrieve the XOnline major version from the HTTP
        //      request.  The User-Agent header is in the form
        //      <service ID>/<vermajor>.<verminor>.<build>.
        //
        public static uint GetMajorVersion(HttpRequest request)
        {
            string[] strings = ParseUserAgent(request);

            return System.UInt32.Parse(strings[1]);
        }

        //------------------------------------------------------
        // GetMinorVersion
        //
        //      Retrieve the XOnline minor version from the HTTP
        //      request.  The User-Agent header is in the form
        //      <service ID>/<vermajor>.<verminor>.<build>.
        //
        public static uint GetMinorVersion(HttpRequest request)
        {
            string[] strings = ParseUserAgent(request);

            return System.UInt32.Parse(strings[2]);
        }

        //------------------------------------------------------
        // GetClientBuild
        //
        //      Retrieve the XOnline client build from the HTTP
        //      request.  The User-Agent header is in the form
        //      <service ID>/<vermajor>.<verminor>.<build>.
        //
        public static uint GetClientBuild(HttpRequest request)
        {
            string[] strings = ParseUserAgent(request);

            return System.UInt32.Parse(strings[3]);
        }

        //------------------------------------------------------
        // IsValidXOnlineRequest
        //
        //      Makes sure that the service identified in the request
        //      header is the one desired by this service.
        //
        public static bool IsValidXOnlineRequest(HttpRequest request, XOService service)
        {
            string[] strings = ParseUserAgent(request);

            if (GetServiceID(request) != service ||
                (XOService)System.UInt32.Parse(strings[0], NumberStyles.AllowHexSpecifier) != service
                )
            {
                return false;
            }

            return true;
        }


        //-----------------------------------------------------
        // VerifyParam
        //
        //      Simple helper to throw an exception if
        //      the provided test is false. Handy when doing lots
        //      of param checks.
        //
        public static void VerifyParam(bool test, string message)
        {
            if (test == false)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MC_BAD_PARAMETER_2, message);
            }
        }

        //-----------------------------------------------------
        // IsTeamPuid
        //
        //      Simple helper to see if a puid is a team or user
        //      puid.
        //
        public static bool IsTeamPuid(ulong puid)
        {
            return ((0xFEFE000000000000 & puid) == 0xFEFE000000000000);
        }



        //-----------------------------------------------------
        // GetServiceAddress
        //
        //      Returns an address from the service configuration
        //      that can be used to contact the given service id.
        //
        public static string GetServiceAddress( XOService service )
        {
            string                  viface;
            IVirtualInterfaceInfo   fdInfo;

            switch (service)
            {
            case XOService.PresNotification:  viface = VirtualInterface.xpnfd_presence_int; break;
            case XOService.StringService:     viface = VirtualInterface.stringsvr_int; break;
            //case XOService.Auto_Update:       viface = VirtualInterface.xbos_autoupdate; break; // no internal interface
            //case XOService.Base_Subscription:  viface = VirtualInterface.xbos_base_subscription; break; // no internal interface
            case XOService.User_Account:      viface = VirtualInterface.xuacs_int; break;
            case XOService.Matchmaking:       viface = VirtualInterface.xmatchfd_int; break;
            case XOService.Stats:             viface = VirtualInterface.xstatsfd_int; break;
            case XOService.Feedback:          viface = VirtualInterface.fbserver_int; break;
            case XOService.Billing_Offering:  viface = VirtualInterface.xbos_int; break;
            case XOService.Lists:             viface = VirtualInterface.Lists_int; break;
            case XOService.Signature_Server:  viface = VirtualInterface.xsig_int; break;
            case XOService.Query:             viface = VirtualInterface.xqry_int; break;
            case XOService.Name_Resolution:   viface = VirtualInterface.stfd_name_resolution_int; break;    // should this have an XdnsIIS VirtualInterface?
            case XOService.Storage:           viface = VirtualInterface.stfd_storage_int; break;
            case XOService.Arbitration:       viface = VirtualInterface.xarb_int; break;
            case XOService.Cron:              viface = VirtualInterface.cron_int; break;
            case XOService.MessagingService:  viface = VirtualInterface.xpnfd_messaging_int; break;
            case XOService.Teams:             viface = VirtualInterface.xpnfd_teams_int; break;
            case XOService.Liveinfo:          viface = VirtualInterface.liveinfo_int; break;
            case XOService.Connection_Server: viface = VirtualInterface.XConnSrv; break;
            case XOService.Profile:           viface = VirtualInterface.profilefd_int; break;
            case XOService.Progress:          viface = VirtualInterface.progressfd_int; break;

            default:
                throw new XRLException(HResult.XONLINE_E_INTERNAL_ERROR, XEvent.Id.COMMON_CODE_66, "Internal virtual interface for service " + service + " not found!   Add it to XRLUtil::GetServiceAddress.");
            }

            fdInfo = Config.GetVirtualInterface(viface, 1);
            if (fdInfo == null)
            {
                throw new XRLException(HResult.XONLINE_E_INTERNAL_ERROR, XEvent.Id.COMMON_CONFIG_278, "Virtual interface for service " + viface.ToString() + " not found!  Check the config file.");
            }

            return String.Format("{0}://{1}:{2}", fdInfo.Protocol, fdInfo.IPAddressString, fdInfo.Port);
        }



        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Sends an http POST request to the given service
        //      id,  with xrl-compliant header information.
        //
        //      NOTE: error hresults returned in the X-Err header
        //      of the response are returned without exception.
        //      If no x-err is found, and the status is not 200,
        //      then an exception is thrown.
        //
        public static HResult PostXrlRequest( XOService service, string url, string authData, byte[] postData, WebHeaderCollection headers, out byte[] responseData )
        {
            Version ver = Assembly.GetExecutingAssembly().GetName().Version;
            HResult hr;
            string  xErr;

            WebClient myWebClient = new WebClient();
            if (authData != null)
            {
                myWebClient.Headers.Add(XHttpHdr.HTTPAUTHDATA, authData);
            }
            myWebClient.Headers.Add("Content-Type", "xon/"+((int)service).ToString("x"));
            // TODO: Ensure the assembly is versioned and use the right version
            myWebClient.Headers.Add("User-Agent", ((int)service).ToString("x")+"/1.0.4325");
            if ((headers == null) || (headers["X-Schema-Ver"] == null))
            {
                myWebClient.Headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(WireData.CurrentSchemaVersion));
            }
            if (headers != null)
            {
                myWebClient.Headers.Add(headers);
            }

            // If any behavior injections have requested to be passed along, do so.
            RequestHeaderBehaviorInjectionMgr.AddPassThroughBehaviorInjections(myWebClient.Headers);

            try
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "POSTing " + postData.Length+ " bytes to " + url + "...");

                responseData = myWebClient.UploadData(url, "POST", postData);
                hr = HResult.S_OK;

                xErr = myWebClient.ResponseHeaders["X-Err"];
                if (xErr != null)
                {
                    hr = HResult.Parse(xErr);
                }

                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, url + " returned " + hr);

            }
            catch (WebException e)
            {
                xErr = null;
                if (e.Response != null && e.Response.Headers != null)
                {
                    xErr = e.Response.Headers["X-Err"];
                }

                if (xErr == null)
                {
                    // not a normal failure, so throw
                    // default to BadRequest if no response is available.
                    HttpStatusCode status = (e.Response == null ? HttpStatusCode.BadRequest : ((HttpWebResponse)e.Response).StatusCode);

                    throw new XrlRequestException(url, e.Message, status, postData, e);
                }

                hr = HResult.Parse(xErr);
                responseData = null;

                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, url + " returned " + hr);
            }

            return hr;
        }

        public static HResult PostXrlRequest( string viface, string path, string authData, byte[] postData, WebHeaderCollection headers, out byte[] responseData )
        {
            IVirtualInterfaceInfo   fdInfo = Config.GetVirtualInterface(viface, 1);
            XOService               service = XOService.InvalidService;
            UriBuilder              uribldr;

            uribldr = new UriBuilder(fdInfo.Protocol, fdInfo.IPAddressString, fdInfo.Port, path);

            service = (XOService)fdInfo.ServiceId;

            if (XOService.InvalidService == service)
            {
                throw new XrlRequestException(uribldr.ToString(), "PostXrlRequest can't find XOService for VirtualInterface '" + viface.ToString() + "'", HttpStatusCode.BadRequest, postData, null);
            }

            if (fdInfo.Protocol.ToLower() != "http")
            {
                throw new XrlRequestException(uribldr.ToString(), "PostXrlRequest only supports 'http' scheme", HttpStatusCode.BadRequest, postData, null);
            }

            return PostXrlRequest( service, uribldr.ToString(), authData, postData, headers, out responseData);
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically and allows custom auth data.
        //
        //
        public static HResult PostXrlRequest( string viface, string path, string authData, XRLObject2 postOb, WebHeaderCollection headers, ref XRLObject2 respOb )
        {
            HResult hr;
            byte[] respData;

            if ( headers == null )
            {
                headers = new WebHeaderCollection();
            }

            headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(postOb.SchemaVersion));

            hr = PostXrlRequest(viface, path, authData, (byte[]) postOb, headers, out respData);

            if( respOb != null && respData != null && respData.Length != 0 )
            {
                respOb.ReadBytes(respData);
            }

            return hr;
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically and allows custom auth data.
        //
        //
        public static HResult PostXrlRequest( string viface, string path, string authData, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            WebHeaderCollection headers = null;
            return PostXrlRequest( viface, path, authData, postOb, headers, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically and allows custom auth data.
        //
        //
        public static HResult PostXrlRequest( string viface, string path, XRLObject2 postOb )
        {
            XRLObject2 respOb = null;

            return PostXrlRequest( viface, path, SGInfo.ToBase64String(), postOb, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but allows for XRLObject2 response object
        //
        //
        public static HResult PostXrlRequest( string viface, string path, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            return PostXrlRequest( viface, path, SGInfo.ToBase64String(), postOb, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same as above but this method will use the port specified in the
        //      config file if -1 is specified for the port. If no
        //      port is specified in the config file, the default service
        //      port 8080 is used.
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, int port, string authData, byte[] postData, WebHeaderCollection headers, out byte[] responseData )
        {
            UriBuilder uribldr;

            uribldr = new UriBuilder(GetServiceAddress(service));

            if (port != -1)
            {
                uribldr.Port = port;
            }

            if (uribldr.Port == -1)
            {
                uribldr.Port = 8080;
            }

            uribldr.Path = path;
            uribldr.Scheme = "http";

            return PostXrlRequest( service, uribldr.ToString(), authData, postData, headers, out responseData);
        }

        public static HResult PostXrlRequest( XOService service, string path, int port, string authData, byte[] postData, out byte[] responseData )
        {
            return PostXrlRequest(service, path, port, authData, postData, null, out responseData);
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but uses default authdata
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, byte[] postData, out byte[] responseData )
        {
            return PostXrlRequest(service, path, -1, SGInfo.ToBase64String(), postData, null, out responseData);
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically and allows custom auth data.
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, string authData, XRLObject2 postOb, WebHeaderCollection headers, ref XRLObject2 respOb )
        {
            HResult hr;
            byte[] respData;

            if ( headers == null )
            {
                headers = new WebHeaderCollection();
            }

            headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(postOb.SchemaVersion));

            hr = PostXrlRequest( service, path, -1, authData, (byte[]) postOb, headers, out respData );

            if( respOb != null && respData != null && respData.Length != 0 )
            {
                respOb.ReadBytes(respData);
            }

            return hr;
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically and allows custom auth data.
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, string authData, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            WebHeaderCollection headers = null;
            return PostXrlRequest( service, path, authData, postOb, headers, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      Same thing as above, but marshalls XRLOjbect2s
        //      automatically.
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            return PostXrlRequest( service, path, SGInfo.ToBase64String(), postOb, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequest
        //
        //      no reponse object version
        //
        //
        public static HResult PostXrlRequest( XOService service, string path, XRLObject2 postOb )
        {
            XRLObject2 respOb = null;

            return PostXrlRequest( service, path, SGInfo.ToBase64String(), postOb, ref respOb );
        }

        //-----------------------------------------------------
        // PostXrlRequestToAlternate
        //
        // This version allows the caller to specify an url directly, bypassing
        // interface lookups from npdb. This shouldn't be allowed in production,
        // but is useful in test environments so we can point our front doors
        // at emulators during stress runs.
        //
        // If the setting xrlutil_allowAlternateUrl is false, then calling this
        // method will throw an exception with an event id of XEvent.Id.COMMON_HACK_78.
        // Presuming the service is not misconfigured, this means that a hacker
        // may be trying to mess with a production environment by sending alternate
        // destination headers.
        //
        public static HResult PostXrlRequestToAlternate(
            XOService service,
            string url,
            string authData,
            XRLObject2 postOb,
            WebHeaderCollection headers,
            XRLObject2 respOb)
        {
            if (!Config.GetBoolSetting(Setting.xrlutil_allowAlternateUrl))
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.COMMON_HACK_79,
                    "PostXrlRequestToAlternate called when xrlutil_allowAlternateUrl setting is false");
            }

            HResult hr;
            byte[] respData;

            hr = PostXrlRequest(service, url, authData, (byte[]) postOb, headers, out respData);

            if( respOb != null && respData != null && respData.Length != 0 )
            {
                BinaryReader reader = new BinaryReader(new MemoryStream(respData));
                respOb.ReadBytes(respData);
            }

            return hr;
        }

        private static string LogBinary(byte[] bytes)
        {
            string result = "";

            if ( bytes != null )
            {
                string[] lines = ByteConvert.ToFormattedStrings(bytes);
                foreach (string s in lines)
                {
                    Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, s);
                }
            }
            else
            {
                result = "(null)";
            }

            return result;
        }

        private static string LogBinary(XRLObject2 xrlo)
        {
            if (xrlo != null)
            {
                return LogBinary((byte[])xrlo);
            }

            return "(null)";
        }

        //------------------------------------------------------
        // GetClientInfo
        //
        //      Retrieve the ip address and machine id from the SG Info
        //      or Active Auth info
        //
        public static void GetClientInfo(out string ipAddress, out ulong machineId)
        {
            ipAddress = string.Empty;
            machineId = 0;

            if (AAInfo.IsActiveAuthAvailable)
            {
                if (AAInfo.Current.XblSamlToken != null &&
                    !ulong.TryParse(AAInfo.Current.XblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_machineid), out machineId))
                {
                    Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW, "GetClientInfo: Failed to parse name_attribute_machineid attribute '{0}'",
                        AAInfo.Current.XblSamlToken.GetAttributeValue(XblSamlToken.name_attribute_machineid));
                }
                ipAddress = AAInfo.Current.IpAddressInternet;
            }
            else if (SGInfo.IsAvailable)
            {
                machineId = SGInfo.Current.MachineId;
                ipAddress = SGInfo.Current.ClientIP.ToString();
            }
        }
    }

    [ComVisible(false)]
    public class XrlRequestException : ExceptionWithEventId
    {

        public XrlRequestException(string url, string message, HttpStatusCode statusCode, byte[] postData, Exception innerException) :
                base(XEvent.Id.MC_XRL_REQUEST_ERROR, "Error hitting URL " + url + "!!\r\n" + message + "\r\nStatus: " + statusCode + "\r\nPost data:" + ByteConvert.ToString(postData), innerException)
        {
            _url        = url;
            _statusCode = statusCode;
            _postData   = postData;
        }


        public string Url
        {
            get { return _url; }
        }

        public byte[] PostData
        {
            get { return _postData; }
        }

        public HttpStatusCode StatusCode
        {
            get { return _statusCode; }
        }


        private string         _url;
        private byte[]         _postData;
        private HttpStatusCode _statusCode;
    }
}
