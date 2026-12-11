using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_subscriptions table
    /// </summary>
    public class T_subscriptions : ReportingTable
    {
        public static Report Log = new Report("T_subscriptions");

        public  T_subscriptions()
        {
            _szTableName = "t_subscriptions";
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long biUserPUID, long biBaseOfferID)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  biUserPUID,  biBaseOfferID);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long biUserPUID, long biBaseOfferID)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_subscriptions(bi_primary_puid, bi_offer_id, dt_start_date, dt_end_date, i_subscription_status_id) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '1/1/2006', '12/31/9999', 1)",  biUserPUID,  biBaseOfferID, DateTime.UtcNow, DateTime.UtcNow);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long biUserPUID, long biBaseOfferID, int i_subscription_status_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  biUserPUID,  biBaseOfferID, i_subscription_status_id);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long biUserPUID, long biBaseOfferID, int i_subscription_status_id)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_subscriptions(bi_primary_puid, bi_offer_id, dt_start_date, dt_end_date, i_subscription_status_id) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '1/1/2006', '12/31/9999', {2})",  biUserPUID,  biBaseOfferID, i_subscription_status_id);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_primary_puid, long bi_offer_id, int i_instances, string vc_svc_instance_id, DateTime dt_start_date)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_subscriptions(bi_primary_puid, bi_offer_id, i_instances, vc_svc_instance_id, dt_start_date, i_subscription_status_id) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, '{3}', '{4}', 1)",  bi_primary_puid,  bi_offer_id,  i_instances,  vc_svc_instance_id,  dt_start_date);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlConnection conn, long bi_primary_puid)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            UpdateOneRow( Cmd,  bi_primary_puid);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlCommand Cmd, long bi_primary_puid)
        {
            Cmd.CommandType = CommandType.Text;

            // Get i_subscription_status_id
            int i_subscription_status_id;
            
            Cmd.CommandText = string.Format("select top 1 i_subscription_status_id from t_subscriptions where bi_primary_puid  = {0} ",  bi_primary_puid);  
            Object obj = Cmd.ExecuteScalar ();

            try
            {
                if(obj == null)
                {
                    Log.Warn("i_subscription_status_id is null for {0}.", bi_primary_puid);
                    throw new Exception("i_subscription_status_id is null");
                }
                else
                    i_subscription_status_id = (int) obj ;

                // Update a row
                Cmd.CommandText   = string.Format("update  t_subscriptions set i_subscription_status_id = {0} where bi_primary_puid = {1} and i_subscription_status_id = {2}", (i_subscription_status_id+1)%5 ,  bi_primary_puid, i_subscription_status_id);  
    	        Cmd.CommandTimeout = 300;
                Cmd.ExecuteNonQuery();
            }
            catch(Exception e)
            {
                if(e.Message.Contains("i_subscription_status_id is null"))
                {
                    ;
                }
                else
                {
                    throw;
                }
                
            }
        }




        /// <summary>
        /// GetContent
        /// </summary>
        public SqlDataReader GetContent(SqlConnection Connection, long bi_primary_puid, long bi_offer_id)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_subscriptions] where bi_primary_puid = {0} and bi_offer_id = {1} ", bi_primary_puid, bi_offer_id);
            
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


        /// <summary>
        /// GetContent
        /// </summary>
        public SqlDataReader GetContent(SqlConnection Connection, long bi_primary_puid, long bi_offer_id, int i_instances, string vc_svc_instance_id, DateTime dt_start_date)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_subscriptions] where bi_primary_puid = {0} and bi_offer_id = {1} and i_instances = {2} and vc_svc_instance_id = '{3}' and dt_start_date = '{4}'", 
                                                        bi_primary_puid, bi_offer_id, i_instances,  vc_svc_instance_id,  dt_start_date);
            
            cmd.CommandText = query;
            SqlDataReader reader = null;
            try
            {
	        cmd.CommandTimeout = 300;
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
}
