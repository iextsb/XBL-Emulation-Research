using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_msg_snd_fact : StagingTable
    {

        public DateRange dt_when;
        public string bi_sender_puid;
        public string i_sender_title_id;
        public string si_msg_type;
        public string vc_recipients_list;
        
        public T_msg_snd_fact()
        {
            _szTableName = "t_msg_snd_fact";
            _szReplicationProvider = "";
        }
        public T_msg_snd_fact(string szReplicationProvider)
        {
            _szReplicationProvider = szReplicationProvider;
            _szTableName = "t_msg_snd_fact_" + szReplicationProvider;
        }

        public void AddOneRow(SqlConnection conn, DateTime dtWhen, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into {0} (dt_when, bi_sender_puid, i_sender_title_id, si_msg_type, vc_recipients_list) ", _szTableName);
            Cmd.CommandText += string.Format(" values ( '{0}', {1},  {2}, {3}, '') ", 
                                                                    dtWhen, bi_user_puid, i_title_id, 1);
            Cmd.ExecuteNonQuery();
        }
    }
}
