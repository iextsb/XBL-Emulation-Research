using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing T_user_per_client_type_data_weekly table
    /// </summary>
    public class T_user_per_client_type_data_weekly : ReportingTable
    {
        public static Report Log = new Report("T_user_per_client_type_data_weekly");

        public  T_user_per_client_type_data_weekly()
        {
            _szTableName = "t_user_per_client_type_data_weekly";
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, byte ti_service_type, byte ti_client_type, DateTime dt_first_signin, DateTime dt_last_signin, DateTime dt_change_datetime, DateTime dt_archive_datetime)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow(Cmd,  bi_user_puid,  ti_service_type,  ti_client_type,  dt_first_signin,  dt_last_signin,    dt_change_datetime,  dt_archive_datetime);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid, byte ti_service_type, byte ti_client_type, DateTime dt_first_signin, DateTime dt_last_signin, DateTime dt_change_datetime, DateTime dt_archive_datetime)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_user_per_client_type_data_weekly(bi_user_puid,  ti_service_type,  ti_client_type,  dt_first_signin,  dt_last_signin,   dt_change_datetime,  dt_archive_datetime) ");	
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, '{3}', '{4}', '{5}', '{6}')",  bi_user_puid,  ti_service_type,  ti_client_type,  dt_first_signin,  dt_last_signin,    dt_change_datetime,  dt_archive_datetime);  
            Cmd.ExecuteNonQuery();
        }
    }
}
