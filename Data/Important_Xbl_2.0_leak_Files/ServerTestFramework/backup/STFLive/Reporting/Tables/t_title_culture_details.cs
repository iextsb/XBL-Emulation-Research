using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_title_culture_details : ReportingTable
    {
        public void AddOneRow(SqlConnection conn, int i_title_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            AddOneRow( Cmd,  i_title_id);
}

        public void AddOneRow(SqlCommand Cmd, int i_title_id)
        {
            string szTitle = string.Concat("Title", i_title_id.ToString());
            
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_title_culture_details( i_title_id, i_culture_id, vc_name, vc_sell_text, vc_publisher, vc_developer, vc_genre, dt_change_datetime ) ");	
            Cmd.CommandText += string.Format("values({0}, 1033, '{1}', '', 'Take-Two Interactive', 'Take-Two Interactive', 'Test','{2}')",  i_title_id, szTitle, DateTime.UtcNow);  
            Cmd.ExecuteNonQuery();
        }
        
    }
}
