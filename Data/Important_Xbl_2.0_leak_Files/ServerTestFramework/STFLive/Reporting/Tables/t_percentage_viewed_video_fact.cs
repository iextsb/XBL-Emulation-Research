using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{

    public class t_percentage_viewed_video_fact : StagingTable
    {
        public DateRange dt_when;
        public string bi_user_puid;
        public string ui_media_instance_id;
        public string vc_ad_id;
        public string i_provider_id;
        public string i_source_id;        
        public DateRange dt_session_start;
        public string i_percentage_viewed;


        // Constructor
        public t_percentage_viewed_video_fact()
        {
            _szTableName = "t_percentage_viewed_video_fact";
            _szReplicationProvider ="";
        }

        // Constructor for replication table
        public t_percentage_viewed_video_fact(string ReplicationProvider)
        {
            _szTableName = "t_percentage_viewed_video_fact_" + ReplicationProvider;
            _szReplicationProvider = ReplicationProvider;
        }

        // Add a row to the table
        public string AddOneRow(DateRange dtWhen, string UserPuid, string MediaInstanceId,
                    string AdId, string ProviderId, string SourceId,
                    DateRange SessionStart, string PercentageViewed)
        {
            string sqlStatement = string.Format("INSERT into {0} (dt_when , bi_user_puid, ui_media_instance_id, vc_ad_id, i_provider_id, i_source_id, dt_session_Start_date, i_percentage_viewed)", _szTableName);
            sqlStatement += string.Format(" VALUES ('{0}', {1}, '{2}', '{3}', {4}, {5}, '{6}', {7} )", dtWhen.dateMax, UserPuid, MediaInstanceId, AdId,
                ProviderId, SourceId, SessionStart.dateMin, PercentageViewed);


            return sqlStatement;
        }



    }

}