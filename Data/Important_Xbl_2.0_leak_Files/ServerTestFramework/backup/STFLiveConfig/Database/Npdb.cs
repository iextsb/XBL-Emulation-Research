/* Npdb wrapper class */

using System;
using System.Data;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Data.Common;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Collection of strings, each representing the name of a server.  This enforces a type on the collection.
    /// </summary>
    public class ServerNames : CollectionBase
    {
        public ServerNames() {}

        public string this[int index]
        {
            get { return List[index] as string; }
            set { List[index] = value; }
        }

        public int Add(string val)
        {
            return List.Add(val);
        }

        public bool Contains(string val)
        {
            return List.Contains(val);
        }

        public void Remove(string val)
        {
            List.Remove(val);
        }
    }

    public class InterfaceBucket
    {
        public string Environment;
        public string Interface;
        public UInt32 TitleId;
        public Int32 Bucket;
        public string Server;
        public string NextServer;
        public DateTime MigrationStart;
        public string Info1;
        public string Info2;
        public string Info3;
        public string Info4;

        public override bool Equals(object obj)
        {
            if (obj is InterfaceBucket)
            {
                return
                    (
                    (obj as InterfaceBucket).TitleId == TitleId &&
                    (obj as InterfaceBucket).Bucket == Bucket &&
                    (obj as InterfaceBucket).Environment == Environment &&
                    (obj as InterfaceBucket).Interface == Interface &&
                    (obj as InterfaceBucket).Server == Server &&
                    (obj as InterfaceBucket).NextServer == NextServer &&
                    (obj as InterfaceBucket).Info1 == Info1 &&
                    (obj as InterfaceBucket).Info2 == Info2 &&
                    (obj as InterfaceBucket).Info3 == Info3 &&
                    (obj as InterfaceBucket).Info4 == Info4
                    );
            }

            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            return String.Format("Environment[{0}] Interface[{1}] TitleId[0x{2:x}] Bucket[{3}] Server[{4}] NextServer[{5}] " +
                "MigrationStart[{6}] Info1[{7}] Info2[{8}] Info3[{9}] Info4[{10}]",
                Environment, Interface, TitleId, Bucket, Server, NextServer, MigrationStart, Info1, Info2, Info3, Info4);
        }
    }

    public class InterfaceBucketCollection : CollectionBase
    {
        public InterfaceBucket this[int index]
        {
            get { return List[index] as InterfaceBucket; }
            set { List[index] = value; }
        }

        public int Add(InterfaceBucket val)
        {
            return List.Add(val);
        }

        public bool Contains(InterfaceBucket val)
        {
            return List.Contains(val);
        }

        public void Remove(InterfaceBucket val)
        {
            List.Remove(val);
        }
    }

    /// <summary>
    /// This is a wrapper class for talking to the NPDB.
    /// </summary>
    [ComVisible(false)]
    public class Npdb : IDisposable
    {
        protected SqlConnection _conn;
        protected string _serverName;
        protected string _databaseName;

        public Npdb()
        {
        }

        public void ConnectToServer(string serverName)
        {
            IInterfaceInfo interfaceInfo = Config.GetInterface(serverName, Interface.npdb);
            ConnectToServer(serverName, interfaceInfo.DBName);
        }

        public void ConnectToServer(string serverName, string databaseName)
        {
            try
            {
                _serverName = serverName;
                _databaseName = databaseName;
                _conn = new SqlConnection("server="+_serverName+";database="+_databaseName+";Integrated Security=SSPI"); 
                _conn.Open();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        public void ConnectToServer()
        {
            try
            {
                _serverName = Config.NpdbServer;
                _databaseName = Config.NpdbDatabase;
                _conn = new SqlConnection(Config.NpdbConnectionString);
                _conn.Open();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        public SqlCommand CreateCommand()
        {
            return _conn.CreateCommand();
        }

        public void Close()
        {
            // locking on a possibly null object is a bad idea, but instead of trying to fix the entire class
            // I am just protecting us a little more
            if (_conn != null)
            {
                lock (_conn)
                {
                    // m_SqlConnection could be null
                    if (_conn != null && _conn.State != ConnectionState.Closed)
                    {
                        try
                        {
                            _conn.Close();
                        }
                        catch
                        {
                            // do nothing
                        }
                        _conn = null;
                    }
                }
            }
        }

        public ulong AllocatePuids(uint bucket, uint blocksize, BulkUserSetBase userSet)
        {
            return AllocatePuids(bucket, blocksize, userSet, 0);
        }

        public ulong AllocatePuids(uint bucket, uint blocksize, BulkUserSetBase userSet, ulong basePuid)
        {
            lock(_conn)
            {
                // call p_puid_get_next_id
                SqlCommand cmd = new SqlCommand("p_puid_get_next_id", _conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("RETURN_CODE", SqlDbType.SmallInt).Direction = ParameterDirection.ReturnValue;
                cmd.Parameters.Add("@bi_next_id", SqlDbType.BigInt).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("@i_bucket_id", SqlDbType.Int).Value = bucket;
                cmd.Parameters.Add("@i_req_block_size", SqlDbType.Int).Value = blocksize;
                if (basePuid!=0)
                {
                    cmd.Parameters.Add("@bi_base", SqlDbType.BigInt).Value = (long)basePuid;
                }

                SqlDataReader reader = cmd.ExecuteReader();
                reader.Read();
                reader.Close();

                // Not a HRESULT
                int retcode = (int)cmd.Parameters["RETURN_CODE"].Value;
                if(0 != retcode)
                {
                    string msg = "";
                    switch(retcode)
                    {
                        case -1000:
                            msg = "DBCriticalError";
                            break;
                        case -1018:
                            msg = "ErrorBadArgument";
                            break;
                        case -1019:
                            msg = "IDGenTranCountExist";
                            break;
                        case -1020:
                            msg = "IDGenDepleted";
                            break;

                    }
                    throw new Exception("AllocatePuids() sql command failed with retcode: " + retcode + ": " + msg);
                }

                Int64 nextPuid = (Int64)cmd.Parameters["@bi_next_id"].Value;

                if (userSet!=null)
                {
                    Global.RO.Debug("AllocatePuids(): next puid: " + nextPuid.ToString() + ", blocksize: " + blocksize);
                    userSet.Base = (ulong)nextPuid;
                    userSet.Count = blocksize;
                }

                return (ulong)nextPuid;
            }
        }

        /// <summary>
        /// Retrieves all servers that exist for a specified environment and interface.
        /// </summary>
        /// <param name="environment">Environment to query for.</param>
        /// <param name="interface">Interface to query for.</param>
        /// <returns>A Collection of strings, each containing the name of a server exposing the interface.</returns>
        public ServerNames GetServerListByInterface(string environment, string iface)
        {
            ServerNames servers = new ServerNames();
            lock(_conn)
            {
                SqlCommand command = null;

                command = _conn.CreateCommand();
                SqlCommand cmd = new SqlCommand("p_config_get_server_list_by_interface", _conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("RETURN_CODE", SqlDbType.SmallInt).Direction = ParameterDirection.ReturnValue;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = iface;

                SqlDataReader reader = cmd.ExecuteReader();
                try {
                    while (reader.Read())
                    {
                        servers.Add(reader.GetString(reader.GetOrdinal("vc_server")));
                    }
                    
                }                
                finally
                {
                    if (reader != null)
                    {
                        reader.Close();
                    }
                }
            }

            return servers;
        }

        /// <summary>
        /// Retrieves all interface buckets for a specified Title ID
        /// </summary>
        /// <param name="titleId">Title Id</param>
        /// <returns>A collection of InterfaceBucket objects.</returns>
        public InterfaceBucketCollection GetInterfaceBuckets(uint titleId)
        {
            InterfaceBucketCollection buckets = null;

            lock(_conn)
            {
                SqlCommand command = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_interface_buckets WHERE i_title_id=0x" + titleId.ToString("x8");

                buckets = GetInterfaceBuckets(command);
            }

            return buckets == null ? new InterfaceBucketCollection() : buckets;
        }

        /// <summary>
        /// Retrieves interface buckets for a specific Title id in a specific environment.
        /// </summary>
        /// <param name="titleId">Title Id</param>
        /// <param name="environment">Environment name (eg: "testnet")</param>
        /// <returns>A collection of InterfaceBucket objects</returns>
        public InterfaceBucketCollection GetInterfaceBuckets(uint titleId, string environment)
        {
            InterfaceBucketCollection buckets = null;

            lock(_conn)
            {
                SqlCommand command = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_interface_buckets WHERE i_title_id=0x" + titleId.ToString("x8") +
                    " AND vc_environment = '" + environment + "'";

                buckets = GetInterfaceBuckets(command);
            }

            return buckets == null ? new InterfaceBucketCollection() : buckets;
        }

        /// <summary>
        /// Retrieves all interface buckets for a specified environment
        /// </summary>
        /// <param name="environment">Environment name (eg: "testnet")</param>
        /// <returns>A collection of InterfaceBucket objects</returns>
        public InterfaceBucketCollection GetInterfaceBuckets(string environment)
        {
            InterfaceBucketCollection buckets = null;

            lock(_conn)
            {
                SqlCommand command = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_interface_buckets WHERE vc_environment = '" + environment + "'";

                buckets = GetInterfaceBuckets(command);
            }

            return buckets == null ? new InterfaceBucketCollection() : buckets;
        }

        /// <summary>
        /// Retrieves interface buckets based on the environment name and interface
        /// </summary>
        /// <param name="environment">Environment name (eg: "testnet")</param>
        /// <param name="interfaceName">Interface name (eg: "libsvr")</param>
        /// <returns>A collection of InterfaceBucket objects</returns>
        public InterfaceBucketCollection GetInterfaceBuckets(string environment, string interfaceName)
        {
            InterfaceBucketCollection buckets = null;

            lock(_conn)
            {
                SqlCommand command = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_interface_buckets WHERE vc_environment='" + environment +
                    "' AND vc_interface='" + interfaceName + "'";

                buckets = GetInterfaceBuckets(command);
            }

            return buckets == null ? new InterfaceBucketCollection() : buckets;
        }

        /// <summary>
        /// Private method that does the actual work to retrieve the interface buckets based on the given command.
        /// </summary>
        /// <param name="command">An SqlCommand object that defines a query for interface retrieval</param>
        /// <returns>
        /// If successful, a collection of InterfaceBucket objects. NULL if an error occurs or if the given
        /// command produced no results.
        /// </returns>
        private InterfaceBucketCollection GetInterfaceBuckets(SqlCommand command)
        {
            InterfaceBucketCollection buckets = new InterfaceBucketCollection();
            SqlDataReader reader = null;

            if (command == null)
            {
                return null;
            }

            reader = command.ExecuteReader();
            try
            {
                while (reader.Read())
                {
                    InterfaceBucket bucket = new InterfaceBucket();
                    bucket.Environment = reader.GetString(reader.GetOrdinal("vc_environment"));
                    bucket.Interface = reader.GetString(reader.GetOrdinal("vc_interface"));
                    bucket.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                    bucket.Bucket = reader.GetInt32(reader.GetOrdinal("i_bucket"));
                    bucket.Server = reader.GetString(reader.GetOrdinal("vc_server"));
                    bucket.NextServer = reader.GetString(reader.GetOrdinal("vc_next_server"));
                    bucket.MigrationStart = reader.GetDateTime(reader.GetOrdinal("dt_migration_start"));
                    bucket.Info1 = reader.GetString(reader.GetOrdinal("vc_info1"));
                    bucket.Info2 = reader.GetString(reader.GetOrdinal("vc_info2"));
                    bucket.Info3 = reader.GetString(reader.GetOrdinal("vc_info3"));
                    bucket.Info4 = reader.GetString(reader.GetOrdinal("vc_info4"));
                    buckets.Add(bucket);
                }
            }
            finally
            {
                if (reader != null)
                {
                    reader.Close();
                }
            }

            return buckets;
        }

        public object ExecuteScalar(string sql)
        {
            object value = null;

            try 
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                value = ExecuteScalar(command);
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }

            return value;
        }

        public object ExecuteScalar(SqlCommand cmd)
        {
            return cmd.ExecuteScalar();
        }

        public int IssueCommand(string sql)
        {
            int affected = 0;

            try 
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                affected = command.ExecuteNonQuery();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }

            return affected;
        }

        public void ReadData(SqlCommand cmd, out SqlDataReader reader)
        {
            try
            {
                reader = cmd.ExecuteReader();

                if (reader == null)
                {
                    throw new DatabaseException(_conn, "Execute reader failed");
                }
            }
            catch (SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        public void ReadData(string sql, out SqlDataReader reader)
        {
            SqlCommand command = new SqlCommand(sql, _conn);
            ReadData(command, out reader);
        }

        #region IDisposable Members

        void IDisposable.Dispose ()
        {
            Close();
        }

        #endregion
    }

    /// <summary> This is a wrapper class for talking to the NPDB healthchecks. </summary>
    [ComVisible(false)]
    public class NpdbHealthchecks: Npdb
    {
        /// <summary>
        /// Retreive a list of healthcheck URLs for all server and components
        /// </summary>
        /// <returns>A list of healthcheck URLs</returns>
        public List<String> GetServerHealthchecks()
        {
            return GetServerHealthchecks(null, null);
        }

        /// <summary>
        /// Retreive a list of healthcheck URLs for all components on a specific
        /// server
        /// </summary>
        /// <param name="server">The server to check</param>
        /// <returns>A list of healthchek URLs for the given server</returns>
        public List<String> GetServerHealthchecks(String server)
        {
            return GetServerHealthchecks(server, null);
        }

        /// <summary>
        /// Retreive a list of healthcheck URLs for all components on a specific
        /// server
        /// </summary>
        /// <param name="server">The server to check</param>
        /// <param name="component">The component to check</param>
        /// <returns>A list of healthchek URLs for the given server/component</returns>
        public List<String> GetServerHealthchecks(String server, String component)
        {
            List<String> serverHealthcheckUrls = new List<string>();
            String healthcheckUrl;

            lock (_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;

                try
                {
                    command = _conn.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "p_config_get_server_healthchecks";
                    command.Parameters.Add("RETURN_VALUE", SqlDbType.Int).Direction = ParameterDirection.ReturnValue;

                    if (!String.IsNullOrEmpty(server))
                    {
                        command.Parameters.Add("vc_server", SqlDbType.VarChar).Value = server;
                    }

                    if (!String.IsNullOrEmpty(component))
                    {
                        command.Parameters.Add("vc_component", SqlDbType.VarChar).Value = component;
                    }

                    reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        healthcheckUrl = (String)reader["vc_healthcheck_url"];
                        serverHealthcheckUrls.Add(healthcheckUrl);
                    }
                }
                finally
                {
                    if (reader != null && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }

            return serverHealthcheckUrls;
        }
    }

    /// <summary> This is a wrapper for the Npdb class, with static methods that can be directly called to get results. </summary>
    public class StaticNpdb
    {
        public static int ExecuteNonQuery(string query)
        {
            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();
                return npdb.IssueCommand(query);
            }
        }

        public static object ExecuteScalar(string query)
        {
            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();
                return npdb.ExecuteScalar(query);
            }
        }

        public static object ExecuteScalar(SqlCommand cmd)
        {
            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();
                return npdb.ExecuteScalar(cmd);
            }
        }

        public static List<string[]> ExecuteQueryGetMultiple(string commandText)
        {
            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();
                SqlDataReader reader;
                npdb.ReadData(commandText, out reader);

                int columns = reader.FieldCount;

                List<string[]> queryResults = new List<string[]>();
                while (reader.Read())
                {
                    List<string> row = new List<string>();
                    for (int i = 0; i < columns; ++i)
                    {
                        row.Add(reader[i].ToString());
                    }

                    queryResults.Add(row.ToArray());
                }
                reader.Close();

                return queryResults; 
            }
        }
    }
}
