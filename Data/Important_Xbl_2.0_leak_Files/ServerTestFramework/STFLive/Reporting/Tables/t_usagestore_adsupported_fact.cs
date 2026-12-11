using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class t_usagestore_adsupported_fact : StagingTable
    {
        public DateRange dt_when;
        public string bi_user_puid;
        public string ui_media_instance_id;
        public string vc_ad_id;
        public string i_provider_id;
        public string i_attribute_id;
        public string i_attribute_value;
        public DateRange dt_date_entry;
        public string i_source_id;


        // Constructor
        public t_usagestore_adsupported_fact()
        {
            _szTableName = "t_usagestore_adsupported_fact";
            _szReplicationProvider ="";
        }

        // Constructor for replication table
        public t_usagestore_adsupported_fact(string ReplicationProvider)
        {
            _szTableName = "t_usagestore_adsupported_fact_" + ReplicationProvider;
            _szReplicationProvider = ReplicationProvider;
        }

        // Add a row to the table
        public string AddOneRow(DateRange dtWhen, string UserPuid, string MediaInstanceId,
                    string AdId, string ProviderId, string AttributeValue,
                    DateRange DateEntry, string SourceId)
        {
            string sqlStatement = string.Format("INSERT into {0} (dt_when , bi_user_puid, ui_media_instance_id, vc_ad_id, i_provider_id, i_attribute_value, dt_date_entry, i_source_id)", _szTableName);
            sqlStatement += string.Format(" VALUES ('{0}', {1}, '{2}', '{3}', {4}, {5}, '{6}', {7} )", dtWhen.dateMax, UserPuid, MediaInstanceId, AdId,
                ProviderId, AttributeValue, DateEntry.dateMin, SourceId);


            return sqlStatement;
        }



    }

}