using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_guest_fact : StagingTable
    {   
        public DateRange dt_when;
        public string bi_user_puid;
        public string i_title_id;
        public string ti_max_guests_count;

        public T_guest_fact()
        {
            _szTableName = "t_guest_fact";
            _szReplicationProvider = "";
        }
     
        public T_guest_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_guest_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, bi_user_puid, i_title_id, ti_max_guests_count) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}) ", dtWhen, bi_user_puid, i_title_id, 2);
            Cmd.ExecuteNonQuery();
        }
    }
}
