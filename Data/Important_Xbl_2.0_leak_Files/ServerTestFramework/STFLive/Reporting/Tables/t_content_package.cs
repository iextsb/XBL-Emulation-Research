using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_content_package : ReportingTable
    {
        public void AddOneRow(SqlConnection conn, long biOfferId)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_content_package (b_content_id, vc_content_name) ");
            Cmd.CommandText += string.Format(" values ( cast({0} as binary(20)), 'contentName_{1}'  ) ", biOfferId, biOfferId);
            Cmd.ExecuteNonQuery();
        }
    }
}
