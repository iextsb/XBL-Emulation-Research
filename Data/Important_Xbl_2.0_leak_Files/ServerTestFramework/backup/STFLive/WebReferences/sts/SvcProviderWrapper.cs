using System;
using System.Net;
using System.Net.Security;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.STS;
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.sts.WebService
{
    public class SvcProviderWrapper : SecurityTicket
    {
        public static int   TimeOut=25000;
        public static int   ConcurrentCalls=0;
        public string       ErrorString="";
        public ulong        ReturnCode=99;

        static protected Regex RegexXCBKReturn1=new Regex(@"<ResponseInfo><ErrorCode/><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");
        static protected Regex RegexXCBKReturn2=new Regex(@"<ResponseInfo><ErrorCode>(?<errorCode>(.)+)</ErrorCode><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");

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

        new public string GetPartnerSecurityTicket(ulong xuid, uint titleId, ushort titleVersion) 
        {
            string results = base.GetPartnerSecurityTicket(xuid, titleId, titleVersion);
            
            return (results);
        }

        new public string GetSecurityTicket(byte platformType, uint titleId, ushort titleVersion, ushort clientVersion, string deviceId) 
        {
            string results = base.GetSecurityTicket(platformType, titleId, titleVersion, clientVersion, deviceId);
                        
            return (results);
        }
        
        



        public SvcProviderWrapper() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.sts))
        {
            ;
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

            base.Url="http://"+ServerAddrPort+"/sts/sts.asmx";
        }

        private SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = Server.EPDefault.Address.ToString();
            base.Url="http://"+Server.IPToString()+"/sts/sts.asmx";
        }

        override protected WebRequest GetWebRequest(Uri url)
        {
            WebRequest wr = base.GetWebRequest(new Uri(Url));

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

    }

   
}
