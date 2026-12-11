using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_machines : ReportingTable
    {
        public static Report Log = new Report("T_machines");

        /// <summary>
        /// AddOneRow
        /// </summary>
        public long AddOneRow(SqlConnection conn)
        {
            long bi_machine_puid;
            
            // Get current max machine id in the table
            try
            {
                bi_machine_puid = GetMaxMachinePUID(conn)+1;
            }
            catch(Exception e)
            {
                if(e.Message.Contains("No data at t_machines"))
                {
                    bi_machine_puid = 0x0019F00000000000;
                }
                else
                {
                    throw;
                }
                
            }

            // Add a row
            AddOneRow(conn, bi_machine_puid);
            
            return bi_machine_puid;
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_machine_puid)
        {
            // Add a row

            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            
            AddOneRow(Cmd, bi_machine_puid) ;
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_machine_puid)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_machines(bi_machine_puid) ");
            Cmd.CommandText += string.Format("values({0})", bi_machine_puid);  
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlConnection conn, long bi_machine_puid)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            UpdateOneRow( Cmd,  bi_machine_puid);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlCommand Cmd, long bi_machine_puid)
        {
            Cmd.CommandType = CommandType.Text;

            // Get si_hash_bucket
            short si_hash_bucket;
            
            Cmd.CommandText = string.Format("select si_hash_bucket from t_machines where bi_machine_puid  = {0} ",  bi_machine_puid);  
            Object obj = Cmd.ExecuteScalar ();

            if(obj == null)
                throw new Exception("si_hash_bucket is null");
            else
                si_hash_bucket = (short) obj ;

            // Update a row
            Cmd.CommandText   = string.Format("update  t_machines set si_hash_bucket = {0} where bi_machine_puid = {1} ", si_hash_bucket+1,  bi_machine_puid);  
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// GetMaxUserID
        /// </summary>
        public long GetMaxMachinePUID(SqlConnection conn)
        {
            long bi_machine_puid;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select max(bi_machine_puid) from t_machines");	
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception("No data at t_machines");
            else
                bi_machine_puid = (long) obj ;
            
            return bi_machine_puid;
        }

        /// <summary>
        /// GetMaxUserID
        /// </summary>
        public long GetMinMachinePUID(SqlConnection conn)
        {
            long bi_machine_puid;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select min(bi_machine_puid) from t_machines");	
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception("No data at t_machines");
            else
                bi_machine_puid = (long) obj;
            
            return bi_machine_puid;
        }

        /// <summary>
        /// FindNextUserID
        /// </summary>
        public long FindNextMachineID(SqlConnection conn, long bi_machine_puid)
        {
            long bi_machine_puid_return;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            
            bi_machine_puid_return = FindNextMachineID( Cmd,  bi_machine_puid);

            return (long) bi_machine_puid_return;
        }

        /// <summary>
        /// FindNextUserID
        /// </summary>
        public long FindNextMachineID(SqlCommand Cmd, long bi_machine_puid)
        {
            long bi_machine_puid_return;
            
            // Get current max title id in the table
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select min(bi_machine_puid) from t_machines where bi_machine_puid > {0}", bi_machine_puid);	
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception("No more data at t_machines");
            else
                bi_machine_puid_return = (long) obj;
            
            return (long) bi_machine_puid_return;
        }

        /// <summary>
        /// GetContent
        /// </summary>
        public virtual SqlDataReader GetContent(SqlConnection Connection, long bi_machine_puid)
        {
            SqlDataReader reader = GetContent( Connection,  bi_machine_puid, "t_machines");

            return reader;
        }        
        
        /// <summary>
        /// GetContent
        /// szTable should be "t_machines" or "t_machines_rt"
        /// </summary>
        protected virtual SqlDataReader GetContent(SqlConnection Connection, long bi_machine_puid, string szTable)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM {0} where bi_machine_puid = {1}", szTable, bi_machine_puid);
            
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
