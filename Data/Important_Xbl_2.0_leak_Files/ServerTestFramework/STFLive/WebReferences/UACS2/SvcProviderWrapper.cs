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
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserAccount.WebService2
{
    public class SvcProviderWrapper : UserAccount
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

        new public void AcceptTermsOfService(ulong userPuid, byte[] signedOwnerPassportPuid, ServiceTypeEnum serviceType) 
        {
            base.AcceptTermsOfService( userPuid,  signedOwnerPassportPuid, serviceType);
        }

        new public void CreateMobileAccount(ulong userPuid, byte[] ownerPassportTicket, ulong machinePuid, string gamertag, byte countryId, ushort languageId, System.DateTime birthDate) 
        {
            base.CreateMobileAccount( userPuid,  ownerPassportTicket,  machinePuid,  gamertag,  countryId,  languageId, birthDate);
        }

        new public string GenerateGamertag(string seed, ulong machinePuid, GamertagSuggestionType gamertagSuggestionType) 
        {
            string results;
            results = base.GenerateGamertag(  seed,  machinePuid,  gamertagSuggestionType);
            
            return (results);
        }

        new public CountryInfo[] GetSupportedCountries(byte serviceType, byte platformType) 
        {
            CountryInfo[] results;
            results = base.GetSupportedCountries(serviceType, platformType);
            
            return (results);
        }

        new public string TestConnection(string inputMessage) 
        {
            string results;
            results = base.TestConnection(inputMessage);

            return (results);
        }

        new public ConsoleApplications ConsoleApplicationsGetByMachinePuid(ulong machinePuid)
        {
            ConsoleApplications results;
            results = base.ConsoleApplicationsGetByMachinePuid(machinePuid);
            return results;
        }

        public SvcProviderWrapper() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs))
        {
            ;
        }

        public SvcProviderWrapper(ulong passportPuid, ulong xuid, ulong machinePuid, uint titleId) : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs))
        {
            PassportPuid = passportPuid;
            Xuid = xuid;
            MachinePuid = machinePuid;
            TitleId = titleId;
            TimeOut = 60000;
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

            FakeAAInfo fakeAAInfo = new FakeAAInfo(PassportPuid, UacsCommon.GetLocalIpAddress());

            STSUtil.GetSecurityTicketParameters gstParam = new STSUtil.GetSecurityTicketParameters();
            gstParam.Puid0 = PassportPuid.ToString();
            gstParam.Xuid0 = Xuid.ToString();
            gstParam.MachineID = MachinePuid.ToString();
            gstParam.TitleID = TitleId.ToString();
            gstParam.Certificate = new X509Certificate2("sts.test.xboxlive.com.pfx","XblRocks!");
            fakeAAInfo.SamlToken = STSUtil.GetSecurityTicket(gstParam);
            
            xonline.common.service.AAInfo.MarshallToHeaders(wr.Headers, fakeAAInfo);

            wr.KeepAlive = false;

            return wr;
        }

    }

#if false
    public class AAInfoWrapper : xonline.common.service.AAInfo
    {
        // Expose the constructor
        public AAInfoWrapper () : base()
        {
            _ipAddressInternet = "";
            _certDeviceId = "";
            _samlToken = "";
        }

        // These properties are serialized to the AuthZ header
        public new ulong PassportPuid { set { _passportPuid = value; } }
        public new string IpAddressInternet { set { _ipAddressInternet = value; } }
        public new ulong? LiveXuid { set { _liveXuid = value; } }
        public new ulong PassportCId { set { _passportCId = value; } }
        public new DateTime NotAfter { set { _notAfterDateTime = value; } }
        public new DateTime IssueInstant { set { _issueInstantDateTime = value; } }
        public new string CertDeviceId { get { return _certDeviceId; } set { _certDeviceId = value; } }
        public string SamlToken { set { _samlToken = value; } }

        // These properties are not serialized
        public xonline.common.service.XblSamlToken SamlSecurityToken { set { _xblSamlToken = value; } }
        public new System.Net.IPAddress OriginatingIP { set { _originatingIP = value; } }
        public new byte? CountryId { set { _countryId = value; } }
        public new System.Collections.BitArray UserPrivileges { set { _userPrivileges = value; } }

        #region AAInfo Abstract Members

        // No need to implement these.

        protected override void PopulateLiveXuid ()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserInfo ()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserPrivileges ()
        {
            throw new NotImplementedException();
        }

        #endregion
    }
#endif
    
}
