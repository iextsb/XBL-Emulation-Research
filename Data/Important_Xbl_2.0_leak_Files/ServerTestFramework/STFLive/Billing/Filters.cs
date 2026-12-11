using System;
using System.Collections;
using System.Collections.Generic;
using StringPair = System.Collections.Generic.KeyValuePair<string, string>;

namespace ServerTestFramework.LiveService.Billing.WebBilling
{
    public class DownloadHistoryFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "DownloadHistory";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Required.
        /// Up to 64 Actions may be specified.
        /// </summary>
        [WebRequestParam("Actions", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> Actions;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;
    }

    public class PurchaseHistoryFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "PurchaseHistory";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("OfferIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> OfferIds;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;
    }
}