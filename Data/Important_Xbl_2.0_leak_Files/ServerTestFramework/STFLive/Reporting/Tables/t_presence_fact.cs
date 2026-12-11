using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_presence_fact : StagingTable
    {
        public DateRange dt_start;
        public string i_duration_ms;
        public string bi_machine_puid;
        public string bi_user_puid;
        public string i_title_id;
        public string bi_xbox_IP;
        public string bi_session_id;
        public string f_playing_now;
        
        public T_presence_fact()
        {
            _szTableName = "t_presence_fact";
            _szReplicationProvider = "";
        }

        public T_presence_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_presence_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_start, i_duration_ms, bi_machine_puid, bi_user_puid, i_title_id, bi_xbox_IP, bi_session_id, f_playing_now) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}, {4}, {5}, {6}, {7}) ", 
                                                                    dtWhen, 1000000, bi_user_puid+ 0x000F000000000000, bi_user_puid, i_title_id, bi_user_puid, bi_user_puid+1000000, 0);
            Cmd.ExecuteNonQuery();
        }
    }
}
