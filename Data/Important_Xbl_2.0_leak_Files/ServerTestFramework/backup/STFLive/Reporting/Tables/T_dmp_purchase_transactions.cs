using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.Database;
using ServerTestFramework.STFLive.Database;
using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_dmp_purchase_transactions table
    /// </summary>
    public class T_dmp_purchase_transactions : ReportingTable
    {
        public static Report Log = new Report("T_dmp_purchase_transactions");

        /// <summary>
        /// AddOneRow
        /// if i_purchase_type_id=1 then Xbox Live Offers, if 2 then MusicNet, if 3 then SyncCast
        /// </summary>
        public Guid AddOneRow(SqlConnection conn, Guid uuid, int i_purchase_type_id)
        {
            // Create a user at t_users
            T_users t_users = new T_users();
            long bi_user_puid = t_users.AddOneRow(conn);   

            // Get a hash
            int hash = UodbWS.GetHashBucket(bi_user_puid);

            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_dmp_purchase_transactions(bi_user_puid, bi_machine_puid, uid_tracking_guid, i_status_id, dt_transaction_start, si_hash_bucket,  i_purchase_type_id) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}', {3}, '{4}', {5}, {6})",  
                                                                    bi_user_puid,  bi_user_puid + 0x000F000000000000, uuid.ToString(),2, DateTime.UtcNow, hash, i_purchase_type_id);  
            Cmd.ExecuteNonQuery();

            // Fill _keyTable
            //_keyTable.Add("uid_tracking_guid", uuid);
            //_keyTable.Add("i_status_id", 2);
            
            return uuid;
        }

        /// <summary>
        /// GetContent
        /// </summary>
        public virtual SqlDataReader  GetContent(SqlConnection Connection, Guid uuid)
        {
            SqlDataReader reader = GetContent( Connection,  uuid, "t_dmp_purchase_transactions");

            return reader;
        }        

        /// <summary>
        /// GetContent
        /// </summary>
        protected SqlDataReader  GetContent(SqlConnection Connection, Guid uuid, string szTable)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM {0} where uid_tracking_guid = '{1}'", szTable, uuid);
            
            cmd.CommandText = query;
            SqlDataReader reader = null;
            try
            {
                reader = cmd.ExecuteReader();
            }
            catch(System.Data.SqlClient.SqlException e)
            {
                Log.Warn(e.Message);
                Log.Warn(query);
            }

            return reader;
        }        


    }

    /// <summary>
    /// A class representing T_dmp_purchase_transactions_music table
    /// </summary>
    public class T_dmp_purchase_transactions_music : T_dmp_purchase_transactions
    {
        /// <summary>
        /// GetContent
        /// </summary>
        public override SqlDataReader  GetContent(SqlConnection Connection, Guid uuid)
        {
            SqlDataReader reader = GetContent( Connection,  uuid, "t_dmp_purchase_transactions_music");

            return reader;
        }        
    }    

    /// <summary>
    /// A class representing T_dmp_purchase_transactions_video table
    /// </summary>
    public class T_dmp_purchase_transactions_video : T_dmp_purchase_transactions
    {
        /// <summary>
        /// GetContent
        /// </summary>
        public override SqlDataReader  GetContent(SqlConnection Connection, Guid uuid)
        {
            SqlDataReader reader = GetContent( Connection,  uuid, "t_dmp_purchase_transactions_video");

            return reader;
        }        
    }    
    
}
