// -------------------------------------------------------------------------------
// class XUserSoapXBL
//
// The wsdl generated class XUser (XUserSoap.cs) can't be used as is
// because it is hard-coded to a specific machine.
// 
// This class provides an implementation that derives from XUser but uses 
// configuration information to send the request to the real XUser servers
//
// -------------------------------------------------------------------------------

using System;
using System.Net;
using System.Web;
using System.Threading;

using xonline.common.config;

using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth;
using Microsoft.XboxLive.Auth.Claims;

using Microsoft.XboxLive.Auth.Tokens;

namespace xonline.xuser.soap
{
    public class XUserSoapClient : XUser
    {
        private string _urlPrefix;
        private IClaimsPrincipal _claimsPrincipal;

        public XUserSoapClient()
        {
            IVirtualInterfaceInfo viInfo = Config.GetVirtualInterface(VirtualInterface.xuser_int, Config.SiteId);
            _urlPrefix = viInfo.Protocol + "://" + viInfo.IPAddressString + ":" + viInfo.Port;

            Uri uri = new Uri(this.Url);
            this.Url = _urlPrefix + uri.LocalPath;

            _claimsPrincipal = new ClaimsPrincipal();
            IClaimsIdentity identity = new ClaimsIdentity();

            identity.Claims.Add(new Claim("http://schemas.microsoft.com/xbox/2011/07/claims/internal", Config.ComponentName, ClaimValueTypes.String, "System"));
            _claimsPrincipal.Identities.Add(identity);
        }

        // This code exists in order to load balance the connection to the
        // various XUser boxes that sit behind a VIP
        //  
        // See http://support.microsoft.com/kb/2551125 as to why it was done
        // this way instead of using ConnectionGroupName
        protected override WebRequest GetWebRequest(Uri uri)
        {
            WebRequest webRequest = base.GetWebRequest(uri);
            HttpWebRequest httpWebRequest = webRequest as HttpWebRequest;

            if (httpWebRequest != null)
            {
                httpWebRequest.KeepAlive = false;

                if (_claimsPrincipal != null) {
                    httpWebRequest.SetXAuthdata(_claimsPrincipal);
                }
            }

            return webRequest;
        }
    }
}

