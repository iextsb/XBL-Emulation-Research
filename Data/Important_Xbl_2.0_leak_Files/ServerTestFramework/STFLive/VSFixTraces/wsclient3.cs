/*==========================================================================
 *
 *  wsclient3.cs
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Text;
using System.Xml;

using Microsoft.Webstore.MetaData;
using Microsoft.Webstore.WstClient;

using STF.common.mgmt;
using STF.common.service;
using STF.common.sql.sqlclient;

#if !NOCSPP
[assembly: XomAreaDefinition(XomAreaName.wsttrace)]
#endif

namespace STF.common.sql.webstore
{
    /// <summary>
    /// The WSTCommandType that determines how the command will be executed.
    ///
    /// Explained as follows:
    ///
    /// WRITEONLY_COMMANDTYPE       -   Use only Write database for the execution.
    /// READTHENWRITE_COMMANDTYPE   -   First use Read database for the execution and, if fail over, use Write database.
    /// READONLY_COMMANDTYPE        -   Use only Read database for the execution.
    /// WRITETHENREAD_COMMANDTYPE   -   First use Write database for the execution and, if fail over, use Read database.
    /// READORWRITE_COMMANDTYPE     -   Use any database (write or read) in the partition and, if fail over, use any other available database.
    ///                                 This balances database access equally.
    /// </summary>
    public enum CmdType : int
    {
        WRITEONLY_COMMANDTYPE       = WstFailoverMode.PrimaryOnly,
        READTHENWRITE_COMMANDTYPE   = WstFailoverMode.SecondaryThenPrimary,
        READONLY_COMMANDTYPE        = WstFailoverMode.SecondaryOnly,
        WRITETHENREAD_COMMANDTYPE   = WstFailoverMode.PrimaryThenSecondary,
        READORWRITE_COMMANDTYPE     = WstFailoverMode.PrimaryOrSecondary,
        WRITE_DEFAULT               = WstFailoverMode.DefaultWrite,
    }

    public enum ParamType : int
    {
        INPUT   = ParameterDirection.Input,
        OUTPUT  = ParameterDirection.Output,
        RETVAL  = ParameterDirection.ReturnValue,
        INOUT   = ParameterDirection.InputOutput
    }


    /// <summary>
    /// WsClient is a thin wrapper around the webstore and SqlClient
    /// classes.   It serves a few functions:
    ///   - according to webstore docs, at least one WstCommand should
    ///     be kept in memory at all times, to track initialization data.
    ///     this class holds one instance for each app used.
    ///   - default values are given in leiu of DbNull (null for strings
    ///     and datetimes, 0 for numeric values).   This saves the consumer
    ///     from having to check IsDbNull any time a column is accessed, and
    ///     the errors resulting from it if they dont check.
    ///   - exceptions thrown as a result of one of the Execute*() functions
    ///     include the stored proc and param values used in the call.
    ///   - stord proc and param values are also show in XomTrace statements.
    ///   - interface is fairly close to WSClient used for 2.1, so transition
    ///     pain from one to another should be minimal.
    /// </summary>
    ///

    public class WSClient : IDisposable
    {
        /// <summary>
        /// for testing only, never use it in server code
        /// </summary>
        public static string SiteName = String.Empty;

        // special values for Partition property
        //
        public const int ANY_PARTITION = -2;
        public const int ALL_PARTITIONS = -1;


        private WstConnection       _cxn        = null;
        private WstCommand          _cmd        = null;
        private WstTransaction      _txn        = null;
        WebstoreDeployment           _dep        = null;
        private int                 _txnNestLevel = 0;
        private bool                _isFirstParam = true;
        private CmdType             _mode = CmdType.WRITE_DEFAULT;
        private string              _simpleDbName = String.Empty;


        private StringBuilder       _paramString      = new StringBuilder();





        // uses CmdType for backwards compat.
        public WSClient(string  applicationName, CmdType cmdType) : this(applicationName, (WstFailoverMode)cmdType) {}

        public WSClient(string applicationName, WstFailoverMode failoverMode)
        {
            _simpleDbName = applicationName;

            // for testing only. In server code the SiteName should be always empty
            applicationName = SiteName + applicationName;

            _cxn = new WstConnection(applicationName);
            _cxn.Open();

            _cmd = _cxn.CreateCommand();
            _cmd.CommandType = CommandType.StoredProcedure;
            _cmd.WstFailoverMode = failoverMode;

            _dep = GetWebStoreDeployment(applicationName);

            _mode = (CmdType)failoverMode;
        }

        public WstCommand Command
        {
            get { return _cmd; }
        }

        public int SetHashVal(int val)
        {
            if(null != _txn)
            {
                throw new XRLException(HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_182, "Transaction in progress. Cannot change hash value!");
            }

            _cmd.Partition  = WstHash.GetHash(val, _dep.Partitions.Count);

            return _cmd.Partition;
        }

        public int SetHashVal(long val)
        {
            if(null != _txn)
            {
                throw new XRLException(HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_183, "Transaction in progress. Cannot change  hash value!");
            }

            _cmd.Partition = WstHash.GetHash(val, _dep.Partitions.Count);
            return _cmd.Partition;
        }

        public int SetHashVal(ulong val)
        {
            return SetHashVal((long)val);
        }

        public int SetHashVal(Puid val)
        {
            return SetHashVal((long) val);
        }

        public int SetHashVal(string val)
        {
            if(null != _txn)
            {
                throw new XRLException(HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_184, "Transaction in progress. Cannot change  hash value!");
            }

            // NOTE: hashing on string is forced to be case-insensitive!
            _cmd.Partition = WstHash.GetHash(val.ToLower(), _dep.Partitions.Count);
            return _cmd.Partition;
        }

        public int SetHashVal(Guid val)
        {
            _cmd.Partition = WstHash.GetHash(val, _dep.Partitions.Count);
            return _cmd.Partition;
        }

        public int CalcPartition( string val )
        {
            return WstHash.GetHash(val.ToLower(), _dep.Partitions.Count);
        }

        public int CalcPartition(int val)
        {
            return WstHash.GetHash(val, _dep.Partitions.Count);
        }

        public int CalcPartition(long val)
        {
            return WstHash.GetHash(val, _dep.Partitions.Count);
        }

        public int CalcPartition(ulong val)
        {
            return CalcPartition((long)val);
        }

        public int CalcPartition(Guid val)
        {
            return WstHash.GetHash(val, _dep.Partitions.Count);
        }

        public int GetPhysicalPartition(int logicalPartition)
        {
            return _cxn.GetSqlPartition(logicalPartition);
        }

        public int Partition
        {
            get { return _cmd.Partition; }
            set
            {
                if(null != _txn)
                {
                    throw new XRLException(HResult.XONLINE_E_DATABASE_TRANSACTION_ERROR, XEvent.Id.COMMON_CODE_185, "Transaction in progress. Cannot change  hash value!");
                }
                _cmd.Partition = value;
            }
        }

        public int PhysicalPartition
        {
            get { return (_cmd.PartitionType == WstPartitionType.Physical ? _cmd.Partition : _cmd.LastPartitionExecuted); }
            set
            {
                _cmd.PartitionType = WstPartitionType.Physical;
                _cmd.Partition = value;
            }
        }


        public WstPartitionType PartitionType
        {
            get { return _cmd.PartitionType; }
            set { _cmd.PartitionType = value; }
        }

        public int PhysicalPartitions
        {
            get { return _cxn.SqlPartitions.Count; }
        }

        public int LogicalPartitions
        {
            get { return _dep.Partitions.Count; }
        }

        public SqlParameterCollection Parameters {
            get { return _cmd.Parameters; }
        }

        /// <summary>
        /// Wrapper for AddParameter junk.  This version assumes INPUT parameter type.
        /// </summary>
        /// <param name="name">The name of the parameter</param>
        /// <param name="val">The value of the parameter</param>
        public void AddParameter(string name, Guid val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, Guid val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.UniqueIdentifier;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "='" + val.ToString() + "'");
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Wrapper for AddParameter junk.  This version assumes INPUT parameter type.
        /// </summary>
        /// <param name="name">The name of the parameter</param>
        /// <param name="val">The value of the parameter</param>
        public void AddParameter(string name, string val)
        {
            AddParameter(ParamType.INPUT, name, val, val.Length);
        }
        public void AddParameter(ParamType pt, string name, string val)
        {
            AddParameter(pt,name,val,val.Length);
        }
        public void AddParameter(ParamType pt, string name, string val, int len)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.NVarChar;
            param.Value = val;
            param.Size = len;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "='" + val + "'");
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Wrapper for AddParameter junk.  This version assumes INPUT parameter type.
        /// </summary>
        /// <param name="name">The name of the parameter</param>
        /// <param name="val">The value of the parameter</param>
        public void AddParameter(string name, byte[] val)
        {
            // The old wsclient wrapper would insert a single byte of 0 if the
            // given byte array was null.  Emulate that behavior here.
            // (use the full param list if you want to actually specify null)
            if ( val == null )
            {
                val = new byte[]{0x0};
            }
            AddParameter(ParamType.INPUT, name, val, (val == null ? 0 : val.Length));
        }
        public void AddParameter(ParamType pt, string name, byte[] val, int len)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Binary;
            param.Value = val;
            param.Size = len;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=0x" + ByteConvert.ToString(val));
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }


        }

        /// <summary>
        /// Overloaded method for ints.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, byte val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, byte val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.TinyInt;
            param.Value = val;

            _cmd.Parameters.Add(param);


            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for shorts.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, short val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, short val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.SmallInt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }


        /// <summary>
        /// Overloaded method for ushorts.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, ushort val)
        {
            AddParameter(ParamType.INPUT, name, (short)val);
        }
        public void AddParameter(ParamType pt, string name, ushort val)
        {
            AddParameter(pt, name, (short)val);
        }


        /// <summary>
        /// Overloaded method for ints.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, int val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, int val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Int;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for uints.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, uint val)
        {
            AddParameter(ParamType.INPUT, name, (int)val);
        }
        public void AddParameter(ParamType pt, string name, uint val)
        {
            AddParameter(pt, name, (int)val);
        }

        /// <summary>
        /// Overloaded method for longs.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, long val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, long val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.BigInt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for ulongs.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, ulong val)
        {
            AddParameter(ParamType.INPUT, name, (long)val);
        }
        public void AddParameter(ParamType pt, string name, ulong val)
        {
            AddParameter(pt, name, (long)val);
        }

        /// <summary>
        /// Overloaded method for doubles.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, double val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, double val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Float;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Overloaded method for decimal.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, decimal val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }

        public void AddParameter(ParamType pt, string name, decimal val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Decimal;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }

        }

        /// <summary>
        /// Overloaded method for DateTimes.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, DateTime val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, DateTime val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.DateTime;

            // force value within range of SqlDateTime
            val = (val < (DateTime)SqlDateTime.MinValue) ? (DateTime)SqlDateTime.MinValue : val;
            val = (val > (DateTime)SqlDateTime.MaxValue) ? (DateTime)SqlDateTime.MaxValue : val;

            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Overloaded method for XmlNode.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, XmlNode val)
        {
            AddParameter(ParamType.INPUT, name, val);
        }
        public void AddParameter(ParamType pt, string name, XmlNode val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.SqlDbType = SqlDbType.Xml;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
                _isFirstParam = false;
            }
        }

        /// <summary>
        /// Overloaded method for DataTable.  Always an INPUT parameter
        /// </summary>
        public void AddParameter(string name, string typeName, DataTable val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)ParamType.INPUT;
            param.SqlDbType = SqlDbType.Structured;
            param.TypeName = typeName;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (!_isFirstParam)
            {
                _paramString.Append(", ");
            }
            _paramString.Append(name + "=" + val);
            _isFirstParam = false;
        }

        /// <summary>
        /// Overloaded method for DbType'd Objects.  Unless noted, assumes INPUT parameter.
        /// </summary>
        public void AddParameter(string name, object val, DbType dbType)
        {
            AddParameter(ParamType.INPUT, name, val, dbType);
        }
        public void AddParameter(ParamType pt, string name, object val, DbType dbType)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.DbType = dbType;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val);
                if (pt == ParamType.OUTPUT) _paramString.Append(" output");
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
            AddParameterObject(ParamType.INPUT, name, val);
        }
        public void AddParameterObject(ParamType pt, string name, object val)
        {
            SqlParameter param = new SqlParameter();
            param.ParameterName = name;
            param.Direction = (ParameterDirection)pt;
            param.Value = val;

            _cmd.Parameters.Add(param);

            if (pt != ParamType.RETVAL)
            {
                if (!_isFirstParam) _paramString.Append(", ");
                _paramString.Append(name + "=" + val.ToString());
                if (pt == ParamType.OUTPUT) _paramString.Append(" Output");
                _isFirstParam = false;
            }
        }

        public string GetStringParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_7, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (string) null : (string) param.Value);
        }

        public byte[] GetByteArrayParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_8, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (byte[])null : (byte[])param.Value);
        }

        public byte GetByteParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_9, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (byte) 0 : (byte) param.Value);
        }

        public short GetShortParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_10, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (short) 0 : (short) param.Value);
        }

        public int GetIntParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_11, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (int) 0 : (int)param.Value);
        }

        public long GetLongParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_12, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (long) 0 : (long) param.Value);
        }

        public double GetDoubleParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_13, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? (double) 0.0 : (double) param.Value);
        }

        public Guid GetGuidParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_13, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? Guid.Empty : (Guid)param.Value);
        }

        /// <summary>
        /// If the OUTPUT parameter is null, DateTime.MinValue is returned.
        /// Use IsNullParameter to determine if the DateTime parameter is
        /// actually null.
        /// </summary>
        public DateTime GetDateParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.MC_BAD_CODE_14, "No parameter found with the name " + name + "!");
            return (Convert.IsDBNull(param.Value) ? DateTime.MinValue : (DateTime) param.Value);
        }

        /// <summary>
        /// Used to determine if an OUTPUT parameter is null.
        /// </summary>
        public bool IsNullParameter(string name)
        {
            SqlParameter param = _cmd.Parameters[name];
            if (param == null) throw new XRLException(HResult.XONLINE_E_DATABASE_PARAMETER_NOT_FOUND, XEvent.Id.COMMON_CODE_85, "No parameter found with the name " + name + "!");
            return Convert.IsDBNull(param.Value);
        }

        public static bool IsDBNull(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.IsDBNull(ordinal);
        }

        public static long GetInt64(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.GetInt64(ordinal);
        }

        public static ulong GetUInt64(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return (ulong) rdr.GetInt64(ordinal);
        }

        public static int GetInt32(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.GetInt32(ordinal);
        }

        public static int? GetNullableInt32(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;
            return rdr.GetInt32(ordinal);
        }

        public static uint GetUInt32(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return (uint) rdr.GetInt32(ordinal);
        }

        public static short GetInt16(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.GetInt16(ordinal);
        }

        public static int? GetNullableInt16(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;
            return rdr.GetInt16(ordinal);
        }

        public static ushort GetUInt16(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return (ushort) rdr.GetInt16(ordinal);
        }

        public static byte GetByte(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.GetByte(ordinal);
        }

        public static byte[] GetBytes(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return GetBytes(rdr, ordinal);
        }

        public static byte[] GetNullableBytes(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;
            return GetBytes(rdr, ordinal);
        }

        private static byte[] GetBytes(WstDataReader rdr, int ordinal)
        {
            // find the number of bytes to be read
            long numBytes = rdr.GetBytes(ordinal, 0, null, 0, 0);

            // allocate the new buffer based on the size
            byte[] b = new byte[numBytes];

            // read the bytes
            rdr.GetBytes(ordinal, 0, b, 0, b.Length);

            return b;
        }

        public static string GetString(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.GetString(ordinal);
        }

        public static string GetNullableString(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;
            return rdr.GetString(ordinal);
        }

        public static DateTime GetDateTime(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.IsDBNull(ordinal) ? DateTime.MinValue : rdr.GetDateTime(ordinal);
        }

        public static DateTime? GetNullableDateTime(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;
            return rdr.GetDateTime(ordinal);
        }

        public static XmlNode GetXml(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);

            XmlDocument document = new XmlDocument();
            document.LoadXml(rdr.GetString(ordinal));
            return document.FirstChild;
        }

        public static XmlNode GetNullableXml(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            if (rdr.IsDBNull(ordinal)) return null;

            XmlDocument document = new XmlDocument();
            document.LoadXml(rdr.GetString(ordinal));
            return document.FirstChild;
        }

        public static Guid GetGuid(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.IsDBNull(ordinal) ? Guid.Empty : rdr.GetSqlGuid(ordinal).Value;
        }

        public static bool GetBoolean(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return rdr.IsDBNull(ordinal) ? false : rdr.GetBoolean(ordinal);
        }

        public static Puid GetPuid(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return (Puid) rdr.GetInt64(ordinal);
        }

        public static HResult GetHResult(WstDataReader rdr, string columnName)
        {
            int ordinal = rdr.GetOrdinal(columnName);
            return (HResult) (uint) rdr.GetInt32(ordinal);
        }

        public static int GetHashPartition(byte[] val, string wstApp)
        {
            return WstHash.GetHash(BitConverter.ToInt64(val, 0), GetPartitionCount(wstApp));
        }

        public static int GetHashPartition(string val, string wstApp)
        {
            return WstHash.GetHash(val.ToLower(), GetPartitionCount(wstApp));
        }

        public static int GetHashPartition(ulong val, string wstApp)
        {
            return GetHashPartition((long)val, wstApp);
        }

        public static int GetHashPartition(long val, string wstApp)
        {
            return WstHash.GetHash(val, GetPartitionCount(wstApp));
        }

        public static int GetPartitionCount(string wstApp)
        {
           WebstoreDeployment dep = GetWebStoreDeployment(wstApp);
           return dep.Partitions.Count;
        }

        public static int GetPhysicalPartitionCount(string wstApp)
        {
           WebstoreDeployment dep = GetWebStoreDeployment(wstApp);
           return dep.SQLFailSafeSets.Count;
        }

        public static WebstoreDeployment GetWebStoreDeployment(string applicationName)
        {
            WebstoreDeployment dep = null;

            string szSiteName = null;
            string szApplicationNameOnly = applicationName;
            string [] arrSiteAndApplication = applicationName.Split(new Char [] {'\\'});

            if (arrSiteAndApplication.Length > 1)
            {
                szSiteName = arrSiteAndApplication[0];
                szApplicationNameOnly = arrSiteAndApplication[1];
            }

            if (null != szSiteName && null != WebstoreMetaData.Instance.Sites[szSiteName])
            {
                dep = WebstoreMetaData.Instance.Sites[szSiteName].Deployments[szApplicationNameOnly];
            }
            else
            {
                dep = WebstoreMetaData.Instance.DefaultConfig.Deployments[szApplicationNameOnly];
            }

            return dep;
        }

        public static IEnumerable<int> GetPhysicalPartitions(string applicationName)
        {
            WebstoreDeployment wstDep = GetWebStoreDeployment(applicationName);
            foreach (WebstoreSQLFss sqlFss in wstDep.SQLFailSafeSets)
            {
                if ( sqlFss.Status == WebstoreFssStatus.NotDeployed )
                    continue;

                yield return sqlFss.FssId;
            }
        }

        public string GetCallSignature()
        {
            return StoredProc + " " + _paramString.ToString();
        }

        public void ClearParameters()
        {
            _isFirstParam = true;
            _cmd        = _cxn.CreateCommand();
            _cmd.WstFailoverMode = (WstFailoverMode)_mode;
            _paramString = new StringBuilder("");
        }

        /// <summary>
        /// The string SQL command to be executed.  In OLE DB this looks something
        /// like this: "{ call p_MySproc(?, ?) }".
        /// </summary>
        public string CommandText
        {
            get { return _cmd.CommandText; }
            set { _cmd.CommandText = value; }
        }


        /// <summary>
        /// The stored proc to be executed.
        /// </summary>
        public string StoredProc
        {
            get { return CommandText; }
            set { _cmd.CommandType = CommandType.StoredProcedure;  CommandText = value; }
        }

        /// <summary>
        /// The sql statement to be executed.
        /// </summary>
        public string CommandSql
        {
            get { return CommandText; }
            set { _cmd.CommandType = CommandType.Text;  CommandText = value; }
        }

        /// <summary>
        /// Used to start a transaction.
        /// </summary>
        public void BeginTransaction()
        {
            if(null != _txn || _txnNestLevel > 0)
            {
                throw new Exception("Transaction already started!");
            }

            _txn = _cxn.BeginTransaction();
            _txnNestLevel++;
        }

        /// <summary>
        /// Used to commit a transaction.
        /// </summary>
        public void CommitTransaction()
        {
            if(null == _txn)
            {
                throw new Exception("No transaction started!");
            }

            _txn.Commit();
            _txnNestLevel--;
            if (0 != _txnNestLevel)
            {
                throw new Exception("Transaction count should be 0!");
            }
            _txn = null;
        }

        /// <summary>
        /// Used to rollback a transaction.
        /// </summary>
        public void RollbackTransaction()
        {
            if(null == _txn)
            {
                throw new Exception("No transaction started!");
            }

            _txn.Rollback();
            _txnNestLevel--;
            if (0 != _txnNestLevel)
            {
                throw new Exception("Transaction count should be 0!");
            }
            _txn = null;
        }

        /// <summary>
        /// Used to Execute the given string on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public WstDataReader Execute(string cmd)
        {
            _cmd.CommandText = cmd;
            if (_txn != null)
            {
                _cmd.Transaction = _txn;
            }
            return Execute();
        }


        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public WstDataReader Execute()
        {
#if !NOCSPP
            Xom.Trace(XomAreaName.wsttrace, LogLevel.L_LOW, "Executing " + StoredProc + " " + _paramString.ToString());
#endif
            if (_txn != null)
            {
                _cmd.Transaction = _txn;
            }

            try {
                SprocFailure.HandleBehaviorInjection(_simpleDbName, StoredProc);
                return _cmd.ExecuteReader();
            }

            catch (Exception e) {
                HResult hr = SqlClient.GetHResult(e);

                throw new XRLException(
                    hr, GetEventId(hr), e,
                    "Error executing {0}\r\nParameters {1}", CommandText, _paramString.ToString()
                );
            }
        }


        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound, without returning a resultset.
        /// </summary>
        public int ExecuteNonQuery(string cmd)
        {
            this.CommandText = cmd;
            return this.ExecuteNonQuery();
        }

        public int ExecuteNonQuery()
        {
#if DEBUG && !NOCSPP
            Xom.Trace(XomAreaName.wsttrace, LogLevel.L_LOW, "Executing " + StoredProc + " " + _paramString.ToString() );
#endif
            try
            {
                if (_txn != null)
                {
                    _cmd.Transaction = _txn;
                }
                SprocFailure.HandleBehaviorInjection(_simpleDbName, StoredProc);
                return _cmd.ExecuteNonQuery();
            }
            catch (Exception e)
            {
                HResult hr = SqlClient.GetHResult(e);

                throw new XRLException(
                    hr, GetEventId(hr), e,
                    "Error executing {0}\r\nParameters {1}", CommandText, _paramString.ToString()
                );
            }
        }


        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound, returning the first column of the first row
        /// </summary>
        public object ExecuteScalar(string cmd)
        {
            this.CommandText = cmd;
            return this.ExecuteScalar();
        }

        public object ExecuteScalar()
        {
#if !NOCSPP
            Xom.Trace(XomAreaName.wsttrace, LogLevel.L_LOW, "Executing " + StoredProc + " " + _paramString.ToString());
#endif
            if (_txn != null)
            {
                _cmd.Transaction = _txn;
            }

            try {
                SprocFailure.HandleBehaviorInjection(_simpleDbName, StoredProc);
                return _cmd.ExecuteScalar();
            }
            catch (Exception e) {
                HResult hr = SqlClient.GetHResult(e);

                throw new XRLException(
                    hr, GetEventId(hr), e,
                    "Error executing {0}\r\nParameters {1}", CommandText, _paramString.ToString()
                );
            }
        }

        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound, without returning a resultset.
        /// </summary>
        public XmlReader ExecuteXmlReader(string cmd)
        {
            this.CommandText = cmd;
            return this.ExecuteXmlReader();
        }

        /// <summary>
        /// Used to Execute the property Cmd on the WebStore hash bucket
        /// to which the client is bound.
        /// </summary>
        public XmlReader ExecuteXmlReader()
        {
#if !NOCSPP
            Xom.Trace(XomAreaName.wsttrace, LogLevel.L_LOW, "Executing " + _cmd.CommandText + " " + _paramString.ToString());
#endif
            if (_txn != null)
            {
                _cmd.Transaction = _txn;
            }

            try {
                SprocFailure.HandleBehaviorInjection(_simpleDbName, StoredProc);
                return _cmd.ExecuteXmlReader();
            }
            catch (Exception e) {
                HResult hr = SqlClient.GetHResult(e);

                throw new XRLException(
                    hr, GetEventId(hr), e,
                    "Error executing {0}\r\nParameters {1}", CommandText, _paramString.ToString()
                );
            }
        }

        private XEvent.Id GetEventId(HResult hr)
        {
            switch (hr)
            {
                case HResult.XONLINE_E_DATABASE_TIMEOUT  :
                    return XEvent.Id.WEBSTORE_EXECUTE_TIMEOUT_ERROR;
                case HResult.XONLINE_E_DATABASE_DEADLOCK :
                    return XEvent.Id.WEBSTORE_EXECUTE_DEADLOCK_ERROR;

                default:
                    return XEvent.Id.WEBSTORE_EXECUTE_ERROR;
            }
        }

        public void Close()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_cmd != null) _cmd.Dispose();
            if (_cxn != null) _cxn.Dispose();
        }
    }
}
