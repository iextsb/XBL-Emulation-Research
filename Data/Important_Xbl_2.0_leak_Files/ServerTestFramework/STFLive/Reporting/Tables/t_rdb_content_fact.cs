using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_content_fact : ReportingTable
    {
        public T_rdb_content_fact()
        {
            _szTableName = "t_rdb_content_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid, int i_title_id, long biOfferId)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, bi_machine_puid, bi_user_puid, bi_owner_machine_puid, i_title_id, bi_offer_id) ", _szTableName);
            
            Cmd.CommandText += string.Format(" values ( {0}, {1},  {2}, {3}, {4}, {5}, {6}) ", 
                                                                        i_date, i_time, bi_user_puid+ 0x000F000000000000, bi_user_puid, bi_user_puid+ 0x000F000000000000, i_title_id,  biOfferId);
            Cmd.ExecuteNonQuery();
        }
    }
}
