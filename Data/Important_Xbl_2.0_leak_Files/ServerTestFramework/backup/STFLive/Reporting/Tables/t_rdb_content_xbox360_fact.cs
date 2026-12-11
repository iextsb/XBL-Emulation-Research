using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_content_xbox360_fact : ReportingTable
    {
        public static Report Log = new Report("T_rdb_content_xbox360_fact");

        public T_rdb_content_xbox360_fact()
        {
            _szTableName = "t_rdb_content_xbox360_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid, long biOfferId)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("select i_content_id from t_content_package where b_content_id = cast({0} as binary(20)) ",  biOfferId);
            Object obj = Cmd.ExecuteScalar ();

            int i_content_id;

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
            {
                Log.Warn("No i_content_id");
                throw new Exception("No i_content_id");
            }
            else
                i_content_id = (int) obj;
            
            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, bi_machine_puid, bi_user_puid, bi_owner_machine_puid, i_title_id, i_content_id) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( {0}, {1},  {2}, {3}, {4}, {5}, {6}  ) ", 
                                                                        i_date, i_time, bi_user_puid+ 0x000F000000000000, bi_user_puid, bi_user_puid+ 0x000F000000000000, 0,  i_content_id);
            Cmd.ExecuteNonQuery();
        }
    }
}
