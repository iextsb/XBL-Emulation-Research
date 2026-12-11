using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class t_rdb_usagestore_adsupported_fact : ReportingTable
    {
        public DateRange dt_when;
        public string bi_user_puid;
        public string i_time;
        public string ui_media_instance_id;
        public string vc_ad_id;
        public string i_provider_id;        
        public string i_attribute_value;
        public DateRange dt_date_entry;
        public string i_source_id;


        // Constructor
        public t_rdb_usagestore_adsupported_fact()
        {
            _szTableName = "t_rdb_usagestore_adsupported_fact";
        }


        // Add a row to the table
        public string AddOneRow(DateRange dtWhen, string Time, string UserPuid, string MediaInstanceId,
                    string AdId, string ProviderId, string AttributeValue,
                    DateRange DateEntry, string SourceId)
        {
            string sqlStatement = string.Format("INSERT into {0} (i_Date, i_time, bi_user_puid, ui_media_instance_id, vc_ad_id, i_provider_id, i_attribute_value, dt_date_entry, i_source_id)", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, {1}, '{2}', '{3}', {4}, {5}, {6}, '{7}', {8}", ReportingHelper.fn_get_i_date(DateTime.Parse(dtWhen.dateMin)), ReportingHelper.fn_get_i_time(DateTime.Parse(dtWhen.dateMin)), UserPuid, MediaInstanceId, AdId,
                ProviderId, AttributeValue, DateEntry.dateMax, SourceId);
            
            return sqlStatement;
        }
        

    }

}