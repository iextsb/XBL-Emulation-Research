using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_content_fact : StagingTable
    {
        public DateRange dt_when;
        public string bi_machine_puid;
        public string bi_user_puid;
        public string bi_owner_machine_puid;
        public string i_title_id;
        public string bi_offer_id;
        public string b_content_id;

        public T_content_fact()
        {
            _szTableName = "t_content_fact";
            _szReplicationProvider ="";
        }
        
        public T_content_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_content_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, int i_title_id, long biOfferId)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, bi_machine_puid, bi_user_puid, bi_owner_machine_puid, i_title_id, bi_offer_id, b_content_id) ", _szTableName);
            
            if(i_title_id != 0) // For Xbox1 content
                Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}, {4}, {5}, {6}) ", 
                                                                        dtWhen, bi_user_puid+ 0x000F000000000000, bi_user_puid, bi_user_puid+ 0x000F000000000000, i_title_id,  biOfferId, 0);
            else // For Xbox360 content
                Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}, {4}, {5}, cast({6} as binary(20))  ) ", 
                                                                        dtWhen, bi_user_puid+ 0x000F000000000000, bi_user_puid, bi_user_puid+ 0x000F000000000000, 0,  0, biOfferId);
            Cmd.ExecuteNonQuery();
        }
    }
}
