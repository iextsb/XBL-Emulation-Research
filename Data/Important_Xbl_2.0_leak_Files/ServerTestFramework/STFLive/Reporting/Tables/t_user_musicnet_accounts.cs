using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_user_musicnet_accounts table
    /// </summary>
    public class T_user_musicnet_accounts : ReportingTable
    {
        public static Report Log = new Report("T_user_musicnet_accounts");

        public  T_user_musicnet_accounts()
        {
            _szTableName = "t_user_musicnet_accounts";
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_user_musicnet_accounts(bi_user_puid, dt_change_datetime) ");	
            Cmd.CommandText += string.Format("values({0}, '{1}')",  bi_user_puid,  DateTime.UtcNow);  
            Cmd.ExecuteNonQuery();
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

            // Update a row
            Cmd.CommandText   = string.Format("update  t_user_musicnet_accounts set dt_change_datetime = '{0}' where bi_user_puid = {1}", DateTime.UtcNow,  bi_user_puid);    
            Cmd.ExecuteNonQuery();
        }


        /// <summary>
        /// GetContent
        /// </summary>
        public SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_user_musicnet_accounts] where bi_user_puid = {0} ", bi_user_puid);
            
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
}
