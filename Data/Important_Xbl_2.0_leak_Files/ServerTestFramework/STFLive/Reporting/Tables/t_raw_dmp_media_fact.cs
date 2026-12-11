using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class T_raw_dmp_media_fact : ReportingTable
    {
        public string uid_tracking_guid;
        public string uid_offer_instance_id;
        public string bi_user_puid;
        public string bi_machine_puid;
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
        public DateRange dt_change_datetime;


        // Constructor
        public T_raw_dmp_media_fact()
        {
            _szTableName = "t_raw_dmp_media_fact";
        }
   

        // Add a row to the table
        public string AddOneRow(string uidTrackingGuid, string uidOfferInstanceID, string biUserPuid, string biMachinePuid, string iStatusID, DateRange dtTransactionStart, 
           DateRange dtTransactionEnd, string vcIPAddress, string iRetailPricePoints, string decRetailPrice, string vcRetailPriceCurrency, string decWholesalePrice,
            string vcWholesalePrice, string uidPromotionID, string iPricingRuleID, DateRange dtChangeDatetime)
        {
            string sqlStatement = string.Format("INSERT into {0} (uid_tracking_guid, uid_offer_instance_id, bi_user_puid, bi_machine_puid, "
                + "i_status_id, dt_transaction_start, dt_transaction_end, vc_ip_address, i_retail_price_points, dec_retail_price, vc_retail_price_currency, " 
                + "dec_wholesale_price, vc_wholesale_price_currency, uid_promotion_id, i_pricing_rule_id, dt_change_datetime)", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, '{1}', {2}, {3}, {4}, '{5}', '{6}', '{7}', {8}, {9}, '{10}', {11}, '{12}', {13}, {14}, '{15}' )",
                uidTrackingGuid, uidOfferInstanceID, biUserPuid, biMachinePuid, iStatusID, dtTransactionStart.dateMin, dtTransactionEnd.dateMax, vcIPAddress, iRetailPricePoints,
                decRetailPrice, vcRetailPriceCurrency, decWholesalePrice, vcWholesalePrice, uidPromotionID, iPricingRuleID, dtChangeDatetime.dateMax);


            return sqlStatement;
        }



    }

}