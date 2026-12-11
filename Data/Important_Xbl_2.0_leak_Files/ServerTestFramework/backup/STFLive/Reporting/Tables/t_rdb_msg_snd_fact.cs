using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_msg_snd_fact : ReportingTable
    {
        public T_rdb_msg_snd_fact()
        {
            _szTableName = "t_rdb_msg_snd_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, bi_sender_puid, i_sender_title_id, si_msg_type, vc_recipients_list) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( {0}, {1},  {2}, {3},{4}, '') ", 
                                                                    i_date, i_time, bi_user_puid, i_title_id, 1);
            Cmd.ExecuteNonQuery();
        }
    }
}
