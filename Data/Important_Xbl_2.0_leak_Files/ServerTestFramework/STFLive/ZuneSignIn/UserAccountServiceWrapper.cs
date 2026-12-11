using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Web.Services;
using System.Web.Services.Protocols;
using System.Xml.Serialization;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.config;
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
using xonline.common.service;

namespace ServerTestFramework.LiveService.ZuneSignIn
{


    public class UserAccountServiceWrapper : UserAccountService
    {
        public string AlternateMusicNetUrl = null;
        public string AlternateBillingUrl = null;
        public string InjectedScsError = null;
        public string AlternateDmpUrl = null;

        public ulong PassportPuid = 0;
        public string IPAddress = "";

        public  UpdateHttpHeaderDelegate UpdateHttpHeader ;

        public delegate void UpdateHttpHeaderDelegate(WebRequest request);


        public UserAccountServiceWrapper(ulong passportPuid, string ipAddress)
        {
            this.PassportPuid = passportPuid;
            this.IPAddress = ipAddress;

            IPEndPoint endpoint = 
                Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs);
            this.Url = "http://" + endpoint.ToString() + 
                "/xuacs/useraccount.asmx";            
        }
        
        public UserAccountServiceWrapper(ulong passportPuid) : 
            this(passportPuid,  
                 Dns.GetHostEntry(Dns.GetHostName()).AddressList[0].ToString())
        {            
        }

        public UserAccountServiceWrapper() : this(0)
        {
        }
                
        protected override WebRequest GetWebRequest (Uri uri)
        {
            WebRequest wr = base.GetWebRequest(uri);

            FakeAAInfo fakeAAInfo = new FakeAAInfo(this.PassportPuid, this.IPAddress);
            AAInfo.MarshallToHeaders(wr.Headers, fakeAAInfo);

            if (AlternateMusicNetUrl != null)
                wr.Headers.Add("AlternateMusicNetUrl", AlternateMusicNetUrl);
            if (AlternateBillingUrl != null)
                wr.Headers.Add("AlternateBillingUrl", AlternateBillingUrl);
            if (InjectedScsError != null)
                wr.Headers.Add("InjectedScsError", InjectedScsError);
            if (AlternateDmpUrl != null)
                wr.Headers.Add("AlternateDmpUrl", AlternateDmpUrl);                

            if (UpdateHttpHeader != null)
                UpdateHttpHeader(wr);
            return wr;
        }

    }
}
