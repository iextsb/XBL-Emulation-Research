using System;
using System.Reflection;
using System.Net;
using System.Collections;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Utilities;

using xonline.common.config;
using xonline.common.diagnostics;
using xonline.common.mgmt;
using xonline.common.service;
using xcs = xonline.common.service;

namespace xonline.common.stfutil
{
    public class StfXrlUtil
    {
        // append the SGIPPort header to the xrl reqest?
        public static bool AppendSGIPPort = false;


        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, string path, XRLObject2 requestObj, ref XRLObject2 responseObj)
        {
            uint hr;
            hr = PostXrlRequest(ref slot, service, false, path, null, requestObj, ref responseObj);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, XRLObject2 requestObj, ref XRLObject2 responseObj)
        {
            uint hr;
            hr = PostXrlRequest(ref slot, service, useInternal, path, null, requestObj, ref responseObj);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, string path, WebHeaderCollection reqHeaders, XRLObject2 requestObj, ref XRLObject2 responseObj)
        {
            uint hr;
            hr = PostXrlRequest(ref slot, service, false, path, reqHeaders, requestObj, ref responseObj);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, WebHeaderCollection reqHeaders, XRLObject2 requestObj, ref XRLObject2 responseObj)
        {
            uint hr;
            byte[] responseData = null;

            hr = PostXrlRequest(ref slot, service, useInternal, path, reqHeaders, requestObj, out responseData);

            if ( responseObj != null && responseData != null && responseData.Length > 0 )
            {
                BinaryReader r = new BinaryReader(new MemoryStream(responseData));
                responseObj.ReadFromRequest(r, (UTF8Encoding)Encoding.UTF8, responseData.Length, null);
            }

            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, string path, XRLObject2 requestObj)
        {
            uint hr;
            byte[] responseData = null;

            hr = PostXrlRequest(ref slot, service, path, requestObj, out responseData);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, string path, WebHeaderCollection reqHeaders, XRLObject2 requestObj)
        {
            uint hr;
            byte[] responseData = null;

            hr = PostXrlRequest(ref slot, service, false, path, reqHeaders, requestObj, out responseData);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, string path, XRLObject2 requestObj, out byte[] responseData)
        {
            uint hr = PostXrlRequest(ref slot, service, false, path, null, requestObj, out responseData);
            return hr;
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, XRLObject2 requestObj, out byte[] responseData)
        {
            WebHeaderCollection webHeaders = new WebHeaderCollection();
            webHeaders.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(requestObj.SchemaVersion));

