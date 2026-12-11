using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class ReportingTable
    //public abstract class ReportingTable
    {
        protected string _szTableName;
        protected Hashtable _keyTable;

        public ReportingTable()
        {
            _keyTable = new Hashtable();

            
        }

        public string TableName
        {
            get { return _szTableName; }
        }

        public Hashtable KeyTable
        {
            get
            {
                return _keyTable;
            }
        }

        /// <summary>
        /// GetMaxUserID
        /// </summary>
        public virtual long GetMaxUserPUID(SqlConnection conn)
        {
            long bi_user_puid;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;
            if(_szTableName == "t_subscriptions")
                Cmd.CommandText = string.Format("select max(bi_primary_puid) from {0} where bi_primary_puid < 0x0009FFFFFFFFFC00", _szTableName);	
            else if(_szTableName == "t_achievements")
                Cmd.CommandText = string.Format("select max(bi_puid) from {0} where bi_puid < 0x0009FFFFFFFFFC00", _szTableName);	
            else
                Cmd.CommandText = string.Format("select max(bi_user_puid) from {0} where bi_user_puid < 0x0009FFFFFFFFFC00", _szTableName);	

	     Cmd.CommandTimeout = 300;
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception(string.Format("No data at {0}", _szTableName));
            else
                bi_user_puid = (long) obj ;
            
            return bi_user_puid;
        }

        /// <summary>
        /// GetMaxUserID - Using Reporting Database
        /// </summary>
        public virtual long GetMaxUserPUID(ReportingDatabase Database)
        {
            long result = 0;
            // Iterate through reader
            SqlConnection Connection = new SqlConnection(string.Format("Integrated Security=SSPI;Initial Catalog={0};server={1}", Database.DatabaseName, Database.ComponentName));
            Connection.Open();

            result = GetMaxUserPUID(Connection);

            if (Connection != null)
            {
                Connection.Close();
            }
            Connection = null;
            return result;
        }


        /// <summary>
        /// GetMinUserID
        /// </summary>
        public virtual long GetMinUserPUID(SqlConnection conn)
        {
            long bi_user_puid;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;
            if (_szTableName == "t_subscriptions")
                Cmd.CommandText = string.Format("select min(bi_primary_puid) from {0} where bi_primary_puid < 0x0009FFFFFFFFFC00", _szTableName);
            else if (_szTableName == "t_achievements")
                Cmd.CommandText = string.Format("select min(bi_puid) from {0} where bi_puid < 0x0009FFFFFFFFFC00", _szTableName);
            else
                Cmd.CommandText = string.Format("select min(bi_user_puid) from {0}", _szTableName); // where bi_user_puid < 0x0009FFFFFFFFFC00", _szTableName);	

	     Cmd.CommandTimeout = 300;
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception(string.Format("No data at {0}", _szTableName));
            else
                bi_user_puid = (long) obj;
            
            return bi_user_puid;
        }

        /// <summary>
        /// GetMinUserID - Using Reporting Database
        /// </summary>
        public virtual long GetMinUserPUID(ReportingDatabase Database)
        {
            long result = 0;
            // Iterate through reader
            SqlConnection Connection = new SqlConnection(string.Format("Integrated Security=SSPI;Initial Catalog={0};server={1}", Database.DatabaseName, Database.ComponentName));
            Connection.Open();

            result = GetMinUserPUID(Connection);

            if (Connection != null)
            {
                Connection.Close();
            }
            Connection = null;
            return result;
        }


        /// <summary>
        /// FindNextUserID
        /// </summary>
        public virtual long FindNextUserID(SqlConnection conn, long bi_user_puid)
        {
            long bi_user_puid_return;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            bi_user_puid_return=FindNextUserID( Cmd,  bi_user_puid);
            
            return (long) bi_user_puid_return;
        }

        /// <summary>
        /// Find Next User ID - Using Reporting Database
        /// </summary>
        public virtual long FindNextUserID(ReportingDatabase Database, long bi_user_puid)
        {
            long result = 0;
            // Iterate through reader
            SqlConnection Connection = new SqlConnection(string.Format("Integrated Security=SSPI;Initial Catalog={0};server={1}", Database.DatabaseName, Database.ComponentName));
            Connection.Open();

            result = FindNextUserID(Connection,bi_user_puid);

            if (Connection != null)
            {
                Connection.Close();
            }
            Connection = null;
            return result;
        }


        /// <summary>
        /// FindNextUserID
        /// </summary>
        public virtual long FindNextUserID(SqlCommand Cmd, long bi_user_puid)
        {
            long bi_user_puid_return;
            
            // Get current max title id in the table
            Cmd.CommandType = CommandType.Text;
            if(_szTableName == "t_subscriptions")
                Cmd.CommandText = string.Format("select min(bi_primary_puid) from {0} where bi_primary_puid > {1}", _szTableName, bi_user_puid);	
            else if(_szTableName == "t_achievements")
                Cmd.CommandText = string.Format("select min(bi_puid) from {0} where bi_puid > {1}", _szTableName, bi_user_puid);	
            else
                Cmd.CommandText = string.Format("select min(bi_user_puid) from {0} where bi_user_puid > {1}", _szTableName, bi_user_puid);	

	     Cmd.CommandTimeout = 300;
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                throw new Exception(string.Format("No data at {0}", _szTableName));
            else
                bi_user_puid_return = (long) obj;
            
            return (long) bi_user_puid_return;
        }

    
        /// <summary>
        /// Get Table Record Count
        /// </summary>
        public virtual long GetRecordCount(ReportingDatabase Database)
        {
            TestRefObject tro = new TestRefObject();
            long result = 0;
            tro.DebugQuery = string.Format("SELECT count(*) FROM {0} (nolock)", _szTableName);
            
            // Iterate through reader
            result = long.Parse(Database.RunDebugQuery(tro));      

            return result;
        }

        
    }//ReportingTable
}
