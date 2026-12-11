using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_provision_fact : StagingTable
    {      
        public DateRange dt_when;
        public string f_active;
        public string bi_user_puid;
        public string i_from_tier_id;
        public string bi_from_offer_id;
        public string i_to_tier_id;
        public string bi_to_offer_id;

        public T_provision_fact()
        {
            _szTableName = "t_provision_fact";
            _szReplicationProvider = "";
        }

        public T_provision_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_provision_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, long bi_base_offer_id)
        {
            long biOfferFrom = 0x07D180000011;
            
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, f_active, bi_user_puid, i_from_tier_id, bi_from_offer_id, i_to_tier_id, bi_to_offer_id, f_sps_validated )", _szTableName);
            Cmd.CommandText += string.Format(" values( '{0}', 1, {1}, 3, {2}, 6, {3}, 1 )", dtWhen, bi_user_puid, biOfferFrom, bi_base_offer_id);
            Cmd.ExecuteNonQuery();
        }
    }
}