            return PostXrlRequest(ref slot, service, useInternal, path, webHeaders, requestObj.GetBytes(), out responseData);
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, WebHeaderCollection reqHeaders, XRLObject2 requestObj, out byte[] responseData)
        {
            if (reqHeaders == null)
            {
                reqHeaders = new WebHeaderCollection();
            }
            
            if (reqHeaders["X-Schema-Ver"] == null)
            {
                reqHeaders.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(requestObj.SchemaVersion));
            }

            return PostXrlRequest(ref slot, service, useInternal, path, reqHeaders, requestObj.GetBytes(), out responseData);
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, byte[] requestData, out byte[] responseData)
        {
            return PostXrlRequest(ref slot, service, useInternal, path, null, requestData, out responseData);
        }

        public static uint PostXrlRequest( ref CSGInfo slot, xcs.XOService service, bool useInternal, string path, WebHeaderCollection reqHeaders, byte[] requestData, out byte[] responseData)
        {
            uint hr;

            MemoryStream reqStream = new MemoryStream(requestData, 0, requestData.Length, true, true);

            string uri = "POST " + path + " HTTP/1.0\r\n";

            WebHeaderCollection headers = new WebHeaderCollection();
            headers.Add("Content-Type", "xon/" + ((int)service).ToString("x"));
            headers.Add("User-Agent", ((int)service).ToString("x")+"/1.0.4325");
            headers.Add("Content-Length", reqStream.Length.ToString());
            if (reqHeaders != null)
            {
                headers.Add(reqHeaders);
            }

            // if no schema version is present, default to be the current schema version
            if (headers["X-Schema-Ver"] == null)
            {
                headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(WireData.CurrentSchemaVersion));
            }

            FDTransaction xAct = new FDTransaction();
            xAct.endPoint = GetServiceEndPoint(service, useInternal);
            xAct.AppendSGIPPort = AppendSGIPPort;

            string headerString = uri + headers.ToString();
            ASCIIEncoding ascii = new ASCIIEncoding();
            byte[] headerBytes = ascii.GetBytes(headerString);

            bool retValue = xAct.Execute(headerBytes, reqStream, ref slot);

            hr = xAct.XErr;

            responseData = xAct.ResponseContents;

            if ( !retValue && xcs.HResult.Succeeded(hr) )
            {
                throw new Exception("StfXrlUtil.PostXrlRequest: failed request: " + headerString);
            }

            return hr;
        }

        public static IPEndPoint GetServiceEndPoint( xcs.XOService service, bool useInternal )
        {
            string addr = GetServiceAddress(service, useInternal);
            LiveServer ls = new LiveServer(service.ToString(), addr);
            return ls.EPDefault;
        }

        //-----------------------------------------------------
        // GetServiceAddress
        //
        //      Returns an address from the service configuration
        //      that can be used to contact the given service id.
        //
        public static string GetServiceAddress( xcs.XOService service, bool useInternal )
        {
            string viface;

            switch (service)
            {
            case xcs.XOService.PresNotification:
                viface = useInternal ? VirtualInterface.xpnfd_presence_int : VirtualInterface.xpnfd_presence;
                break;

            case xcs.XOService.StringService:
                viface = useInternal ? VirtualInterface.stringsvr_int : VirtualInterface.stringsvr;
                break;

            case xcs.XOService.Auto_Update:
                Assert.AreEqual( false, useInternal ); // no internal interface
                viface = VirtualInterface.xbos_autoupdate;
                break;

            case xcs.XOService.Base_Subscription:
                Assert.AreEqual( false, useInternal ); // no internal interface
                viface = VirtualInterface.xbos_base_subscription;
                break;

            case xcs.XOService.User_Account:
                viface = useInternal ? VirtualInterface.xuacs_int : VirtualInterface.xuacs;
                break;

            case xcs.XOService.Matchmaking:
                viface = useInternal ? VirtualInterface.xmatchfd_int : VirtualInterface.xmatchfd;
                break;

            case xcs.XOService.Stats:
                viface = useInternal ? VirtualInterface.xstatsfd_int : VirtualInterface.xstatsfd;
                break;

            case xcs.XOService.Feedback:
                Assert.AreEqual( false, useInternal ); // no internal interface
                viface = VirtualInterface.fbserver;
                break;

            case xcs.XOService.Billing_Offering:
                Assert.AreEqual( false, useInternal ); // no internal interface
                viface = VirtualInterface.xbos_billing_offering;
                break;

            case xcs.XOService.Signature_Server:
                viface = useInternal ? VirtualInterface.xsig_int : VirtualInterface.xsig;
                break;

            case xcs.XOService.Query:
                viface = useInternal ? VirtualInterface.xqry_int : VirtualInterface.xqry;
                break;

            case xcs.XOService.Name_Resolution:
                viface = useInternal ? VirtualInterface.stfd_name_resolution_int : VirtualInterface.stfd_name_resolution;
                break;

            case xcs.XOService.Storage:
                //TODO: VirtualInterface has no internal interface for storage
                // but needs one
                viface = VirtualInterface.stfd_storage;
                break;

            case xcs.XOService.Arbitration:
                viface = useInternal ? VirtualInterface.xarb_int : VirtualInterface.xarb;
                break;

            case xcs.XOService.Cron:
                Assert.IsTrue( useInternal ); // no external interface
                viface = VirtualInterface.cron_int;
                break;

            case xcs.XOService.MessagingService:
                //TODO: VirtualInterface has no internal interface for
                // messaging but needs one
                viface = VirtualInterface.xpnfd_messaging;
                break;

            case xcs.XOService.Teams:
                //TODO: VirtualInterface has no internal interface for
                // teams but needs one
                viface = VirtualInterface.xpnfd_teams;
                break;

            case xcs.XOService.DRM:
                viface = useInternal ? VirtualInterface.xbos_drm_int : VirtualInterface.xbos_drm;
                break;

            case xcs.XOService.Crypto:
                Assert.AreEqual(true, useInternal); // no external interface
                viface = VirtualInterface.xcrypto_int;
                break;

            default:
                throw new XRLException(xcs.HResult.XONLINE_E_INTERNAL_ERROR, XEvent.Id.COMMON_CODE_86, "Setting name for service " + service + " not found!   Add it to StfXrlUtil.GetServiceAddress.");
            }

            IVirtualInterfaceInfo fdInfo = Config.GetVirtualInterface(viface, Config.MainSiteId);
            if ( fdInfo == null )
            {
                throw new XRLException(xcs.HResult.XONLINE_E_INTERNAL_ERROR, XEvent.Id.COMMON_CONFIG_283, "Virtual interface for service " + viface.ToString() + " not found!  Check the config database.");
            }

            return fdInfo.IPAddressString + ":" + fdInfo.Port;
        }
    }
}
