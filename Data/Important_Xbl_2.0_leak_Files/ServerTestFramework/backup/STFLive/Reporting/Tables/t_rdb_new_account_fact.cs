using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_rdb_new_account_fact : ReportingTable
    {
        public T_rdb_new_account_fact()
        {
            _szTableName = "t_rdb_new_account_fact";
        }

        public void AddOneRow(SqlConnection conn, int iDate, int iTime, long bi_user_puid, long bi_base_offer_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (i_date, i_time, ti_console_type, bi_machine_puid, bi_user_puid, bi_user_passport_puid, bi_owner_passport_puid, ti_country_id, i_language_id, i_culture_id, bi_offer_id )", _szTableName);
            Cmd.CommandText += string.Format(" select {0}, {1}, u.ti_account_type, u.bi_machine_puid, u.bi_user_puid, u.bi_user_puid, u.bi_user_puid, u.ti_country_id, 1, 1033,  {2}", iDate, iTime,  bi_base_offer_id);
            Cmd.CommandText += string.Format(" from t_users u where u.bi_user_puid = {0}", bi_user_puid);  
            Cmd.ExecuteNonQuery();
        }
    }
}
