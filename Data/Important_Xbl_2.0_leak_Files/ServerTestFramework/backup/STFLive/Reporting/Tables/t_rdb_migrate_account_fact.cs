using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_migrate_account_fact : ReportingTable
    {
        public T_rdb_migrate_account_fact()
        {
            _szTableName = "t_rdb_migrate_account_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, ti_console_type, bi_user_puid, bi_user_passport_puid) ", _szTableName);
            Cmd.CommandText += string.Format(" values( {0}, {1}, 0, {2}, {3} )", i_date, i_time, bi_user_puid, bi_user_puid);
            Cmd.ExecuteNonQuery();
        }
    }
}
