/* Catalog wrapper class */

using System;

using xonline.common.config;
using xonline.common.sql.sqlclient;
using System.Data.SqlClient;

namespace ServerTestFramework.Database
{
    public class Catalog
    {
        public static void OfferIdToOfferInstanceId(ulong offerId, int emsUserTypeId, string countryCode, int emsPaymentTypeId, out Guid? catalogOfferId, out Guid? catalogOfferInstanceId)
        {
            catalogOfferId = null;
            catalogOfferInstanceId = null;

            using (SqlClient c = new SqlClient(Interface.fecatalogdbxbox, true))
            {
                c.StoredProc = "dbo.GetOfferInstanceIdFromLegacyOffer";
                c.AddParameter("@liveOfferId", offerId);
                c.AddParameter("@paymentTypeId", emsPaymentTypeId);
                c.AddParameter("@countryCode", countryCode);
                c.AddParameter("@userTypeId", emsUserTypeId);

                using (SqlDataReader r = c.Execute())
                {
                    if (r.Read())
                    {
                        if (!r.IsDBNull(r.GetOrdinal("offerInstanceId")))
                        {
                            catalogOfferInstanceId = r.GetGuid(r.GetOrdinal("offerInstanceId"));
                        }
                        if (!r.IsDBNull(r.GetOrdinal("offerId")))
                        {
                            catalogOfferId = r.GetGuid(r.GetOrdinal("offerId"));
                        }
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Error retrieving catalog offerInstanceId for legacyofferid {0},paymenttype {1},countrycode {2}",
                            offerId.ToString("x"), emsPaymentTypeId.ToString(), countryCode));
                    }
                }
            }
        }
    }
}
