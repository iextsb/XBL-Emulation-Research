/*
 * Copyright (c) 2003 Microsoft Corporation
 *
 * Storage Front-Door (stfd)
 *
 * StorageDomain.cs
 *
 * Domain policy and properties
 *
 * */

using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

using xonline.common.config;
using xonline.common.service;
using xonline.common.mgmt;

// trace area for StorageDomain code
[assembly: XomAreaDefinition(XomAreaName.domTrace)]

namespace xonline.common.protocol
{
    public class StorageDomainConstants
    {
        // domain id constants for the current storage domains
        public const uint _MIN = 0;
        public const uint STATS = 0;
        public const uint TITLE = 1;
        public const uint TUSER = 2;
        public const uint TTEAM = 3;
        public const uint MSG   = 4;
        public const uint XESTATS = 5;
        public const uint GLOBAL = 6;
        public const uint PICS  = 7;
        public const uint VID   = 8;
        public const uint ZPIC  = 9;
        public const uint AVATAR  = 10;
        public const uint _MAX = 10;
    }
    

    public class StorageDomain
    {

        public uint _id;
        public string _name;
        public string _description;
        public string _webstoreApp;

        public StorageDomainPolicy _policy = new StorageDomainPolicy();

        public StorageDomainPolicy Policy
        {
            get { return _policy; }
        }

        public string Name
        {
            get { return _name; }
        }
        public uint Id
        {
            get { return _id; }
        }
        public string WebstoreApp
        {
            get { return _webstoreApp; }
        }

    }

    
    public class StorageDomainList
    {
        private static Hashtable _domainHash = null;                
        public static Hashtable DomainHash
        {
          get 
          { 
                if ( _domainHash == null )
                {
                    LoadFromDb();
                }
              return StorageDomainList._domainHash; 
          }
        }

        private static StorageDomain[] _domainList = null;

        public static StorageDomain GetDomain(string name)
        {
            return (StorageDomain) DomainHash[name];
        }

        public static StorageDomain GetDomain(uint domainId)
        {
            if ( _domainList == null )
            {
                LoadFromDb();
            }

            return (StorageDomain) _domainList[(int)domainId];
        }

       

        protected static void LoadFromDb()
        {
            SqlConnection conn = null;
            SqlCommand cmd = null;
            SqlDataReader rdr = null;

            Hashtable h = new Hashtable();
            string connString = null;

            try
            {
                connString = ConfigUtil.NpdbConnectionString;
                Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "Domain.LoadFromDb: NPDB connection string='" + connString + "'");
            }
            catch (Exception e)
            {
                throw new ExceptionWithEventId(
                    XEvent.Id.COMMON_CONFIG_270,
                    "Domain.LoadFromDb: Failed to retrieve NPDB config data.",
                    e);
            }

