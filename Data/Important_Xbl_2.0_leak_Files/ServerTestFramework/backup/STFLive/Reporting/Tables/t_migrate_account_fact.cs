using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_migrate_account_fact : StagingTable
    {        
        public DateRange dt_when;
        public string ti_console_type;
        public string bi_user_puid;
        public string bi_user_passport_puid;

        public T_migrate_account_fact()
        {
            _szTableName = "t_migrate_account_fact";
            _szReplicationProvider = "";
        }
        
        public T_migrate_account_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_migrate_account_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, ti_console_type, bi_user_puid, bi_user_passport_puid) ", _szTableName);
            Cmd.CommandText += string.Format(" values( '{0}', 0, {1}, {2} )", dtWhen, bi_user_puid, bi_user_puid);
            Cmd.ExecuteNonQuery();
        }
    }
}
