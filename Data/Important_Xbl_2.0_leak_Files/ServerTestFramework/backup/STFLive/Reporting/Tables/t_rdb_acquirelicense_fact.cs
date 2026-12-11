using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class T_rdb_acquirelicense_fact : ReportingTable
    {
        public string i_date;
        public string i_time;
        public string ui_media_instance_id;
        public string ui_offer_instance_id;
        public string bi_purchase_machine_puid;
        public string bi_license_request_puid;
        public string bi_user_puid;


        // Constructor
        public T_rdb_acquirelicense_fact()
        {
            _szTableName = "t_rdb_acquirelicense_fact";
        }

   
        // Add a row to the table
        public string AddOneRow(string iDate, string iTime, string MediaInstanceId, string OfferInstanceId,
                     string PurchaseMachinePuid, string LicenseRequestPuid, string UserPuid)
        {
            string sqlStatement = string.Format("INSERT into {0} (i_Date, i_Time, ui_media_instance_id, ui_offer_instance_id, bi_purchase_machine_puid, bi_license_request_puid, bi_user_puid) ", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, {1}, '{2}', '{3}', {4}, {5}, {6} )", iDate, iTime, MediaInstanceId, OfferInstanceId, PurchaseMachinePuid, LicenseRequestPuid, UserPuid);


            return sqlStatement;
        }



    }

}