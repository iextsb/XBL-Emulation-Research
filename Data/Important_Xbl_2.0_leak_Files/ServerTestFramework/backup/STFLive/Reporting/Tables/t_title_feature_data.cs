using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_title_feature_data : ReportingTable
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

            Cmd.CommandText   = string.Format("insert into t_title_feature_data(i_titleId, vc_Name, b_LiveDownloads, b_MultiplayerVersus, b_PremiumOffers, b_XboxSupport, b_Xbox2Support ) ");	
            Cmd.CommandText += string.Format("values({0}, '{1}', 0, 0, 0, 0, 0)",  i_title_id, szTitle);  
            Cmd.ExecuteNonQuery();
        }

    }
}