            try
            {
                conn = new SqlConnection(connString);
                conn.Open();
                Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "Domain.LoadFromDb: opened connection.");
            }
            catch (Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_DATABASE_ERROR,
                    XEvent.Id.COMMON_CODE_41,
                    "Domain.LoadFromDb: failed to connect to NPDB SQL server: " + ConfigUtil.NpdbConnectionString,
                    e);
            }

            try
            {
                Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "Domain.LoadFromDb: calling CreateCommand");
                cmd = conn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.p_storage_get_domains";

                Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "Domain.LoadFromDb: executing dbo.p_storage_get_domains");
                rdr = cmd.ExecuteReader();
                Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "Domain.LoadFromDb: executed dbo.p_storage_get_domains");

                while ( rdr.Read() )
                {
                    StorageDomain d = new StorageDomain();
                    d._id = (uint) rdr.GetInt32(0);
                    d._name = rdr.GetString(1);
                    d._description = rdr.GetString(2);
                    d._webstoreApp = rdr.GetString(3);
                    d._policy._maxFileSize = (ulong) rdr.GetInt64(4);
                    d._policy._cacheReadFiles = (rdr.GetByte(5) != 0);
                    d._policy._readFileCacheTimeSeconds = rdr.GetInt32(6);
                    d._policy._cacheEnumFiles = (rdr.GetByte(7) != 0);
                    d._policy._enumFileCacheTimeSeconds = rdr.GetInt32(8);
                    d._policy._quotaEnabled = (rdr.GetByte(9) != 0);
                    d._policy._allowOverwrites = (rdr.GetByte(10) != 0);
                    d._policy._allowCrossTitle = (rdr.GetByte(11) != 0);
                    d._policy._allowPreviewVersioning = (rdr.GetByte(12) != 0);
                    d._policy._pathValidationString = rdr.GetString(13);
                    //d._policy._defaultExpiryInDays = rdr.GetInt32(14);
                    if (!rdr.GetSqlInt32(14).IsNull )
                    {
                        d._policy._defaultExpiryInDays = rdr.GetInt32(14);
                    } else 
                    {
                         d._policy._defaultExpiryInDays = Int32.MaxValue;
                    }

                    if ( d._policy._pathValidationString != null && d._policy._pathValidationString.Length > 0 )
                    {
                        d._policy._pathValidationRegex = new Regex(d._policy._pathValidationString, RegexOptions.IgnoreCase|RegexOptions.Compiled);
                    }

                    h.Add(d._name, d);

                    Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL,
                        "StorageDomainList: loaded domain id=" + d._id +
                             ", name=" + d._name +
                             ", webstore app=" + d._webstoreApp +
                             ", description=" + d._description + "\r\n" +
                         "StorageDomainList: Policy for domain " + d._name + "\r\n" +
                             d._policy.ToString());
                }

                rdr.Close();
                rdr = null;

                if ( h.Count == 0)
                {
                    throw new ExceptionWithEventId(XEvent.Id.STFD_MISSING_OR_BAD_CONFIG,
                        "Calling 'p_storage_get_domains' in NPDB returned 0 rows.  Check to ensure the t_storage_domains table is populated correctly." );
                }

                uint maxDomainId = 0;
                foreach (string name in h.Keys)
                {
                    StorageDomain d = (StorageDomain) h[name];
                    if ( d._id > maxDomainId )
                    {
                        maxDomainId = d._id;
                    }
                }

                StorageDomain[] domainList = new StorageDomain[maxDomainId+1];

                foreach (string name in h.Keys)
                {
                    StorageDomain d = (StorageDomain) h[name];
                    domainList[d._id] = d;
                }

                cmd = conn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.p_storage_get_domain_permissions";

                rdr = cmd.ExecuteReader();

                while ( rdr.Read() )
                {
                    uint domainId = (uint) rdr.GetInt32(0);
                    uint operation = (uint) rdr.GetInt32(1);
                    uint allowed = (uint) rdr.GetInt32(2);


                    StorageDomain d = domainList[domainId];
                    if ( d == null )
                    {
                        throw new ExceptionWithEventId(
                            XEvent.Id.COMMON_CONFIG_272,
                            "Calling 'p_storage_get_domain_permissions' in NPDB returned domain id=" + domainId + " which was not found in domain list.  Check to ensure the t_storage_domains and t_storage_domain_permissions tables are populated correctly." );
                    }

                    d._policy._permissions[operation] = allowed;

                    Xom.Trace(XomAreaName.domTrace, LogLevel.L_NORMAL, "StorageDomainList: loaded domain id=" + domainId + ", operation=" + operation + ", allowed=" + allowed);
                }

                rdr.Close();
                rdr = null;

                if ( h.Count == 0)
                {
                    throw new ExceptionWithEventId(XEvent.Id.STFD_MISSING_OR_BAD_CONFIG_1,
                        "Calling 'p_storage_get_domains' in NPDB returned 0 rows.  Check to ensure the t_storage_domains table is populated correctly." );
                }

                _domainHash = h;
                _domainList = domainList;
            }
            catch (Exception e)
            {
                Xom.Trace(XomAreaName.domTrace, LogLevel.L_ERROR, "Domain.LoadFromDb: caught exception: " + e);
                throw;
            }
            finally
            {
                if ( rdr != null )
                {
                    rdr.Close();
                    rdr = null;
                }

                if ( conn != null )
                {
                    conn.Close();
                    conn = null;
                }
            }
        }

        public static void ReloadFromDb()
        {
            _domainHash = null;
            _domainList = null;
        }

        
 
    }


    public class StorageDomainPolicy
    {
        public StorageDomainPolicy()
        {
            _permissions = new uint[ProtocolConstants.maxStorageOperations];
        }

        public ulong  _maxFileSize;
        public bool   _cacheReadFiles;
        public int    _readFileCacheTimeSeconds;
        public bool   _cacheEnumFiles;
        public int    _enumFileCacheTimeSeconds;
        public bool   _quotaEnabled;
        public bool   _allowOverwrites;
        public bool   _allowCrossTitle;
        public bool   _allowPreviewVersioning;
        public string _pathValidationString;
        public Regex  _pathValidationRegex;
        public int    _defaultExpiryInDays;


        [XmlIgnore]
        public uint[] _permissions;

        public ulong MaxFileSize
        {
            get { return _maxFileSize; }
        }
        public bool CacheReadFiles
        {
            get { return _cacheReadFiles; }
        }
        public int ReadFileCacheTimeSeconds
        {
            get { return _readFileCacheTimeSeconds; }
        }
        public bool CacheEnumFiles
        {
            get { return _cacheEnumFiles; }
        }
        public int EnumFileCacheTimeSeconds
        {
            get { return _enumFileCacheTimeSeconds; }
        }
        public bool QuotaEnabled
        {
            get { return _quotaEnabled; }
        }
        public bool AllowOverwrites
        {
            get { return _allowOverwrites; }
        }
        public bool AllowCrossTitle
        {
            get { return _allowCrossTitle; }
        }
        public bool AllowPreviewVersioning
        {
            get { return _allowPreviewVersioning; }
        }
        public string PathValidationString
        {
            get { return _pathValidationString; }
        }
        public Regex PathValidationRegex
        {
            get { return _pathValidationRegex; }
        }
        public int DefaultExpiryInDays
        {
          get { return _defaultExpiryInDays; }
        }

        [XmlIgnore]
        public uint[] Permissions {
            get { return _permissions; }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append("_maxFileSize: " + _maxFileSize + "\n");
            sb.Append("_cacheReadFiles: " + _cacheReadFiles + "\n");
            sb.Append("_readFileCacheTimeSeconds: " + _readFileCacheTimeSeconds + "\n");
            sb.Append("_cacheEnumFiles: " + _cacheEnumFiles + "\n");
            sb.Append("_enumFileCacheTimeSeconds: " + _enumFileCacheTimeSeconds + "\n");
            sb.Append("_quotaEnabled: " + _quotaEnabled + "\n");
            sb.Append("_allowOverwrites: " + _allowOverwrites + "\n");
            sb.Append("_allowCrossTitle: " + _allowCrossTitle + "\n");
            sb.Append("_allowPreviewVersioning: " + _allowPreviewVersioning + "\n");
            sb.Append("_pathValidationString: " + _pathValidationString + "\n");
            sb.Append("_defaultExpiryInDays: " + _defaultExpiryInDays.ToString() + "\n");

            return sb.ToString();
        }
    }
}
