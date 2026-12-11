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

namespace ServerTestFramework.LiveService.Billing.WebService2
{
    public class SvcProviderWrapper : Billing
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


        new public string TestConnection(string inputMessage) {
            string results;
            results = base.TestConnection(inputMessage);

            return results;
        }
        
        new public void PurchaseMediaOffers(ulong userPuid, ulong machinePuid, string[] offerIds, int[] mediaTypes, uint[] expectedPrices, PaymentTypeEnum paymentType, string paymentInstrumentId, string billingToken, int storeId) {
            base.PurchaseMediaOffers(
                        userPuid,
                        machinePuid,
                        offerIds,
                        mediaTypes,
                        expectedPrices,
                        paymentType,
                        paymentInstrumentId,
                        billingToken,
                        storeId);
        }

        
        new public PurchaseStatus[] GetPurchaseStatus(ulong userPuid, string[] offerIds) {
            PurchaseStatus[] results;
            results = base.GetPurchaseStatus(
                        userPuid,
                        offerIds);

            return results;
        }
        
        new public MediaInstanceUrl[] FindMediaInstanceUrls(string[] mediaInstanceIds, ulong userPuid) {
            MediaInstanceUrl[] results;
            results = base.FindMediaInstanceUrls(
                        mediaInstanceIds,
                        userPuid);

            return results;
        }
        
        new public VerifyTokenResults VerifyToken(ulong userPuid, ulong machinePuid, string billingToken, int storeId) {
            VerifyTokenResults results;
            results = base.VerifyToken(
                        userPuid,
                        machinePuid,
                        billingToken,
                        storeId);

            return results;
        }
        
        
        new public void CancelSubscription(ulong userPuid, ulong machinePuid, ulong offerId, bool undoDelayedCancel) {
            base.CancelSubscription (
                        userPuid,
                        machinePuid,
                        offerId,
                        undoDelayedCancel);
        }
        
        new public GamertagEnumerateResult GamertagEnumerate(ulong userPuid, PaymentTypeEnum paymentType, uint titleId) {
            GamertagEnumerateResult results;
            results = base.GamertagEnumerate(
                        userPuid,
                        paymentType,
                        titleId);

            return results;
        }
        
        new public SubscriptionEnumerateResults SubscriptionEnumerate(ulong userPuid, ulong machinePuid, uint offerType, uint paymentType, uint titleId, bool queryForNew, bool queryForRenewals, bool queryForCurrent, bool queryForCancelled, bool queryForSuspended) {
            SubscriptionEnumerateResults results;
            results = base.SubscriptionEnumerate(
                        userPuid,
                        machinePuid,
                        offerType,
                        paymentType,
                        titleId,
                        queryForNew,
                        queryForRenewals,
                        queryForCurrent,
                        queryForCancelled,
                        queryForSuspended);

            return results;
        }
        
        new public void PurchaseBillingOffer(ulong userPuid, ulong machinePuid, ulong offerId, uint paymentType, string paymentInstrumentId, string billingToken) {
            base.PurchaseBillingOffer(
                        userPuid,
                        machinePuid,
                        offerId,
                        paymentType,
                        paymentInstrumentId,
                        billingToken);
        }
        
        new public uint PurchaseGamertag(ulong userPuid, ulong machinePuid, System.Guid offerGuId, PaymentTypeEnum paymentType, string gamertag, string token) {
            uint results;
            results = base.PurchaseGamertag(
                        userPuid,
                        machinePuid,
                        offerGuId,
                        paymentType,
                        gamertag,
                        token);
                        
            return results;
        }
        
        
        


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

            base.Url="http://"+ServerAddrPort+"/xbos/billing.asmx";
        }

        private SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            base.Timeout=TimeOut;

            ServerAddr = Server.EPDefault.Address.ToString();
            base.Url="http://"+Server.IPToString()+"/xbos/billing.asmx";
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

            FakeAAInfo fakeAAInfo = new FakeAAInfo(PassportPuid);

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
