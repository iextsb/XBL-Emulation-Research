// -------------------------------------------------------------------------------
// class XMachineSoapXBL
//
// The wsdl generated class XMachine (XMachineSoap.cs) can't be used as is
// because it is hard-coded to a specific machine.
// 
// This class provides an implementation that derives from XMachine but uses 
// configuration information to send the request to the real XMachine servers
//
// -------------------------------------------------------------------------------

using System;
using System.Net;
using System.Web;

using xonline.common.service;
using xonline.common.config;

namespace xonline.server.xmachine.fd.soap 
{
    public class XMachineSoapClient : XMachine
    {
        private string _urlPrefix;

        public XMachineSoapClient( )
        {
            IVirtualInterfaceInfo viInfo = Config.GetVirtualInterface(VirtualInterface.xmachine_int, Config.SiteId);
            _urlPrefix = viInfo.Protocol + "://" + viInfo.IPAddressString + ":" + viInfo.Port;
                
            Uri uri = new Uri(this.Url);
            this.Url = _urlPrefix + uri.LocalPath;
        }

        // This code exists in order to load balance the connection to the
        // various XMachine boxes that sit behind a VIP
        //  
        // See http://support.microsoft.com/kb/2551125 as to why it was done
        // this way instead of using ConnectionGroupName
        protected override WebRequest GetWebRequest(Uri url)
        {
            WebRequest req = base.GetWebRequest(url);
            if (req is HttpWebRequest)
            {
                ((HttpWebRequest) req).KeepAlive = false;
            }
            return req;
        }
    } 
}

