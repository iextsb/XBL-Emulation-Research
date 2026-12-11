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

using xonline.common.service;
using xonline.common.config;
using Microsoft.Xbox.Devices.Test.Integration.Common;
using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth;
using Microsoft.XboxLive.Auth.Claims;

using Microsoft.XboxLive.Auth.Tokens;
using xonline.xuser.soap;

namespace xonline.xuser.soap 
{
    public class XUserTestSoapClient : XUserSoapClient
    {
        public bool AllowAuthHeaderToBeAdded = true;

        public XUserTestSoapClient()
        {
        }

        public XUserTestSoapClient(string subUrl, bool provideNoClaimsByDefault): this(provideNoClaimsByDefault)
        {
            IVirtualInterfaceInfo viInfo = Config.GetVirtualInterface(VirtualInterface.xuser_int, Config.SiteId);
            string url = string.Format("{0}://{1}:{2}/{3}", "http", viInfo.IPAddressString, viInfo.Port, subUrl);
            this.Url = url;
        }

        //!TODO: Delete this after all old tests are updated
        public XUserTestSoapClient(bool provideNoClaimsByDefault)
        {
            //Old soap client didn't set any claims by default.  New one sets internal claim by default.  This makes the new one act more like the old one.
            if (provideNoClaimsByDefault)
            {
                System.Reflection.FieldInfo fi = typeof(XUserSoapClient).GetField("_claimsPrincipal", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                fi.SetValue(this, null);

                Thread.CurrentPrincipal = new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("", ""), new string[0]);
            }
        }

        //
        // Overrides for injecting the correct token into the request
        //

        public xonline.xuser.soap.UserMachine[] MachineGet(ulong userPuid, System.Nullable<ulong> machinePuid, string friendlyName, System.Nullable<System.DateTime> since, ulong userId, System.Nullable<ulong> deviceId)
        {
            bool machinePuidSpecified = false;
            bool sinceSpecified = false;
            if (machinePuid.HasValue)
            {
                machinePuidSpecified = true;
            }
            if (deviceId.HasValue)
            {
                AuthTestHelper.SetClaimsOnThread(userId, deviceId.Value);
            }
            else
            {
                AuthTestHelper.SetClaimsOnThread(userId);
            }
            if (since.HasValue)
            {
                sinceSpecified = true;
            }
            return base.MachineGet(userPuid, true, machinePuid, machinePuidSpecified, friendlyName, since, sinceSpecified);
        }

        public xonline.xuser.soap.UserMachine[] MachineGet(ulong userPuid, System.Nullable<ulong> machinePuid, string friendlyName, System.Nullable<System.DateTime> since)
        {
            return MachineGet(userPuid, machinePuid, friendlyName, since, userPuid, machinePuid);
        }

        public void ReplaceXAuthdataClaims(System.Collections.Generic.IEnumerable<Claim> newClaims)
        {
            IClaimsPrincipal cp=GetDefaultClaimsPrincipal();
            cp.Identities[0].Claims.Clear();
            foreach (Claim c in newClaims)
            {
                cp.Identities[0].Claims.Add(c);
            }
        }

        private IClaimsPrincipal GetDefaultClaimsPrincipal()
        {
            System.Reflection.FieldInfo fi = typeof(XUserSoapClient).GetField("_claimsPrincipal", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (IClaimsPrincipal)fi.GetValue(this);
        }

        protected override WebRequest GetWebRequest(Uri url)
        {
            //!TODO: Delete this after all the old tests are updated
            //The older tests do some funky things with Thread.CurrentPrincipal.  This exists to allow that to continue working now that we're using the real xuser proxy instead of a duplicated old copy of it.
            if (AllowAuthHeaderToBeAdded && Thread.CurrentPrincipal != null && Thread.CurrentPrincipal is IClaimsPrincipal)
            {
                IClaimsPrincipal claimsPrincipal = Thread.CurrentPrincipal as IClaimsPrincipal;
                if (claimsPrincipal != null && claimsPrincipal.Identities.Count > 0)
                {
                    System.Reflection.FieldInfo fi = typeof(XUserSoapClient).GetField("_claimsPrincipal", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    fi.SetValue(this, claimsPrincipal);
                }
            }

            //Let the real client code do it's thing.
            WebRequest req = base.GetWebRequest(url);

            if (!AllowAuthHeaderToBeAdded)
            {
                req.Headers.Remove("Authorization");
            }

            return req;
        }
    }
}

