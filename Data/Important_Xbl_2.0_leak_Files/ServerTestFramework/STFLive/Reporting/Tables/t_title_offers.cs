using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_title_offers : ReportingTable
    {
        public void AddOneRow(SqlConnection conn, int i_title_id, long bi_offer_id)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_title_offers(i_title_id, bi_offer_id, dt_Change_datetime) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, '{2}')",  i_title_id, bi_offer_id, DateTime.UtcNow);  
            Cmd.ExecuteNonQuery();
        }
    }
}
