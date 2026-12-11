using System;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using ServerTestFramework;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Callback
{
    /// <summary>
    /// Summary description for SvcProviderWrapper.
    /// </summary>
    public class SvcProviderWrapper : ISvcProvider
    {
        public string AlternateMusicNetUrl = null;
        public string AlternateBillingUrl = null;
        public string InjectedScsError = null;
        public string AlternateDmpUrl = null;

        public static int ConcurrentCalls=0;
        public int errorCode=-1;
        public int responseClass=-1;
        public int expectedTransaction=-1;
        public int expectedStatus=-1;
        
        /// <summary>
        /// This is the default ServiceComponentId, which will be used in the event that we cannot look up the service component id using the provided offer or instance id.
        /// It is the ServiceComponentId for Gold PP 12 Months and can be looked up by running the following SQL query against UODB:
        /// SELECT vc_billing_svc_component_id FROM t_offers WHERE bi_offer_id=0XFFFE07D18000001A -- 0XFFFE07D18000001A is the offer id for Gold PP 12 Months
        ///
        /// TODO - The reason why we need a default ServiceComponentId here is because there are several negative Xcbk test cases that
        /// test with an invalid Offer Id or Instance Id. Naturally, we won't be able to look up the ServiceComponentId for those invalid Offer Ids from the DB,
        /// which means when those tests call ProvisionService, DisableService, etc. an error will occur. The short-term fix is to just default to
        /// a valid service component id; however, the long-term solution is to decouple the logic of looking up the ServiceComponentId from the 
        /// ProvisionService, DisableService etc. methods, and provide an overload that takes in a service component id. 
        /// Unfortunately, there are still a lot of open questions regarding the expected behavior of those negative test cases,
        /// so I am checking this fix in as a temporary stop-gap solution, and will follow up with a more long-term fix for the test cases.
        /// </summary>
        private const string ServiceComponentId = "b4ddce9d-dd08-4273-8919-705e5be296fe";

        static protected Regex RegexXCBKReturn1=new Regex(@"<ResponseInfo><ErrorCode/><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");
        static protected Regex RegexXCBKReturn2=new Regex(@"<ResponseInfo><ErrorCode>(?<errorCode>(.)+)</ErrorCode><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");

        static public void Initialize()
        {
            ServicePointManager.ServerCertificateValidationCallback += delegate(
                object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors
                )
            {
                if (sslPolicyErrors != SslPolicyErrors.None)
                {
                    Console.WriteLine("Security Support Provider Interface (SSPI) Status Code = " + sslPolicyErrors.ToString());
                }
                return true;
            };
        }

        public bool CheckProvisioningStatus(string serviceId)
        {
            string s1= CheckProvisioningStatus(0,0,serviceId);
            ParseReturn(s1);
            return (errorCode==0) && (responseClass==0);
        }

        public bool ValidateProvisioningData(string serviceId,string details)
        {
            string response;
            string s1= ValidateProvisioningData(0,0,serviceId,details,out response);
            // For some reason VPD returns data through response instead of s1
            ParseReturn(response);
            return (errorCode==0) && (responseClass==0);
        }

        public void ParseReturn(string str)
        {
            Match match;
            match=RegexXCBKReturn1.Match(str);
            if (match.Length!=0)
            {
                errorCode=0;
                responseClass=Int32.Parse(match.Groups["responseClass"].Value);
            }
            match=RegexXCBKReturn2.Match(str);
            if (match.Length!=0)
            {
                errorCode=Int32.Parse(match.Groups["errorCode"].Value);
                responseClass=Int32.Parse(match.Groups["responseClass"].Value);
            }
        }

        public bool VerifyFlags(SubscriptionInfo newSi)
        {
            if (newSi.transactionFlag!=expectedTransaction ||
                newSi.statusId!=expectedStatus)
            {
                Global.RO.Warn("Flags don't match! TF:"+expectedTransaction+":"+newSi.transactionFlag+
                    "   Status:"+expectedStatus+":"+newSi.statusId);
                return false;
            }
            if (((TimeSpan)(newSi.changeTime-DateTime.Now)).TotalHours>9)
            {
                Global.RO.Warn("Date "+newSi.changeTime+", expected "+DateTime.Now);
                return false;
            }
            return true;
        }

        public bool ProvisionService(ref SubscriptionInfo sInfo)
        {
            return ProvisionService(ref sInfo,"Friendly","","<AlreadyProvisioned>1</AlreadyProvisioned>");
        }


        public bool ProvisionService(ref SubscriptionInfo sInfo,string friendlyName,string baseServiceInstanceId,string details)
        {
            System.Threading.Interlocked.Increment(ref ConcurrentCalls);
            int puidlo=(int) (sInfo.userPuid & 0xFFFFFFFF);
            int puidhi=(int) (sInfo.userPuid >> 32);
            string s1;
            string serviceComponentId;
            XbosWS.GetServiceComponentId(sInfo.offerId, out serviceComponentId, ServiceComponentId);
            s1 = ProvisionService(puidhi, puidlo, serviceComponentId, sInfo.serviceInstanceId, friendlyName, baseServiceInstanceId, details);
            ParseReturn(s1);
            expectedTransaction=sInfo.transactionFlag & ~1;
            expectedStatus=sInfo.statusId;
            System.Threading.Interlocked.Decrement(ref ConcurrentCalls);
            return (errorCode==0) && (responseClass==0);
        }

        public bool ProvisionService(ulong puid, string instanceId)
        {
            System.Threading.Interlocked.Increment(ref ConcurrentCalls);
            int puidlo=(int) (puid & 0xFFFFFFFF);
            int puidhi=(int) (puid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(instanceId, out serviceComponentId, ServiceComponentId);
            string s1 = ProvisionService(puidhi, puidlo, serviceComponentId, instanceId, "Friendly!", "baseid", "details");
            ParseReturn(s1);
            System.Threading.Interlocked.Decrement(ref ConcurrentCalls);
            return (errorCode==0) && (responseClass==0);
        }


        public bool DeprovisionService(ref SubscriptionInfo sInfo)
        {
            System.Threading.Interlocked.Increment(ref ConcurrentCalls);
            int puidlo=(int) (sInfo.userPuid & 0xFFFFFFFF);
            int puidhi=(int) (sInfo.userPuid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(sInfo.offerId, out serviceComponentId, ServiceComponentId);
            string s1 = DeprovisionService(puidhi, puidlo, serviceComponentId, sInfo.serviceInstanceId, false);
            ParseReturn(s1);
            expectedTransaction=sInfo.transactionFlag;
            expectedStatus=4;
            System.Threading.Interlocked.Decrement(ref ConcurrentCalls);
            return (errorCode==0) && (responseClass==0);
        }


        public bool EnableService(ref SubscriptionInfo sInfo)
        {
            int puidlo=(int) (sInfo.userPuid & 0xFFFFFFFF);
            int puidhi=(int) (sInfo.userPuid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(sInfo.offerId, out serviceComponentId, ServiceComponentId);
            string s1 = EnableService(puidhi, puidlo, serviceComponentId, sInfo.serviceInstanceId);
            ParseReturn(s1);
            expectedTransaction=sInfo.transactionFlag;
            expectedStatus=1;
            return (errorCode==0) && (responseClass==0);
        }


        public bool DisableService(ulong puid, string instanceId)
        {
            int puidlo=(int) (puid & 0xFFFFFFFF);
            int puidhi=(int) (puid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(instanceId, out serviceComponentId, ServiceComponentId);
            string s1 = DisableService(puidhi, puidlo, serviceComponentId, instanceId, "");
            expectedStatus=2;
            ParseReturn(s1);
            return (errorCode==0) && (responseClass==0);
        }

        public bool DisableService(ref SubscriptionInfo sInfo, string details)
        {
            int puidlo=(int) (sInfo.userPuid & 0xFFFFFFFF);
            int puidhi=(int) (sInfo.userPuid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(sInfo.offerId, out serviceComponentId, ServiceComponentId);
            string s1 = DisableService(puidhi, puidlo, serviceComponentId, sInfo.serviceInstanceId, details);
            expectedTransaction=sInfo.transactionFlag & ~2;
            expectedStatus=2;
            ParseReturn(s1);
            return (errorCode==0) && (responseClass==0);
        }

        public bool DeprovisionService(int puidhi, int puidlo, string instanceId, bool removeService, out string errorString)
        {
            string serviceComponentId;
            XbosWS.GetServiceComponentId(instanceId, out serviceComponentId, ServiceComponentId);
            string s1 = DeprovisionService(puidhi, puidlo, serviceComponentId, instanceId, removeService);
            ParseReturn(s1);
            errorString = s1;
            return (errorCode==0) && (responseClass==0);
        }

        public bool DeprovisionService(ulong puid, string instanceId, bool removeService, out string errorString)
        {
            int puidlo=(int) (puid & 0xFFFFFFFF);
            int puidhi=(int) (puid >> 32);
            string serviceComponentId;
            XbosWS.GetServiceComponentId(instanceId, out serviceComponentId, ServiceComponentId);
            string s1 = DeprovisionService(puidhi, puidlo, serviceComponentId, instanceId, removeService);
            ParseReturn(s1);
            errorString = s1;
            return (errorCode==0) && (responseClass==0);
        }


        public bool DeprovisionService(ulong puid, string instanceId, string serviceComponentId, bool removeService, out string errorString)
        {
            int puidlo = (int)(puid & 0xFFFFFFFF);
            int puidhi = (int)(puid >> 32);
            string s1 = DeprovisionService(puidhi, puidlo, serviceComponentId, instanceId, removeService);
            ParseReturn(s1);
            errorString = s1;
            return (errorCode == 0) && (responseClass == 0);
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

            return wr;
        }

        public SvcProviderWrapper():this(Global.XEnv.GetVirtualInterface(VirtualInterface.xcbk).ToString())
        {
        }

        public SvcProviderWrapper(string Server)
        {
            ServicePointManager.DefaultConnectionLimit=22;

            Url="https://"+Server+"/xcbk/sprov.asmx";

//            ServicePoint sp=ServicePointManager.FindServicePoint(Prov.Url, null);
//            Console.WriteLine("CurrentConnections = " + sp.CurrentConnections);
            Credentials=new NetworkCredential("spsp_xbox_sp","XuAb6KleM4vzilAmtCsvFCtZLMw");
        }
    }
}
