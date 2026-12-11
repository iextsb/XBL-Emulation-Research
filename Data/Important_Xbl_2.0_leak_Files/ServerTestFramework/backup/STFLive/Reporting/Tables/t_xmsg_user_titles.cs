using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_xmsg_user_titles table
    /// </summary>
    public class T_xmsg_user_titles : ReportingTable
    {
        public static Report Log = new Report("T_xmsg_user_titles");

        public  T_xmsg_user_titles()
        {
            _szTableName = "t_xmsg_user_titles";
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, int i_title_id, int i_creds)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid,  i_title_id, i_creds);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid, int i_title_id, int i_creds)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_xmsg_user_titles(bi_user_puid, i_title_id, dt_last_logon, i_creds) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}', {3})",  bi_user_puid,  i_title_id, DateTime.UtcNow, i_creds);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid,  i_title_id);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid, int i_title_id)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_xmsg_user_titles(bi_user_puid, i_title_id, dt_last_logon) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}')",  bi_user_puid,  i_title_id, DateTime.UtcNow);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid)
        {
            T_titles t_titles = new T_titles();
            int i_title_id;
            
            i_title_id = t_titles.GetOneTitle(conn, 2);

            AddOneRow(conn,  bi_user_puid,  i_title_id);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlConnection conn, long bi_user_puid)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            UpdateOneRow( Cmd,  bi_user_puid);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlCommand Cmd, long bi_user_puid)
        {
            Cmd.CommandType = CommandType.Text;

            // Get i_subscription_status_id
            int i_achievements;
            
            try
            {
                Cmd.CommandText = string.Format("select top 1 i_achievements from t_xmsg_user_titles where bi_user_puid  = {0}",  bi_user_puid);  
                Object obj = Cmd.ExecuteScalar ();

                if(obj == null)
                {
                    Log.Warn("i_achievements is null for {0}.", bi_user_puid);
                    throw new Exception("i_achievements is null");
                }
                else
                    i_achievements = (int) obj ;

                // Update a row
                Cmd.CommandText   = string.Format("update  t_xmsg_user_titles set i_achievements = {0} where bi_user_puid = {1} and i_achievements = {2}", i_achievements+1,  bi_user_puid, i_achievements);  
    	     Cmd.CommandTimeout = 300;
                Cmd.ExecuteNonQuery();
            }
            catch(Exception e)
            {
                if(e.Message.Contains("i_achievements is null"))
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
        public SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid, int i_title_id)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_xmsg_user_titles] where bi_user_puid = {0} and i_title_id = {1} ", bi_user_puid, i_title_id);
            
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
