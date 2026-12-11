using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_fdb_time : StagingTable
    {
        public T_fdb_time(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_fdb_time_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_change_datetime, vc_cleanser_ip, vc_filterdb_ip) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( '{0}', '10.20.202.24', '10.20.206.25') ", dtWhen);
            Cmd.ExecuteNonQuery();
        }
    }
}
