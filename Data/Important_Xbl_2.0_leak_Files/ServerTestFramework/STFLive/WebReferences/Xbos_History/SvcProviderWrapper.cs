using System;
using System.Net;
using System.Net.Security;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.STS;
//using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
using xonline.common.config;
using xonline.common.protocol;

using ServerTestFramework.LiveService.UserAccount.WebService;
using xonline.common.service;
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
 
namespace ServerTestFramework.LiveService.Billing.History.WebService 
{
    public class SvcProviderWrapper : History {
        public static int   TimeOut=25000;
        public static int   ConcurrentCalls=0;
        public string       ErrorString="";
        public ulong        ReturnCode=99;

        static protected Regex RegexXCBKReturn1=new Regex(@"<ResponseInfo><ErrorCode/><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");
        static protected Regex RegexXCBKReturn2=new Regex(@"<ResponseInfo><ErrorCode>(?<errorCode>(.)+)</ErrorCode><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");

        public string AlternateMusicNetUrl = null;
        public string AlternateBillingUrl = null;
        public string InjectedScsError = null;
        public string AlternateDmpUrl = null;

        public string ServerAddr;
        public ulong PassportPuid;
        public ulong Xuid;
        public ulong MachinePuid;
        public uint TitleId;

        static public void Initialize()
        {
            //ServicePointManager.CertificatePolicy=new MyCertPolicy();
            ServicePointManager.ServerCertificateValidationCallback += delegate(
                object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
            {
                if (sslPolicyErrors != SslPolicyErrors.None)
                {
                    Console.WriteLine("Security Support Provider Interface (SSPI) Status Code = " + sslPolicyErrors.ToString());
                }
                return true;
            };
        }
        
        new public string TestConnection(string inputMessage) {
            string results;
            results = base.TestConnection(inputMessage);

            return results;
        }
        
        new public System.Xml.XmlNode Execute(string methodName, string[] Names, string[] Values, int PageSize, int PageNum, ulong UserPuid, ulong MachinePuid) {
            System.Xml.XmlNode results;       
            results = base.Execute(
                        methodName,
                        Names,
                        Values,
                        PageSize,
                        PageNum,
                        UserPuid,
                        MachinePuid);
            return results;
        }
        
        new public System.Xml.XmlNode Query(string methodName, string[] Names, string[] Values, ulong UserPuid, ulong MachinePuid) {
            System.Xml.XmlNode results;       
            results = base.Query(
                        methodName,
                        Names,
                        Values,
                        UserPuid,
                        MachinePuid);
            return results;
        }
#if false
        public SvcProviderWrapper() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering))
        {
            ;
        }

        public SvcProviderWrapper(ulong passportPuid, ulong xuid, ulong machinePuid, uint titleId) : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering))
        {
            PassportPuid = passportPuid;
            Xuid = xuid;
            MachinePuid = machinePuid;
            TitleId = titleId;
            TimeOut = 60000;
        }

        public SvcProviderWrapper(ulong _passportPuid) : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering))
        {
            PassportPuid = _passportPuid;
        }

        private SvcProviderWrapper(System.Net.IPEndPoint ServerEP)
        {
            string ServerAddrPort;
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = ServerEP.Address.ToString();
            ServerAddrPort = ServerAddr;
            if (ServerEP.Port != 80)
            {
                ServerAddrPort += ":" + ServerEP.Port;
            }

            base.Url="http://"+ServerAddrPort+"/xbos/history.asmx";
        }

        private SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = Server.EPDefault.Address.ToString();
            base.Url="http://"+Server.IPToString()+"/xbos/history.asmx";
        }

        override protected WebRequest GetWebRequest(Uri url)
        {
            WebRequest wr = base.GetWebRequest(new Uri(Url));

            if (AlternateMusicNetUrl != null)
                wr.Headers.Add("AlternateMusicNetUrl", AlternateMusicNetUrl);
            if (AlternateBillingUrl != null)
                wr.Headers.Add("AlternateBillingUrl", AlternateBillingUrl);
            if (InjectedScsError != null)
                wr.Headers.Add("InjectedScsError", InjectedScsError);
            if (AlternateDmpUrl != null)
                wr.Headers.Add("AlternateDmpUrl", AlternateDmpUrl);

            FakeAAInfo fakeAAInfo = new FakeAAInfo();
            fakeAAInfo.PassportPuid = PassportPuid;

            STSUtil.GetSecurityTicketParameters gstParam = new STSUtil.GetSecurityTicketParameters();
            gstParam.Puid0 = PassportPuid.ToString();
            gstParam.Xuid0 = Xuid.ToString();
            gstParam.MachineID = MachinePuid.ToString();
            gstParam.TitleID = TitleId.ToString();
            gstParam.Certificate = new X509Certificate2("sts.test.xboxlive.com.pfx","XblRocks!");
            fakeAAInfo.SamlToken = STSUtil.GetSecurityTicket(gstParam);
            
            xonline.common.service.AAInfo.MarshallToHeaders(wr.Headers, fakeAAInfo);

            return wr;
        }       
#endif
        public SvcProviderWrapper(ulong _passportPuid) : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering))
        {
            PassportPuid = _passportPuid;
        }

        private SvcProviderWrapper(System.Net.IPEndPoint ServerEP)
        {
            string ServerAddrPort;
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = ServerEP.Address.ToString();
            ServerAddrPort = ServerAddr;
            if (ServerEP.Port != 80)
            {
                ServerAddrPort += ":" + ServerEP.Port;
            }

            base.Url="http://"+ServerAddrPort+"/xbos/history.asmx";
        }

        private SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = Server.EPDefault.Address.ToString();
            base.Url="http://"+Server.IPToString()+"/xbos/history.asmx";
        }

        override protected WebRequest GetWebRequest(Uri url)
        {
            HttpWebRequest wr = (HttpWebRequest) base.GetWebRequest(new Uri(Url));

            if (AlternateMusicNetUrl != null)
                wr.Headers.Add("AlternateMusicNetUrl", AlternateMusicNetUrl);
            if (AlternateBillingUrl != null)
                wr.Headers.Add("AlternateBillingUrl", AlternateBillingUrl);
            if (InjectedScsError != null)
                wr.Headers.Add("InjectedScsError", InjectedScsError);
            if (AlternateDmpUrl != null)
                wr.Headers.Add("AlternateDmpUrl", AlternateDmpUrl);

            if (wr.Headers[XHttpHdr.AUTHZ] == null)
            {
                FakeAAInfo aainfo = new FakeAAInfo(PassportPuid);
                wr.Headers.Add(XHttpHdr.AUTHZ, aainfo.ConvertToHttpHeaderValue());
            }

            wr.KeepAlive = false;
            
            return wr;
        }

    }
    
}
