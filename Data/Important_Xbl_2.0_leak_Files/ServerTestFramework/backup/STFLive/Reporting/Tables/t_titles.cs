using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_titles
    /// </summary>
    public class T_titles : ReportingTable
    {
        public static Report Log = new Report("T_titles");

        /// <summary>
        /// AddOneRow
        /// </summary>
        public int FindNextTitleId(SqlCommand Cmd, byte ti_console_type_id)
        {
            int iTitleID=0;
            
            // Get current max title id in the table
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select max(i_title_id) from t_titles");	
            Object obj = Cmd.ExecuteScalar ();

            try
            {
                if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                {
                    if(ti_console_type_id == 0)
                       iTitleID = 1297285220;
                    else if(ti_console_type_id == 2)
                       iTitleID = 1297287125;
                    else if(ti_console_type_id == 3)
                       iTitleID = -21615;
                    else
                    {
                        iTitleID=0;
                        Log.Warn("Unkonwn ti_console_type_id");
                        throw new Exception("Stop Test");
                    }
                }
                else
                    iTitleID = (int) obj + 1;
            }
            catch(Exception e)
            {
                if(e.Message  != "Stop Test")
                    throw;
            }

            return iTitleID;
        }
                    
        /// <summary>
        /// AddOneRow
        /// </summary>
        public int FindNextTitleId(SqlConnection conn, byte ti_console_type_id)
        {
            int iTitleID=0;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            
            iTitleID = FindNextTitleId(Cmd,  ti_console_type_id);
            
            return iTitleID;
        }
                    

        /// <summary>
        /// AddOneRow
        /// </summary>
        public int AddOneRow(SqlConnection conn, byte ti_console_type_id)
        {
            int iTitleID=0;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            iTitleID = FindNextTitleId(Cmd,  ti_console_type_id);

            AddOneRow(Cmd,  ti_console_type_id,  iTitleID);

            return iTitleID;
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public int AddOneRow(SqlConnection conn, byte ti_console_type_id, int iTitleID)
        {
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow(Cmd,  ti_console_type_id,  iTitleID);

            return iTitleID;
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public int AddOneRow(SqlCommand Cmd, byte ti_console_type_id, int iTitleID)
        {
            // Add a row
            Cmd.CommandText   = string.Format("insert into t_titles(i_title_id, ti_console_type_id, dt_last_modified, dt_change_datetime) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}', '{3}')",  iTitleID, ti_console_type_id, DateTime.UtcNow, DateTime.UtcNow);  
            Cmd.ExecuteNonQuery();

            //
            // Add t_title_culture_details
            //
            T_title_culture_details t_title_culture_details =  new T_title_culture_details();
            t_title_culture_details.AddOneRow(Cmd, iTitleID);      

            //
            // Add t_title_feature_data
            //
            T_title_feature_data t_title_feature_data =  new T_title_feature_data();
            t_title_feature_data.AddOneRow(Cmd, iTitleID);

            //
            // Add t_publisher_titles
            //
            T_publisher_titles t_publisher_titles =  new T_publisher_titles();
            t_publisher_titles.AddOneRow(Cmd, iTitleID);

            return iTitleID;
        }


        /// <summary>
        /// GetOneTitle
        /// </summary>
        public int GetOneTitle(SqlConnection conn, byte ti_console_type_id)
        {
            int iTitleID=0;
            
            // Get one title id from the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select top 1 i_title_id from t_titles where ti_console_type_id = {0}", ti_console_type_id);	
            Object obj = Cmd.ExecuteScalar ();


            if(obj == null)
            //if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
            {
                iTitleID = AddOneRow(conn,  ti_console_type_id);
            }
            else
                iTitleID = (int) obj;

            return iTitleID;
        }
        
    }
}
