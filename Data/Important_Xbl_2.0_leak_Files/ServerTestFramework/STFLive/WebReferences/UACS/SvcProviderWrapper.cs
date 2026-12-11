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
//using ServerTestFramework.LiveService.ZuneSignIn;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;

namespace ServerTestFramework.LiveService.UserAccount.WebService
{
    public class SvcProviderWrapper : SvcProvider
    {
        //UserAccount Prov=new UserAccount();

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
        public string AlternateppsaProfileUrl = null;
        public string AlternateppsaCredentialUrl = null;
        public string ClientType = null;


        public string ServerAddr;
        public ulong PassportPuid;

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

        new public AddCreditCardResults AddCreditCard(
                    ulong userPuid, 
                    ulong machinePuid, 
                    string addressStreet1, 
                    string addressStreet2, 
                    string addressCity, 
                    string addressDistrict, 
                    string addressState, 
                    string addressPostalCode, 
                    string phonePrefix, 
                    string phoneNumber, 
                    string phoneExtension, 
                    byte cardType, 
                    string accountHolderName, 
                    string accountNumber, 
                    string cardVerificationNumber, 
                    string expirationDate) 
        {
            AddCreditCardResults results;
            results=base.AddCreditCard(
                     userPuid, 
                     machinePuid, 
                     addressStreet1, 
                     addressStreet2, 
                     addressCity, 
                     addressDistrict, 
                     addressState, 
                     addressPostalCode, 
                     phonePrefix, 
                     phoneNumber, 
                     phoneExtension, 
                     cardType, 
                     accountHolderName, 
                     accountNumber, 
                     cardVerificationNumber, 
                     expirationDate);

            return (results);
        }
        
        
        new public GetPointsBalanceResults GetPointsBalance(ulong userPuid) 
        {
            GetPointsBalanceResults results;
            results = base.GetPointsBalance(userPuid);

            return (results);
        }
        
        
        new public SignInResults SignIn() 
        {
            SignInResults results;
            results = base.SignIn();
            
            return (results);
        }
        
        
        new public GetPaymentInstrumentResults GetPaymentInstruments(ulong userPuid, ulong machinePuid) 
        {
            GetPaymentInstrumentResults results;
            results = base.GetPaymentInstruments(userPuid, machinePuid);

            return (results);
        }
        
        
        new public GetUserAuthorizationInfo GetUserAuthorization(int serviceType, uint titleId) 
        {
            GetUserAuthorizationInfo results;
            results = base.GetUserAuthorization(serviceType, titleId);

            return (results);
        }

        new public string TestConnection(string inputMessage) 
        {
            string results;
            results = base.TestConnection(inputMessage);

            return (results);
        }


        public SvcProviderWrapper(ulong _passportPuid) : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs))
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

            base.Url="http://"+ServerAddrPort+"/xuacs/useraccount.asmx";
        }

        private SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = Server.EPDefault.Address.ToString();
            base.Url="http://"+Server.IPToString()+"/xuacs/useraccount.asmx";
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
            if (AlternateppsaProfileUrl != null)
                wr.Headers.Add("AlternatePpProfileServiceApiUrl", AlternateppsaProfileUrl);
            if (AlternateppsaCredentialUrl != null)
                wr.Headers.Add("AlternatePpCredentialServiceApiUrl", AlternateppsaCredentialUrl);
            if (ClientType != null)
                wr.Headers.Add("X-ClientType", ClientType);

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
