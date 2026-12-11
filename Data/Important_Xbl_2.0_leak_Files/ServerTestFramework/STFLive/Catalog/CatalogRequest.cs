using System;

namespace ServerTestFramework.LiveService.Catalog
{
    public class CatalogRequest : FilterWebRequest
    {
        public static class CatalogOperation
        {
            public static readonly String TestConnection = "TestConnection";
            public static readonly String Query = "Query";
            public static readonly String Execute = "Execute";
        }

        public static readonly String CATALOG_BASE_URL = "Catalog/catalog.asmx";

        /// <summary>
        /// Creates a catalog request of the given operation using values from a 
        /// provided filter.  This uses the filter name as the method name.
        /// </summary>
        /// <param name="operation">The operation to perform</param>
        /// <param name="filter">The filter to use in the request</param>
        public CatalogRequest(String operation, FilterBase filter)
            : base(CATALOG_BASE_URL, operation, filter)
        {
        }

        /// <summary>
        /// Sends this web request to the Catalog web interface
        /// </summary>
        /// <returns>True if the request was successfull, false otherwise</returns>
        public override bool SendRequest()
        {
            return SendRequest(Global.XEnv.GetVirtualInterface(xonline.common.config.Interface.catalog));
        }
    }

    public class CatalogResponse : WebResponseBase
    {
        public CatalogResponse()
        {
        }
    }
}
