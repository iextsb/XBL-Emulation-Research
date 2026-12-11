using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_new_account_fact : StagingTable
    {        
        public DateRange dt_when;
        public string ti_console_type;
        public string bi_machine_puid;
        public string bi_user_puid;
        public string bi_user_passport_puid;
        public string bi_owner_passport_puid;
        public string ti_country_id;
        public string i_language_id;
        public string i_culture_id;
        public string bi_offer_id;
        public string i_hresult;
        public T_new_account_fact()
        {
            _szTableName = "t_new_Account_fact";
            _szReplicationProvider = "";
        }


        public T_new_account_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_new_account_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, long bi_base_offer_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, ti_console_type, bi_machine_puid, bi_user_puid, bi_user_passport_puid, bi_owner_passport_puid, ", _szTableName);
            Cmd.CommandText  += string.Format(" ti_country_id, i_language_id, i_culture_id, bi_offer_id, i_hresult ) ");	
            Cmd.CommandText += string.Format(" select '{0}', u.ti_account_type, u.bi_machine_puid, u.bi_user_puid, u.bi_user_puid, u.bi_user_puid, u.ti_country_id, 1, 1033, ", dtWhen);
            Cmd.CommandText += string.Format(" {0}, 0 from t_users u where u.bi_user_puid = {1}",  bi_base_offer_id, bi_user_puid);  
            Cmd.ExecuteNonQuery();
        }
    }
}
