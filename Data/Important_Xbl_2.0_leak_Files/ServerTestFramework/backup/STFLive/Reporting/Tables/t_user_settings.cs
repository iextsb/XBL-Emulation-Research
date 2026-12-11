using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_user_settings table
    /// </summary>
    public class T_user_settings : ReportingTable
    {
        public static Report Log = new Report("T_user_settings");

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, int i_title_id, int i_setting_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_user_settings(bi_user_puid, i_title_id, i_setting_id) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, {2})",  bi_user_puid,  i_title_id, i_setting_id);  
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// GetContent
        /// </summary>
        public SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid, int i_title_id, int i_setting_id)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_user_settings] where bi_user_puid = {0} and i_title_id = {1} and i_setting_id = {2}", 
                                                        bi_user_puid, i_title_id, i_setting_id);
            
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
