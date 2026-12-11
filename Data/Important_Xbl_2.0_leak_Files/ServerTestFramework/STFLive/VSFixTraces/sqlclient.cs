/*==========================================================================
 *
 *  sqlclient.cs
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using System.Xml;
using STF.common.config;
using STF.common.service;
using STF.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.sqltrace)]

namespace STF.common.sql.sqlclient
{
    public class SqlClient : IDisposable
    {
        private StringBuilder _paramString = new StringBuilder();
        private bool _isFirstParam = true;
        private bool _closeUnderlyingConnection = true;
        private SqlCommand _cmd;


        // Allow initialization for typed interfaces such as NPDB
        public SqlClient(IInterfaceInfo iface)
        {
            Initialize(BuildConnectionString(iface));
        }

        // Allow initialization for typed virtualized interfaces such as CatalogDB
        public SqlClient(IVirtualInterfaceInfo viface)
        {
            Initialize(BuildConnectionString(viface));
        }

        // Assume the interface in question is a singleton, such as NPDB
        public SqlClient(string iface) : this(iface, false)
        {
        }

        // Find the referenced interface or virtualInterface
        public SqlClient(string iface, bool isVirtual)
        {
            if (iface == Interface.npdb)
            {
                // Special case for npdb connections, because it isn't required to
                // load the config from npdb in order to figure out how to talk to npdb
                Initialize(Config.NpdbConnectionString);
            }
            else if (isVirtual)
            {
                IVirtualInterfaceInfo iVirtualInterfaceInfo = null;
                iVirtualInterfaceInfo = Config.GetVirtualInterface(iface);
                Initialize(BuildConnectionString(iVirtualInterfaceInfo));
            }

            else
            {
                IInterfaceInfo iInterfaceInfo = null;
                iInterfaceInfo = Config.GetSingleInterface(iface);
                Initialize(BuildConnectionString(iInterfaceInfo));
            }
        }

        // Lookup based partitioning
        public SqlClient(string iface, uint titleid, uint bucket)
        {
            IBucketServer bucketServer = Config.GetTitleBucketServer(iface, titleid, bucket);

            if (null == bucketServer)
            {
                throw new XRLException(HResult.XONLINE_E_SERVER_CONFIG_ERROR, XEvent.Id.MC_BAD_CONFIG_DATA_5,
                        "SqlClient.SqlClient: BucketServer not found for " + iface.ToString() + " titleid " + titleid + " bucket " + bucket);
            }

            IInterfaceInfo iInterfaceInfo = bucketServer.CurrentServer;

            Initialize(BuildConnectionString(iInterfaceInfo));
        }


        private string Initialize(string cxnStr)
        {
            SqlConnection cxn;

            cxn = new SqlConnection(cxnStr);
            cxn.Open();

            _cmd = new SqlCommand("", cxn);

            // Propagate the timeout value from NPDB to the command
            SqlConnectionStringBuilder  scsb = new SqlConnectionStringBuilder(cxnStr);
            _cmd.CommandTimeout = scsb.ConnectTimeout;

            return cxnStr;
        }

        public string StoredProc
        {
            get { return _cmd.CommandText; }
            set
            {
                _cmd.CommandText = value;
                _cmd.CommandType = CommandType.StoredProcedure;
            }
        }

        public SqlCommand Command
        {
            get { return _cmd; }
            set { _cmd = value; }
        }

        /// <summary>
        /// Wrapper for AddParameter junk.  This version assumes Input parameter type.
        /// </summary>
        /// <param name="name">The name of the parameter</param>
        /// <param name="val">The value of the parameter</param>
        public void AddParameter(string name, string val)
        {
            AddParameter(ParameterDirection.Input, name, val, val.Length);
        }
        public void AddParameter(ParameterDirection pt, string name, string val, int len)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.NVarChar;
            param.Value = val;
            param.Size = len;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "='" + val + "'");
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Wrapper for AddParameter junk.  This version assumes Input parameter type.
        /// </summary>
        /// <param name="name">The name of the parameter</param>
        /// <param name="val">The value of the parameter</param>
        public void AddParameter(string name, byte[] val)
        {
            AddParameter(ParameterDirection.Input, name, val, (val == null ? 0 : val.Length));
        }
        public void AddParameter(ParameterDirection pt, string name, byte[] val, int len)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Binary;
            param.Value = val;
            param.Size = len;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=0x" + ByteConvert.ToString(val));
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }


        }

        /// <summary>
        /// Overloaded method for ints.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, byte val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, byte val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.TinyInt;
            param.Value = val;

            _cmd.Parameters.Add(param);


            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for shorts.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, short val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, short val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.SmallInt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }


        /// <summary>
        /// Overloaded method for ushorts.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, ushort val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, ushort val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.SmallInt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }


        /// <summary>
        /// Overloaded method for ints.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, int val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, int val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Int;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for uints.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, uint val)
        {
            AddParameter(ParameterDirection.Input, name, (int)val);
        }
        public void AddParameter(ParameterDirection pt, string name, uint val)
        {
            AddParameter(pt, name, (int)val);
        }

        /// <summary>
        /// Overloaded method for longs.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, long val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, long val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.BigInt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for ulongs.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, ulong val)
        {
            AddParameter(ParameterDirection.Input, name, (long)val);
        }
        public void AddParameter(ParameterDirection pt, string name, ulong val)
        {
            AddParameter(pt, name, (long)val);
        }

        /// </summary>
        public void AddParameter(string name, DateTime val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, DateTime val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.DateTime;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for Guids.  Unless noted, assumes Input parameter.
        /// </summary>
        /// <param name="name">Name of the parameter.</param>
        /// <param name="val">Value to assign to the parameter.</param>
        public void AddParameter(string name, Guid val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, Guid val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.UniqueIdentifier;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val.ToString());
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Overloaded method for doubles.  Unless noted, assumes Input parameter.
        /// </summary>
        public void AddParameter(string name, double val)
        {
            AddParameter(ParameterDirection.Input, name, val);
        }
        public void AddParameter(ParameterDirection pt, string name, double val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Float;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParameterDirection.Output) _paramString.Append(" output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Overloaded method for DbType'd Objects.  Unless noted, assumes Input parameter.
        /// </summary>
        /// <param name="name">Name of the parameter.</param>
        /// <param name="val">Value to assign to the parameter.</param>
        /// <param name="dbType">The database type of the parameter</param>
        public void AddParameter(string name, object val, DbType dbType)
        {
            AddParameter(ParameterDirection.Input, name, val, dbType);
        }
        public void AddParameter(ParameterDirection pt, string name, object val, DbType dbType)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.DbType = dbType;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val.ToString());
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Add object parameter. Useful if you want to pass a DBNull value for example. I
        /// opted to name this differently from 'AddParameter' to avoid conflicts.
        /// </summary>
        /// <param name="name">Name of the parameter.</param>
        /// <param name="val">Value to assign to the parameter.</param>
        public void AddParameterObject(string name, object val)
        {
            AddParameterObject(ParameterDirection.Input, name, val);
        }
        public void AddParameterObject(ParameterDirection pt, string name, object val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = pt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParameterDirection.ReturnValue)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val.ToString());
                if (pt == ParameterDirection.Output) _paramString.Append(" Output");
                _isFirstParam = false;
            }
        }

        public string GetStringParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE, "No parameter found with the name " + name + "!");
            return (string)(param.Value == DBNull.Value ? null : param.Value);
        }

        public byte[] GetByteArrayParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_1, "No parameter found with the name " + name + "!");
            return (byte[])(param.Value == DBNull.Value ? null : param.Value);
        }

        public byte GetByteParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_2, "No parameter found with the name " + name + "!");
            return (byte)(param.Value == DBNull.Value ? 0 : param.Value);
        }

        public short GetShortParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_3, "No parameter found with the name " + name + "!");
            return (short)(param.Value == DBNull.Value ? 0 : param.Value);
        }

        public int GetIntParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_4, "No parameter found with the name " + name + "!");
            return (int)(param.Value == DBNull.Value ? 0 : param.Value);
        }

        public long GetLongParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_5, "No parameter found with the name " + name + "!");
            return (long)(param.Value == DBNull.Value ? 0 : param.Value);
        }

        public DateTime GetDateParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_6, "No parameter found with the name " + name + "!");
            return (DateTime)(param.Value == DBNull.Value ? null : param.Value);
        }

        public Decimal GetDecimalParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_15, "No parameter found with the name " + name + "!");
            return (Decimal)(param.Value == DBNull.Value ? null : param.Value);
        }

        public Guid GetGuidParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_16, "No parameter found with the name " + name + "!");
            return (Guid)(param.Value == DBNull.Value ? null : param.Value);
        }

        public static byte[] GetBytes(SqlDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);

            // find the number of bytes to be read
            long numBytes = rdr.GetBytes(ordinal, 0, null, 0, 0);

            // allocate the new buffer based on the size
            byte[] b = new byte[numBytes];

            // read the bytes
            rdr.GetBytes(ordinal, 0, b, 0, b.Length);

            return b;
        }

        /// <summary>
        /// Used to Execute the given string on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public SqlDataReader Execute(string cmd)
        {
            _cmd.CommandText = cmd;
            return Execute();
        }


        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public SqlDataReader Execute()
        {
#if !NOCSPP
            Xom.Trace(XomAreaName.sqltrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString());
#endif
            try
            {
                SprocFailure.HandleBehaviorInjection(_cmd.Connection.Database, StoredProc);
                return _cmd.ExecuteReader();
            }
            catch(Exception e)
            {
                string msg = (e is SqlException ? BuildSqlExceptionMessage((SqlException)e) : e.Message);
                msg += "\r\nConnection string: " + _cmd.Connection.ConnectionString;

                throw new XRLException(
                    GetHResult(e), XEvent.Id.SQL_EXECUTE_READER,
                    "Error executing " +  _cmd.CommandText + " " + _paramString.ToString() + "\r\n" + msg, e
                );
            }
        }

        /// <summary>
        /// Used to Execute the property Cmd to which the client is bound with specific CommandBehaviors
        /// </summary>
        /// <remarks>
        /// Specifying CommandBehavior.CloseConnection as one of the passed behaviors will alter the way that the
        /// SqlClient handles its Close() and Dispose() functionality. If CommandBehavior.CloseConnection is specified,
        /// it is expected that the caller is responsible for closing the connection by calling the Close method of the
        /// returned SqlDataReader. This allows for the separation of the code that is performing the query from the code
        /// that is processing the results, allowing the data processing code to close the connection (through SqlDataReader.Close())
        /// when it is done with it. See the code below for an example of how this is used.
        /// </remarks>
        /// <example>
        /// class CultureDataAccess
        /// {
        ///     public static SqlDataReader GetSupportedCultures()
        ///     {
        ///         SqlDataReader reader = null;
        ///         SqlClient client = new SqlClient(iface);
        ///
        ///         using (client)
        ///         {
        ///             client.StoredProc = "p_culture_GetSupportedCultures";
        ///             reader = client.Execute(CommandBehavior.CloseConnection | CommandBehavior.SingleResult);
        ///         }
        ///
        ///         return reader;
        ///     }
        /// }
        ///
        /// class SupportedCultures
        /// {
        ///     public Hashtable Cultures = null;
        ///     private void PopulateCultures()
        ///     {
        ///         Hashtable newCultures = new Hashtable();
        ///
        ///         SqlDataReader reader = CultureDataAccess.GetSupportedCultures();
        ///         using(reader)
        ///         {
        ///             int userLanguageOrdinal = reader.GetOrdinal("UserLanguage");
        ///             int cultureOrdinal = reader.GetOrdinal("CultureName");
        ///
        ///             while (reader.Read())
        ///             {
        ///                 newCultures.Add((string) reader.GetValue(userLanguageOrdinal), (string) reader.GetValue(cultureOrdinal));
        ///             }
        ///         }
        ///         cultures = newCultures;
        ///     }
        /// }
        /// </example>
        /// <param name="behavior">Provides a description of the results of the query and its effect on the database.</param>
        /// <returns>A SqlDataReader containing the results of the query.</returns>
        public SqlDataReader Execute(CommandBehavior behavior)
        {
#if !NOCSPP
            Xom.Trace(XomAreaName.sqltrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString());
#endif
            SqlDataReader reader = null;

            try
            {
                SprocFailure.HandleBehaviorInjection(_cmd.Connection.Database, StoredProc);
                reader = _cmd.ExecuteReader(behavior);
            }
            catch(Exception e)
            {
                string msg = (e is SqlException ? BuildSqlExceptionMessage((SqlException)e) : e.Message);
                msg += "\r\nConnection string: " + _cmd.Connection.ConnectionString;

                throw new XRLException(GetHResult(e),
                    XEvent.Id.SQL_EXECUTE_READER_BEHAVIOR,
                    "Error executing " +  _cmd.CommandText + " " + _paramString.ToString() + "\r\n" + msg, e
                );
            }

            if ((behavior & CommandBehavior.CloseConnection) == CommandBehavior.CloseConnection)
            {
                _closeUnderlyingConnection = false;
            }

            return reader;

        }
        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound, without returning a resultset.
        /// </summary>
        public void ExecuteNonQuery(string cmd)
        {
            _cmd.CommandText = cmd;
            ExecuteNonQuery();
        }

        public void ExecuteNonQuery()
        {
#if DEBUG && !NOCSPP
            Xom.Trace(XomAreaName.sqltrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString() );
#endif
            try
            {
                SprocFailure.HandleBehaviorInjection(_cmd.Connection.Database, StoredProc);
                _cmd.ExecuteNonQuery();
            }
            catch(Exception e)
            {
                string msg = (e is SqlException ? BuildSqlExceptionMessage((SqlException)e) : e.Message);
                msg += "\r\nConnection string: " + _cmd.Connection.ConnectionString;

                throw new XRLException(
                    GetHResult(e), XEvent.Id.SQL_EXECUTE_NON_QUERY,
                    "Error executing " +  _cmd.CommandText + " " + _paramString.ToString() + "\r\n" + msg, e
                );
            }
        }


        public object ExecuteScalar()
        {
#if DEBUG && !NOCSPP
            Xom.Trace(XomAreaName.sqltrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString() );
#endif
            try
            {
                SprocFailure.HandleBehaviorInjection(_cmd.Connection.Database, StoredProc);
                return _cmd.ExecuteScalar();
            }
            catch(Exception e)
            {
                string msg = (e is SqlException ? BuildSqlExceptionMessage((SqlException)e) : e.Message);

                throw new XRLException(
                    GetHResult(e), XEvent.Id.SQL_EXECUTE_SCALAR,
                    "Error executing " +  _cmd.CommandText + " " + _paramString.ToString() + "\r\n" + msg, e
                );
            }
        }

        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public XmlReader ExecuteXmlReader()
        {
#if DEBUG && !NOCSPP
            Xom.Trace(XomAreaName.sqltrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString());
#endif
            try
            {
                SprocFailure.HandleBehaviorInjection(_cmd.Connection.Database, StoredProc);
                return _cmd.ExecuteXmlReader();
            }
            catch(Exception e)
            {
                string msg = (e is SqlException ? BuildSqlExceptionMessage((SqlException)e) : e.Message);
                msg += "\r\nConnection string: " + _cmd.Connection.ConnectionString;

                throw new XRLException(
                    GetHResult(e), XEvent.Id.SQL_EXECUTE_READER,
                    "Error executing " +  _cmd.CommandText + " " + _paramString.ToString() + "\r\n" + msg, e
                );
            }
        }



        public void BeginTransaction()
        {
            if (_cmd.Transaction != null)
            {
                throw new XRLException(
                    HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_74,
                    "Attempted to create a transaction when one is already pending!"
                );
            }

            _cmd.Transaction = _cmd.Connection.BeginTransaction();
        }

        public void CommitTransaction()
        {
            if (_cmd.Transaction == null)
            {
                throw new XRLException(
                    HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_75,
                    "Attempting to commit a non-existent transaction!"
                );
            }

            _cmd.Transaction.Commit();
            _cmd.Transaction = null;
        }

        public void RollbackTransaction()
        {
            if (_cmd.Transaction == null)
            {
                throw new XRLException(
                    HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_76,
                    "Attempting to roll back a non-existent transaction!"
                );
            }

            _cmd.Transaction.Rollback();
            _cmd.Transaction = null;
        }


        public void ClearParameters()
        {
            _paramString = new StringBuilder();
            _cmd.Parameters.Clear();
        }


        public void Close()
        {
            if (_closeUnderlyingConnection)
            {
                _cmd.Connection.Close();
            }
        }

        public void Dispose()
        {
            if (_closeUnderlyingConnection)
            {
                _cmd.Connection.Dispose();
            }
        }



        private string BuildConnectionString(IInterfaceInfo iInterfaceInfo)
        {
            if (null == iInterfaceInfo)
            {
                throw new XRLException(HResult.XONLINE_E_SERVER_CONFIG_ERROR, XEvent.Id.MC_BAD_CONFIG_DATA_6,
                        "SqlClient.BuildConnectionString: Interface provided is null!");
            }

            string connectString;

            try
            {
                connectString = iInterfaceInfo.SqlConnectionString;
            }
            catch (Exception ex)
            {
                throw new XRLException(HResult.XONLINE_E_SERVER_CONFIG_ERROR, XEvent.Id.MC_BAD_CONFIG_DATA_7,
                    "SqlClient.BuildConnectionString: Can't get connection string", ex);
            }

            return connectString;
        }

        private string BuildConnectionString(IVirtualInterfaceInfo viInterfaceInfo)
        {
            if (null == viInterfaceInfo)
            {
                throw new XRLException(HResult.XONLINE_E_SERVER_CONFIG_ERROR, XEvent.Id.MC_BAD_CONFIG_DATA_6,
                        "SqlClient.BuildConnectionString: VirtualInterface provided is null!");
            }

            string connectString;

            try
            {
                connectString = viInterfaceInfo.SqlConnectionString;
            }
            catch (Exception ex)
            {
                throw new XRLException(HResult.XONLINE_E_SERVER_CONFIG_ERROR, XEvent.Id.MC_BAD_CONFIG_DATA_7,
                    "SqlClient.BuildConnectionString: Can't get connection string", ex);
            }

            return connectString;
        }


        private static string BuildSqlExceptionMessage(SqlException e)
        {
            StringBuilder bldr = new StringBuilder();
            bldr.Append(e.Message + "\r\n\r\n");

            foreach (SqlError serr in e.Errors)
            {
                bldr.Append(serr.ToString() + "\r\n");
            }

            return bldr.ToString();
        }

        public static HResult GetHResult(Exception e)
        {
            if (e is SqlException)
            {
                // to lower up front to ease comparisons
                string message = e.Message.ToLower();

                if (message.Contains("timeout"))
                    return HResult.XONLINE_E_DATABASE_TIMEOUT;
                else if (message.Contains("deadlock"))
                    return HResult.XONLINE_E_DATABASE_DEADLOCK;
                else if (message.Contains("primary key constraint") || message.Contains("unique key constraint"))
                    return HResult.XONLINE_E_DATABASE_DUPLICATE_KEY;
                else if (message.Contains("reference constraint") || message.Contains("foreign key constraint")) {
                    return HResult.XONLINE_E_DATABASE_FOREIGN_KEY_VIOLATION;
                }
            }

            return HResult.XONLINE_E_DATABASE_EXECUTE_ERROR;
        }
    }
}
