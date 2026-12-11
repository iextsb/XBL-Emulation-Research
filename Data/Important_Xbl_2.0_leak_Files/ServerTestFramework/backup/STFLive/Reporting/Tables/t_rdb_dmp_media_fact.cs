using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class T_rdb_dmp_media_fact : ReportingTable
    {
        public string i_date;
        public string i_time;
        public string bi_user_puid;
        public string bi_machine_puid;
        public string uid_tracking_guid;
        public string bi_media_id;
        public string i_status_id;
        public DateRange dt_transaction_start;
        public DateRange dt_transaction_end;
        public string vc_ip_address;
        public string i_retail_price_points;
        public string dec_retail_price;
        public string vc_retail_price_currency;
        public string dec_wholesale_price;
        public string vc_wholesale_price_currency;
        public string uid_promotion_id;
        public string i_pricing_rule_id;
        public string ti_media_type;
        public string bi_price_combo_id;
        public string uuid_offerinstance_id;


        // Constructor
        public T_rdb_dmp_media_fact()
        {
            _szTableName = "t_rdb_dmp_media_fact";
        }


        // Add a row to the table
        public string AddOneRow(string iDate, string iTime, string biUserPuid, string biMachinePuid, string uidTrackingGuid, string biMediaID, string iStatusID, DateRange dtTransactionStart,
           DateRange dtTransactionEnd, string vcIPAddress, string iRetailPricePoints, string decRetailPrice, string vcRetailPriceCurrency, string decWholesalePrice,
            string vcWholesalePrice, string uidPromotionID, string iPricingRuleID, string tiMediaType, string biPriceComboID, string uuidOfferInstanceID)
        {
            string sqlStatement = string.Format("INSERT into {0} (i_date, i_time, bi_user_puid, bi_machine_puid, uid_tracking_guid, bi_media_id, "
                + "i_status_id, dt_transaction_start, dt_transaction_end, vc_ip_address, i_retail_price_points, dec_retail_price, vc_retail_price_currency, "
                + "dec_wholesale_price, vc_wholesale_price_currency, uid_promotion_id, i_pricing_rule_id, ti_media_type, bi_price_combo_id, uuid_offerinstance_id)", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, '{7}', '{8}', '{9}', {10}, {11}, '{12}', {13}, '{14}', {15}, {16}, {17}, {18}, '{19}' )",
                iDate, iTime, biUserPuid, biMachinePuid, uidTrackingGuid, biMediaID, iStatusID, dtTransactionStart.dateMin, dtTransactionEnd.dateMax, vcIPAddress, iRetailPricePoints,
                decRetailPrice, vcRetailPriceCurrency, decWholesalePrice, vcWholesalePrice, uidPromotionID, iPricingRuleID, tiMediaType, biPriceComboID, uuidOfferInstanceID);


            return sqlStatement;
        }



    }

}