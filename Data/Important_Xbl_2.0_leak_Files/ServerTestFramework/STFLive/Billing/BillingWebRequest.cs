using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Text;
using StringPair = System.Collections.Generic.KeyValuePair<string, string>;

using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing.WebBilling
{
    public abstract class BillingWebRequest : FilterWebRequest
    {
        public const string BILLING_BASE_URL = "/xbos/billing.asmx/";
        public const string HISTORY_BASE_URL = "/xbos/history.asmx/";

        public static class BillingOperation
        {
            public static readonly string PurchaseOffers = "PurchaseOffers";
            public static readonly string PurchaseMediaOffers = "PurchaseMediaOffers";
            public static readonly string GetPurchaseStatus = "GetPurchaseStatus";
            public static readonly string Query = "Query";
            public static readonly string Execute = "Execute";
        }

        public static class HistoryMethod
        {
            public static readonly string PurchaseHistory = "PurchaseHistory";
            public static readonly string DownloadHistory = "DownloadHistory";
        }

        public BillingWebRequest(string basePath, string operation)
            : base(basePath, operation)
        {
        }

        public BillingWebRequest(String basePath, String operation, FilterBase filter)
            : base(basePath, operation, filter)
        {
        }
                
        public bool SendRequest(ulong passportPuid)
        {
            if (Headers == null)
            {
                Headers = new WebHeaderCollection();
            }

            ServerTestFramework.LiveService.FakeAAInfoNameSpace.FakeAAInfo fAAInfo = new ServerTestFramework.LiveService.FakeAAInfoNameSpace.FakeAAInfo(passportPuid);
            Headers.Add(XHttpHdr.AUTHZ, fAAInfo.ConvertToHttpHeaderValue());

            return SendRequest();
        }

        public override bool SendRequest()
        {
            return SendRequest(Global.XEnv.GetVirtualInterface(xonline.common.config.Interface.xbos_billing_offering));
        }
    }

    public class PurchaseOffersWebRequest : BillingWebRequest
    {
        [WebRequestParam("userPuid", WebRequestParamType.StandAlone)]
        public ulong UserPuid;
        [WebRequestParam("machinePuid", WebRequestParamType.StandAlone)]
        public ulong MachinePuid;
        [WebRequestParam("ipAddress", WebRequestParamType.StandAlone)]
        public string IPAddress;
        [WebRequestParam("offerIds", WebRequestParamType.StandAlone)]
        public Guid[] OfferIds;
        [WebRequestParam("expectedPrices", WebRequestParamType.StandAlone)]
        public uint[] ExpectedPrices;
        [WebRequestParam("paymentType", WebRequestParamType.StandAlone)]
        public uint PaymentType;
        [WebRequestParam("paymentInstrumentId", WebRequestParamType.StandAlone)]
        public string PaymentInstrumentId;
        [WebRequestParam("billingToken", WebRequestParamType.StandAlone)]
        public string BillingToken;
        [WebRequestParam("storeId", WebRequestParamType.StandAlone)]
        public uint StoreId = 2;

        public PurchaseOffersWebRequest()
            : base(BILLING_BASE_URL, BillingOperation.PurchaseOffers)
        {
            this.UseSSL = true;
        }
    }

    public class PurchaseMediaOffersWebRequest : BillingWebRequest
    {
        [WebRequestParam("userPuid", WebRequestParamType.StandAlone)]
        public ulong UserPuid;
        [WebRequestParam("machinePuid", WebRequestParamType.StandAlone)]
        public ulong MachinePuid;
        [WebRequestParam("offerIds", WebRequestParamType.StandAlone)]
        public Guid[] OfferIds;
        [WebRequestParam("mediaTypes", WebRequestParamType.StandAlone)]
        public int[] MediaTypes;
        [WebRequestParam("expectedPrices", WebRequestParamType.StandAlone)]
        public uint[] ExpectedPrices;
        [WebRequestParam("paymentType", WebRequestParamType.StandAlone)]
        public uint PaymentType;
        [WebRequestParam("paymentInstrumentId", WebRequestParamType.StandAlone)]
        public string PaymentInstrumentId;
        [WebRequestParam("billingToken", WebRequestParamType.StandAlone)]
        public string BillingToken;
        [WebRequestParam("storeId", WebRequestParamType.StandAlone)]
        public uint StoreId = 2;

        public PurchaseMediaOffersWebRequest()
            : base(BILLING_BASE_URL, BillingOperation.PurchaseMediaOffers)
        {
            this.UseSSL = true;
        }
    }

    public class PurchaseHistoryWebRequest : BillingWebRequest
    {
        [WebRequestParam("userPuid", WebRequestParamType.StandAlone)]
        public ulong UserPuid;
        [WebRequestParam("machinePuid", WebRequestParamType.StandAlone)]
        public ulong MachinePuid;
        [WebRequestParam("methodName", WebRequestParamType.StandAlone)]
        public string MethodName;

        public PurchaseHistoryWebRequest()
            : base(HISTORY_BASE_URL, BillingOperation.Query)
        {
            MethodName = HistoryMethod.PurchaseHistory;
            this.UseSSL = true;
        }

        public PurchaseHistoryFilter Filter
        {
            get { return baseFilter as PurchaseHistoryFilter; }
        }

        [Obsolete("This method is obsolete in favor of directly passing the filter", true)]
        public PurchaseHistoryWebRequest(ulong userPuid, ulong machinePuid, List<StringPair> filterList)
            : this()
        {
            UserPuid = userPuid;
            MachinePuid = machinePuid;

            System.Collections.Hashtable t = new System.Collections.Hashtable();
            foreach (StringPair pair in filterList)
            {
                t.Add(pair.Key, pair.Value);
            }

            baseFilter = new PurchaseHistoryFilter();
            baseFilter.BuildFilter(t);            
        }

        public PurchaseHistoryWebRequest(ulong userPuid, ulong machinePuid, PurchaseHistoryFilter filter)
            : this()
        {
            UserPuid = userPuid;
            MachinePuid = machinePuid;

            this.baseFilter = filter;
        }
    }
    
    public class BillingWebResponse : WebResponseBase
    {
    }
}
