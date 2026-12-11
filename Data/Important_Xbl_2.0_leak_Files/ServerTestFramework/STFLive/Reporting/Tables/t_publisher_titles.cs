using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_publisher_titles : ReportingTable
    {
        public static Report Log = new Report("T_publisher_titles");

        public void AddOneRow(SqlConnection conn, int i_title_id)
        {
            // Check if exists
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  i_title_id);
        }

        public void AddOneRow(SqlCommand Cmd, int i_title_id)
        {
            string szTitle = string.Concat("Title", i_title_id.ToString());

            // Check if exists
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select count(*) from t_publisher_titles where i_title_id = {0}", i_title_id);	
            int iCount = (int) Cmd.ExecuteScalar ();

            try
            {
                // Add a row unless it already exists
                if(iCount > 0)
                {
                    Log.Info("i_title_id {0} already exists at t_publisher_titles", i_title_id);
                    throw new Exception("already exists");
                }

                Cmd.CommandText   = string.Format("insert into t_publisher_titles(c_publisher_code, i_title_id,  dt_change_datetime) ");	
                Cmd.CommandText += string.Format("values('MS', {0}, '{1}' )",  i_title_id, DateTime.UtcNow);  
                Cmd.ExecuteNonQuery();
            }
            catch(Exception e)
            {
                if(e.Message  != "already exists")
                    throw;
            }
        }
        
    }
}
