using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.Database;
using ServerTestFramework.STFLive.Database;
using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_elite_migration_fact : StagingTable
    {
        public T_elite_migration_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_elite_migration_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid)
        {
            long biOldMachinePUID, biNewMachinePUID;
            
            // Add a row
            biOldMachinePUID = bi_user_puid + 0x000F000000000000;
            biNewMachinePUID = bi_user_puid + 0x000F100000000000;

            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when,bi_sgnonce,bi_user_puid,bi_old_machine_puid,bi_new_machine_puid,i_user_licenses,i_machine_licenses,i_hr) ", _szTableName);
            Cmd.CommandText += string.Format(" values( '{0}', {1}, {2}, {3}, {4}, {5}, {6}, {7} )", dtWhen, 0, bi_user_puid, biOldMachinePUID, biNewMachinePUID, 2, 1, 0);
            Cmd.ExecuteNonQuery();
        }
    }
}
