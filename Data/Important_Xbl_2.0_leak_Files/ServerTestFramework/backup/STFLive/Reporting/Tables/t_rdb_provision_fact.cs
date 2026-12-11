using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_provision_fact : ReportingTable
    {
        public T_rdb_provision_fact()
        {
            _szTableName = "t_rdb_provision_fact";
        }

        public void AddOneRow(SqlConnection conn, int i_date, int i_time, long bi_user_puid, long bi_base_offer_id)
        {
            long biOfferFrom = 0x07D180000011;
            
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, f_active, bi_user_puid, i_from_tier_id, bi_from_offer_id, i_to_tier_id, bi_to_offer_id, f_sps_validated )", _szTableName);
            Cmd.CommandText += string.Format(" values( {0}, {1}, 1, {2}, 3, {3}, 6, {4}, 1 )", i_date, i_time, bi_user_puid, biOfferFrom, bi_base_offer_id);
            Cmd.ExecuteNonQuery();
        }
    }
}
