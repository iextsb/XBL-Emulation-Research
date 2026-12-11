using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class t_rdb_usagestore_fact : ReportingTable
    {
        public string i_date;
        public string i_time;
        public string bi_user_puid;
        public string ui_media_instance_id;
        public string i_attribute_id;
        public string i_attribute_value;
        public DateRange dt_date_entry;
        public string i_source_id;


        // Constructor
        public t_rdb_usagestore_fact()
        {
            _szTableName = "t_rdb_usagestore_fact";
        }
      

        // Add a row to the table
        public string AddOneRow(string iDate, string iTime, string UserPuid, string MediaInstanceId,
                    string AttributeId, string AttributeValue,DateRange DateEntry, string SourceId)
        {
            string sqlStatement = string.Format("INSERT into {0} (dt_when , bi_user_puid, ui_media_instance_id, i_attribute_id, i_attribute_value, dt_date_entry, i_source_id)", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, {1}, {2}, '{3}', {4}, {5}, '{6}', {7} )", iDate, iTime, UserPuid, MediaInstanceId, 
                    AttributeId, AttributeValue, DateEntry.dateMax, SourceId);

            return sqlStatement;
        }



    }

}