using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class t_rdb_percentage_viewed_video_fact : ReportingTable
    {
        public DateRange dt_when;
        public string i_time;
        public string bi_user_puid;        
        public string ui_media_instance_id;
        public string i_provider_id;
        public string i_source_id;
        public DateRange dt_session_start;
        public string i_percentage_viewed;


        // Constructor
        public t_rdb_percentage_viewed_video_fact()
        {
            _szTableName = "t_rdb_percentage_viewed_video_fact";
        }


        // Add a row to the table
        public string AddOneRow(DateRange dtWhen, string UserPuid, string MediaInstanceId,
                    string ProviderId, string SourceId,
                    DateRange SessionStart, string PercentageViewed)
        {
            string sqlStatement = string.Format("INSERT into {0} (i_Date, i_time, bi_user_puid, ui_media_instance_id, i_provider_id, i_source_id, dt_session_start_date, i_percentage_viewed)", _szTableName);
            sqlStatement += string.Format(" VALUES ({0}, {1}, {2}, '{3}', {4}, {5}, '{6}', {7}", ReportingHelper.fn_get_i_date(DateTime.Parse(dtWhen.dateMin)), ReportingHelper.fn_get_i_time(DateTime.Parse(dtWhen.dateMin)), UserPuid, MediaInstanceId,
                ProviderId, SourceId, SessionStart.dateMax, PercentageViewed);
            
            return sqlStatement;
        }
        

    }

}