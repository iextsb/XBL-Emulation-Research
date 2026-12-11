using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class T_acquirelicense_fact : StagingTable
    {
        public DateRange dt_when;
        public string ui_media_instance_id;
        public string ui_offer_instance_id;
        public string bi_purchase_machine_puid;
        public string bi_license_request_puid;
        public string bi_user_puid;


        // Constructor
        public T_acquirelicense_fact()
        {
            _szTableName = "t_acquirelicense_fact";
            _szReplicationProvider ="";
        }

        // Constructor for replication table
        public T_acquirelicense_fact(string ReplicationProvider)
        {
            _szTableName = "t_acquirelicense_fact_" + ReplicationProvider;
            _szReplicationProvider = ReplicationProvider;
        }

        // Add a row to the table
        public string AddOneRow(DateRange dtWhen, string MediaInstanceId, string OfferInstanceId,
                     string PurchaseMachinePuid, string LicenseRequestPuid, string UserPuid)
        {
            string sqlStatement = string.Format("INSERT into {0} (dt_when, ui_media_instance_id, ui_offer_instance_id, bi_purchase_machine_puid, bi_license_request_puid, bi_user_puid) ", _szTableName);
            sqlStatement += string.Format(" VALUES ('{0}', '{1}', '{2}', {3}, {4}, {5} )", dtWhen.dateMax, MediaInstanceId, OfferInstanceId, PurchaseMachinePuid, LicenseRequestPuid, UserPuid);


            return sqlStatement;
        }



    }

}