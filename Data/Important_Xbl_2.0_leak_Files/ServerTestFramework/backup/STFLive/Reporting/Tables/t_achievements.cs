using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_achievements table
    /// </summary>
    public class T_achievements : ReportingTable
    {
        public static Report Log = new Report("T_achievements");

        public  T_achievements()
        {
            _szTableName = "t_achievements";
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, int i_title_id, long bi_puid, int i_achievement_id )
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd ,  i_title_id,  bi_puid,  i_achievement_id );
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd , int i_title_id, long bi_puid, int i_achievement_id )
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_achievements(i_title_id,  bi_puid,  i_achievement_id, i_date_achieved, i_time_achieved) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}',{3},{4})",  i_title_id, bi_puid, i_achievement_id, ReportingHelper.fn_get_i_date(DateTime.UtcNow), ReportingHelper.fn_get_i_time(DateTime.UtcNow));  
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_puid)
        {
            T_titles t_titles = new T_titles();
            int i_title_id;
            
            i_title_id = t_titles.GetOneTitle(conn, 2);

            AddOneRow(conn,  i_title_id,  bi_puid, 123);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlConnection conn, long bi_puid)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            UpdateOneRow( Cmd,  bi_puid);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlCommand Cmd, long bi_puid)
        {
            Cmd.CommandType = CommandType.Text;
            
            Cmd.CommandText = string.Format("select top 1 i_title_id, i_achievement_id from t_achievements where bi_puid  = {0}",  bi_puid);  
            SqlDataReader reader = null;
            reader = Cmd.ExecuteReader ();
            reader.Read();

            bool bResult = reader.HasRows;
            if(bResult == false)
                throw new Exception("no rows returned for t_achievements");

            int i_title_id = reader.GetInt32(0);
            int i_achievement_id = reader.GetInt32(1);

            reader.Close();

            // Update a row
            Cmd.CommandText   = string.Format("update  t_achievements set dt_change_datetime = '{0}' where bi_puid = {1} and i_title_id = {2} and i_achievement_id = {3}", 
                                                                    DateTime.UtcNow,  bi_puid, i_title_id, i_achievement_id);  
            Cmd.ExecuteNonQuery();
        }


        /// <summary>
        /// GetContent
        /// </summary>
        public SqlDataReader GetContent(SqlConnection Connection, long bi_puid, int i_title_id, int i_achievement_id)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [t_achievements] where bi_puid = {0} and i_title_id = {1} and i_achievement_id = {2} ", bi_puid, i_title_id, i_achievement_id);
            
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
