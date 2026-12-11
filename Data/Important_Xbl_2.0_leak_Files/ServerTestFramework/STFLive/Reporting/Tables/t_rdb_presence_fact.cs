using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_presence_fact : ReportingTable
    {
        public T_rdb_presence_fact()
        {
            _szTableName = "t_rdb_presence_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, i_duration_ms, bi_machine_puid, bi_user_puid, i_title_id, bi_xbox_IP) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( {0}, {1},  {2}, {3}, {4}, {5}, {6}) ", 
                                                                    i_date, i_time, 1000000, bi_user_puid+ 0x000F000000000000, bi_user_puid, i_title_id, bi_user_puid);
            Cmd.ExecuteNonQuery();
        }
    }
}
