using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_session_fact : StagingTable
    {
        public DateRange dt_start;
        public string i_duration_ms;
        public string bi_user_puid;
        public string i_title_id;
        public string bi_session_id;

        public T_session_fact()
        {
            _szTableName = "t_session_fact";
            _szReplicationProvider = "";
        }

        public T_session_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_session_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_start, i_duration_ms, bi_user_puid, i_title_id, bi_session_id) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}, {4}) ", 
                                                                    dtWhen, 1000000, bi_user_puid, i_title_id, bi_user_puid+1000000);
            Cmd.ExecuteNonQuery();
        }
    }
}
