using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Xml;
using System.Globalization;
using Microsoft.Win32;

namespace STF.common.config
{
    // Since it is no longer possible for the config code to reference Xom explicitly,
    // Add the code to perform XomLogging via a delegate.  All of the code that performs
    // Logging in config should now go through the event delegate, which in xonline
    // builds should point to Xom.NtEvent

    public delegate void LogEventHandler(uint eventId, string message, string componentName);

    // No explicit initialization is required by the component
    // to get configuration information. The current environment name, siteid, server name,
    // and component name are detected automatically by the class. The current
    // component name is set to the current assembly name for C# components. Non-C#
    // components or C# components that need or want to specify a different component name
    // (e.g. shared code) may use one of the GetSetting overrides.
    [ComVisible(false)]
    public partial class ConfigInstance : ConfigEventLogger
    {
        public event LogEventHandler HandleLogEvent;

        public interface IConfigurationOverride
        {
            string GetInjectedNpdbValue(string setting, string value);
        }

        /// <summary>
        /// This class encapsulates all NPDB discovery logic.  This logic was moved out of
        /// the Config class on 5/8/2008 so that very restricted locking could occur
        /// on the setting of _npdbServer and _npdbDatabase via lock(this), rather than
        /// piggy-backing on _rwLock in the Config class.
        /// </summary>
        private class NpdbInfo
        {
            private readonly ConfigInstance _configInstance;
            private string _npdbServer;
            private string _npdbDatabase;

            public NpdbInfo(ConfigInstance instance, string npdbServer, string npdbDatabase)
            {
                _configInstance = instance;
                _npdbServer = npdbServer;
                _npdbDatabase = npdbDatabase;
            }

            public string NpdbServer
            {
                get
                {
                    string capturedErrors = "";

                    if (_npdbServer != null)
                    {
                        // we've already figured out where NPDB lives, so return it
                        return _npdbServer;
                    }

                    lock (this)
                    {
                        if (_npdbServer != null)
                        {
                            // we've already figured out where NPDB lives, so return it
                            return _npdbServer;
                        }

                        // 1st precedence is to use the server specified in the XBL_CONFIG_SERVER environment variable
                        string serverEnvSetting = System.Environment.GetEnvironmentVariable(_xblConfigServerEnvVarName);
                        if (serverEnvSetting != null)
                        {
                            _npdbServer = serverEnvSetting;

                            _configInstance.LogNtEvent(
                                ConfigEvent.Id.COMMON_INFO_9,
                                "Using NPDB server specified in '" + _xblConfigServerEnvVarName + 
                                "' environment variable, value: " + _npdbServer
                            );

                            return _npdbServer;
                        }

                        // 2nd precedence is to use the server specified in the Server value in the registry key:
                        // \HKLM\Software\Microsoft\XboxLive\CommonConfig
                        RegistryKey commonConfig = Registry.LocalMachine.OpenSubKey(_CommonConfigRegKeyPath);
                        if (commonConfig != null)
                        {
                            object o = commonConfig.GetValue(_ServerRegValueName);

                            if (o != null)
                            {
                                // we should be able to cast this to a string, but we don't want to
                                // completely fail if the cast is bad
                                try
                                {
                                    string temp = (string) o;

                                    _npdbServer = temp;

                                    _configInstance.LogNtEvent(
                                        ConfigEvent.Id.COMMON_INFO_10,
                                        "Using NPDB server specified in registry at '" +
                                        _CommonConfigRegKeyPath + "', value: " + _npdbServer
                                    );

                                    return _npdbServer;
                                }
                                catch (InvalidCastException)
                                {
                                    string errorMessage = "Unable to cast '" +
                                                          _ServerRegValueName +
                                                          "' registry value at path '" + _CommonConfigRegKeyPath +
                                                          "' to a string. This registry setting will be ignored";
                                    capturedErrors += errorMessage + "\n";
                                    _configInstance.LogNtEvent(
                                        ConfigEvent.Id.COMMON_CONFIG_71,
                                        errorMessage
                                    );
                                }
                            }
                        }

                        // 3rd precedence is to use the server pointed to by DNS
                        GetHostByName delegateGetHostByName = Dns.GetHostEntry;
                        IAsyncResult iAsyncResult = delegateGetHostByName.BeginInvoke(
                            _xblConfigServerDNSName,
                            null,
                            null);

                        // wait for up to iTimeoutMilliseconds for the read operation
                        // to complete
                        bool bSignal = iAsyncResult.AsyncWaitHandle.WaitOne(_xblConfigDNSTimeout, false);
                        if (!bSignal)
                        {
                            // the wait timed out, log an NT event noting this, and move along
                            string errorMessage = "Dns.GetHostByName(" + _xblConfigServerDNSName +
                                                  ") timed out. DNS will not be used to find NPDB";
                            capturedErrors += errorMessage + "\n";
                            _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_72, errorMessage);
                        }
                        else
                        {
                            try
                            {
                                IPHostEntry ipHostEntry = delegateGetHostByName.EndInvoke(iAsyncResult);
                                if (ipHostEntry == null)
                                {
                                    // apparently there was no record, log an NT event noting this, and move along
                                    string errorMessage = "Dns.GetHostByName(" + _xblConfigServerDNSName +
                                                          ") returned null. DNS will not be used to find NPDB";
                                    capturedErrors += errorMessage + "\n";
                                    _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_73, errorMessage);
                                }
                                else
                                {
                                    if (ipHostEntry.AddressList.Length < 1)
                                    {
                                        // apparently there was a record, but no addresses for it.
                                        // log an NT event noting this, and move along
                                        string errorMessage = "Dns.GetHostByName(" +
                                                              _xblConfigServerDNSName +
                                                              ") returned a zero length list of IP addresses. DNS will not be used to find NPDB";
                                        capturedErrors += errorMessage + "\n";
                                        
                                        _configInstance.LogNtEvent(
                                            ConfigEvent.Id.COMMON_CONFIG_74,
                                            errorMessage
                                        );
                                    }
                                    else
                                    {
                                        // we have at least one IP address. Use the first one in the list
                                        if (ipHostEntry.AddressList.Length > 1)
                                        {
                                            string errorMessage = "Dns.GetHostByName(" +
                                                                  _xblConfigServerDNSName +
                                                                  ") returned " + ipHostEntry.AddressList.Length +
                                                                  " IP addresses. The first address in the list will be used and the rest will be ignored";
                                            _configInstance.LogNtEvent(
                                                ConfigEvent.Id.COMMON_CONFIG_75,
                                                errorMessage
                                            );
                                        }

                                        _npdbServer = ipHostEntry.AddressList[0].ToString();

                                        _configInstance.LogNtEvent(
                                           ConfigEvent.Id.COMMON_INFO_11,
                                           "Using NPDB server specified by DNS for hostname '" +
                                           _xblConfigServerDNSName + "'value: " + _npdbServer
                                           
                                        );

                                        return _npdbServer;
                                    }
                                }
                            }
                            catch (SocketException e)
                            {
                                // Dns.GetHostByName will throw a socket exception if the host is not
                                // known. Simply log an event and move along
                                string errorMessage = "Dns.GetHostByName(" + _xblConfigServerDNSName +
                                                      ") threw a SocketException. DNS will not be used to find NPDB. Exception message: " +
                                                      e.Message;
                                capturedErrors += errorMessage + "\n";
                                _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_76, errorMessage);
                            }
                        }

                        // 4th precedence is to use the server specified in CommonConfig.xml
                        // in the directory where the calling assembly lives
                        string defaultConfigFile = Path.Combine(_configInstance.AssemblyDirectory, _defaultConfigFileName);
                        if (!File.Exists(defaultConfigFile))
                        {
                            string errorMessage = "The default xml configuration file '" +
                                                  defaultConfigFile + "' was not found.";

                            capturedErrors += errorMessage + "\n";
                            _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_77, errorMessage);
                        }
                        else
                        {
                            string temp = _configInstance.LoadServerFromXml(defaultConfigFile);

                            // if we got a server, then we're done, otherwise, fall through
                            // to the next option to figure out the server
                            if (temp != null)
                            {
                                _npdbServer = temp;

                                _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_12, 
                                   "Using NPDB server specified in '" + defaultConfigFile +
                                   "' xml configuration file, value: " + _npdbServer
                                );

                                return _npdbServer;
                            }
                        }

                        // if we get here, we didn't figure out where NPDB lives, so we log an
                        // event and throw
                        ApplicationException ae =
                            new ApplicationException("Unable to determine location of NPDB\n" + capturedErrors);
                        _configInstance.LogNtEvent(
                            ConfigEvent.Id.COMMON_CONFIG_78, 
                            ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }
                }
                set
                {
                    lock (this)
                    {
                        // flush any cached information, then remember what
                        // server the caller wants us to use from now on.
                        _configInstance.DiscardCachedValues();

                        _npdbServer = value;

                        _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_13, 
                                   "Using NPDB server specified by caller, value: " + _npdbServer );
                    }
                }
            }

            public string NpdbDatabase
            {
                get
                {
                    if (_npdbDatabase != null)
                    {
                        // we've already figured out what the name of the NPDB database is, so return it
                        return _npdbDatabase;
                    }

                    lock (this)
                    {
                        if (_npdbDatabase != null)
                        {
                            return _npdbDatabase;
                        }

                        // 1st precedence is to use the server specified in the XBL_CONFIG_DATABASE environment variable
                        string databaseEnvSetting = System.Environment.GetEnvironmentVariable(_xblConfigDatabaseEnvVarName);
                        if (databaseEnvSetting != null)
                        {
                            _npdbDatabase = databaseEnvSetting;

                            _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_14, 
                                       "Using NPDB database name specified in '" +
                                       _xblConfigDatabaseEnvVarName + "' environment variable, value: " + _npdbDatabase);
                            return _npdbDatabase;
                        }

                        // 2nd precedence is to use the database name specified in the Database value in the registry key:
                        // \HKLM\Software\Microsoft\XboxLive\CommonConfig
                        RegistryKey commonConfig = Registry.LocalMachine.OpenSubKey(_CommonConfigRegKeyPath);
                        if (commonConfig != null)
                        {
                            object o = commonConfig.GetValue(_DatabaseRegValueName);
                            // we should be able to cast this to a string, but we don't want to
                            // completely fail if the cast is bad
                            string temp = null;
                            try
                            {
                                temp = (string)o;
                            }
                            catch (InvalidCastException)
                            {
                                _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_79, 
                                           "Unable to cast '" + _DatabaseRegValueName +
                                           "' registry value at path '" + _CommonConfigRegKeyPath +
                                           "' to a string. This registry setting will be ignored"
                                           );
                            }

                            // if we got a database name, then we're done, otherwise, fall through
                            // to the next option to figure out the database name
                            if (temp != null)
                            {
                                _npdbDatabase = temp;

                                _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_15, 
                                           "Using NPDB database name specified in registry at '" +
                                           _CommonConfigRegKeyPath + "', value: " + _npdbDatabase
                                           );
                                return _npdbDatabase;
                            }
                        }

                        // 3rd precedence is to use the database name specified in CommonConfig.xml
                        // in the directory where the calling assembly lives
                        string defaultConfigFile = Path.Combine(Path.GetDirectoryName(_configInstance.AssemblyPath), _defaultConfigFileName);
                        if (File.Exists(defaultConfigFile))
                        {
                            string temp2 = _configInstance.LoadDatabaseFromXml(defaultConfigFile);

                            _npdbDatabase = temp2;

                            // if we got a server, then we're done, otherwise, fall through
                            // to the next option to figure out the server
                            if (_npdbDatabase != null)
                            {
                                _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_16,
                                           "Using NPDB database name specified in '" +
                                           defaultConfigFile +
                                           "' xml configuration file, value: " + _npdbDatabase
                                           );
                                return _npdbDatabase;
                            }
                        }

                        // if we get here, none of the locations above specified a value for the
                        // database name, so we use the default of "npdb". I don't want services
                        // to compile defaults in, because I want those defaults to be in NPDB,
                        // but since this is a bootstrap to get to npdb, I think it's ok to compile
                        // in a default.
                        _configInstance.LogNtEvent(ConfigEvent.Id.COMMON_INFO_17, 
                                   "Using default NPDB database name of '" + _defaultDatabaseName +
                                   "'");

                        _npdbDatabase = _defaultDatabaseName;

                        return _npdbDatabase;
                    }
                }
                set
                {
                    lock(this)
                    {
                        // flush any cached information, then remember what
                        // database name the caller wants us to use from now on.
                        _configInstance.DiscardCachedValues();

                        _npdbDatabase = value;

                        _configInstance.LogNtEvent(
                            ConfigEvent.Id.COMMON_INFO_18,
                            "Using NPDB database name specified by caller, value: " + _npdbDatabase
                        );
                    }
                }
            }
        }

        // This ReaderWriterLock is used in place of the lock(typeof(Config)) idiom
        // that was found to be too slow.
        private readonly ReaderWriterLock _rwLock;
        private readonly NpdbInfo _npdbInfo;
        private readonly string _connStringSuffix = null;

        // We use this timeout on all lock requests. If we ever see it timeout
        // we're very likely in a deadlock situation and should investigate.
        // The config class should not be holding write locks for 60 seconds.
        private const int _rwLockTimeout = 60000;

        private Hashtable _refreshFunction; // A hash table of ArrayList, Hashtable1 =  (function, ArrayList) and ArrayList = (table)

        public Hashtable RefreshFunction
        {
            get
            {
                if (null != _refreshFunction)
                {
                    return _refreshFunction;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (null != _refreshFunction)
                    {
                        return _refreshFunction;
                    }

                    _refreshFunction = NpdbAccess.GetAllRefreshFunctions(NpdbConnectionString);

                    return _refreshFunction;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }

            set
            {
                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    _refreshFunction = value;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public static ConfigInstance Create()
        {
            return new ConfigInstance();
        }

        public static ConfigInstance Create(string npdbServer, string npdbDatabase)
        {
            return new ConfigInstance(npdbServer, npdbDatabase);
        }

        public static ConfigInstance Create(string npdbServer, string npdbDatabase, string connectionStringSuffix)
        {
            return new ConfigInstance(npdbServer, npdbDatabase, connectionStringSuffix);
        }

        // We need the reader writer lock to be initialized before any
        // member is called, so we initialize it in a constructor.
        // We also use this opportunity to attach our global change
        // event handlers.
        private ConfigInstance()
        {
            _rwLock = new ReaderWriterLock();
            SettingChange += SettingChangeFilter.GlobalHandler;
            _npdbInfo = new NpdbInfo(this, null, null);
        }

        // We need the reader writer lock to be initialized before any
        // member is called, so we initialize it in a constructor.
        // We also use this opportunity to attach our global change
        // event handlers.
        private ConfigInstance(string npdbServer, string npdbDatabase)
        {
            _rwLock = new ReaderWriterLock();
            SettingChange += SettingChangeFilter.GlobalHandler;
            _npdbInfo = new NpdbInfo(this, npdbServer, npdbDatabase);
        }

        // We need the reader writer lock to be initialized before any
        // member is called, so we initialize it in a constructor.
        // We also use this opportunity to attach our global change
        // event handlers.
        //
        // RWLock is initialized first by calling base constructor
        private ConfigInstance(string npdbServer, string npdbDatabase, string connectionStringSuffix)
            : this(npdbServer, npdbDatabase)
        {
            _connStringSuffix = connectionStringSuffix;
            if (_connStringSuffix.Length > 0 && _connStringSuffix[0] != ';')
                _connStringSuffix = ";" + _connStringSuffix;
        }

        public const string _xblConfigServerEnvVarName = "XBL_CONFIG_SERVER";
        private const string _xblConfigDatabaseEnvVarName = "XBL_CONFIG_DATABASE";

        private const string _xblConfigServerDNSName = "npdb";
        private const int _xblConfigDNSTimeout = 60000;

        private int _npdbConnectionTimeout = 15;

        public int NpdbConnectionTimeout
        {
            get
            {
                return _npdbConnectionTimeout;
            }
            set
            {
                Interlocked.Exchange(ref _npdbConnectionTimeout, value);
            }
        }

        private const string _defaultConfigFileName = "CommonConfig.xml";
        private const string _defaultDatabaseName = "npdb";

        private const string _npdbServerXpath = "/npdb/@server";
        private const string _npdbDBNameXpath = "/npdb/@dbname";

        // this is relative to HKLM
        private const string _CommonConfigRegKeyPath = "Software\\Microsoft\\XboxLive\\CommonConfig";
        private const string _ServerRegValueName = "Server";
        private const string _DatabaseRegValueName = "Database";

        private IConfigurationOverride _configOverride;
        private Assembly _assembly;
        private string _assemblyPath;
        private string _applicationName;
        private string _componentName;
        private string _environment;
        private string _environmentType;
        private int _siteId;
        private bool _siteIdLookedUp;
        private string _server;
        private string _component = config.Component.unknown;
        private int _mainSiteId;
        private bool _mainSiteIdLookedUp;
        private Hashtable _reportMessageComponentIdMapping;

        private Random _rand;

        private int _inUpdate;

        // this Timer is what checks for updates, and the timer callback
        // needs to impersonte the windows identity of the process that
        // is using config
        private Timer _refreshTimer;
        private Int64 _latestChangeId;
        private bool _firstTimerCallback;
        private int _minEventInterval;
        private int _cacheRefreshInterval;

        public IConfigurationOverride ConfigurationOverride
        {
            get
            {
                return _configOverride;
            }
            set
            {
                _configOverride = value;
            }
        }

        public Int64 LatestChangeId
        {
            get
            {
                return _latestChangeId;
            }
        }
        private Int64 LatestChangeIdSet
        {
            set
            {
                Interlocked.Exchange(ref _latestChangeId, value);
            }
        }

        public TimeSpan MinEventInterval
        {
            get
            {
                return new TimeSpan(0, 0, 0, 0, _minEventInterval);
            }
        }
        private int MinEventIntervalSet
        {
            set
            {
                Interlocked.Exchange(ref _minEventInterval, value);
            }
        }

        public int CacheRefreshInterval
        {
            get
            {
                return _cacheRefreshInterval;
            }
        }
        private int CacheRefreshIntervalSet
        {
            set
            {
                Interlocked.Exchange(ref _cacheRefreshInterval, value);
            }
        }

        private void RefreshTimerInit()
        {
            if (_refreshTimer == null)
            {
                // get the minimum interval that must pass before we'll signal
                // an additional NT event for a particular stale cache line
                MinEventIntervalSet = GetMinEventInterval();

                // log the min event interval
                LogMinEventInterval();

                // get the iterval that we'll check for updates in npdb
                CacheRefreshIntervalSet = GetCacheRefreshInterval();

                // log the cache refresh interval
                LogCacheRefreshInterval();

                RecreateRefreshTimer();
            }
        }

        private void RecreateRefreshTimer()
        {
            // for informational purposes, log the current windows identity
            WindowsIdentity current = WindowsIdentity.GetCurrent();
            string currentName = (current == null ? "<unknown identity>" : current.Name);

            LogNtEvent(
                       ComponentName,
                       "The NPDB refresh timer is being created by a thread using the following windows identity: " +
                       currentName + "\n", ConfigEvent.Id.COMMON_INFO_4);

            // get the latest change id in the database
            LatestChangeIdSet = GetLatestChangeId();
            // no need to check return, will throw if invalid

            // setup the timer that will periodically call CheckForUpdates
            // make sure we keep a reference to the timer, or else it
            // will be disposed on us

            _firstTimerCallback = true;
            Timer timerToDispose = Interlocked.Exchange(
                ref _refreshTimer,
                new Timer(CheckForUpdatesCallback, null,
                          CacheRefreshInterval +
                          Rand.Next(0, CacheRefreshInterval),
                          CacheRefreshInterval));


            //  Dispose the old timer.
            if (timerToDispose != null)
            {
                timerToDispose.Dispose();
            }
        }

        private void CheckForUpdatesCallback(object state)
        {
            if (_firstTimerCallback)
            {
                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_firstTimerCallback)
                    {
                        WindowsIdentity current = WindowsIdentity.GetCurrent();
                        string currentName = (current == null ? "<unknown identity>" : current.Name);

                        // for informational purposes, log the current windows identity
                        // but we only do this the first time the timer calls us
                        LogNtEvent(
                            ConfigEvent.Id.COMMON_INFO_4,
                            "The NPDB refresh timer is being called by a thread using the following windows identity: " +
                            currentName + "\n"
                        );

                        _firstTimerCallback = false;
                    }
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }

            CheckForUpdates();
        }


        private bool ShouldUpdateData(NpdbRefreshTypes refreshType, Hashtable htModifiedTables)
        {
            bool fRet = false;

            ArrayList arrTablesOfInterest = (ArrayList)RefreshFunction[refreshType];

            if (null != arrTablesOfInterest)
            {
                foreach (string szTable in arrTablesOfInterest)
                {
                    if (htModifiedTables.ContainsKey(szTable))
                    {
                        fRet = true; //i am interested in this table
                        break;
                    }
                }
            }
            else
            {
                fRet = true;// if this function is not configured, then by default we would refresh by default
            }

            return fRet;
        }


        //While this could be use for other things, it is currently planned to be used for testing
        #region NPDB Refresh Type Notification

        public event RefreshTypeEventHandler _npdbRefreshNotification = null;
        protected void OnNpdbRefresh(NpdbRefreshTypes npdbRefreshType)
        {
            if (null != _npdbRefreshNotification)
            {
                _npdbRefreshNotification(npdbRefreshType);
            }
        }

        #endregion

        public void CheckForUpdates()
        {
            // track how much time is spent processing the change
            System.Diagnostics.Stopwatch timeElapsed = new System.Diagnostics.Stopwatch();
            timeElapsed.Start();

            if (Interlocked.CompareExchange(ref _inUpdate, 1, 0) == 1)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_69,
                    "A prior configuration change has not yet finished propagating\n"
                   + "through the system.  If this persists it may indicate a\n"
                   + "deadlocked state.");
                return;
            }

            try
            {
                // get the highest change id in NPDB
                Int64 currentChangeId = GetLatestChangeId();
                // no need to check return, will throw if invalid

                // if the latest change id is higher than the one
                // from our last check, something has changed in NPDB
                // and we need to refresh the cache
                if (currentChangeId > LatestChangeId)
                {
                    //LogNtEvent(ConfigEvent.Id.COMMON_INFO_6,
                    //    "A configuration change has been detected in NPDB\n"
                    //    + "NPDB will now be examined for relevant changes\n"
                    //    + "Previous Change ID: " + LatestChangeId + "\n"
                    //    + "New Change ID: " + currentChangeId + "\n");

                    // Get a list of the tables that have been modified
                    // since the last change id we were aware of
                    Hashtable modifiedTables = GetModifiedTables(LatestChangeId);

                    // Update the latest change id first, before we do anything
                    // below. We want to make sure that no matter what happens
                    // in the calls below, we won't reexamine the caches for
                    // the same change again.
                    LatestChangeIdSet = currentChangeId;

                    if (null != modifiedTables["t_config_refresh_functions"])
                    {
                        RefreshFunction = NpdbAccess.GetAllRefreshFunctions(NpdbConnectionString);
                    }

                    OnNpdbRefresh(NpdbRefreshTypes.REFRESH_STARTS);

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_SERVER_LIST, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_SERVER_LIST);
                        RefreshServerLists();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_INTERFACES, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_INTERFACES);
                        RefreshInterfaces();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_INTERFACE_BUCKETS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_INTERFACE_BUCKETS);
                        RefreshInterfaceBuckets();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_VIRTUAL_INTERFACE_LISTS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_VIRTUAL_INTERFACE_LISTS);
                        RefreshVirtualInterfaceLists();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_VIRTUAL_INTERFACES, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_VIRTUAL_INTERFACES);
                        RefreshVirtualInterfaces();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_SETTINGS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_SETTINGS);
                        RefreshSettings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_MULTI_SETTINGS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_MULTI_SETTINGS);
                        RefreshMultiSettings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_GAME_CONFIG, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_GAME_CONFIG);
                        RefreshGameConfig();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_XDELAY, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_XDELAY);
                        RefreshXDelaySettings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_XRL_MAPPINGS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_XRL_MAPPINGS);
                        RefreshXrlMappings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_HEALTH_MAPPINGS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_HEALTH_MAPPINGS);
                        RefreshHealthMappings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_LIVE_REGISTRY_SETTINGS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_LIVE_REGISTRY_SETTINGS);
                        RefreshLiveRegistrySettings();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_SERVICE_KEYS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_SERVICE_KEYS);
                        RefreshServiceKeys();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_CONFIG_BLOBS, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_CONFIG_BLOBS);
                        RefreshConfigBlobs();
                    }

                    if (ShouldUpdateData(NpdbRefreshTypes.REFRESH_ETX_MANIFEST, modifiedTables))
                    {
                        OnNpdbRefresh(NpdbRefreshTypes.REFRESH_ETX_MANIFEST);
                        RefreshEtxManifest();
                    }

                    OnNpdbRefresh(NpdbRefreshTypes.REFRESH_ENDS);

                    // Record an informational event indicating how much time was spent
                    // processing the change.
                    LogNtEvent(ConfigEvent.Id.CONFIG_CHANGE_PROCESSED,
                        "NPDB configuration change ID: " + currentChangeId + " has been processed.\n"
                        + "Time elapsed: " + timeElapsed.Elapsed.Milliseconds + " milliseconds.\n");
                }

                // the caches have been refreshed, the client code has been
                // signaled of each change, so we're done.
            }
            catch (Exception e)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_COMM_7,
                    "Failed to retrieve all configuration changes.\n"
                    + "Some cached configuration settings will be used\n"
                    + "until this issue is resolved.\n"
                    + "(time elapsed processing: " + timeElapsed.Elapsed.Milliseconds + " milliseconds)\n"
                    + "Exception Message: " + e.Message + "\n");
            }
            finally
            {
                Interlocked.Exchange(ref _inUpdate, 0);
            }
        }

        public string ProcessConfigCache(string xmgmtCommand, string [] commandArgs)
        {
            switch (xmgmtCommand)
            {
                case "assemblypath":
                    return AssemblyPath;

                case "cacherefreshinterval":
                    return CacheRefreshInterval.ToString();

                case "component":
                    return Component;

                case "componentname":
                    return ComponentName;

                case "environment":
                    return Environment;

                case "help":
                    return ProcessConfigCacheHelp();

                case "interface":
                    return ProcessConfigCacheInterface(commandArgs);

                case "interfaces":
                    return ProcessConfigCacheInterfaces();

                case "interfacebucket":
                    return ProcessConfigCacheInterfaceBucket(commandArgs);

                case "interfacebuckets":
                    return ProcessConfigCacheInterfaceBuckets(Interface.None);

                case "latestchangeid":
                    return LatestChangeId.ToString();

                case "mainsiteid":
                    return MainSiteId.ToString();

                case "mineventinterval":
                    return MinEventInterval.TotalMilliseconds.ToString();

                case "multisetting":
                    return ProcessConfigCacheMultiSetting(commandArgs);

                case "multisettings":
                    return ProcessConfigCacheMultiSettings();

                case "nativenpdbconnectionstring":
                    return NativeNpdbConnectionString;

                case "npdbconnectionstring":
                    return NpdbConnectionString;

                case "npdbdatabase":
                    return NpdbDatabase;

                case "npdbserver":
                    return NpdbServer;

                case "server":
                    return Server;

                case "serverlist":
                    return ProcessConfigCacheServerList(commandArgs);

                case "serverlists":
                    return ProcessConfigCacheServerLists();

                case "setting":
                    return ProcessConfigCacheSetting(commandArgs);

                case "settings":
                    return ProcessConfigCacheSettings();

                case "siteid":
                    return SiteId.ToString();

                case "virtualinterface":
                    return ProcessConfigCacheVirtualInterface(commandArgs);

                case "virtualinterfaces":
                    return ProcessConfigCacheVirtualInterfaces();

                case "virtualinterfacelist":
                    return ProcessConfigCacheVirtualInterfaceList(commandArgs);

                case "virtualinterfacelists":
                    return ProcessConfigCacheVirtualInterfaceLists();

                default:
                    return ProcessConfigCacheHelp();
            }
        }

        private static string ProcessConfigCacheHelp()
        {
            //.........1.........2.........3.........4.........5.........6.........7..........8
            return
                 "configcache <command> [parameters]\r\n"
                + " where <command> is one of:\r\n"
                + "  assemblypath        - show current assembly path\r\n"
                + "  cacherefreshinterval- show the amount of time (in milliseconds)\r\n"
                + "                        between checks for updates in npdb\r\n"
                + "  component           - show current default component\r\n"
                + "                        note: may be 'unknown' if component name\r\n"
                + "                        does not match any known components\r\n"
                + "  componentname       - show current component name\r\n"
                + "  environment         - show current default environment\r\n"
                + "  help                - show this message\r\n"
                + "  interface <server> <name> \r\n"
                + "                      - show interface cache entry for interface <name>\r\n"
                + "                        on server <server> that matches current default\r\n"
                + "                        environment\r\n"
                + "  interfaces          - show entire interface cache\r\n"
                + "  interfacebucket <name> \r\n"
                + "                      - show interfacebucket cache entries for interface\r\n"
                + "                        <name> for the default environment\r\n"
                + "  interfacebuckets    - show entire interfacebucket cache\r\n"
                + "  latestchangeid      - show the latest changeid known by this component\r\n"
                + "  mainsiteid          - show main site id\r\n"
                + "                        the main site id is the site that contains npdb\r\n"
                + "  mineventinterval    - show the amount of time (in milliseconds)\r\n"
                + "                        that must elapse before a duplicate stale config\r\n"
                + "                        event will be written\r\n"
                + "  multisetting <name> - show multisetting cache entry for <name>\r\n"
                + "                        that matches current default environment,\r\n"
                + "                        siteid, server, and component\r\n"
                + "  multisettings       - show entire multisetting cache\r\n"
                + "  nativenpdbconnectionstring\r\n"
                + "                      - show npdb connection string used by native code\r\n"
                + "  npdbconnectionstring- show npdb connection string\r\n"
                + "  npdbdatabase        - show npdb database name\r\n"
                + "  npdbserver          - show npdb server ip or name\r\n"
                + "  server              - show current default server name\r\n"
                + "  serverlist <name>   - show server list cache entry for interface <name>\r\n"
                + "                        that matches current default environment\r\n"
                + "  serverlists         - show entire server list cache\r\n"
                + "  setting <name>      - show setting cache entry for <name>\r\n"
                + "                        that matches current default environment,\r\n"
                + "                        siteid, server, and component\r\n"
                + "  settings            - show entire setting cache\r\n"
                + "  siteid              - show current default siteid\r\n"
                + "  virtualinterface <name> <site>\r\n"
                + "                      - show virtual interface cache line for virtual\r\n"
                + "                        interface <name> for site id <site> in the\r\n"
                + "                        default environment\r\n"
                + "  virtualinterfaces   - show entire virtual interface cache\r\n"
                + "  virtualinterfacelist <site>\r\n"
                + "                      - show virtual interface list cache line for\r\n"
                + "                        siteid <site> for the default environment\r\n"
                + "  virtualinterfacelists\r\n"
                + "                      - show entire virtual interface list cache\r\n";
        }

        private string ProcessConfigCacheInterface(string[] args)
        {
            if (args.Length != 3
                || String.IsNullOrEmpty(args[1])
                || String.IsNullOrEmpty(args[2]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string server = args[1];
            string interfaceName = args[2];

            // create the key of the cache line we're looking for:
            InterfaceKey key = new InterfaceKey();
            key._environment = Environment;
            key._server = server;
            key._iface = interfaceName;

            // see if we have a cache line for this entry
            if (InterfaceCache.ContainsKey(key))
            {
                InterfaceCacheLine cacheLine = (InterfaceCacheLine)InterfaceCache[key];

                // we have a cache line, so return it
                return "{environment,server,interface}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No interface cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheInterfaces()
        {
            // iterate through all Interface cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(InterfaceCache.Count
                + " lines are present in the interface cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,server,interface}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in InterfaceCache)
            {
                InterfaceKey key = (InterfaceKey)de.Key;
                InterfaceCacheLine cacheLine = (InterfaceCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        private string ProcessConfigCacheInterfaceBucket(string[] args)
        {
            if (args.Length != 2
                || string.IsNullOrEmpty(args[1]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string iface = args[1];

            // use ProcessConfigCacheInterfaceBuckets to output the cache lines,
            // but only those that match the interface provided
            return ProcessConfigCacheInterfaceBuckets(iface);
        }

        private string ProcessConfigCacheInterfaceBuckets(string iface)
        {
            // iterate through all InterfaceBucket cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            if (iface == Interface.None)
            {
                output.Append(InterfaceBucketCache.Count
                    + " lines are present in the interface bucket cache\r\n");
                output.Append("Format of cache lines is:\r\n");
            }
            output.Append("{environment,interface,titleid,bucket}{value,isStale,lastEventTime,newValue}\r\n");
            if (iface == Interface.None)
            {
                output.Append("\r\n");
            }

            foreach (DictionaryEntry de in InterfaceBucketCache)
            {
                InterfaceBucketKey key = (InterfaceBucketKey)de.Key;
                if (iface == Interface.None || key._iface == iface)
                {
                    InterfaceBucketCacheLine cacheLine = (InterfaceBucketCacheLine)de.Value;
                    output.Append("{" + key + "}{" + cacheLine + "}\r\n");
                }
            }

            return output.ToString();
        }

        private string ProcessConfigCacheMultiSetting(string[] args)
        {
            if (args.Length != 2
                || string.IsNullOrEmpty(args[1]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string multiSetting = args[1];

            // create the key of the cache line we're looking for:
            MultiSettingKey key = new MultiSettingKey();
            key._environment = Environment;
            key._siteId = SiteId;
            key._server = Server;
            key._component = Component;
            key._multiSetting = multiSetting;

            // see if we have a cache line for this entry
            if (MultiSettingCache.ContainsKey(key))
            {
                MultiSettingCacheLine cacheLine = (MultiSettingCacheLine)MultiSettingCache[key];

                // we have a cache line, so output it
                return "{environment,siteid,server,component,multisetting}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No multisetting cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheMultiSettings()
        {
            // iterate through all MultiSetting cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(MultiSettingCache.Count
                + " lines are present in the multisetting cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,siteid,server,component,multisetting}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in MultiSettingCache)
            {
                MultiSettingKey key = (MultiSettingKey)de.Key;
                MultiSettingCacheLine cacheLine = (MultiSettingCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        private string ProcessConfigCacheServerList(string[] args)
        {
            if (args.Length != 2
                || string.IsNullOrEmpty(args[1]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string iface = args[1];

            // create the key of the cache line we're looking for:
            ServerListKey key = new ServerListKey();
            key._environment = Environment;
            key._iface = iface;

            // see if we have a cache line for this entry
            if (ServerListCache.ContainsKey(key))
            {
                ServerListCacheLine cacheLine = (ServerListCacheLine)ServerListCache[key];

                // we have a cache line, so return it
                return "{environment,interface}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No server list cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheServerLists()
        {
            // iterate through all ServerList cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(ServerListCache.Count
                + " lines are present in the server list cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,interface}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in ServerListCache)
            {
                ServerListKey key = (ServerListKey)de.Key;
                ServerListCacheLine cacheLine = (ServerListCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        private string ProcessConfigCacheSetting(string[] args)
        {
            if (args.Length != 2
                || string.IsNullOrEmpty(args[1]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string setting = args[1];

            // create the key of the cache line we're looking for:
            SettingsKey key = new SettingsKey();
            key._environment = Environment;
            key._siteId = SiteId;
            key._server = Server;
            key._component = Component;
            key._setting = setting;

            // see if we have a cache line for this entry
            if (SettingsCache.ContainsKey(key))
            {
                SettingsCacheLine cacheLine = (SettingsCacheLine)SettingsCache[key];

                // we have a cache line, so output it
                return "{environment,siteid,server,component,setting}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No setting cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheSettings()
        {
            // iterate through all Setting cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(SettingsCache.Count
                + " lines are present in the setting cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,siteid,server,component,setting}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in SettingsCache)
            {
                SettingsKey key = (SettingsKey)de.Key;
                SettingsCacheLine cacheLine = (SettingsCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        private string ProcessConfigCacheVirtualInterface(string[] args)
        {
            if (args.Length != 3
                || args[1] == null
                || args[2] == null
                || args[1] == String.Empty
                || args[2] == String.Empty)
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string virtualInterface = args[1];
            string siteIdString = args[2];
            int siteId;

            // try to parse the siteid
            try
            {
                siteId = Int32.Parse(siteIdString);
            }
            catch (Exception)
            {
                return "Error: " + siteIdString + " is not a valid site id\r\n";
            }

            // create the key of the cache line we're looking for:
            VirtualInterfaceKey key = new VirtualInterfaceKey();
            key._environment = Environment;
            key._siteId = siteId;
            key._virtualInterface = virtualInterface;

            // see if we have a cache line for this entry
            if (VirtualInterfaceCache.ContainsKey(key))
            {
                VirtualInterfaceCacheLine cacheLine
                    = (VirtualInterfaceCacheLine)VirtualInterfaceCache[key];

                // we have a cache line, so return it
                return "{environment,siteid,virtualinterface}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No virtual interface cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheVirtualInterfaces()
        {
            // iterate through all VirtualInterface cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(VirtualInterfaceCache.Count
                + " lines are present in the virtual interface cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,siteid,virtualinterface}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in VirtualInterfaceCache)
            {
                VirtualInterfaceKey key = (VirtualInterfaceKey)de.Key;
                VirtualInterfaceCacheLine cacheLine = (VirtualInterfaceCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        private string ProcessConfigCacheVirtualInterfaceList(string[] args)
        {
            if (args.Length != 2
                || string.IsNullOrEmpty(args[1]))
            {
                return "Error: invalid command arguments\r\n\r\n"
                    + ProcessConfigCacheHelp();
            }

            string siteIdString = args[1];

            // convert the siteid to an integer
            int siteId;
            try
            {
                siteId = Int32.Parse(siteIdString);
            }
            catch (Exception)
            {
                return "Error: " + siteIdString + " is not a valid site number\r\n";
            }

            // create the key of the cache line we're looking for:
            VirtualInterfaceListKey key = new VirtualInterfaceListKey();
            key._environment = Environment;
            key._siteId = siteId;

            // see if we have a cache line for this entry
            if (VirtualInterfaceListCache.ContainsKey(key))
            {
                VirtualInterfaceListCacheLine cacheLine
                    = (VirtualInterfaceListCacheLine)VirtualInterfaceListCache[key];

                // we have a cache line, so return it
                return "{environment,siteid}{value,isStale,lastEventTime,newValue}\r\n"
                    + "{" + key + "}{" + cacheLine + "}\r\n";
            }
            return "Error: No virtual interface list cache line found matching key {" + key + "}\r\n";
        }

        private string ProcessConfigCacheVirtualInterfaceLists()
        {
            // iterate through all VirtualInterfaceList cache lines, and add each
            // one to the output string
            StringBuilder output = new StringBuilder();
            output.Append(VirtualInterfaceListCache.Count
                + " lines are present in the virtual interface list cache\r\n");
            output.Append("Format of cache lines is:\r\n");
            output.Append("{environment,siteid}{value,isStale,lastEventTime,newValue}\r\n\r\n");

            foreach (DictionaryEntry de in VirtualInterfaceListCache)
            {
                VirtualInterfaceListKey key = (VirtualInterfaceListKey)de.Key;
                VirtualInterfaceListCacheLine cacheLine = (VirtualInterfaceListCacheLine)de.Value;
                output.Append("{" + key + "}{" + cacheLine + "}\r\n");
            }

            return output.ToString();
        }

        public string ProcessConfigCacheRefresh()
        {
            Int64 startingChangeId = LatestChangeId;
            try
            {
                CheckForUpdates();
            }
            catch (Exception e)
            {
                string errMessage = "Exception calling CheckForUpdates, details below:\r\n"
                    + "Exception Message: " + e.Message + "\r\n"
                    + "Exception Stack Trace: " + e.StackTrace + "\r\n";
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_70,
                    errMessage);
                return errMessage;
            }

            Int64 endingChangeId = LatestChangeId;
            if (endingChangeId != startingChangeId)
            {
                return "Changes in NPDB detected, old changeid = "
                    + startingChangeId
                    + ", new changeid = "
                    + endingChangeId + "\r\n";
            }
            return "No changes in NPDB detected, current changeid = " + endingChangeId + "\r\n";
        }

        private delegate IPHostEntry GetHostByName(string s);

        public string NpdbServer
        {
            get
            {
                return _npdbInfo.NpdbServer;
            }
            set
            {
                _npdbInfo.NpdbServer = value;
            }
        }

        public string NpdbDatabase
        {
            get
            {
                return _npdbInfo.NpdbDatabase;
            }
            set
            {
                _npdbInfo.NpdbDatabase = value;
            }
        }

        private string LoadServerFromXml(string xmlFile)
        {
            XmlDocument configXmlDoc = new XmlDocument();
            try
            {
                configXmlDoc.Load(xmlFile);
            }
            catch (XmlException)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_80, "Error loading Xml from configuration file '" + xmlFile + "' This configuration file will be ignored.");
                return null;
            }

            XmlNode serverNode = configXmlDoc.SelectSingleNode(_npdbServerXpath);
            if (serverNode == null)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_81, "Unable to locate server information in '" + xmlFile + "' at xpath: " + _npdbServerXpath);
                return null;
            }

            return serverNode.Value;
        }

        private string LoadDatabaseFromXml(string xmlFile)
        {
            XmlDocument configXmlDoc = new XmlDocument();
            try
            {
                configXmlDoc.Load(xmlFile);
            }
            catch (XmlException)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_82, "Error loading Xml from configuration file '" + xmlFile + "' This configuration file will be ignored.");
                return null;
            }

            XmlNode databaseNode = configXmlDoc.SelectSingleNode(_npdbDBNameXpath);
            if (databaseNode == null)
            {
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_83, "Unable to locate database name information in '" + xmlFile + "' at xpath: " + _npdbDBNameXpath);
                return null;
            }

            return databaseNode.Value;
        }

        private Random Rand
        {
            get
            {
                if (_rand == null)
                {
                    _rand = new Random();
                }
                return _rand;
            }
        }

        public Assembly Assembly
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            get
            {
                if (_assembly == null)
                {
                    _assembly = System.Reflection.Assembly.GetCallingAssembly();
                }

                return _assembly;
            }

            set
            {
                _assembly = value;
            }
        }


        public string AssemblyPath
        {
            get
            {
                if (_assemblyPath == null)
                {
                    Uri assemblyUri = new Uri(Assembly.CodeBase);
                    _assemblyPath = assemblyUri.LocalPath;
                }

                return _assemblyPath;
            }
        }

        public string AssemblyDirectory
        {
            get
            {
                return Path.GetDirectoryName(AssemblyPath);
            }
        }

        internal string SqlApplicationName
        {
            get
            {
                if (String.IsNullOrEmpty(_applicationName))
                {
                    _applicationName = ComponentName;
                }

                return _applicationName;
            }

            set
            {
                _applicationName = value;
            }
        }

        public string ComponentName
        {
            get
            {
                if (_componentName == null)
                {
                    _componentName = ConfigAttribute.GetComponent();
                }

                return _componentName;
            }

            set
            {
                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (String.Equals(_componentName, value, StringComparison.OrdinalIgnoreCase))
                    {
                        // no change, *do not* throw away the ConfigCache, else lots of 
                        // settings break.
                        return;
                    }
                    
                    // We probably shouldn't allow you to change the component name more 
                    // than once, since doing so basically orphans the previous settings 
                    // -- it becomes impossible to update those values with a restart of 
                    // the service.  This should be left for the future though, to 
                    // preserve backward compatibility this late in the release.

                    //we need to flush the cache because changing the component name could 
                    //mean new overridden values. any settings loaded prior to this are 
                    //now orphaned unless the code calls GetSetting() again.
                    DiscardCachedValues();

                    string componentName = _componentName;
                    _componentName = value;

                    LogNtEvent(
                        ConfigEvent.Id.COMMON_INFO_19,  (string.IsNullOrEmpty(componentName) ?
                        "Component name is being set" : "ComponentName is being changed from "
                        + componentName) + " to " + _componentName
                    );
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public string NpdbConnectionStringWithTimeout(int timeout)
        {
            string connString = "Data Source=" + NpdbServer
                    + ";Initial Catalog=" + NpdbDatabase
                    + ";Integrated Security=SSPI"
                    + ";Connection Timeout=" + timeout
                    + ";Application Name=" + SqlApplicationName;

            if (_connStringSuffix != null)
            {
                connString = connString + _connStringSuffix;
            }

            return connString;
        }

        public string NpdbConnectionString
        {
            get
            {
                return NpdbConnectionStringWithTimeout(NpdbConnectionTimeout);
            }
        }

        public string NativeNpdbConnectionString
        {
            get
            {
                string connString = "Provider=SQLOLEDB"
                    + ";Data Source=" + NpdbServer
                    + ";Initial Catalog=" + NpdbDatabase
                    + ";Trusted_Connection=yes"
                    + ";Connection Timeout=" + NpdbConnectionTimeout
                    + ";Application Name=" + SqlApplicationName;

                if (_connStringSuffix != null)
                {
                    connString = connString + _connStringSuffix;
                }

                return connString;
            }
        }

        public string Environment
        {
            get
            {
                if (_environment != null)
                {
                    return _environment;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_environment != null)
                    {
                        return _environment;
                    }

                    GetCurrentEnvironment();

                    return _environment;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public string EnvironmentType
        {
            get
            {
                if (_environmentType != null)
                {
                    return _environmentType;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_environmentType != null)
                    {
                        return _environmentType;
                    }

                    GetCurrentEnvironment();

                    return _environmentType;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        // Some features are only allowed in test environments.  Encapsulate what
        // constitutes a test environment here
        public bool IsTestEnvironment()
        {
            return Config.EnvironmentType.Equals("development", StringComparison.OrdinalIgnoreCase);
        }


        protected void GetCurrentEnvironment()
        {
            // we dont' know what the current environment is, so let's figure it out
            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_current_environment";
                cmd.CommandType = CommandType.StoredProcedure;

                using(SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader == null || !reader.Read())
                    {
                        ApplicationException ae =
                            new ApplicationException(
                                "p_config_get_current_environment returned zero rows, cannot determine current environment.");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_84,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    string env = (string) reader["vc_environment"];

                    if (string.IsNullOrEmpty(env))
                    {
                        ApplicationException ae =
                            new ApplicationException(
                                "p_config_get_current_environment returned a null or an empty string, cannot determine current environment.");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_85,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    string envType = (string) reader["vc_environment_type"];

                    if (string.IsNullOrEmpty(envType))
                    {
                        ApplicationException ae =
                            new ApplicationException(
                                "p_config_get_current_environment returned a null or an empty string, cannot determine current environment type.");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_85,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    if (reader.Read())
                    {
                        // more than one row was returned, throw
                        ApplicationException ae =
                            new ApplicationException(
                                "p_config_get_current_environment returned more than one row, cannot determine current environment.");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_86,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    // everything is good -- set environment and environment type
                    _environment = env.Trim();
                    _environmentType = envType.Trim();

                    LogNtEvent(ConfigEvent.Id.COMMON_INFO_20, "Current environment is " + _environment + " (type: " + _environmentType + ")");
                }
            }
        }

        public int SiteId
        {
            get
            {
                if (_siteIdLookedUp)
                {
                    return _siteId;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_siteIdLookedUp)
                    {
                        return _siteId;
                    }

                    // look up both the server id and the
                    // site id while we're at it
                    int tempSiteId;
                    GetServerInfo(Server, out tempSiteId);

                    _siteId = tempSiteId;
                    _siteIdLookedUp = true;

                    return _siteId;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public int MainSiteId
        {
            get
            {
                if (_mainSiteIdLookedUp)
                {
                    return _mainSiteId;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_mainSiteIdLookedUp)
                    {
                        return _mainSiteId;
                    }
                    int tempSiteId = 1;

                    // Temporary hack to get around issue where NpdbServer can be an IP address.  Need to be able to get site information
                    // from npdb, but since there are installation dependencies that need to be worked out first.
                    // GetServerInfo(NpdbServer, out tempSiteId);
                    if (tempSiteId == 0)
                    {
                        // this shouldn't happen. NPDB must exist, and we have to know what
                        // site it's in!
                        ApplicationException ae = new ApplicationException("Could not determine site for NPDB server named '"
                            + NpdbServer
                            + "'");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_88, ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    _mainSiteId = tempSiteId;
                    _mainSiteIdLookedUp = true;

                    LogNtEvent(ConfigEvent.Id.COMMON_INFO_21, "NPDB is in siteid " + _mainSiteId);
                    return _mainSiteId;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public string Server
        {
            get
            {
                if (_server != null)
                {
                    return _server;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_server != null)
                    {
                        return _server;
                    }

                    // determine the machine name of the server we are currently running on
                    string machineName = System.Environment.MachineName;
                    if (machineName == String.Empty)
                    {
                        ApplicationException ae =
                            new ApplicationException(
                                "Cannot determine current machine name: Process.GetCurrentProcess().MachineName is null or String.Empty");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_89,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    _server = machineName;

                    // reset the site and server ids, so the next time anyone needs to know
                    // the site, it's sure to get looked up, using whatever
                    // server name we settled on
                    _siteIdLookedUp = false;
                    _siteId = 0;

                    LogNtEvent(ConfigEvent.Id.COMMON_INFO_22, "Current server is " + _server);
                    return _server;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        /// <summary>
        /// DO NOT USE!!!  SERIOUSLY!!!  WHAT ARE YOU THINKING???
        /// This is a Test Only Method.
        /// DO NOT USE!!!  SERIOUSLY!!!
        /// </summary>
        public string ServerSet_TestOnly_DoNotUse
        {
            set
            {
                _server = value;

                // reset the site and server ids, so the next time anyone needs to know
                // the site, it's sure to get looked up, using whatever
                // server name we settled on
                _siteIdLookedUp = false;
                _siteId = 0;
            }
        }

        public string Component
        {
            get
            {
                if (_component != STF.common.config.Component.unknown)
                {
                    return _component;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_component != STF.common.config.Component.unknown)
                    {
                        return _component;
                    }

                    if (ComponentExists(ComponentName))
                    {
                        _component = ComponentName;
                    }
                    else
                    {
                        // can't convert it to an enum, so the component is not known
                        LogNtEvent(ConfigEvent.Id.COMMON_INFO_23,
                                   "Unable to determine current component, using Component.unknown. " +
                                   "Component specific overrides will not be used by this component. ");
                    }

                    LogNtEvent(ConfigEvent.Id.COMMON_INFO_24, "Current component is " + _component);
                    return _component;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        /// <summary>
        /// Gets the ID used by the cleanser's ReportMessage protocol based on the current component.
        /// 0 is returned if no mapping for the current component has been defined.
        /// </summary>
        public int ReportMessageComponentId
        {
            get
            {
                int id = 0;
                object mappedInfo = ReportMessageComponentIdMapping[Component];

                if (mappedInfo != null)
                {
                    id = ((ReportMessageComponentInfo)mappedInfo).ComponentID;
                }

                return id;
            }
        }

        public string ReportMessageCleanserVirtualInterface
        {
            get
            {
                string virtInt = "cleanseriis";
                object mappedInfo = ReportMessageComponentIdMapping[Component];

                if (mappedInfo != null)
                {
                    virtInt = ((ReportMessageComponentInfo)mappedInfo).VirtualInterface;
                }

                return virtInt;
            }
        }

        private Hashtable ReportMessageComponentIdMapping
        {
            get
            {
                if (_reportMessageComponentIdMapping == null)
                {
                    int numDefaultMaps = config.Component.ReportMessageComponents.Length;
                    Hashtable defaultMaps = new Hashtable(config.Component.ReportMessageComponents.Length);


                    for (int i = 0; i < numDefaultMaps; i++)
                    {
                        defaultMaps.Add(config.Component.ReportMessageComponents[i], config.Component.ReportMessageComponentInfoList[i]);
                    }

                    _reportMessageComponentIdMapping = defaultMaps;
                }

                return _reportMessageComponentIdMapping;
            }
        }

        // Allows components to add additional mappings without having to modify the default mappings in
        // the Component class.
        public void AddReportMessageComponentIdMapping(string component, int reportMessageId)
        {
            lock (ReportMessageComponentIdMapping)
            {
                ReportMessageComponentIdMapping.Add(component, new ReportMessageComponentInfo(reportMessageId, component));
            }
        }

        public void RemoveReportMessageComponentIdMapping(string component)
        {
            lock (ReportMessageComponentIdMapping)
            {
                ReportMessageComponentIdMapping.Remove(component);
            }
        }

        // This method discards all cached configuration information,
        // forcing it to be reread from the source. Services can use this
        // in response to an xmgmt command asking them to reread configuration data.
        public void DiscardCachedValues()
        {
            _rwLock.AcquireWriterLock(_rwLockTimeout);
            try
            {
                // shut down the Timer that's calling into CheckForUpdates
                // periodically
                if (_refreshTimer != null)
                {
                    _refreshTimer.Dispose();
                }

                // CheckForUpdates will do nothing if _refreshTimer == null,
                // so if it gets called once or twice after this function
                // returns, there should be no harm done. The other option would
                // be to wait on an event that Dispose would signal when it's
                // shut everything down, but I'm not sure how long that might take
                // and I don't want to block the caller for an indefinate amount
                // of time.
                _refreshTimer = null;

                // clear the other cache related statics, plus the caches themselves
                LatestChangeIdSet = 0;

                // flush the cache used by GetServerListByInterface
                _serverListCache = null;

                // flush the cache used by GetInterface
                _interfaceCache = null;

                // flush the cache used by GetTitleBucketServer
                // and the bucket count cache
                _interfaceBucketCache = null;
                _bucketCountCache = null;

                // flush the cache used by GetVirtualInterface
                _virtualInterfaceCache = null;

                // flush the cache used by GetVirtualInterfaceList
                _virtualInterfaceListCache = null;

                // flush the cache used by GetSetting
                _settingsCache = null;

                // flush the cache used by GetMultiSetting
                _multiSettingCache = null;

                // clear the rest of the state, which will all get
                // redetermined on the next call that needs it.
                // We do not clear _componentName, so C++ clients can
                // do it once only at startup and be sure it will "stick".
                _environment = null;
                _siteId = 0;
                _siteIdLookedUp = false;
                _server = null;
                _component = config.Component.unknown;
                _mainSiteId = 0;
                _mainSiteIdLookedUp = false;
            }
            finally
            {
                _rwLock.ReleaseWriterLock();
            }
        }

        private Int64 GetLatestChangeId()
        {
            // call p_config_get_latest_change_id to retrieve the most
            // recent change id from t_config_log

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_latest_change_id";
                cmd.CommandType = CommandType.StoredProcedure;

                object o = cmd.ExecuteScalar();
                if (o == null)
                {
                    ApplicationException ae = new ApplicationException("p_config_get_latest_change_id did not return a value");
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_91, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }

                try
                {
                    // try to cast the returned object to an Int64
                    return (Int64)o;
                }
                catch (InvalidCastException e)
                {
                    ApplicationException ae = new ApplicationException("p_config_get_latest_change_id returned an object that could not be cast to Int64", e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_92, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }
        }

        private Hashtable GetModifiedTables(Int64 changeId)
        {
            // call p_config_get_modifed_tables to retrieve the list
            // of tables that have been modified since changeId
            Hashtable modifiedTables = new Hashtable();
            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_modified_tables";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@bi_change_id", SqlDbType.BigInt).Value = changeId;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            modifiedTables.Add(reader["vc_table"], true);
                        }
                    }
                }
            }

            return modifiedTables;
        }

        public void GetServerInfo(string server, out int siteId)
        {
            if (server == null)
            {
                ArgumentNullException e = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_93, e + "\n" + System.Environment.StackTrace);
                throw e;
            }

            // default to zero
            siteId = 0;

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_server_info";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null && reader.Read())
                    {
                        // i_site_id is declared not null
                        siteId = (Int32)reader["i_site_id"];

                        // sanity check - make sure only one row was received
                        if (reader.Read())
                        {
                            ApplicationException ae =
                                new ApplicationException("p_config_get_server_info returned more than one row");
                            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_94,
                                       ae + "\n" + System.Environment.StackTrace);
                            throw ae;
                        }
                    }
                }

                // We don't throw if the server was not found, since it
                // is valid to ask about a server that's not in the database.
                // Instead we just return default of 0 for siteId
            }
            return;
        }

        // Gets a list of server names that are exposing a particular interface name
        public string[] GetServerListByInterface(string iface)
        {
            return GetServerListByInterfaceFromCache(Environment, iface);
        }

        // attach ServerListChangeEventHandler delegates to this event to be notified
        // when server lists change in NPDB
        public event ServerListChangeEventHandler ServerListChange;
        protected void OnServerListChange(ServerListChangeEventArgs e)
        {
            if (ServerListChange != null)
            {
                ServerListChange(null, e);
            }
        }

        // if the ServerListChangeHandler wants to veto the change, it calls
        // VetoServerListChange, which sets the _approveServerListChange flag to false
        private bool _approveServerListChange = true;
        public void VetoServerListChange()
        {
            // ServerListChangeEventHandlers call this method if they
            // need to indicate that the server list change indicated by
            // the ServerListChangeEventArgs should not be committed
            // to the cache
            _approveServerListChange = false;
        }

        // the server list cache is implemented as a Hashtable, where the
        // keys are ServerListKey objects and the values are ServerListCacheLine
        // objects.
        private Hashtable _serverListCache;
        private class ServerListKey : IComparable
        {
            public string _environment;
            public string _iface;

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _iface.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _iface;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(ServerListKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to ServerListKey.CompareTo is not a ServerListKey");
                }

                ServerListKey key = (ServerListKey)o;

                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                return String.Compare(_iface, key._iface, false, CultureInfo.InvariantCulture);
            }
        }

        private class ServerListCacheLine
        {
            public string[] _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public string[] _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return CollectionToString(_value) + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + CollectionToString(_newValue);
            }
        }

        private Hashtable ServerListCache
        {
            get
            {
                if (_serverListCache != null)
                {
                    return _serverListCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_serverListCache != null)
                    {
                        return _serverListCache;
                    }

                    _serverListCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _serverListCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        private string[] GetServerListByInterfaceFromCache(string environment, string iface)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_95, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested setting
            ServerListKey key = new ServerListKey();
            key._environment = environment;
            key._iface = iface;

            if (ServerListCache.ContainsKey(key))
            {
                ServerListCacheLine cacheLine = (ServerListCacheLine)ServerListCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleServerListEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the server list was not found in the cache, so
            // get the info from the database and add it to the cache
            string[] value = GetServerListByInterfaceFromDB(environment, iface);

            ServerListCacheLine newCacheLine = new ServerListCacheLine();
            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock(ServerListCache)
            {
                ServerListCache[key] = newCacheLine;
            }

            return value;
        }

        private void RefreshServerLists()
        {
            // for each line in the server list cache, requery that virtual interface list from NPDB
            foreach (DictionaryEntry de in ServerListCache)
            {
                // requery for the server list from the database
                ServerListKey key = (ServerListKey)de.Key;
                string[] value = GetServerListByInterfaceFromDB(
                    key._environment,
                    key._iface);

                // has the server list changed?
                ServerListCacheLine cacheLine = (ServerListCacheLine)de.Value;
                if (!CollectionEquals(value, cacheLine._value))
                {
                    // if the server list has changed, but Config.ServerListChange
                    // is null (which means no delegates have been attached to the Event) then
                    // we can't commit this change to the cache, because we didn't get approval
                    // from the client code. So mark this cache line as dirty, log an event,
                    // and move along to the next cache line
                    if (ServerListChange == null)
                    {
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                        LogServerListChangeNoHandlerEvent(key, cacheLine._value, value);
                        continue;
                    }

                    // if we get here, ServerListChange is not null, so
                    // we signal the Event to notify the client code of the change.
                    // first we set _approveServerListChange to true, so we can
                    // see if any of the event handlers vetoed the change
                    ServerListChangeEventArgs eventArgs
                        = new ServerListChangeEventArgs(
                        key._environment,
                        key._iface,
                        cacheLine._value,
                        value);
                    _approveServerListChange = true;

                    // we want to wrap this in a try catch block, so if any
                    // registered handlers throw an exception we behave in
                    // a predictable fashion
                    try
                    {
                        OnServerListChange(eventArgs);
                    }
                    catch (Exception e)
                    {
                        // Log that the exception was thrown and then treat
                        // this as a rejected change
                        LogServerListChangeExceptionEvent(key, cacheLine._value, value, e);
                        _approveServerListChange = false;
                    }

                    // if _approveServerListChange is still true, then none of the
                    // ServerListChangeEventHandler delegates called VetoServerListChange,
                    // therefore we can commit the change to the cache
                    if (_approveServerListChange)
                    {
                        LogServerListChangeAcceptedEvent(key, cacheLine._value, value);
                        cacheLine._value = value;
                    }
                    else
                    {
                        // if _approveServerListChange is now false, one or more of the
                        // ServerListChangeEventHandler delegates called VetoServerListChange,
                        // therefore we should flag this cache line as dirty, and log
                        // an NT event
                        LogServerListChangeRejectedEvent(key, cacheLine._value, value);
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                    }
                }
                else if (cacheLine._dirty)
                {
                    //  In this case the values are equal but the cacheline is currently marked dirty
                    //  This means the value has been returned to its original value, clear the
                    //  dirty flag.
                    cacheLine._dirty = false;
                    cacheLine._lastEvent = DateTime.MinValue;
                    cacheLine._newValue = null;
                }
            }
        }

        private void LogServerListChangeAcceptedEvent(
            ServerListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_25,
                "A server list change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogServerListChangeRejectedEvent(
            ServerListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_96,
                "A server list change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogServerListChangeNoHandlerEvent(
            ServerListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_97,
                "A server list change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogServerListChangeExceptionEvent(
            ServerListKey key,
            string[] oldValue,
        string[] newValue,
        Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_98,
                "A server list change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogStaleServerListEvent(
            ServerListKey key,
            ServerListCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_99,
                    "This component is not using the latest server list information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "Interface: " + key._iface + "\n"
                    + "Stale Value: " + CollectionToString(cacheLine._value) + "\n"
                    + "New Value: " + CollectionToString(cacheLine._newValue) + "\n");

                // remember the current time...
                LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                try
                {
                    cacheLine._lastEvent = DateTime.Now;
                }
                finally
                {
                    _rwLock.DowngradeFromWriterLock(ref lc);
                }
            }
        }

        private string[] GetServerListByInterfaceFromDB(string environment, string iface)
        {
            SortedList serverList = new SortedList();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_server_list_by_interface";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = (string)environment;
                cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = (string)iface.ToString();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            string server = ((string) reader["vc_server"]).ToUpper();

                            // sanity check - make sure it's not a duplicate,
                            // This would indicate a problem with the db schema or stored proc
                            // since the primary key on the servers table should ensure no duplicates
                            // are created
                            if (serverList.Contains(server))
                            {
                                ApplicationException ae = new ApplicationException(
                                    "Duplicate server named '"
                                    + server
                                    + "' returned by p_config_get_server_list_by_interface");
                                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_100,
                                           ae + "\n" + System.Environment.StackTrace);
                                throw ae;
                            }

                            serverList.Add(server, server);
                        }
                    }
                }
            }

            // convert the sorted list to an array
            string[] servers = new string[serverList.Count];
            serverList.Values.CopyTo(servers, 0);
            return servers;
        }

        public IInterfaceInfo GetInterface(
            string iface)
        {
            return GetInterfaceFromCache(Environment, iface, Server);
        }


        public IInterfaceInfo GetInterface(
            string server,
            string iface)
        {
            return GetInterfaceFromCache(Environment, iface, server);
        }


        public IInterfaceInfo GetInterface(
            string environment,
            string server,
        string iface)
        {
            return GetInterfaceFromCache(environment, iface, server);
        }



        // attach InterfaceChangeEventHandler delegates to this event to be notified
        // when interface info changes in NPDB
        public event InterfaceChangeEventHandler InterfaceChange;
        protected void OnInterfaceChange(InterfaceChangeEventArgs e)
        {
            if (InterfaceChange != null)
            {
                InterfaceChange(null, e);
            }
        }

        // if the InterfaceChangeHandler wants to veto the change, it calls
        // VetoInterfaceChange, which sets the _approveInterfaceChange flag to false
        private bool _approveInterfaceChange = true;
        public void VetoInterfaceChange()
        {
            // InterfaceChangeEventHandlers call this method if they
            // need to indicate that the interface change indicated by
            // the InterfaceChangeEventArgs should not be committed
            // to the cache
            _approveInterfaceChange = false;
        }

        // the virtual interface cache is implemented as a hashtable, where the
        // keys are InterfaceKey objects and the values are InterfaceCacheLine
        // objects.
        private Hashtable _interfaceCache;
        private class InterfaceKey : IComparable
        {
            public string _environment;
            public string _server;
            public string _iface;

            public InterfaceKey()
            {

            }

            public InterfaceKey(string environment, string server, string iface)
            {
                _environment = environment;
                _server = server;
                _iface = iface;
            }


            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _server.GetHashCode()
                    + _iface.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _server + ","
                    + _iface;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(InterfaceKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to InterfaceKey.CompareTo is not a InterfaceKey");
                }

                InterfaceKey key = (InterfaceKey)o;
                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                int serverCompare = String.Compare(_server, key._server, false, CultureInfo.InvariantCulture);
                if (serverCompare != 0)
                {
                    return serverCompare;
                }

                // servers are equal

                return String.Compare(_iface, key._iface, false, CultureInfo.InvariantCulture);
            }
        }

        private class InterfaceCacheLine
        {
            public IInterfaceInfo _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public IInterfaceInfo _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return _value.ToString() + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + (_newValue == null ? "<null>" : _newValue.ToString());
            }
        }

        private Hashtable InterfaceCache
        {
            get
            {
                if (_interfaceCache != null)
                {
                    return _interfaceCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_interfaceCache != null)
                    {
                        return _interfaceCache;
                    }

                    _interfaceCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _interfaceCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        // gets the interface information from the cache if present,
        // or from the database if not present, and adds that information to the
        // cache. If the cache does not exist, it is created
        private IInterfaceInfo GetInterfaceFromCache(
            string environment,
            string iface,
        string server)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_101, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_102, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested interface
            InterfaceKey key = new InterfaceKey(environment, server, iface);

            if (InterfaceCache.ContainsKey(key))
            {
                InterfaceCacheLine cacheLine = (InterfaceCacheLine)InterfaceCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleInterfaceEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the interface was not found in the cache, so
            // get the info from the database and add it to the cache
            IInterfaceInfo value = GetInterfaceFromDB(
                environment,
                server,
                iface);

            AddToInterfaceCache(key, value);

            return value;
        }


        private void AddToInterfaceCache(InterfaceKey key, IInterfaceInfo value)
        {
            if (!InterfaceCache.ContainsKey(key))
            {

                InterfaceCacheLine newCacheLine = new InterfaceCacheLine();
                newCacheLine._value = value;
                newCacheLine._dirty = false;

                // set the last event time to a valid time that's far enough in the
                // past to guarantee that if the line gets dirty, we'll log the
                // event the first time
                newCacheLine._lastEvent = DateTime.MinValue;

                lock(InterfaceCache)
                {
                    InterfaceCache[key] = newCacheLine;
                }
            }
        }


        private void RemoveFromInterfaceCache(InterfaceKey key)
        {
            if (InterfaceCache.ContainsKey(key))
            {
                lock(InterfaceCache)
                {
                    InterfaceCache.Remove(key);
                }
            }
        }

        private void RefreshInterfaces()
        {
            ArrayList interfacesToDelete = new ArrayList();

            // for each line in the interface cache, requery that interface from NPDB
            foreach (DictionaryEntry de in InterfaceCache)
            {
                // requery for the interface from the database
                InterfaceKey key = (InterfaceKey)de.Key;
                IInterfaceInfo value;

                try
                {
                    value = GetInterfaceFromDB(
                        key._environment,
                        key._server,
                        key._iface);
                }
                catch (ApplicationException)
                {
                    // for whatever reason, this key didnt refresh so well.  we'll just remove it from the cache.
                    interfacesToDelete.Add(key);
                    continue;
                }

                // has the interface changed?
                InterfaceCacheLine cacheLine = (InterfaceCacheLine)de.Value;
                if (value.ToString() != cacheLine._value.ToString())
                {
                    // if the interface has changed, but Config.InterfaceChange
                    // is null (which means no delegates have been attached to the Event) then
                    // we can't commit this change to the cache, because we didn't get approval
                    // from the client code. So mark this cache line as dirty, log an event,
                    // and move along to the next cache line
                    if (InterfaceChange == null)
                    {
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                        LogInterfaceChangeNoHandlerEvent(key, cacheLine._value, value);
                        continue;
                    }

                    // if we get here, InterfaceChange is not null, so we
                    // we signal the Event to notifiy the client code of the change.
                    // first we set _approveInterfaceChange to true, so we can
                    // see if any of the event handlers vetoed the change
                    InterfaceChangeEventArgs eventArgs
                        = new InterfaceChangeEventArgs(
                            key._environment,
                            key._server,
                            key._iface,
                            cacheLine._value,
                            value);

                    _approveInterfaceChange = true;

                    // we want to wrap this in a try catch block, so if any
                    // registered handlers throw an exception we behave in
                    // a predictable fashion
                    try
                    {
                        OnInterfaceChange(eventArgs);
                    }
                    catch (Exception e)
                    {
                        // Log that the exception was thrown and then treat
                        // this as a rejected change
                        LogInterfaceChangeExceptionEvent(key, cacheLine._value, value, e);

                        _approveInterfaceChange = false;
                    }

                    // if _approveInterfaceChange is still true, then none of the
                    // VirtualChangeEventHandler delegates called VetoInterfaceChange,
                    // therefore we can commit the change to the cache
                    if (_approveInterfaceChange)
                    {
                        LogInterfaceChangeAcceptedEvent(key, cacheLine._value, value);

                        cacheLine._value = value;
                    }
                    else
                    {
                        // if _approveInterfaceChange is now false, one or more of the
                        // InterfaceChangeEventHandler delegates called VetoInterfaceChange,
                        // therefore we should flag this cache line as dirty, and log
                        // an NT event
                        LogInterfaceChangeRejectedEvent(key, cacheLine._value, value);

                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                    }
                }
                else if (cacheLine._dirty)
                {
                    //  In this case the values are equal but the cacheline is currently marked dirty
                    //  This means the value has been returned to its original value, clear the
                    //  dirty flag.
                    LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                    try
                    {
                        cacheLine._dirty = false;
                        cacheLine._lastEvent = DateTime.MinValue;
                        cacheLine._newValue = null;
                    }
                    finally
                    {
                        _rwLock.DowngradeFromWriterLock(ref lc);
                    }
                }
            }

            // remove any keys that didnt refresh.
            lock (InterfaceCache)
            {
                foreach (InterfaceKey key in interfacesToDelete)
                {
                    InterfaceCache.Remove(key);
                }
            }
        }

        private void LogInterfaceChangeAcceptedEvent(
            InterfaceKey key,
            IInterfaceInfo oldValue,
        IInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_26,
                "An interface change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Server: " + key._server + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceChangeRejectedEvent(
            InterfaceKey key,
            IInterfaceInfo oldValue,
        IInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_103,
                "An interface change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Server: " + key._server + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceChangeNoHandlerEvent(
            InterfaceKey key,
            IInterfaceInfo oldValue,
        IInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_104,
                "An interface change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Server: " + key._server + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceChangeExceptionEvent(
            InterfaceKey key,
            IInterfaceInfo oldValue,
        IInterfaceInfo newValue,
        Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_105,
                "An interface change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Server: " + key._server + "\n"
                + "Interface: " + key._iface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogStaleInterfaceEvent(
            InterfaceKey key,
            InterfaceCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_106,
                    "This component is not using the latest interface information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "Server: " + key._server + "\n"
                    + "Interface: " + key._iface + "\n"
                    + "Stale Value: " + cacheLine._value.ToString() + "\n"
                    + "New Value: " + cacheLine._newValue.ToString() + "\n");

                // remember the current time...
                cacheLine._lastEvent = DateTime.Now;
            }
        }

        // Retrieves the information required to reach an interface on a particular server
        private IInterfaceInfo GetInterfaceFromDB(
            string environment,
            string server,
        string iface)
        {
            if (environment == null)
            {
                ArgumentNullException e = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_107, e + "\n" + System.Environment.StackTrace);
                throw e;
            }

            if (server == null)
            {
                ArgumentNullException e = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_108, e + "\n" + System.Environment.StackTrace);
                throw e;
            }

#if TEST
        if (_overrides.Contains(server + "_" + iface.ToString()))
        {
            return (IInterfaceInfo)_overrides[server + "_" + iface.ToString()];
        }

#endif

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();
                SqlDataReader reader;
                InterfaceInfo interfaceInfo;

                // This proc gets the default interface info from t_interfaces
                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_interface";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;
                cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = iface;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = ComponentName;

                using (reader = cmd.ExecuteReader())
                {
                    if (reader != null && !reader.Read())
                    {
                        ApplicationException ae = new ApplicationException("Interface '"
                                                                           + iface
                                                                           + "' not present on server '"
                                                                           + server
                                                                           + "' for environment '"
                                                                           + environment
                                                                           + "'");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_109,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    interfaceInfo = CreateInterfaceInfo(server, reader);
                }

                OverrideInterfaceInfo(server, iface, interfaceInfo, npdbConnection);

                return interfaceInfo;
            }
        }


        // Adds the information regarding an interface on a particular server
        private IInterfaceInfo AddServerInterfaceToDB(
            string environment,
            string server,
            string iface)
        {
            ValidateParameterIsNull(environment, "environment", ConfigEvent.Id.COMMON_CONFIG_107);
            ValidateParameterIsNull(server, "server", ConfigEvent.Id.COMMON_CONFIG_108);

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();
                SqlDataReader reader;
                InterfaceInfo interfaceInfo;

                // This proc gets the default interface info from t_interfaces
                using (reader = AddServerInterface(npdbConnection, environment, server, iface))
                {
                    if (!reader.Read())
                    {
                        ApplicationException ae = new ApplicationException("Unable to add Interface '"
                                                                           + iface
                                                                           + "' on server '"
                                                                           + server
                                                                           + "'");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_109,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    interfaceInfo = CreateInterfaceInfo(server, reader);
                }

                OverrideInterfaceInfo(server, iface, interfaceInfo, npdbConnection);

                return interfaceInfo;
            }
        }


        // Adds the information regarding an interface on a particular server
        private void RemoveServerInterfaceFromDB(
            string environment,
            string server,
            string iface)
        {
            ValidateParameterIsNull(environment, "environment", ConfigEvent.Id.COMMON_CONFIG_107);
            ValidateParameterIsNull(server, "server", ConfigEvent.Id.COMMON_CONFIG_108);

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                // This proc gets the default interface info from t_interfaces
                RemoveServerInterface(npdbConnection, environment, server, iface);
            }
        }


        private void OverrideInterfaceInfo(string server, string iface, InterfaceInfo interfaceInfo, SqlConnection npdbConnection)
        {
            // now, get any environment type overrides and apply them
            SqlDataReader reader = GetEnvironmentTypeInterfaceOverrides(npdbConnection, iface);
            if (reader.Read())
            {
                OverrideInterfaceInfoOnEnvironmentType(interfaceInfo, reader);
            }
            reader.Close();


            // now, get any environment overrides and apply them
            reader = GetEnvironmentInterfaceOverrides(npdbConnection, iface);
            if (reader.Read())
            {
                OverrideInterfaceInfoOnEnvironment(interfaceInfo, reader);
            }
            reader.Close();


            // now, get any server overrides and apply them
            reader = GetServerInterfaceOverrides(npdbConnection, server, iface);
            if (reader.Read())
            {
                OverrideInterfaceInfoOnServer(interfaceInfo, reader);
            }
            reader.Close();

        }


        private static void OverrideInterfaceInfoOnServer(InterfaceInfo interfaceInfo, IDataRecord reader)
        {

            // there is an override row, so apply anything that's not null
            if (reader["i_port"] != DBNull.Value)
            {
                interfaceInfo.Port = (Int32)reader["i_port"];
            }

            if (reader["i_port_end"] != DBNull.Value)
            {
                interfaceInfo.PortEnd = (Int32)reader["i_port_end"];
            }

            if (reader["vc_vdir"] != DBNull.Value)
            {
                interfaceInfo.VDir = (string)reader["vc_vdir"];
            }

            if (reader["vc_dbname"] != DBNull.Value)
            {
                interfaceInfo.DBName = (string)reader["vc_dbname"];
            }

            if (reader["vc_sharename"] != DBNull.Value)
            {
                interfaceInfo.Sharename = (string)reader["vc_sharename"];
            }

            if (reader["i_timeout"] != DBNull.Value)
            {
                interfaceInfo.Timeout = (Int32)reader["i_timeout"];
            }

            if (reader["vc_info1"] != DBNull.Value)
            {
                interfaceInfo.Info1 = (string)reader["vc_info1"];
            }

            if (reader["vc_info2"] != DBNull.Value)
            {
                interfaceInfo.Info2 = (string)reader["vc_info2"];
            }
        }

        private static void OverrideInterfaceInfoOnEnvironment(InterfaceInfo interfaceInfo, IDataRecord reader)
        {

            // there is an override row, so apply anything that's not null
            if (reader["i_port"] != DBNull.Value)
            {
                interfaceInfo.Port = (Int32)reader["i_port"];
            }

            if (reader["i_port_end"] != DBNull.Value)
            {
                interfaceInfo.PortEnd = (Int32)reader["i_port_end"];
            }

            if (reader["vc_vdir"] != DBNull.Value)
            {
                interfaceInfo.VDir = (string)reader["vc_vdir"];
            }

            if (reader["vc_dbname"] != DBNull.Value)
            {
                interfaceInfo.DBName = (string)reader["vc_dbname"];
            }

            if (reader["vc_sharename"] != DBNull.Value)
            {
                interfaceInfo.Sharename = (string)reader["vc_sharename"];
            }

            if (reader["i_timeout"] != DBNull.Value)
            {
                interfaceInfo.Timeout = (Int32)reader["i_timeout"];
            }

            if (reader["vc_info1"] != DBNull.Value)
            {
                interfaceInfo.Info1 = (string)reader["vc_info1"];
            }

            if (reader["vc_info2"] != DBNull.Value)
            {
                interfaceInfo.Info2 = (string)reader["vc_info2"];
            }
        }

        private static void OverrideInterfaceInfoOnEnvironmentType(InterfaceInfo interfaceInfo, IDataRecord reader)
        {

            // there is an override row, so apply anything that's not null
            if (reader["i_port"] != DBNull.Value)
            {
                interfaceInfo.Port = (Int32)reader["i_port"];
            }

            if (reader["i_port_end"] != DBNull.Value)
            {
                interfaceInfo.PortEnd = (Int32)reader["i_port_end"];
            }

            if (reader["vc_vdir"] != DBNull.Value)
            {
                interfaceInfo.VDir = (string)reader["vc_vdir"];
            }

            if (reader["vc_dbname"] != DBNull.Value)
            {
                interfaceInfo.DBName = (string)reader["vc_dbname"];
            }

            if (reader["vc_sharename"] != DBNull.Value)
            {
                interfaceInfo.Sharename = (string)reader["vc_sharename"];
            }

            if (reader["i_timeout"] != DBNull.Value)
            {
                interfaceInfo.Timeout = (Int32)reader["i_timeout"];
            }

            if (reader["vc_info1"] != DBNull.Value)
            {
                interfaceInfo.Info1 = (string)reader["vc_info1"];
            }

            if (reader["vc_info2"] != DBNull.Value)
            {
                interfaceInfo.Info2 = (string)reader["vc_info2"];
            }
        }

        private InterfaceInfo CreateInterfaceInfo(string server, SqlDataReader reader)
        {
            InterfaceInfo interfaceInfo = new InterfaceInfo();

            interfaceInfo.ServerName = server.ToUpper();
            interfaceInfo.Interface = (string)reader["vc_interface"];

            // vc_protocol is declared as not null
            interfaceInfo.Protocol = (string)reader["vc_protocol"];

            // vc_ip is declared as not null, but could be invalid
            try
            {
                interfaceInfo.IPAddress = IPAddress.Parse((string)reader["vc_ip"]);
            }
            catch (Exception e)
            {
                ApplicationException ae = new ApplicationException(
                    "Could not parse vc_ip as an IPAddress, value: "
                    + (string)reader["vc_ip"],
                    e);
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_111, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // vc_ip_netmask may be null or invalid
            if (reader["vc_ip_netmask"] != DBNull.Value)
            {
                try
                {
                    interfaceInfo.IPNetMask = IPAddress.Parse((string)reader["vc_ip_netmask"]);
                }
                catch (Exception e)
                {
                    ApplicationException ae = new ApplicationException(
                        "Could not parse vc_ip_netmask as an IPAddress, value: "
                        + (string)reader["vc_ip_netmask"],
                        e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_112, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }

            // vc_ip_default_gateway may be null or invalid
            if (reader["vc_ip_default_gateway"] != DBNull.Value)
            {
                try
                {
                    interfaceInfo.IPDefaultGateway = IPAddress.Parse((string)reader["vc_ip_default_gateway"]);
                }
                catch (Exception e)
                {
                    ApplicationException ae = new ApplicationException(
                        "Could not parse vc_ip_netmask as an IPAddress, value: "
                        + (string)reader["vc_ip_netmask"],
                        e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_113, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }

            // i_port may be null
            if (reader["i_port"] != DBNull.Value)
            {
                interfaceInfo.Port = (Int32)reader["i_port"];
            }

            // i_port_end may be null
            if (reader["i_port_end"] != DBNull.Value)
            {
                interfaceInfo.PortEnd = (Int32)reader["i_port_end"];
            }

            // vc_vsite may be null
            if (reader["vc_vsite"] != DBNull.Value)
            {
                interfaceInfo.VSite = (string)reader["vc_vsite"];
            }

            // i_vsite_id may be null
            if (reader["i_vsite_id"] != DBNull.Value)
            {
                interfaceInfo.VSiteId = (Int32)reader["i_vsite_id"];
            }

            // vc_vdir may be null
            if (reader["vc_vdir"] != DBNull.Value)
            {
                interfaceInfo.VDir = (string)reader["vc_vdir"];
            }

            // vc_dbname may be null
            if (reader["vc_dbname"] != DBNull.Value)
            {
                interfaceInfo.DBName = (string)reader["vc_dbname"];
            }

            // vc_sharename may be null
            if (reader["vc_sharename"] != DBNull.Value)
            {
                interfaceInfo.Sharename = (string)reader["vc_sharename"];
            }

            // i_timeout may be null
            if (reader["i_timeout"] != DBNull.Value)
            {
                interfaceInfo.Timeout = (Int32)reader["i_timeout"];
            }

            // i_service_id may be null
            if (reader["i_service_id"] != DBNull.Value)
            {
                interfaceInfo.ServiceId = (Int32)reader["i_service_id"];
            }

            // vc_service_name may be null
            if (reader["vc_service_name"] != DBNull.Value)
            {
                interfaceInfo.ServiceName = (string)reader["vc_service_name"];
            }

            // vc_mac may be null
            if (reader["vc_mac"] != DBNull.Value)
            {
                interfaceInfo.Mac = (string)reader["vc_mac"];
            }

            // vc_sg_ip_begin may be null or invalid
            if (reader["vc_sg_ip_begin"] != DBNull.Value)
            {
                try
                {
                    interfaceInfo.SgIpAddressBegin = IPAddress.Parse((string)reader["vc_sg_ip_begin"]);
                }
                catch (Exception e)
                {
                    ApplicationException ae = new ApplicationException(
                        "Could not parse vc_sg_ip_begin as an IPAddress, value: "
                        + (string)reader["vc_sg_ip_begin"],
                        e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_114, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }

            // vc_sg_ip_end may be null or invalid
            if (reader["vc_sg_ip_end"] != DBNull.Value)
            {
                try
                {
                    interfaceInfo.SgIpAddressEnd = IPAddress.Parse((string)reader["vc_sg_ip_end"]);
                }
                catch (Exception e)
                {
                    ApplicationException ae = new ApplicationException(
                        "Could not parse vc_sg_ip_end as an IPAddress, value: "
                        + (string)reader["vc_sg_ip_end"],
                        e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_115, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }

            // i_sg_port_begin may be null
            if (reader["i_sg_port_begin"] != DBNull.Value)
            {
                interfaceInfo.SgPortBegin = (Int32)reader["i_sg_port_begin"];
            }

            // i_sg_port_end may be null
            if (reader["i_sg_port_end"] != DBNull.Value)
            {
                interfaceInfo.SgPortEnd = (Int32)reader["i_sg_port_end"];
            }

            // b_need_sg_info may be null
            if (reader["b_need_sg_info"] != DBNull.Value)
            {
                interfaceInfo.NeedSGInfo = (bool)reader["b_need_sg_info"];
            }

            // vc_wiretap_ip may be null or invalid
            if (reader["vc_wiretap_ip"] != DBNull.Value)
            {
                try
                {
                    interfaceInfo.WiretapIpAddress = IPAddress.Parse((string)reader["vc_wiretap_ip"]);
                }
                catch (Exception e)
                {
                    ApplicationException ae = new ApplicationException(
                        "Could not parse vc_wiretap_ip as an IPAddress, value: "
                        + (string)reader["vc_wiretap_ip"],
                        e);
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_116, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
                }
            }

            // b_disabled may be null
            if (reader["b_disabled"] != DBNull.Value)
            {
                interfaceInfo.NicDisabled = (bool)reader["b_disabled"];
            }

            // vc_username may be null
            if (reader["vc_username"] != DBNull.Value)
            {
                interfaceInfo.Username = (string)reader["vc_username"];
                interfaceInfo.Username = interfaceInfo.Username.Replace("%COMPUTERNAME%", System.Environment.MachineName);
            }

            // vc_password may be null
            if (reader["vc_password"] != DBNull.Value)
            {
                interfaceInfo.Password = (string)reader["vc_password"];
            }

            // vc_info1 may be null
            if (reader["vc_info1"] != DBNull.Value)
            {
                interfaceInfo.Info1 = (string)reader["vc_info1"];
            }

            // vc_info2 may be null
            if (reader["vc_info2"] != DBNull.Value)
            {
                interfaceInfo.Info2 = (string)reader["vc_info2"];
            }

            // i_min_connection_pool_size may be null
            if (reader["i_min_connection_pool_size"] != DBNull.Value)
            {
                interfaceInfo.MinConnectionPoolSize = (Int32)reader["i_min_connection_pool_size"];
            }

            // i_max_connection_pool_size may be null
            if (reader["i_max_connection_pool_size"] != DBNull.Value)
            {
                interfaceInfo.MaxConnectionPoolSize = (Int32)reader["i_max_connection_pool_size"];
            }

            // i_load_balance_timeout may be null
            if (reader["i_load_balance_timeout"] != DBNull.Value)
            {
                interfaceInfo.LoadBalanceTimeout = (Int32)reader["i_load_balance_timeout"];
            }

            // i_connection_timeout may be null
            if (reader["i_connection_timeout"] != DBNull.Value)
            {
                interfaceInfo.ConnectionTimeout = (Int32)reader["i_connection_timeout"];
            }

            // Do we have another result set?
            if (reader.NextResult())
            {
                // Generic Notification Interfaces are stored here
                while (reader.Read())
                {
                    string vc_notification = (string)reader["vc_notification"];
                    string vc_url          = (string)reader["vc_url"];

                    interfaceInfo.AddNotificationUrl( vc_notification, vc_url );
                }
            }

            return interfaceInfo;
        }

        // Retrieves the information required to reach a particular interface,
        // when the caller expects only one server to expose that interface.
        // A good example of when this might be used is when querying for
        // a non-partitioned database interface. The interface is not virtual,
        // but there will still only be one instance of that interface because
        // the data is not partitioned. If more than one server exposes the
        // specified interface, then an ApplicationException will be thrown
        public IInterfaceInfo GetSingleInterface(string iface)
        {
            string[] servers = GetServerListByInterface(iface);
            if (servers.Length == 0)
            {
                ApplicationException ae = new ApplicationException("Could not find Interface '"
                    + iface
                    + "' on any Server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_117, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }
            if (servers.Length > 1)
            {
                ApplicationException ae = new ApplicationException("More than one Server was found exposing Interface '"
                    + iface
                    + "' when only one was expected");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_118, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            return GetInterface(servers[0], iface);
        }

        public IBucketServer GetBucketServer(string iface, uint bucket)
        {
            return GetTitleBucketServer(iface, 0, bucket);
        }

        public IBucketServer GetTitleBucketServer(
            string iface,
            uint titleId,
            uint bucket)
        {
            return GetInterfaceBucketFromCache(Environment, iface, titleId, bucket);
        }

        // attach InterfaceBucketChangeEventHandler delegates to this event to be notified
        // when interface bucket info changes in NPDB
        public event InterfaceBucketChangeEventHandler InterfaceBucketChange;
        protected void OnInterfaceBucketChange(InterfaceBucketChangeEventArgs e)
        {
            InterfaceBucketChange(null, e);
        }

        // if the InterfaceBucketChangeHandler wants to veto the change, it calls
        // VetoInterfaceBucketChange, which sets the _approveInterfaceBucketChange
        // flag to false
        private bool _approveInterfaceBucketChange = true;
        public void VetoInterfaceBucketChange()
        {
            // InterfaceBucketChangeEventHandlers call this method if they
            // need to indicate that the interface change indicated by
            // the InterfaceBucketChangeEventArgs should not be committed
            // to the cache
            _approveInterfaceBucketChange = false;
        }

        // the virtual interface cache is implemented as a hashtable, where the
        // keys are InterfaceBucketKey objects and the values are InterfaceBucketCacheLine
        // objects.
        private Hashtable _interfaceBucketCache;
        private class InterfaceBucketKey : IComparable
        {
            public string _environment;
            public string _iface;
            public uint _titleId;
            public uint _bucket;

            public InterfaceBucketKey()
            {

            }

            public InterfaceBucketKey(string szEnvironment, string szInterface, uint titleId, uint bucketId)
            {
                _environment = szEnvironment;
                _iface   = szInterface;
                _titleId = titleId;
                _bucket  = bucketId;
            }

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _iface.GetHashCode()
                    + _titleId.GetHashCode()
                    + _bucket.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _iface + ","
                    + _titleId + ","
                    + _bucket;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public string ToXmlBatchQueryFormat()
            {
                return String.Format(   @"<a vc_environment=""{0}"" vc_interface=""{1}"" i_title_id=""{2}"" i_bucket=""{3}""/>",
                                        _environment,
                                        _iface,
                                        (int)_titleId,  // cast to signed integer, so that we don't overflow the signed column in sql
                                        _bucket
                                     );
            }

            public int CompareTo(object o)
            {
                if (typeof(InterfaceBucketKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to InterfaceBucketKey.CompareTo is not a InterfaceBucketKey");
                }

                InterfaceBucketKey key = (InterfaceBucketKey)o;
                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                int ifaceCompare = String.Compare(_iface, key._iface, false, CultureInfo.InvariantCulture);
                if (ifaceCompare != 0)
                {
                    return ifaceCompare;
                }

                // interfaces are equal

                if (_titleId < key._titleId)
                {
                    return -1;
                }
                if (_titleId > key._titleId)
                {
                    return 1;
                }
                // titleids are equal

                if (_bucket < key._bucket)
                {
                    return -1;
                }
                if (_bucket > key._bucket)
                {
                    return 1;
                }
                // buckets are equal

                return 0;
            }

        }

        private class InterfaceBucketCacheLine
        {
            public IBucketServer _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public IBucketServer _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return _value.ToString() + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + (_newValue == null ? "<null>" : _newValue.ToString());
            }
        }

        private Hashtable InterfaceBucketCache
        {
            get
            {
                if (_interfaceBucketCache != null)
                {
                    return _interfaceBucketCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_interfaceBucketCache != null)
                    {
                        return _interfaceBucketCache;
                    }

                    _interfaceBucketCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _interfaceBucketCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        // gets the interface bucket information from the cache if present,
        // or from the database if not present, and adds that information to the
        // cache. If the cache does not exist, it is created
        private IBucketServer GetInterfaceBucketFromCache(
            string environment,
            string iface,
            uint titleId,
            uint bucket)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_119, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested interface bucket
            InterfaceBucketKey key = new InterfaceBucketKey();
            key._environment = environment;
            key._iface = iface;
            key._titleId = titleId;
            key._bucket = bucket;

            if (InterfaceBucketCache.ContainsKey(key))
            {
                InterfaceBucketCacheLine cacheLine = (InterfaceBucketCacheLine)InterfaceBucketCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleInterfaceBucketEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            //hit the database
            Hashtable htBucketValuesFromNpdb = NpdbAccess.GetBatchBucketsFromDB(NpdbConnectionString, key.ToXmlBatchQueryFormat());
            IBucketServer value = (IBucketServer) htBucketValuesFromNpdb[key];

            if (null == value)
            {
                string szMessage = String.Format("Specified interface bucket was not found.This probably indicates a configuration error.  Details below.\nInterface {0} TitleID {1} Bucket {2}", iface, titleId, bucket);

                ApplicationException ae = new ApplicationException(szMessage);

                throw ae;
            }


            InterfaceBucketCacheLine newCacheLine = new InterfaceBucketCacheLine();

            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock(InterfaceBucketCache)
            {
                InterfaceBucketCache[key] = newCacheLine;
            }

            return value;
        }

        private void RefreshInterfaceBuckets()
        {
            StringBuilder xml = new StringBuilder();

            int nBatchCount = 0;

            // First - Construct an xml
            foreach (DictionaryEntry de in InterfaceBucketCache)
            {
                try
                {
                    InterfaceBucketKey key = (InterfaceBucketKey) de.Key;

                    xml.Append(key.ToXmlBatchQueryFormat());
                    nBatchCount = nBatchCount + 1;
                }
                catch (Exception e)
                {
                    LogNtEvent(ConfigEvent.Id.COMMON_BUCKETS_BATCH_CONSTRUCTION, e.Message);
                }
            }

            Hashtable htBucketValuesFromNpdb = null;

            // Second - Perform database transaction
            if (xml.Length > 0)
            {
                try
                {
                    string szXmlQuery = xml.ToString();

                    LogNtEvent(ConfigEvent.Id.COMMON_BUCKET_COUNT,
                               String.Format("Querying {0} number of buckets at once from NPDB", nBatchCount));

                    htBucketValuesFromNpdb = NpdbAccess.GetBatchBucketsFromDB(NpdbConnectionString, szXmlQuery);
                }
                catch (Exception e)
                {
                    LogNtEvent(ConfigEvent.Id.COMMON_BUCKET_BATCH_QUERY, e.Message);
                }
            }

            // Third - Analyze Result
            if (null != htBucketValuesFromNpdb)
            {
                foreach (DictionaryEntry deResult in htBucketValuesFromNpdb)
                {
                    InterfaceBucketKey key = (InterfaceBucketKey) deResult.Key;
                    InterfaceBucketCacheLine cacheLine = (InterfaceBucketCacheLine) InterfaceBucketCache[key];

                    if (null != cacheLine)
                    {
                        IBucketServer value = (IBucketServer) deResult.Value;

                        if (value.ToString() != cacheLine._value.ToString())
                        {
                            // if the interface bucket has changed, but Config.InterfaceBucketChange
                            // is null (which means no delegates have been attached to the Event) then
                            // we can't commit this change to the cache, because we didn't get approval
                            // from the client code. So mark this cache line as dirty, log an event,
                            // and move along to the next cache line
                            if (InterfaceBucketChange == null)
                            {
                                cacheLine._dirty = true;
                                cacheLine._newValue = value;
                                LogInterfaceBucketChangeNoHandlerEvent(key, cacheLine._value, value);
                                continue;
                            }

                            // if we get here, InterfaceBucketChange is not null, so we
                            // we signal the Event to notify the client code of the change.
                            // first we set _approveInterfaceBucketChange to true, so we can
                            // see if any of the event handlers vetoed the change
                            InterfaceBucketChangeEventArgs eventArgs
                                = new InterfaceBucketChangeEventArgs(
                                    key._environment,
                                    key._titleId,
                                    key._bucket,
                                    key._iface,
                                    cacheLine._value,
                                    value);

                            _approveInterfaceBucketChange = true;

                            // we want to wrap this in a try catch block, so if any
                            // registered handlers throw an exception we behave in
                            // a predictable fashion
                            try
                            {
                                OnInterfaceBucketChange(eventArgs);
                            }
                            catch (Exception e)
                            {
                                // Log that the exception was thrown and then treat
                                // this as a rejected change
                                LogInterfaceBucketChangeExceptionEvent(key, cacheLine._value, value, e);
                                _approveInterfaceBucketChange = false;
                            }

                            // if _approveInterfaceBucketChange is still true, then none of the
                            // InterfaceBucketChangeEventHandler delegates called VetoInterfaceBucketChange,
                            // therefore we can commit the change to the cache
                            if (_approveInterfaceBucketChange)
                            {
                                LogInterfaceBucketChangeAcceptedEvent(key, cacheLine._value, value);
                                cacheLine._value = value;
                            }
                            else
                            {
                                // if _approveInterfaceBucketChange is now false, one or more of the
                                // InterfaceBucketChangeEventHandler delegates called VetoInterfaceBucketChange,
                                // therefore we should flag this cache line as dirty, and log
                                // an NT event
                                LogInterfaceBucketChangeRejectedEvent(key, cacheLine._value, value);
                                cacheLine._dirty = true;
                                cacheLine._newValue = value;
                            }
                        }
                        else if (cacheLine._dirty)
                        {
                            //  In this case the values are equal but the cacheline is currently marked dirty
                            //  This means the value has been returned to its original value, clear the
                            //  dirty flag.
                            LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                            try
                            {
                                cacheLine._dirty = false;
                                cacheLine._lastEvent = DateTime.MinValue;
                                cacheLine._newValue = null;
                            }
                            finally
                            {
                                _rwLock.DowngradeFromWriterLock(ref lc);
                            }
                        }
                    }
                }
            }
        }

        private void LogInterfaceBucketChangeAcceptedEvent(
            InterfaceBucketKey key,
            IBucketServer oldValue,
        IBucketServer newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_27,
                "An interface bucket change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "TitleId: " + key._titleId + "\n"
                + "Bucket: " + key._bucket + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceBucketChangeRejectedEvent(
            InterfaceBucketKey key,
            IBucketServer oldValue,
        IBucketServer newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_120,
                "An interface bucket change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "TitleId: " + key._titleId + "\n"
                + "Bucket: " + key._bucket + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceBucketChangeNoHandlerEvent(
            InterfaceBucketKey key,
            IBucketServer oldValue,
        IBucketServer newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_121,
                "An interface bucket change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "TitleId: " + key._titleId + "\n"
                + "Bucket: " + key._bucket + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogInterfaceBucketChangeExceptionEvent(
            InterfaceBucketKey key,
            IBucketServer oldValue,
        IBucketServer newValue,
        Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_122,
                "An interface bucket change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "Interface: " + key._iface + "\n"
                + "TitleId: " + key._titleId + "\n"
                + "Bucket: " + key._bucket + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogStaleInterfaceBucketEvent(
            InterfaceBucketKey key,
            InterfaceBucketCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_123,
                    "This component is not using the latest interface bucket information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "Interface: " + key._iface + "\n"
                    + "TitleId: " + key._titleId + "\n"
                    + "Bucket: " + key._bucket + "\n"
                    + "Stale Value: " + cacheLine._value.ToString() + "\n"
                    + "New Value: " + cacheLine._newValue.ToString() + "\n");

                // remember the current time...
                cacheLine._lastEvent = DateTime.Now;
            }
        }

        public uint GetBucketNum(string iface, ulong hashValue)
        {
            return (uint)(hashValue % GetBucketCount(iface));
        }

        public uint GetRandomBucketNum(string iface)
        {
            return (uint)(Rand.Next(0, (int)GetBucketCount(iface) - 1));
        }

        // We do not support changing the number of buckets on the fly.
        // the idea is that we choose the number of buckets to be large enough that
        // we can accomplish any load balancing we wish by moving a bucket from
        // one server to another. This way, we can add new servers on the fly, then
        // move buckets from existing servers to new servers using stateful
        // server migration. Therefore, we do not implement notifications like the
        // other caches in this class, because it should never change.
        private Hashtable _bucketCountCache;

        private Hashtable BucketCountCache
        {
            get
            {
                if (_bucketCountCache != null)
                {
                    return _bucketCountCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_bucketCountCache != null)
                    {
                        return _bucketCountCache;
                    }

                    _bucketCountCache = new Hashtable();

                    return _bucketCountCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        public uint GetBucketCount(string iface)
        {
            uint bucketCount;
            if (TryGetBucketCount(iface, out bucketCount)) return bucketCount;

            ApplicationException ae = new ApplicationException(
                "No interface buckets found for specified interface " + iface + ". " +
                "This probably indicates a configuration error.  Details below.\n\n" +
                "p_config_get_interface_partition_count(" + String.Join(",", new string[]
                { Environment, iface }) + ") did not return any results ! Check npdb.t_interface_buckets."
            );

            LogNtEvent(
                ConfigEvent.Id.COMMON_CONFIG_126, ae + "\n" + System.Environment.StackTrace
            );

            throw ae;
        }


        public bool TryGetBucketCount(string iface, out uint bucketCount)
        {
            if (!BucketCountCache.Contains(iface))
            {
                using (SqlConnection cxn = new SqlConnection(NpdbConnectionString))
                {
                    cxn.Open();
                    SqlCommand cmd = new SqlCommand("p_config_get_interface_partition_count", cxn);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add(new SqlParameter("@vc_environment", Environment));
                    cmd.Parameters.Add(new SqlParameter("@vc_interface", iface));
                    cmd.Parameters.Add(new SqlParameter("@i_num_buckets", 0));
                    cmd.Parameters[2].SqlDbType = SqlDbType.Int;
                    cmd.Parameters[2].Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    if (cmd.Parameters[2].Value == DBNull.Value)
                    {
                        bucketCount = 0;
                        return false;
                    }

                    lock(BucketCountCache)
                    {
                        BucketCountCache[iface] = (uint)((int)cmd.Parameters[2].Value) + 1;
                    }
                }
            }

            bucketCount = (uint) BucketCountCache[iface];
            return true;
        }

        public void CompleteMigration(string iface, uint bucket)
        {
            CompleteTitleMigration(iface, 0, bucket);
        }

        // this method does not modify the interface bucket cache - we rely on the usual
        // detection and notification procedure to take care of that
        public void CompleteTitleMigration(string iface, uint titleId, uint bucket)
        {
            using (SqlConnection cxn = new SqlConnection(NpdbConnectionString))
            {
                cxn.Open();
                SqlCommand cmd = new SqlCommand("p_config_complete_bucket_migration", cxn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add(new SqlParameter("@vc_environment", Environment));
                cmd.Parameters.Add(new SqlParameter("@vc_interface", iface));
                cmd.Parameters.Add(new SqlParameter("@i_title_id", (int)titleId));
                cmd.Parameters.Add(new SqlParameter("@i_bucket", (int)bucket));

                cmd.ExecuteNonQuery();
            }
        }

        public string[] GetVirtualInterfaceListBySite(Site site)
        {
            ApplicationException ae;
            string[] virtualInterfaces = null;
            switch (site)
            {
                case Site.main:
                    virtualInterfaces = GetVirtualInterfaceListBySite(MainSiteId);
                    break;

                case Site.same:
                    if (SiteId == 0)
                    {
                        ae = new ApplicationException("GetVirtualInterfaceListBySite(Site.same) called when current site is unknown");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_127, ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }
                    virtualInterfaces = GetVirtualInterfaceListBySite(SiteId);
                    break;

                case Site.only:
                    ae = new ApplicationException("GetVirtualInterfaceListBySite(Site.only) is not allowed");
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_128, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
            }

            return virtualInterfaces;
        }

        public string[] GetVirtualInterfaceListBySite(int siteId)
        {
            return GetVirtualInterfaceListBySiteFromCache(Environment, siteId);
        }

        // attach VirtualInterfaceListChangeEventHandler delegates to this event to be notified
        // when virtual interface lists change in NPDB
        public event VirtualInterfaceListChangeEventHandler VirtualInterfaceListChange;
        protected void OnVirtualInterfaceListChange(VirtualInterfaceListChangeEventArgs e)
        {
            if (VirtualInterfaceListChange != null)
            {
                VirtualInterfaceListChange(null, e);
            }
        }

        // if the VirtualInterfaceListChangeHandler wants to veto the change, it calls
        // VetoVirtualInterfaceListChange, which sets the _approveVirtualInterfaceListChange flag to false
        private bool _approveVirtualInterfaceListChange = true;
        public void VetoVirtualInterfaceListChange()
        {
            // VirtualInterfaceListChangeEventHandlers call this method if they
            // need to indicate that the virtual interface list change indicated by
            // the VirtualInterfaceListChangeEventArgs should not be committed
            // to the cache
            _approveVirtualInterfaceListChange = false;
        }

        // the virtual interface list cache is implemented as a hashtable, where the
        // keys are VirtualInterfaceListKey objects and the values are VirtualInterfaceListCacheLine
        // objects.
        private Hashtable _virtualInterfaceListCache;
        private class VirtualInterfaceListKey : IComparable
        {
            public string _environment;
            public int _siteId;

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _siteId.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _siteId;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(VirtualInterfaceListKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to VirtualInterfaceListKey.CompareTo is not a VirtualInterfaceListKey");
                }

                VirtualInterfaceListKey key = (VirtualInterfaceListKey)o;
                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                if (_siteId < key._siteId)
                {
                    return -1;
                }
                if (_siteId > key._siteId)
                {
                    return 1;
                }
                // siteids are equal

                return 0;
            }

        }

        private class VirtualInterfaceListCacheLine
        {
            public string[] _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public string[] _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return CollectionToString(_value) + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + CollectionToString(_newValue);
            }
        }

        private Hashtable VirtualInterfaceListCache
        {
            get
            {
                if (_virtualInterfaceListCache != null)
                {
                    return _virtualInterfaceListCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_virtualInterfaceListCache != null)
                    {
                        return _virtualInterfaceListCache;
                    }

                    _virtualInterfaceListCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _virtualInterfaceListCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        private string[] GetVirtualInterfaceListBySiteFromCache(string environment, int siteId)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_129, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested setting
            VirtualInterfaceListKey key = new VirtualInterfaceListKey();
            key._environment = environment;
            key._siteId = siteId;

            if (VirtualInterfaceListCache.ContainsKey(key))
            {
                VirtualInterfaceListCacheLine cacheLine = (VirtualInterfaceListCacheLine)VirtualInterfaceListCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleVirtualInterfaceListEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the virtual interface list was not found in the cache, so
            // get the info from the database and add it to the cache
            string[] value = GetVirtualInterfaceListBySiteFromDB(environment, siteId);

            VirtualInterfaceListCacheLine newCacheLine = new VirtualInterfaceListCacheLine();

            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock (VirtualInterfaceListCache)
            {
                VirtualInterfaceListCache[key] = newCacheLine;
            }

            return value;
        }

        private void RefreshVirtualInterfaceLists()
        {
            // for each line in the virtual interface list cache, requery that virtual interface list from NPDB
            foreach (DictionaryEntry de in VirtualInterfaceListCache)
            {
                // requery for the virtual interface list from the database
                VirtualInterfaceListKey key = (VirtualInterfaceListKey) de.Key;
                string[] value = GetVirtualInterfaceListBySiteFromDB(
                    key._environment,
                    key._siteId);
                // GetVirtualInterfaceList will throw if the virtual interface does not exist

                // has the virtual interface list changed?
                VirtualInterfaceListCacheLine cacheLine = (VirtualInterfaceListCacheLine) de.Value;
                if (!CollectionEquals(value, cacheLine._value))
                {
                    // if the virtual interface list has changed, but Config.VirtualInterfaceListChange
                    // is null (which means no delegates have been attached to the Event) then
                    // we can't commit this change to the cache, because we didn't get approval
                    // from the client code. So mark this cache line as dirty, log an event,
                    // and move along to the next cache line
                    if (VirtualInterfaceListChange == null)
                    {
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                        LogVirtualInterfaceListChangeNoHandlerEvent(key, cacheLine._value, value);
                        continue;
                    }

                    // if we get here, VirtualInterfaceListChange is not null, so we
                    // we signal the Event to notifiy the client code of the change.
                    // first we set _approveVirtualInterfaceListChange to true, so we can
                    // see if any of the event handlers vetoed the change
                    VirtualInterfaceListChangeEventArgs eventArgs
                        = new VirtualInterfaceListChangeEventArgs(
                            key._environment,
                            key._siteId,
                            cacheLine._value,
                            value);
                    _approveVirtualInterfaceListChange = true;

                    // we want to wrap this in a try catch block, so if any
                    // registered handlers throw an exception we behave in
                    // a predictable fashion
                    try
                    {
                        OnVirtualInterfaceListChange(eventArgs);
                    }
                    catch (Exception e)
                    {
                        // Log that the exception was thrown and then treat
                        // this as a rejected change
                        LogVirtualInterfaceListChangeExceptionEvent(key, cacheLine._value, value, e);
                        _approveVirtualInterfaceListChange = false;
                    }

                    // if _approveVirtualInterfaceListChange is still true, then none of the
                    // VirtualInterfaceListChangeEventHandler delegates called VetoVirtualInterfaceListChange,
                    // therefore we can commit the change to the cache
                    if (_approveVirtualInterfaceListChange)
                    {
                        LogVirtualInterfaceListChangeAcceptedEvent(key, cacheLine._value, value);
                        cacheLine._value = value;
                    }
                    else
                    {
                        // if _approveVirtualInterfaceListChange is now false, one or more of the
                        // VirtualInterfaceListChangeEventHandler delegates called VetoVirtualInterfaceListChange,
                        // therefore we should flag this cache line as dirty, and log
                        // an NT event
                        LogVirtualInterfaceListChangeRejectedEvent(key, cacheLine._value, value);
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                    }
                }
                else if (cacheLine._dirty)
                {
                    //  In this case the values are equal but the cacheline is currently marked dirty
                    //  This means the value has been returned to its original value, clear the
                    //  dirty flag.
                    cacheLine._dirty = false;
                    cacheLine._lastEvent = DateTime.MinValue;
                    cacheLine._newValue = null;
                }
            }
        }

        private void LogVirtualInterfaceListChangeAcceptedEvent(
            VirtualInterfaceListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_28,
                "A virtual interface list change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogVirtualInterfaceListChangeRejectedEvent(
            VirtualInterfaceListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_130,
                "A virtual interface list change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogVirtualInterfaceListChangeNoHandlerEvent(
            VirtualInterfaceListKey key,
            string[] oldValue,
        string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_131,
                "A virtual interface list change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogVirtualInterfaceListChangeExceptionEvent(
            VirtualInterfaceListKey key,
            string[] oldValue,
        string[] newValue,
        Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_132,
                "A virtual interface list change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n"
                + "Exception Message:" + e.Message + "\n"
                + "Exception Stack Trace:" + e.StackTrace + "\n");
        }

        private void LogStaleVirtualInterfaceListEvent(
            VirtualInterfaceListKey key,
            VirtualInterfaceListCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_133,
                    "This component is not using the latest virtual interface list information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "SiteId: " + key._siteId + "\n"
                    + "Stale Value: " + CollectionToString(cacheLine._value) + "\n"
                    + "New Value: " + CollectionToString(cacheLine._newValue) + "\n");

                // remember the current time...
                cacheLine._lastEvent = DateTime.Now;
            }
        }

        private string[] GetVirtualInterfaceListBySiteFromDB(string environment, int siteId)
        {
            SortedList virtualInterfaceList = new SortedList();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_virtual_interface_list_by_site";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@i_site_id", SqlDbType.NVarChar).Value = siteId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            string virtualInterface = (string) reader["vc_virtual_interface"];

                            // add it to the list
                            virtualInterfaceList.Add(virtualInterface, virtualInterface);
                        }
                    }
                }
            }

            // convert the sorted list to an array
            string[] virtualInterfaces = new string[virtualInterfaceList.Count];
            virtualInterfaceList.Values.CopyTo(virtualInterfaces, 0);
            return virtualInterfaces;
        }

        public IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(Site site)
        {
            ApplicationException ae;
            IVirtualInterfaceInfo[] virtualInterfaceInfos = null;
            switch (site)
            {
                case Site.main:
                    virtualInterfaceInfos = GetVirtualInterfaceInfoBySite(MainSiteId);
                    break;

                case Site.same:
                    if (SiteId == 0)
                    {
                        ae = new ApplicationException("GetVirtualInterfaceInfoBySite(Site.same) called when current site is unknown");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_135, ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }
                    virtualInterfaceInfos = GetVirtualInterfaceInfoBySite(SiteId);
                    break;

                case Site.only:
                    ae = new ApplicationException("GetVirtualInterfaceInfoBySite(Site.only) is not allowed");
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_136, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
            }

            return virtualInterfaceInfos;
        }

        public IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(int siteId)
        {
            string[] virtualInterfaces = GetVirtualInterfaceListBySite(siteId);

            IVirtualInterfaceInfo[] virtualInterfaceInfos
                = new IVirtualInterfaceInfo[virtualInterfaces.Length];

            for (int i = 0; i < virtualInterfaces.Length; ++i)
            {
                virtualInterfaceInfos[i] = GetVirtualInterface(virtualInterfaces[i], siteId);
            }

            return virtualInterfaceInfos;
        }

        // Retrieves the information required to reach a virtual interface.
        public bool TryGetVirtualInterface(string virtualInterface, out IVirtualInterfaceInfo virtualInterfaceInfo)
        {
            virtualInterfaceInfo = GetVirtualInterface(virtualInterface, Site.same, true);
            return virtualInterfaceInfo != null;
        }

        // Retrieves the information required to reach a virtual interface.
        public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface)
        {
            return GetVirtualInterface(virtualInterface, Site.same, false);
        }

        public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, Site site)
        {
            return GetVirtualInterface(virtualInterface, site, false);
        }

        private IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, Site site, bool tryGet)
        {
            ApplicationException ae;
            IVirtualInterfaceInfo virtualInterfaceInfo = null;
            switch (site)
            {
                case Site.main:
                    virtualInterfaceInfo = GetVirtualInterface(virtualInterface, MainSiteId, tryGet);
                    break;

                case Site.same:
                    if (SiteId == 0)
                    {
                        ae = new ApplicationException("GetVirtualInterface(Site.same) called when current site is unknown");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_137, ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }
                    virtualInterfaceInfo = GetVirtualInterface(virtualInterface, SiteId, tryGet);
                    break;

                case Site.only:
                    ae = new ApplicationException("GetVirtualInterface(Site.only) not yet implemented");
                    LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_138, ae + "\n" + System.Environment.StackTrace);
                    throw ae;
            }

            return virtualInterfaceInfo;
        }

        public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, int siteId)
        {
            return GetVirtualInterfaceFromCache(virtualInterface, siteId, Environment, false);
        }

        private IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, int siteId, bool tryGet)
        {
            return GetVirtualInterfaceFromCache(virtualInterface, siteId, Environment, tryGet);
        }

        // attach VirtualInterfaceChangeEventHandler delegates to this event to be notified
        // when virtual interface info changes in NPDB
        public event VirtualInterfaceChangeEventHandler VirtualInterfaceChange;
        protected void OnVirtualInterfaceChange(VirtualInterfaceChangeEventArgs e)
        {
            if (VirtualInterfaceChange != null)
            {
                VirtualInterfaceChange(null, e);
            }
        }

        // if the VirtualInterfaceChangeHandler wants to veto the change, it calls
        // VetoVirtualInterfaceChange, which sets the _approveVirtualInterfaceChange flag to false
        private bool _approveVirtualInterfaceChange = true;
        public void VetoVirtualInterfaceChange()
        {
            // VirtualInterfaceChangeEventHandlers call this method if they
            // need to indicate that the virtual interface change indicated by
            // the VirtualInterfaceChangeEventArgs should not be committed
            // to the cache
            _approveVirtualInterfaceChange = false;
        }

        // the virtual interface cache is implemented as a hashtable, where the
        // keys are VirtualInterfaceKey objects and the values are VirtualInterfaceCacheLine
        // objects.
        private Hashtable _virtualInterfaceCache;
        private class VirtualInterfaceKey : IComparable
        {
            public string _environment;
            public int _siteId;
            public string _virtualInterface;

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _siteId.GetHashCode()
                    + _virtualInterface.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _siteId + ","
                    + _virtualInterface;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(VirtualInterfaceKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to VirtualInterfaceKey.CompareTo is not a VirtualInterfaceKey");
                }

                VirtualInterfaceKey key = (VirtualInterfaceKey)o;

                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                if (_siteId < key._siteId)
                {
                    return -1;
                }
                if (_siteId > key._siteId)
                {
                    return 1;
                }
                // siteids are equal

                return String.Compare(_virtualInterface, key._virtualInterface, false, CultureInfo.InvariantCulture);
            }
        }

        private class VirtualInterfaceCacheLine
        {
            public IVirtualInterfaceInfo _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public IVirtualInterfaceInfo _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return _value.ToString() + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + (_newValue == null ? "<null>" : _newValue.ToString());
            }
        }

        private Hashtable VirtualInterfaceCache
        {
            get
            {
                if (_virtualInterfaceCache != null)
                {
                    return _virtualInterfaceCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_virtualInterfaceCache != null)
                    {
                        return _virtualInterfaceCache;
                    }

                    _virtualInterfaceCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _virtualInterfaceCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        // gets the virtual interface information from the cache if present,
        // or from the database if not present, and adds that information to the
        // cache. If the cache does not exist, it is created
        private IVirtualInterfaceInfo GetVirtualInterfaceFromCache(
            string virtualInterface,
            int siteId,
            string environment,
            bool tryGet)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_139, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested setting
            VirtualInterfaceKey key = new VirtualInterfaceKey();
            key._environment = environment;
            key._siteId = siteId;
            key._virtualInterface = virtualInterface;

            if (VirtualInterfaceCache.ContainsKey(key))
            {
                VirtualInterfaceCacheLine cacheLine = (VirtualInterfaceCacheLine)VirtualInterfaceCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleVirtualInterfaceEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the virtual interface was not found in the cache, so
            // get the info from the database and add it to the cache
            IVirtualInterfaceInfo value = GetVirtualInterfaceFromDB(
                virtualInterface,
                siteId,
                environment,
                tryGet
            );

            if (value == null) return null;
            VirtualInterfaceCacheLine newCacheLine = new VirtualInterfaceCacheLine();

            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock (VirtualInterfaceCache)
            {
                VirtualInterfaceCache[key] = newCacheLine;
            }

            return value;
        }

        private void RefreshVirtualInterfaces()
        {
            // for each line in the virtual interface cache, requery that virtual interface from NPDB
            foreach (DictionaryEntry de in VirtualInterfaceCache)
            {
                // requery for the virtual interface from the database
                VirtualInterfaceKey key = (VirtualInterfaceKey)de.Key;
                IVirtualInterfaceInfo value = GetVirtualInterfaceFromDB(
                    key._virtualInterface,
                    key._siteId,
                    key._environment,
                    false);
                // GetVirtualInterface will throw if the virtual interface does not exist

                // has the virtual interface changed?
                VirtualInterfaceCacheLine cacheLine = (VirtualInterfaceCacheLine)de.Value;
                if (value.ToString() != cacheLine._value.ToString())
                {
                    // if the virtual interface has changed, but Config.VirtualInterfaceChange
                    // is null (which means no delegates have been attached to the Event) then
                    // we can't commit this change to the cache, because we didn't get approval
                    // from the client code. So mark this cache line as dirty, log an event,
                    // and move along to the next cache line
                    if (VirtualInterfaceChange == null)
                    {
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;

                        LogVirtualInterfaceChangeNoHandlerEvent(key, cacheLine._value, value);
                        continue;
                    }

                    // if we get here, VirtualInterfaceChange is not null, so we
                    // we signal the Event to notifiy the client code of the change.
                    // first we set _approveVirtualInterfaceChange to true, so we can
                    // see if any of the event handlers vetoed the change
                    VirtualInterfaceChangeEventArgs eventArgs
                        = new VirtualInterfaceChangeEventArgs(
                            key._environment,
                            key._siteId,
                            key._virtualInterface,
                            cacheLine._value,
                            value);
                    _approveVirtualInterfaceChange = true;

                    // we want to wrap this in a try catch block, so if any
                    // registered handlers throw an exception we behave in
                    // a predictable fashion
                    try
                    {
                        OnVirtualInterfaceChange(eventArgs);
                    }
                    catch (Exception e)
                    {
                        // Log that the exception was thrown and then treat
                        // this as a rejected change
                        LogVirtualInterfaceChangeExceptionEvent(key, cacheLine._value, value, e);
                        _approveVirtualInterfaceChange = false;
                    }

                    // if _approveVirtualInterfaceChange is still true, then none of the
                    // VirtualInterfaceChangeEventHandler delegates called VetoVirtualInterfaceChange,
                    // therefore we can commit the change to the cache
                    if (_approveVirtualInterfaceChange)
                    {
                        LogVirtualInterfaceChangeAcceptedEvent(key, cacheLine._value, value);
                        cacheLine._value = value;
                    }
                    else
                    {
                        // if _approveVirtualInterfaceChange is now false, one or more of the
                        // VirtualInterfaceChangeEventHandler delegates called VetoVirtualInterfaceChange,
                        // therefore we should flag this cache line as dirty, and log
                        // an NT event
                        LogVirtualInterfaceChangeRejectedEvent(key, cacheLine._value, value);
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                    }
                }
                else if (cacheLine._dirty)
                {
                    //  In this case the values are equal but the cacheline is currently marked dirty
                    //  This means the value has been returned to its original value, clear the
                    //  dirty flag.
                    cacheLine._dirty = false;
                    cacheLine._lastEvent = DateTime.MinValue;
                    cacheLine._newValue = null;
                }
            }
        }

        private void LogVirtualInterfaceChangeAcceptedEvent(
            VirtualInterfaceKey key,
            IVirtualInterfaceInfo oldValue,
        IVirtualInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_29,
                "A virtual interface change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "VirtualInterface: " + key._virtualInterface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogVirtualInterfaceChangeRejectedEvent(VirtualInterfaceKey key, IVirtualInterfaceInfo oldValue, IVirtualInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_140,
                "A virtual interface change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "VirtualInterface: " + key._virtualInterface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogVirtualInterfaceChangeNoHandlerEvent(VirtualInterfaceKey key, IVirtualInterfaceInfo oldValue, IVirtualInterfaceInfo newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_141,
                "A virtual interface change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "VirtualInterface: " + key._virtualInterface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n");
        }

        private void LogVirtualInterfaceChangeExceptionEvent(
            VirtualInterfaceKey key,
            IVirtualInterfaceInfo oldValue,
            IVirtualInterfaceInfo newValue,
            Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_142,
                "A virtual interface change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "VirtualInterface: " + key._virtualInterface + "\n"
                + "Old Value: " + oldValue.ToString() + "\n"
                + "New Value: " + newValue.ToString() + "\n"
                + "Exception Message:" + e.Message + "\n"
                + "Exception Stack Trace:" + e.StackTrace + "\n");
        }

        private void LogStaleVirtualInterfaceEvent(VirtualInterfaceKey key, VirtualInterfaceCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_143,
                    "This component is not using the latest virtual interface information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "SiteId: " + key._siteId + "\n"
                    + "VirtualInterface: " + key._virtualInterface + "\n"
                    + "Stale Value: " + cacheLine._value.ToString() + "\n"
                    + "New Value: " + cacheLine._newValue.ToString() + "\n");

                // remember the current time...
                cacheLine._lastEvent = DateTime.Now;
            }
        }

        // Get the virtual interface information directly from the database
        private IVirtualInterfaceInfo GetVirtualInterfaceFromDB(
            string virtualInterface,
            int siteId,
            string environment,
            bool tryGet)
        {
            // default contructor inits everything to null or invalid values. These will be used
            // if no value is provided in NPDB for a particular value
            VirtualInterfaceInfo virtualInterfaceInfo = new VirtualInterfaceInfo();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_virtual_interface";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@i_site_id", SqlDbType.NVarChar).Value = siteId;
                cmd.Parameters.Add("@vc_virtual_interface", SqlDbType.NVarChar).Value = virtualInterface;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = ComponentName;

                SqlDataReader reader;
                
                using(reader = cmd.ExecuteReader())
                {
                    if(reader != null)
                    {
                        if (!reader.Read())
                        {
                            if (tryGet) return null;

                            ApplicationException ae = new ApplicationException("VirtualInterface '"
                                + virtualInterface
                                + "' not present in site id "
                                + siteId);
                            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_144, ae + "\n" + System.Environment.StackTrace);
                            throw ae;
                        }

                        // if it's returned by the stored proc, it can't be null
                        virtualInterfaceInfo.VirtualInterface = (string)reader["vc_virtual_interface"];

                        // if it's returned by the stored proc, it can't be null
                        virtualInterfaceInfo.Interface = (string)reader["vc_interface"];

                        // vc_protocol is declared as not null
                        virtualInterfaceInfo.Protocol = (string)reader["vc_protocol"];

                        // vc_ip may be null, and could be invalid
                        if (reader["vc_ip"] != DBNull.Value)
                        {
                            try
                            {
                                virtualInterfaceInfo.IPAddressString = (string)reader["vc_ip"];
                            }
                            catch (Exception e)
                            {
                                ApplicationException ae = new ApplicationException(
                                    "Could not parse vc_ip as an IPAddress, value: "
                                    + (string)reader["vc_ip"],
                                    e);
                                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_147, ae + "\n" + System.Environment.StackTrace);
                                throw ae;
                            }
                        }

                        // i_port may be null
                        if (reader["i_port"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Port = (Int32)reader["i_port"];
                        }

                        // i_port_end may be null
                        if (reader["i_port_end"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.PortEnd = (Int32)reader["i_port_end"];
                        }

                        // vc_vdir may be null
                        if (reader["vc_vdir"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.VDir = (string)reader["vc_vdir"];
                        }

                        // vc_webstore_app may be null
                        if (reader["vc_webstore_app"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.WebstoreApp = (string)reader["vc_webstore_app"];
                        }

                        // i_timeout may be null
                        if (reader["i_timeout"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Timeout = (Int32)reader["i_timeout"];
                        }

                        // i_service_id may be null
                        if (reader["i_service_id"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.ServiceId = (Int32)reader["i_service_id"];
                        }

                        // old version of this stored proc will not return this column. Until we have
                        // regular builds of testnet, I'll squash the exception that indicates the
                        // column is not returned. This will allow developers to deploy private
                        // builds that include this new config code without requiring NPDB to be updated
                        try
                        {
                            // vc_service_name may be null
                            if (reader["vc_service_name"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.ServiceName = (string)reader["vc_service_name"];
                            }
                        }
                        catch (IndexOutOfRangeException)
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        // old version of this stored proc will not return this column. Until we have
                        // regular builds of testnet, I'll squash the exception that indicates the
                        // column is not returned. This will allow developers to deploy private
                        // builds that include this new config code without requiring NPDB to be updated
                        try
                        {
                            // b_need_sg_info may be null
                            if (reader["b_need_sg_info"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.NeedSGInfo = (bool)reader["b_need_sg_info"];
                            }
                        }
                        catch (IndexOutOfRangeException)
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        // i_internet_port may be null
                        if (reader["i_internet_port"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.InternetPort = (Int32)reader["i_internet_port"];
                        }

                        // i_internet_port_end may be null
                        if (reader["i_internet_port_end"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.InternetPortEnd = (Int32)reader["i_internet_port_end"];
                        }

                        // vc_info1 may be null
                        if (reader["vc_info1"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info1 = (string)reader["vc_info1"];
                        }

                        // vc_info2 may be null
                        if (reader["vc_info2"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info2 = (string)reader["vc_info2"];
                        }
                        // i_min_connection_pool_size may be null
                        if (reader["i_min_connection_pool_size"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.MinConnectionPoolSize = (Int32)reader["i_min_connection_pool_size"];
                        }

                        // i_max_connection_pool_size may be null
                        if (reader["i_max_connection_pool_size"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.MaxConnectionPoolSize = (Int32)reader["i_max_connection_pool_size"];
                        }

                        // i_load_balance_timeout may be null
                        if (reader["i_load_balance_timeout"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.LoadBalanceTimeout = (Int32)reader["i_load_balance_timeout"];
                        }

                        // i_connection_timeout may be null
                        if (reader["i_connection_timeout"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.ConnectionTimeout = (Int32)reader["i_connection_timeout"];
                        }

                        // vc_health_xrl may be null or might not exist
                        try
                        {
                            if (reader["vc_health_xrl"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.HealthCheckUrl = (string)reader["vc_health_xrl"];
                            }
                        } 
                        catch (IndexOutOfRangeException)
                        {
                            // Ignore
                        }

                        // Do we have another result set?
                        if (reader.NextResult())
                        {
                            // Generic Notification Interfaces are stored here
                            while (reader.Read())
                            {
                                string vc_notification = (string)reader["vc_notification"];
                                string vc_url          = (string)reader["vc_url"];

                                virtualInterfaceInfo.AddNotificationUrl( vc_notification, vc_url );
                            }
                        }

                    }
                }

                // now, get any environment type overrides and apply them
                cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_environment_type_virtual_interface_overrides";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_virtual_interface", SqlDbType.NVarChar).Value = virtualInterface;
                
                using(reader = cmd.ExecuteReader())
                {
                    if (reader != null && reader.Read())
                    {
                        // there is an override row, so apply anything that's not null
                        if (reader["i_port"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Port = (Int32) reader["i_port"];
                        }

                        if (reader["i_port_end"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.PortEnd = (Int32) reader["i_port_end"];
                        }

                        if (reader["vc_vdir"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.VDir = (string) reader["vc_vdir"];
                        }

                        if (reader["vc_webstore_app"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.WebstoreApp = (string) reader["vc_webstore_app"];
                        }

                        if (reader["i_timeout"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Timeout = (Int32) reader["i_timeout"];
                        }

                        try
                        {
                            if (reader["i_internet_port"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.InternetPort = (Int32) reader["i_internet_port"];
                            }
                        }
                        catch
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        try
                        {
                            if (reader["i_internet_port_end"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.InternetPortEnd = (Int32) reader["i_internet_port_end"];
                            }
                        }
                        catch
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        if (reader["vc_info1"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info1 = (string) reader["vc_info1"];
                        }

                        if (reader["vc_info2"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info2 = (string) reader["vc_info2"];
                        }
                    }
                }

                // now, get any site overrides and apply them
                cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_site_virtual_interface_overrides";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@i_site_id", SqlDbType.NVarChar).Value = siteId;
                cmd.Parameters.Add("@vc_virtual_interface", SqlDbType.NVarChar).Value = virtualInterface;
                
                using(reader = cmd.ExecuteReader())
                {
                    if (reader != null && reader.Read())
                    {
                        // there is an override row, so apply anything that's not null
                        if (reader["i_port"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Port = (Int32) reader["i_port"];
                        }

                        if (reader["i_port_end"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.PortEnd = (Int32) reader["i_port_end"];
                        }

                        if (reader["vc_vdir"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.VDir = (string) reader["vc_vdir"];
                        }

                        if (reader["vc_webstore_app"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.WebstoreApp = (string) reader["vc_webstore_app"];
                        }

                        if (reader["i_timeout"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Timeout = (Int32) reader["i_timeout"];
                        }

                        try
                        {
                            if (reader["i_internet_port"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.InternetPort = (Int32) reader["i_internet_port"];
                            }
                        }
                        catch
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        try
                        {
                            if (reader["i_internet_port_end"] != DBNull.Value)
                            {
                                virtualInterfaceInfo.InternetPortEnd = (Int32) reader["i_internet_port_end"];
                            }
                        }
                        catch
                        {
                            // just squash the exception, which treats the column like a NULL
                        }

                        if (reader["vc_info1"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info1 = (string) reader["vc_info1"];
                        }

                        if (reader["vc_info2"] != DBNull.Value)
                        {
                            virtualInterfaceInfo.Info2 = (string) reader["vc_info2"];
                        }
                    }
                }
            }

            return virtualInterfaceInfo;
        }

        // use this API to retrieve the value for a boolean setting for the
        // current component on the current server
        public bool GetBoolSetting(string setting)
        {
            string val = GetSetting(setting);
            return Config.ConvertBoolSetting(val);
        }

        // use this API to retrieve the value for a signed integer setting for the
        // current component on the current server
        public int GetIntSetting(string setting)
        {
            string val = GetSetting(setting);
            return Int32.Parse(val);
        }

        // use this API to retrieve the value for an unsigned integer setting for the
        // current component on the current server
        public uint GetUIntSetting(string setting)
        {
            string val = GetSetting(setting);
            return UInt32.Parse(val);
        }

        // use this API to retrieve the value for an IP address as an unsigned integer setting for the
        // current component on the current server
        public uint GetUIntIpSetting(string setting)
        {
            string val = GetSetting(setting);
            return ConfigUtil.IpAddressToDword(IPAddress.Parse(val));
        }

        // use this API to retrieve the value for a signed integer setting for the
        // current component on the current server
        public long GetLongSetting(string setting)
        {
            string val = GetSetting(setting);
            return Int64.Parse(val);
        }

        // use this API to retrieve the value for an unsigned integer setting for the
        // current component on the current server
        public ulong GetULongSetting(string setting)
        {
            string val = GetSetting(setting);
            return UInt64.Parse(val);
        }

        // use this API to retrieve the value for a double precision floating point setting for the
        // current component on the current server
        public double GetDoubleSetting(string setting)
        {
            string val = GetSetting(setting);
            return Double.Parse(val);
        }

        // use this API to retrieve the value for a setting for the
        // current component on the current server
        public string GetSetting(string setting)
        {
            string value = GetSettingFromCache(
                Environment,
                SiteId,
                Server,
                Component,
                setting);

            IConfigurationOverride configOverride = this.ConfigurationOverride;
            if (configOverride != null)
                return configOverride.GetInjectedNpdbValue(setting, value);
            else
                return value;
        }

        // Gets a setting from the blob table
        public byte[] GetBlobSetting(string setting)
        {
            using (SqlConnection npdb = new SqlConnection(NpdbConnectionString))
            {
                npdb.Open();

                // Read certificate template from npdb
                SqlCommand cmd = npdb.CreateCommand();
                cmd.CommandText = "dbo.p_config_blob_get";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_config_blob_name", SqlDbType.NVarChar).Value = setting;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader == null || !reader.Read())
                    {
                        return null;
                    }

                    return reader.GetSqlBytes(0).Value;
                }
            }
        }

        // attach SettingChangeEventHandler delegates to this event to be notified
        // when settings change in NPDB
        public event SettingChangeEventHandler SettingChange;
        protected void OnSettingChange(SettingChangeEventArgs e)
        {
            if (SettingChange != null)
            {
                SettingChange(this, e);
            }
        }

        // if the SettingChangeEventHandler wants to veto the change, it calls
        // VetoSetingChange, which sets the _approveSettingsChange flag to false
        private bool _approveSettingsChange = true;
        public void VetoSettingChange()
        {
            // SettingChangeEventHandlers call this method if they
            // need to indicate that the setting change indicated by
            // the SettingChangeEventArgs should not be committed
            // to the cache
            _approveSettingsChange = false;
        }



        // the settings cache is implemented as a hashtable, where the
        // keys are SettingsKey objects and the values are SettingsCacheLine
        // objects.
        private Hashtable _settingsCache;
        private class SettingsKey : IComparable
        {
            public string _environment;
            public int _siteId;
            public string _server;
            public string _component;
            public string _setting;

            public SettingsKey()
            {

            }

            public SettingsKey(string szEnvironment, int iSiteId, string szServer, string szComponent, string szSetting)
            {
                _environment = szEnvironment;
                _siteId = iSiteId;
                _server = szServer;
                _component = szComponent;
                _setting = szSetting;
            }

            public string ToXmlBatchQueryFormat()
            {
                return String.Format(@"<a vc_setting=""{0}""/>", _setting);
            }

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                                 + _siteId.GetHashCode()
                                 + _server.GetHashCode()
                                 + _component.GetHashCode()
                                 + _setting.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                       + _siteId + ","
                       + _server + ","
                       + _component + ","
                       + _setting;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(SettingsKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to SettingsKey.CompareTo is not a SettingsKey");
                }

                SettingsKey key = (SettingsKey)o;
                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                if (_siteId < key._siteId)
                {
                    return -1;
                }
                if (_siteId > key._siteId)
                {
                    return 1;
                }
                // siteids are equal

                int serverCompare = String.Compare(_server, key._server, false, CultureInfo.InvariantCulture);
                if (serverCompare != 0)
                {
                    return serverCompare;
                }

                // servers are equal

                int componentCompare = String.Compare(_component, key._component, false, CultureInfo.InvariantCulture);
                if (componentCompare != 0)
                {
                    return componentCompare;
                }

                // components are equal

                return String.Compare(_setting, key._setting, false, CultureInfo.InvariantCulture);
            }
        }

        private class SettingsCacheLine
        {
            public string _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public string _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return _value + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + (_newValue ?? "<null>");
            }
        }

        private Hashtable SettingsCache
        {
            get
            {
                if (_settingsCache != null)
                {
                    return _settingsCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_settingsCache != null)
                    {
                        return _settingsCache;
                    }

                    _settingsCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();

                    return _settingsCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        /*
        private string SettingCacheToString()
        {
            StringBuilder sb = new StringBuilder();

            foreach (DictionaryEntry de in SettingsCache)
            {
                SettingsKey key = (SettingsKey)de.Key;
                SettingsCacheLine cacheLine = (SettingsCacheLine)de.Value;

                sb.Append(key.ToString());
                sb.Append(":");
                sb.Append(cacheLine.ToString());
                sb.Append("\n");
            }

            return sb.ToString();
        }
        */

        private string GetSettingFromCache(
            string environment,
            int siteId,
            string server,
            string component,
            string setting)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_148, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_149, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested setting
            SettingsKey key = new SettingsKey();
            key._environment = environment;
            key._siteId = siteId;
            key._server = server;
            key._component = component;
            key._setting = setting;

            if (SettingsCache.ContainsKey(key))
            {
                SettingsCacheLine cacheLine = (SettingsCacheLine)SettingsCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleSettingEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the setting was not found in the cache, so use
            // ConfigSql to get it and add it to the cache
            string value = GetSettingFromDB(
                environment,
                siteId,
                server,
                component,
                setting);

            SettingsCacheLine newCacheLine = new SettingsCacheLine();
            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock (SettingsCache)
            {
                SettingsCache[key] = newCacheLine;
            }

            return value;
        }

        internal void TryCacheSettings(
            params string[] settings)
        {
            string environment = Environment;
            int siteId = SiteId;
            string server = Server;
            string component = Component;

            StringBuilder settingsToLoad = new StringBuilder();

            foreach (string setting in settings)
            {
                SettingsKey key = new SettingsKey();
                key._environment = environment;
                key._siteId = siteId;
                key._server = server;
                key._component = component;
                key._setting = setting;

                if (!SettingsCache.ContainsKey(key))
                {
                    settingsToLoad.Append(key.ToXmlBatchQueryFormat());
                }
            }

            if (settingsToLoad.Length > 0)
            {
                Hashtable htSettingValue =
                    NpdbAccess.GetBatchSettingsFromDB(NpdbConnectionString, environment, siteId, server, component, settingsToLoad.ToString());

                foreach (SettingsKey key in htSettingValue.Keys)
                {
                    SettingsCacheLine newCacheLine = new SettingsCacheLine();
                    newCacheLine._value = (string)htSettingValue[key];
                    newCacheLine._dirty = false;

                    // set the last event time to a valid time that's far enough in the
                    // past to guarantee that if the line gets dirty, we'll log the
                    // event the first time
                    newCacheLine._lastEvent = DateTime.MinValue;

                    // save the line in the cache
                    lock (SettingsCache)
                    {
                        SettingsCache[key] = newCacheLine;
                    }
                }
            }
        }

        private void LogSettingChangeAcceptedEvent(SettingsKey key, string oldValue, string newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_30,
                "A setting change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "Setting: " + key._setting + "\n"
                + "Old Value: " + oldValue + "\n"
                + "New Value: " + newValue + "\n");
        }

        private void LogSettingChangeRejectedEvent(SettingsKey key, string oldValue, string newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_150,
                "A setting change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "Setting: " + key._setting + "\n"
                + "Old Value: " + oldValue + "\n"
                + "New Value: " + newValue + "\n");
        }

        private void LogSettingChangeNoHandlerEvent(SettingsKey key, string oldValue, string newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_151,
                "A setting change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "Setting: " + key._setting + "\n"
                + "Old Value: " + oldValue + "\n"
                + "New Value: " + newValue + "\n");
        }

        private void LogSettingChangeExceptionEvent(
            SettingsKey key,
            string oldValue,
        string newValue,
        Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_152,
                "A setting change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "Setting: " + key._setting + "\n"
                + "Old Value: " + oldValue + "\n"
                + "New Value: " + newValue + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogStaleSettingEvent(SettingsKey key, SettingsCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_153,
                    "This component is not using the latest setting information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "SiteId: " + key._siteId + "\n"
                    + "Server: " + key._server + "\n"
                    + "Component: " + key._component + "\n"
                    + "Setting: " + key._setting + "\n"
                    + "Stale Value: " + cacheLine._value + "\n"
                    + "New Value: " + cacheLine._newValue + "\n");

                cacheLine._lastEvent = DateTime.Now;
            }
        }

        private int GetMinEventInterval()
        {
            // get the minimum interval that must pass before we'll signal
            // an additional NT event for a particular stale cache line
            string minEventIntervalString = GetSettingFromDB(
                Environment,
                SiteId,
                Server,
                Component,
                Setting.config_minEventInterval);
            // GetSetting will throw if the setting is not found, we do not
            // need to check for that condition here

            // try to parse the event interval as an integer
            int minEventIntervalMilliseconds;
            try
            {
                minEventIntervalMilliseconds = Int32.Parse(minEventIntervalString);
            }
            catch (Exception e)
            {
                ApplicationException ae = new ApplicationException(
                    "Unable to parse '"
                    + minEventIntervalString
                    + "' (config_minEventInterval) as an int", e);
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_154, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            return minEventIntervalMilliseconds;
        }

        private int GetCacheRefreshInterval()
        {
            // get the interval we should check for config updates from npdb
            string cacheRefreshIntervalString = GetSettingFromDB(
                Environment,
                SiteId,
                Server,
                Component,
                Setting.config_cacheRefreshInterval);
            // GetSettingFromDB will throw if the setting is not found, we do not
            // need to check for that condition here

            // try to parse the refresh interval as an integer
            try
            {
                int cacheRefreshInterval = Int32.Parse(cacheRefreshIntervalString);
                return cacheRefreshInterval;
            }
            catch (Exception e)
            {
                ApplicationException ae = new ApplicationException(
                    "Unable to parse '"
                    + cacheRefreshIntervalString
                    + "' (config_cacheRefreshInterval) as an int", e);
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_155, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }
        }

        private void LogMinEventInterval()
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_31,
                       "The minimum interval between consecutive stale data events is set to " +
                       MinEventInterval.TotalMilliseconds + " milliseconds\n");
        }

        private void LogCacheRefreshInterval()
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_32,
                       "This component will check for updates in NPDB every " +
                       CacheRefreshInterval + " milliseconds\n");
        }

        private void RefreshSettings()
        {
            // first we should deal with any changes to the two settings
            // that this class consumes

            // we can simply refresh this one unconditionally, no muss, no fuss
            TimeSpan newMinEventInterval = new TimeSpan(0, 0, 0, 0, GetMinEventInterval());
            if (newMinEventInterval != MinEventInterval)
            {
                MinEventIntervalSet = newMinEventInterval.Milliseconds;
                LogMinEventInterval();
            }

            // get the interval we should check for config updates from npdb
            int newCacheRefreshInterval = GetCacheRefreshInterval();
            if (newCacheRefreshInterval != CacheRefreshInterval)
            {
                CacheRefreshIntervalSet = newCacheRefreshInterval;
                LogCacheRefreshInterval();
                RecreateRefreshTimer();
            }

            StringBuilder xml = new StringBuilder();

            int nSettingCount = 0;

            // First - Construct an xml that will be used for batch queries from NPDB
            foreach (DictionaryEntry de in SettingsCache)
            {
                try
                {
                    SettingsKey key = (SettingsKey) de.Key;

                    xml.AppendFormat(key.ToXmlBatchQueryFormat());
                    nSettingCount = nSettingCount + 1;
                }
                catch (Exception e)
                {
                    LogNtEvent(ConfigEvent.Id.COMMON_SETTING_BATCH_CONSTRUCTION, e.Message);
                }
            }

            Hashtable htSettingValuesInNpdb = null;

            // Second - Perform database transaction
            if (xml.Length > 0)
            {
                try
                {
                    string szXmlQuery = xml.ToString();

                    LogNtEvent(ConfigEvent.Id.COMMON_SETTING_BATCH_COUNT,
                               String.Format("Querying {0} number of setting at once from NPDB", nSettingCount));

                    htSettingValuesInNpdb = NpdbAccess.GetBatchSettingsFromDB(
                        NpdbConnectionString, 
                        Environment,
                        SiteId,
                        Server,
                        Component,
                        szXmlQuery
                        );
                }
                catch (Exception e)
                {
                    LogNtEvent(ConfigEvent.Id.COMMON_SETTING_BATCH_QUERY, e.Message);
                }
            }

            // Third - Analyze Result
            if (null != htSettingValuesInNpdb)
            {
                foreach (DictionaryEntry deResult in htSettingValuesInNpdb)
                {
                    SettingsKey key = (SettingsKey) deResult.Key;
                    SettingsCacheLine cacheLine = (SettingsCacheLine) SettingsCache[key];

                    if (null != cacheLine)
                    {
                        string value = (string) deResult.Value;

                        if (value != cacheLine._value)
                        {
                            // if the setting has changed, but Config.SettingChange is null (which means
                            // no delegates have been attached to the Event) then we can't commit
                            // this change to the cache, because we didn't get approval from the
                            // client code. So mark this cache line as dirty, log an event,
                            // and move along to the next cache line
                            if (SettingChange == null)
                            {
                                LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                                try
                                {
                                    cacheLine._dirty = true;
                                    cacheLine._newValue = value;
                                }
                                finally
                                {
                                    _rwLock.DowngradeFromWriterLock(ref lc);
                                }

                                LogSettingChangeNoHandlerEvent(key, cacheLine._value, value);
                                continue;
                            }

                            // if we get here, SettingChange is not null, so we
                            // we signal the Event to notifiy the client code of the change.
                            // first we set _approveSettingChange to true, so we can
                            // see if any of the event handlers vetoed the change
                            SettingChangeEventArgs eventArgs
                                = new SettingChangeEventArgs(
                                    key._environment,
                                    key._siteId,
                                    key._server,
                                    key._component,
                                    key._setting,
                                    cacheLine._value,
                                    value);
                            _approveSettingsChange = true;

                            // we want to wrap this in a try catch block, so if any
                            // registered handlers throw an exception we behave in
                            // a predictable fashion
                            try
                            {
                                OnSettingChange(eventArgs);
                            }
                            catch (Exception e)
                            {
                                // Log that the exception was thrown and then treat
                                // this as a rejected change
                                LogSettingChangeExceptionEvent(key, cacheLine._value, value, e);
                                _approveSettingsChange = false;
                            }

                            // if _approveSettingChange is still true, then none of the
                            // SettingChangeEventHandler delegates called VetoSettingChange,
                            // therefore we can commit the change to the cache
                            if (_approveSettingsChange)
                            {
                                LogSettingChangeAcceptedEvent(key, cacheLine._value, value);
                                cacheLine._value = value;
                            }
                            else
                            {
                                // if _approveSettingChange is now false, one or more of the
                                // SettingChangeEventHandler delegates called VetoSettingChange,
                                // therefore we should flag this cache line as dirty, and log
                                // an NT event
                                LogSettingChangeRejectedEvent(key, cacheLine._value, value);
                                cacheLine._dirty = true;
                                cacheLine._newValue = value;
                            }
                        }
                        else if (cacheLine._dirty)
                        {
                            LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                            try
                            {
                                //  In this case the values are equal but the cacheline is currently marked dirty
                                //  This means the value has been returned to its original value, clear the
                                //  dirty flag.
                                cacheLine._dirty = false;
                                cacheLine._lastEvent = DateTime.MinValue;
                                cacheLine._newValue = null;
                            }
                            finally
                            {
                                _rwLock.DowngradeFromWriterLock(ref lc);
                            }
                        }
                    }
                }
            }
        }

        private string GetSettingFromDB(
            string environment,
            int siteId,
            string server,
            string component,
            string setting)
        {
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_156,
                           ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_157,
                           ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            SettingsKey key = new SettingsKey(environment, siteId, server, component, setting);

            //this should throw exception for database issues or can't find setting
            Hashtable htSettingValue =
                NpdbAccess.GetBatchSettingsFromDB(NpdbConnectionString, environment, siteId, server, component, key.ToXmlBatchQueryFormat());

            string szValue = (string) htSettingValue[key];

            if (null == szValue)
            {
                //we did not find it - throw the same exception as we did before
                ApplicationException ae =
                    new ApplicationException("Setting '" + setting + "' not found in t_settings table in NPDB");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_158,
                           ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            return szValue;
        }

        public void RegisterDynamicSetting(string setting)
        {
            SettingChangeFilter.RegisterDynamicSetting(setting);
        }

        public void UnRegisterDynamicSetting(string setting)
        {
            SettingChangeFilter.UnRegisterDynamicSetting(setting);
        }

        // use this API to retrieve the values for a multisetting for the
        // current component on the current server
        public string[] GetMultiSetting(
            string multiSetting)
        {
            return GetMultiSettingFromCache(
                Environment,
                SiteId,
                Server,
                Component,
                multiSetting);
        }

        // this API provides a way to explicitly specify the component name
        // may be useful for shared code
        public string[] GetMultiSetting(
            string multiSetting,
            string component)
        {
            return GetMultiSettingFromCache(
                    Environment,
                    SiteId,
                    Server,
                    component,
                    multiSetting);
        }

        // this API provides a way to explicitly specify the environment, siteid, server, and component
        public string[] GetMultiSetting(
            string environment,
            int siteId,
        string server,
        string component,
        string multiSetting)
        {
            return GetMultiSettingFromCache(
                    environment,
                    siteId,
                    server,
                    component,
                    multiSetting);
        }

        // attach MultiSettingChangeEventHandler delegates to this event to be notified
        // when multi settings change in NPDB
        public event MultiSettingChangeEventHandler MultiSettingChange;
        protected void OnMultiSettingChange(MultiSettingChangeEventArgs e)
        {
            if (MultiSettingChange != null)
            {
                MultiSettingChange(null, e);
            }
        }

        // if the MultiSettingChangeEventHandler wants to veto the change, it calls
        // VetoMultiSettingChange, which sets the _approveMultiSettingChange flag to false
        private bool _approveMultiSettingChange = true;
        public void VetoMultiSettingChange()
        {
            // MultiSettingChangeEventHandlers call this method if they
            // need to indicate that the multi setting change indicated by
            // the MultiSettingChangeEventArgs should not be committed
            // to the cache
            _approveMultiSettingChange = false;
        }

        // the multisetting cache is implemented as a hashtable, where the
        // keys are MultiSettingKey objects and the values are MultiSettingCacheLine
        // objects.
        private Hashtable _multiSettingCache;
        private class MultiSettingKey : IComparable
        {
            public string _environment;
            public int _siteId;
            public string _server;
            public string _component;
            public string _multiSetting;

            public override int GetHashCode()
            {
                return unchecked(_environment.GetHashCode()
                    + _siteId.GetHashCode()
                    + _server.GetHashCode()
                    + _component.GetHashCode()
                    + _multiSetting.GetHashCode());
            }

            public override string ToString()
            {
                return _environment + ","
                    + _siteId + ","
                    + _server + ","
                    + _component + ","
                    + _multiSetting;
            }

            public override bool Equals(object o)
            {
                return (CompareTo(o) == 0);
            }

            public int CompareTo(object o)
            {
                if (typeof(MultiSettingKey) != o.GetType())
                {
                    throw new ArgumentException(
                        "Object provided to MultiSettingKey.CompareTo is not a MultiSettingKey");
                }

                MultiSettingKey key = (MultiSettingKey)o;
                int environmentCompare = String.Compare(_environment, key._environment, false, CultureInfo.InvariantCulture);
                if (environmentCompare != 0)
                {
                    return environmentCompare;
                }

                // environments are equal

                if (_siteId < key._siteId)
                {
                    return -1;
                }
                if (_siteId > key._siteId)
                {
                    return 1;
                }
                // siteids are equal

                int serverCompare = String.Compare(_server, key._server, false, CultureInfo.InvariantCulture);
                if (serverCompare != 0)
                {
                    return serverCompare;
                }

                // servers are equal

                int componentCompare = String.Compare(_component, key._component, false, CultureInfo.InvariantCulture);
                if (componentCompare != 0)
                {
                    return componentCompare;
                }

                // components are equal

                return String.Compare(_multiSetting, key._multiSetting, false, CultureInfo.InvariantCulture);
            }
        }

        private class MultiSettingCacheLine
        {
            public string[] _value;
            public bool _dirty;
            public DateTime _lastEvent;
            public string[] _newValue; // used to store the new value if the line is dirty

            public override string ToString()
            {
                return CollectionToString(_value) + ","
                    + _dirty + ","
                    + _lastEvent + ","
                    + (_newValue == null ? "<null>" : CollectionToString(_newValue));
            }
        }

        private Hashtable MultiSettingCache
        {
            get
            {
                if (_multiSettingCache != null)
                {
                    return _multiSettingCache;
                }

                _rwLock.AcquireWriterLock(_rwLockTimeout);
                try
                {
                    if (_multiSettingCache != null)
                    {
                        return _multiSettingCache;
                    }

                    _multiSettingCache = new Hashtable();

                    // make sure the timer callback has been set up
                    RefreshTimerInit();


                    return _multiSettingCache;
                }
                finally
                {
                    _rwLock.ReleaseWriterLock();
                }
            }
        }

        /*
                private string MultiSettingCacheToString()
                {
                    StringBuilder sb = new StringBuilder();

                    foreach (DictionaryEntry de in MultiSettingCache)
                    {
                        MultiSettingKey key = (MultiSettingKey)de.Key;
                        MultiSettingCacheLine cacheLine = (MultiSettingCacheLine)de.Value;

                        sb.Append(key.ToString());
                        sb.Append(":");
                        sb.Append(cacheLine.ToString());
                        sb.Append("\n");
                    }

                    return sb.ToString();
                }
        */

        private string[] GetMultiSettingFromCache(
            string environment,
            int siteId,
            string server,
            string component,
            string multiSetting)
        {
            // validate parameters
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_161, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_162, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // check the cache for the requested multi setting
            MultiSettingKey key = new MultiSettingKey();
            key._environment = environment;
            key._siteId = siteId;
            key._server = server;
            key._component = component;
            key._multiSetting = multiSetting;

            if (MultiSettingCache.ContainsKey(key))
            {
                MultiSettingCacheLine cacheLine = (MultiSettingCacheLine)MultiSettingCache[key];

                // if this cache line is dirty, we should consider logging an NT event
                if (cacheLine._dirty)
                {
                    LogStaleMultiSettingEvent(key, cacheLine);
                }

                // we've done our duty and notified ops that this process is using
                // stale config data, so return the stale data and get on with it
                return cacheLine._value;
            }

            // if we get here, the multi setting was not found in the cache,
            // so get it from the database and add it to the cache
            string[] value = GetMultiSettingFromDB(
                environment,
                siteId,
                server,
                component,
                multiSetting);

            MultiSettingCacheLine newCacheLine = new MultiSettingCacheLine();

            newCacheLine._value = value;
            newCacheLine._dirty = false;

            // set the last event time to a valid time that's far enough in the
            // past to guarantee that if the line gets dirty, we'll log the
            // event the first time
            newCacheLine._lastEvent = DateTime.MinValue;

            // save the line in the cache
            lock (MultiSettingCache)
            {
                MultiSettingCache[key] = newCacheLine;
            }

            return value;
        }

        private void RefreshMultiSettings()
        {
            // for each line in the multi settings cache,
            // requery that multi setting from NPDB
            foreach (DictionaryEntry de in MultiSettingCache)
            {
                // requery for the multi setting from the database
                MultiSettingKey key = (MultiSettingKey)de.Key;
                string[] value = GetMultiSettingFromDB(
                    key._environment,
                    key._siteId,
                    key._server,
                    key._component,
                    key._multiSetting);
                // GetMultiSetting will throw if the multisetting does not exist

                // has the multisetting changed?
                MultiSettingCacheLine cacheLine = (MultiSettingCacheLine)de.Value;
                if (!CollectionEquals(value, cacheLine._value))
                {
                    // if the multi setting has changed, but Config.MultiSettingChange is null (which means
                    // no delegates have been attached to the Event) then we can't commit
                    // this change to the cache, because we didn't get approval from the
                    // client code. So mark this cache line as dirty, log an event,
                    // and move along to the next cache line
                    if (MultiSettingChange == null)
                    {
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                        LogMultiSettingChangeNoHandlerEvent(key, cacheLine._value, value);
                        continue;
                    }

                    // if we get here, MultiSettingChange is not null, so we
                    // we signal the Event to notifiy the client code of the change.
                    // first we set _approveMultiSettingChange to true, so we can
                    // see if any of the event handlers vetoed the change
                    MultiSettingChangeEventArgs eventArgs
                        = new MultiSettingChangeEventArgs(
                            key._environment,
                            key._siteId,
                            key._server,
                            key._component,
                            key._multiSetting,
                            cacheLine._value,
                            value);
                    _approveMultiSettingChange = true;

                    // we want to wrap this in a try catch block, so if any
                    // registered handlers throw an exception we behave in
                    // a predictable fashion
                    try
                    {
                        OnMultiSettingChange(eventArgs);
                    }
                    catch (Exception e)
                    {
                        // Log that the exception was thrown and then treat
                        // this as a rejected change
                        LogMultiSettingChangeExceptionEvent(key, cacheLine._value, value, e);
                        _approveMultiSettingChange = false;
                    }

                    // if _approveMultiSettingChange is still true, then none of the
                    // MultiSettingChangeEventHandler delegates called VetoSettingChange,
                    // therefore we can commit the change to the cache
                    if (_approveMultiSettingChange)
                    {
                        LogMultiSettingChangeAcceptedEvent(key, cacheLine._value, value);
                        cacheLine._value = value;
                    }
                    else
                    {
                        // if _approveMultiSettingChange is now false, one or more of the
                        // MultiSettingChangeEventHandler delegates called VetoMultiSettingChange,
                        // therefore we should flag this cache line as dirty, and log
                        // an NT event
                        LogMultiSettingChangeRejectedEvent(key, cacheLine._value, value);
                        cacheLine._dirty = true;
                        cacheLine._newValue = value;
                    }
                }
                else if (cacheLine._dirty)
                {
                    //  In this case the values are equal but the cacheline is currently marked dirty
                    //  This means the value has been returned to its original value, clear the
                    //  dirty flag.
                    cacheLine._dirty = false;
                    cacheLine._lastEvent = DateTime.MinValue;
                    cacheLine._newValue = null;
                }
            }
        }

        private void LogMultiSettingChangeAcceptedEvent(
            MultiSettingKey key,
            string[] oldValue,
            string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_INFO_33,
                "A multisetting change has been accepted by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "MultiSetting: " + key._multiSetting + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogMultiSettingChangeRejectedEvent(
            MultiSettingKey key,
            string[] oldValue,
            string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_163,
                "A multisetting change has been rejected by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "MultiSetting: " + key._multiSetting + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogMultiSettingChangeNoHandlerEvent(
            MultiSettingKey key,
            string[] oldValue,
            string[] newValue)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_164,
                "A multisetting change event was not handled by this component (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "MultiSetting: " + key._multiSetting + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n");
        }

        private void LogMultiSettingChangeExceptionEvent(
            MultiSettingKey key,
            string[] oldValue,
            string[] newValue,
            Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_165,
                "A multisetting change handler threw an exception! (details below)\n"
                + "Environment: " + key._environment + "\n"
                + "SiteId: " + key._siteId + "\n"
                + "Server: " + key._server + "\n"
                + "Component: " + key._component + "\n"
                + "MultiSetting: " + key._multiSetting + "\n"
                + "Old Value: " + CollectionToString(oldValue) + "\n"
                + "New Value: " + CollectionToString(newValue) + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogStaleMultiSettingEvent(
            MultiSettingKey key,
            MultiSettingCacheLine cacheLine)
        {
            // check to see how long ago we logged an event about this setting
            if ((DateTime.Now - cacheLine._lastEvent) >= MinEventInterval)
            {
                // time for another event!
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_166,
                    "This component is not using the latest multisetting information from NPDB (details below)\n"
                    + "Operator action may be required. Please investigate!\n"
                    + "Note: This event will not be logged again for this particular problem until at least "
                    + MinEventInterval.TotalMilliseconds
                    + " milliseconds have elapsed\n"
                    + "Environment: " + key._environment + "\n"
                    + "SiteId: " + key._siteId + "\n"
                    + "Server: " + key._server + "\n"
                    + "Component: " + key._component + "\n"
                    + "MultiSetting: " + key._multiSetting + "\n"
                    + "Stale Value: " + CollectionToString(cacheLine._value) + "\n"
                    + "New Value: " + CollectionToString(cacheLine._newValue) + "\n");

                // remember the current time...
                LockCookie lc = _rwLock.UpgradeToWriterLock(_rwLockTimeout);
                try
                {
                    cacheLine._lastEvent = DateTime.Now;
                }
                finally
                {
                    _rwLock.DowngradeFromWriterLock(ref lc);
                }
            }
        }


        // all the other GetSetting methods call this one to do the real work
        private string[] GetMultiSettingFromDB(
            string environment,
            int siteId,
            string server,
            string component,
            string multiSetting)
        {
            // server is allowed to be null - which simply indicates that the caller is not
            // running on a server that is listed in the xml file, but we have to be
            // given an environment
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_167, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // unlike regular settings, multisettings are allowed to exist as a name but
            // have no values assigned to them. i.e. the list of values assigned to a multisetting
            // is allowed to be zero length. Therefore, we approach multisettings in the opposite
            // way we approach settings. First we look for the most specific overrides, working
            // our way back to the default values. If no values were specified at any level, then
            // we return a zero length array of strings.
            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                // Because there may be multiple rows that apply to this component, on this server
                // in this site, we need some precedence rules. vc_component is considered the
                // most significant field, since it is the most granular, followed by
                // vc_server, then i_site_id.
                //
                // The table below show the 8 possible rows returned by p_config_get_setting_overrides
                // in order from higest to lowest precedence.
                //
                // i_site_id,  vc_server,  vc_component
                // <match>,     <match>,    <match>
                // -1,          <match>,    <match>
                // <match>,     ALL,        <match>
                // -1,          ALL,        <match>
                // <match>,     <match>,    ALL
                // -1,          <match>,    ALL
                // <match>,     ALL,        ALL
                // -1,          ALL,        ALL
                //
                // The code below loops through any rows returned, and applies the precedence in
                // the chart above. The most significant result is returned.
                //
                // The stored proc is basically returning 8 possible sets of values, all mixed together.
                // To fix this, we examine each one, and decide which of the 8 sets the row is part of
                // and add it to an ArrayList for that set. Once we've processed all the rows, we
                // find the non-empty set with the highest precedence and return that, if
                // any rows were returned.
                ArrayList matchedComponentServerSite = new ArrayList();
                ArrayList matchedComponentServer = new ArrayList();
                ArrayList matchedComponentSite = new ArrayList();
                ArrayList matchedComponent = new ArrayList();
                ArrayList matchedServerSite = new ArrayList();
                ArrayList matchedServer = new ArrayList();
                ArrayList matchedSite = new ArrayList();
                ArrayList matchedNone = new ArrayList();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_multisetting_overrides";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@i_site_id", SqlDbType.Int).Value = siteId;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server ?? "ALL";
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = component;
                cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multiSetting;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            int siteOverride = (Int32) reader["i_site_id"];
                            string serverOverride = ((string) reader["vc_server"]).ToUpper();
                            string componentOverride = (string) reader["vc_component"];
                            string value = (string) reader["vc_value"];

                            if (componentOverride == "ALL")
                            {
                                if (serverOverride == "ALL")
                                {
                                    if (siteOverride == -1)
                                    {
                                        matchedNone.Add(value);
                                    }
                                    else
                                    {
                                        matchedSite.Add(value);
                                    }
                                }
                                else
                                {
                                    if (siteOverride == -1)
                                    {
                                        matchedServer.Add(value);
                                    }
                                    else
                                    {
                                        matchedServerSite.Add(value);
                                    }
                                }
                            }
                            else
                            {
                                if (serverOverride == "ALL")
                                {
                                    if (siteOverride == -1)
                                    {
                                        matchedComponent.Add(value);
                                    }
                                    else
                                    {
                                        matchedComponentSite.Add(value);
                                    }
                                }
                                else
                                {
                                    if (siteOverride == -1)
                                    {
                                        matchedComponentServer.Add(value);
                                    }
                                    else
                                    {
                                        matchedComponentServerSite.Add(value);
                                    }
                                }
                            }
                        }
                    }
                }

                // walk through the ArrayLists in order from highest to
                // lowest precedence. Return the first one to contain any
                // values, if any.
                ArrayList values = null;
                if (matchedComponentServerSite.Count > 0)
                {
                    values = matchedComponentServerSite;
                }
                else if (matchedComponentServer.Count > 0)
                {
                    values = matchedComponentServer;
                }
                else if (matchedComponentSite.Count > 0)
                {
                    values = matchedComponentSite;
                }
                else if (matchedComponent.Count > 0)
                {
                    values = matchedComponent;
                }
                else if (matchedServerSite.Count > 0)
                {
                    values = matchedServerSite;
                }
                else if (matchedServer.Count > 0)
                {
                    values = matchedServer;
                }
                else if (matchedSite.Count > 0)
                {
                    values = matchedSite;
                }
                else if (matchedNone.Count > 0)
                {
                    values = matchedNone;
                }

                // if values is not null, then we have a hit, so return it
                if (values != null)
                {
                    string[] valuesArray = new string[values.Count];
                    values.CopyTo(valuesArray);
                    return valuesArray;
                }

                // if we get here, then there was no applicable data in the
                // t_multisetting_overrides table, so next we check
                // t_environment_type_multisetting_overrides
                cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_environment_type_multisetting_override";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multiSetting;

                ArrayList envTypeValues = new ArrayList();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            // we have an environment type override, so use it
                            // vc_value is declared as not null
                            envTypeValues.Add(reader["vc_value"]);
                        }
                    }
                }

                // if envTypeValues is not zero length, then we have a hit, so return it
                if (envTypeValues.Count > 0)
                {
                    string[] valuesArray = new string[envTypeValues.Count];
                    envTypeValues.CopyTo(valuesArray);
                    return valuesArray;
                }

                // finally check the t_multisettings table
                cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_multisetting";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multiSetting;

                ArrayList defaultValues = new ArrayList();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            // we have an environment type override, so use it
                            // vc_value is declared as not null
                            defaultValues.Add(reader["vc_value"]);
                        }
                    }
                }

                // if defaultValues is not null, then we have a hit, so return it
                if (defaultValues.Count != 0)
                {
                    string[] valuesArray = new string[defaultValues.Count];
                    defaultValues.CopyTo(valuesArray);
                    return valuesArray;
                }
            }

            // if we get here, then there were no applicable multisetting rows
            // anywhere, so return a zero length array
            return new string[0];
        }

        // the following methods are intended for use by Setup and not services
        public string[] GetInstallUnitListByServer(
            string server)
        {
            return GetInstallUnitListByServer(Environment, server);
        }

        public InstallUnitInfo[] GetInstallUnitInfoByServer(
            string server)
        {
            throw new Exception("not yet implemented");
        }

        public string[] GetInstallUnitListByServer(
            string environment,
            string server)
        {
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_168, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }
            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_169, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            ArrayList installUnitList = new ArrayList();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_install_unit_list_by_server";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            string installUnitString = (string) reader["vc_install_unit"];

                            // add it to the list
                            installUnitList.Add(installUnitString);
                        }
                    }
                }
            }

            installUnitList.Sort();

            string[] installUnits = new string[installUnitList.Count];
            installUnitList.CopyTo(installUnits);
            return installUnits;
        }

        public InstallUnitInfo[] GetInstallUnitInfoByServer(
            string environment,
            string server)
        {
            throw new Exception("not yet implemented");
        }

        public IInstallUnitInfo GetInstallUnit(string installUnit)
        {
            // default constructor inits everything to null
            InstallUnitInfo installUnitInfo = new InstallUnitInfo();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_install_unit";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_install_unit", SqlDbType.NVarChar).Value = installUnit;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if(reader != null)
                    {
                        if (!reader.Read())
                        {
                            ApplicationException ae =
                                new ApplicationException("install unit " + installUnit + " not found in npdb");
                            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_171,
                                       ae + "\n" + System.Environment.StackTrace);
                            throw ae;
                        }

                        if (reader["vc_info1"] != DBNull.Value)
                        {
                            installUnitInfo.Info1 = (string)reader["vc_info1"];
                        }
                        if (reader["vc_info2"] != DBNull.Value)
                        {
                            installUnitInfo.Info2 = (string)reader["vc_info2"];
                        }
                        if (reader["vc_info3"] != DBNull.Value)
                        {
                            installUnitInfo.Info3 = (string)reader["vc_info3"];
                        }
                        if (reader["vc_info4"] != DBNull.Value)
                        {
                            installUnitInfo.Info4 = (string)reader["vc_info4"];
                        }
                    }
                }
            }

            return installUnitInfo;
        }

        public string[] GetComponentListByServer(
            string server)
        {
            return GetComponentListByServer(Environment, server);
        }

        public ComponentInfo[] GetComponentInfoByServer(
            string server)
        {
            throw new Exception("not yet implemented");
        }

        public string[] GetComponentListByServer(
            string environment,
            string server)
        {
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_172, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }
            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_173, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            SortedList componentList = new SortedList();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_component_list_by_server";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            string component = (string) reader["vc_component"];

                            // add it to the list, use the string value as the
                            // key so we get the list in alphabetical order
                            componentList.Add(component, component);
                        }
                    }
                }
            }

            // convert the sorted list to an array of Components
            string[] components = new string[componentList.Count];
            componentList.Values.CopyTo(components, 0);
            return components;
        }


        public bool CheckServerConfiguration(string environment, string server, string component)
        {
            bool hasComponent = false;

            if (String.IsNullOrEmpty(server))
            {
                throw new ArgumentException("Server parameter cannot be empty. Current value - {0} ", server);
            }

            if (String.IsNullOrEmpty(environment))
            {
                throw new ArgumentException("Environment parameter cannot be empty. Current value - {0} ", environment);
            }

            //Get the list of components for the Server, Environment
            string[] components = GetComponentListByServer(environment, server);


            //If component param is empty, we dont check the entries. We just check to make sure the Server has atleast one component.
            if ((string.IsNullOrEmpty(component)) || (String.Compare(component, ".", true) == 0))
            {
                if (components.Length > 0)
                {
                    hasComponent = true;
                }
            }
            else
            {

                for (int i = 0; i < components.Length; i++)
                {
                    //Console.WriteLine(" \t {0}, {1} , {2} ", environment, server, aComponent);
                    string aComponent = components[i];
                    if (String.Equals(aComponent, component, StringComparison.CurrentCultureIgnoreCase))
                    {
                        hasComponent = true;
                        break;
                    }
                }
            }

            return hasComponent;
        }

        public ComponentInfo[] GetComponentInfoByServer(
            string environment,
            string server)
        {
            throw new Exception("not yet implemented");
        }

        private bool ComponentExists(string component)
        {
            if (component == config.Component.unknown)
            {
                ArgumentException ae = new ArgumentException("Component.unknown cannot be passed to Config.ComponentExists", "component");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_175, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_component";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = component;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    return reader == null ? false : reader.Read();
                }
            }
        }

        public IComponentInfo GetComponent(string component)
        {
            if (component == config.Component.unknown)
            {
                ArgumentException ae =
                    new ArgumentException("Component.unknown cannot be passed to Config.GetComponent", "component");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_175, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            // default constructor inits everything to null or invalid values
            ComponentInfo componentInfo = new ComponentInfo();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();
                cmd.CommandText = "p_config_get_component";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = component;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader == null || !reader.Read())
                    {
                        ArgumentException ae =
                            new ArgumentException("component " + component + " not found in npdb");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_176,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    if (reader["vc_executable"] != DBNull.Value)
                    {
                        componentInfo.Executable = (string)reader["vc_executable"];
                    }
                    if (reader["vc_installer"] != DBNull.Value)
                    {
                        string installerString = (string)reader["vc_installer"];
                        try
                        {
                            componentInfo.Installer = (Installer)Enum.Parse(typeof(Installer), installerString);
                        }
                        catch (ArgumentException)
                        {
                            // this may be a new installer type that was added after this
                            // component was created, map it to "unspecified" and warn
                            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_177,
                                       "Installer of '" + installerString +
                                       "' returned by p_config_get_component " +
                                       "is not recognized by this component and will be ignored.");
                            componentInfo.Installer = Installer.unspecified;
                        }
                    }
                    if (reader["vc_username"] != DBNull.Value)
                    {
                        componentInfo.Username = (string)reader["vc_username"];
                        componentInfo.Username =
                            componentInfo.Username.Replace("%COMPUTERNAME%", System.Environment.MachineName);
                    }
                    if (reader["vc_password"] != DBNull.Value)
                    {
                        componentInfo.Password = (string)reader["vc_password"];
                    }
                    if (reader["vc_info1"] != DBNull.Value)
                    {
                        componentInfo.Info1 = (string)reader["vc_info1"];
                    }
                    if (reader["vc_info2"] != DBNull.Value)
                    {
                        componentInfo.Info2 = (string)reader["vc_info2"];
                    }
                }
            }

            return componentInfo;
        }

        public string[] GetInterfaceListByServer(
            string server)
        {
            return GetInterfaceListByServer(Environment, server);
        }

        public InterfaceInfo[] GetInterfaceInfoByServer(
            string server)
        {
            throw new Exception("not yet implemented");
        }

        public string[] GetInterfaceListByServer(
            string environment,
            string server)
        {
            if (environment == null)
            {
                ArgumentNullException ae = new ArgumentNullException("environment");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_178, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }
            if (server == null)
            {
                ArgumentNullException ae = new ArgumentNullException("server");
                LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_179, ae + "\n" + System.Environment.StackTrace);
                throw ae;
            }

            SortedList interfaceList = new SortedList();

            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_interface_list_by_server";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader != null)
                    {
                        while (reader.Read())
                        {
                            string interfaceString = (string) reader["vc_interface"];

                            // add it to the list
                            interfaceList.Add(interfaceString, interfaceString);
                        }
                    }
                }
            }

            // convert the sorted list to an array
            string[] interfaces = new string[interfaceList.Count];
            interfaceList.Values.CopyTo(interfaces, 0);
            return interfaces;
        }

        // also used by SG, in addition to setup
        public InterfaceInfo[] GetInterfaceInfoByServer(
            string environment,
            string server)
        {
            throw new Exception("not yet implemented");
        }

        // attach GameConfigChangeEventHandler delegates to this event to be notified
        // when t_game_config is modified in NPDB
        public event GameConfigChangeEventHandler GameConfigChange;
        protected void OnGameConfigChange(EventArgs e)
        {
            if (GameConfigChange != null)
            {
                GameConfigChange(null, e);
            }
        }

        private void RefreshGameConfig()
        {
            LogGameConfigChangeEvent();
            try
            {
                OnGameConfigChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogGameConfigChangeExceptionEvent(e);
            }
        }

        private void LogGameConfigChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_INFO_34,
            //    "This component has been notified of a change to t_game_config in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogGameConfigChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_181,
                "A game config change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        // attach XdelaySettingsChangeEventHandler delegates to this event to be notified
        // when t_xdelay_settings is modified in NPDB
        public event XdelaySettingsChangeEventHandler XdelaySettingsChange;
        protected void OnXdelaySettingsChange(EventArgs e)
        {
            if (XdelaySettingsChange != null)
            {
                XdelaySettingsChange(null, e);
            }
        }

        private void RefreshXDelaySettings()
        {
            LogXdelaySettingsChangeEvent();
            try
            {
                OnXdelaySettingsChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogXdelaySettingsChangeExceptionEvent(e);
            }
        }

        private void LogXdelaySettingsChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_INFO_35,
            //    "This component has been notified of a change to t_xdelay_settings in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogXdelaySettingsChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_182,
                "An xdelay settings change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        // attach XrlMappingsChangeEventHandler delegates to this event to be notified
        // when t_xdelay_settings is modified in NPDB
        public event XrlMappingsChangeEventHandler XrlMappingsChange;
        protected void OnXrlMappingsChange(EventArgs e)
        {
            if (XrlMappingsChange != null)
            {
                XrlMappingsChange(null, e);
            }
        }

        private void RefreshXrlMappings()
        {
            LogXrlMappingsChangeEvent();
            try
            {
                OnXrlMappingsChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogXrlMappingsChangeExceptionEvent(e);
            }
        }

        private void LogXrlMappingsChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_INFO_36,
            //    "This component has been notified of a change to t_xrl_virtual_interface_mappings in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogXrlMappingsChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_183,
                "An xrl mappings change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        // attach HealthMappingsChangeEventHandler delegates to this event to be notified
        // when t_health_mappings is modified in NPDB
        public event HealthMappingsChangeEventHandler HealthMappingsChange;
        protected void OnHealthMappingsChange(EventArgs e)
        {
            if (HealthMappingsChange != null)
            {
                HealthMappingsChange(null, e);
            }
        }

        private void RefreshHealthMappings()
        {
            LogHealthMappingsChangeEvent();
            try
            {
                OnHealthMappingsChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogHealthMappingsChangeExceptionEvent(e);
            }
        }

        private void LogHealthMappingsChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_HEALTH_CHANGE,
            //    "This component has been notified of a change to t_health_mappings in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogHealthMappingsChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_HEALTH_CHANGE,
                "A health mappings change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        #region Config Blob Refresh

        protected void RefreshConfigBlobs()
        {
            LogConfigBlobsChangeEvent();
            try
            {
                OnConfigBlobsChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                LogConfigBlobsChangeExceptionEvent(e);
            }
        }

        private void LogConfigBlobsChangeEvent()
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_CONFIG_BLOBS_CHANGE,
                "This component has been notified of a change to t_config_blobs in NPDB\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n");
        }

        private void LogConfigBlobsChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_CONFIG_BLOBS_CHANGE,
                "A config_blobs change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n"
                );
        }

        public virtual event ConfigBlobChangeEventHandler ConfigBlobChange;

        protected void OnConfigBlobsChange(EventArgs e)
        {
            if (ConfigBlobChange != null)
            {
                ConfigBlobChange(null, e);
            }
        }

        #endregion

        #region ETX Manifest Refresh

        protected void RefreshEtxManifest()
        {
            LogEtxManifestChangeEvent();
            try
            {
                OnEtxManifestChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                LogEtxManifestChangeExceptionEvent(e);
            }
        }

        private void LogEtxManifestChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_ETX_MANIFEST_CHANGE,
            //    "This component has been notified of a change to the etx manifest in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogEtxManifestChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_ETX_MANIFEST_CHANGE,
                "A etx manifest change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                );
        }

        public virtual event EtxManifestChangeEventHandler EtxManifestChange;

        protected void OnEtxManifestChange(EventArgs e)
        {
            if (EtxManifestChange != null)
            {
                EtxManifestChange(null, e);
            }
        }

        #endregion

        // attach LiveRegistrySettingsChangeEventHandler delegates to this event to be notified
        // when t_live_registry_settings is modified in NPDB
        public event LiveRegistrySettingsChangeEventHandler LiveRegistrySettingsChange;
        protected void OnLiveRegistrySettingsChange(EventArgs e)
        {
            if (LiveRegistrySettingsChange != null)
            {
                LiveRegistrySettingsChange(null, e);
            }
        }

        private void RefreshLiveRegistrySettings()
        {
            LogLiveRegistrySettingsChangeEvent();
            try
            {
                OnLiveRegistrySettingsChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogLiveRegistrySettingsChangeExceptionEvent(e);
            }
        }

        private void LogLiveRegistrySettingsChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_LIVE_REGISTRY_SETTINGS_CHANGE,
            //    "This component has been notified of a change to t_live_registry_settings in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogLiveRegistrySettingsChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_LIVE_REGISTRY_SETTINGS_CHANGE,
                "A live_registry_settings change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        // attach ServiceKeysChangeEventHandler delegates to this event to be notified
        // when t_service_keys is modified in NPDB
        public event ServiceKeysChangeEventHandler ServiceKeysChange;
        protected void OnServiceKeysChange(EventArgs e)
        {
            if (ServiceKeysChange != null)
            {
                ServiceKeysChange(null, e);
            }
        }

        private void RefreshServiceKeys()
        {
            LogServiceKeysChangeEvent();

            try
            {
                OnServiceKeysChange(EventArgs.Empty);
            }
            catch (Exception e)
            {
                // note the exception was thrown
                LogServiceKeysChangeExceptionEvent(e);
            }
        }

        private void LogServiceKeysChangeEvent()
        {
            //LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_INFO_SERVICE_KEYS_CHANGE,
            //    "This component has been notified of a change to t_service_keys in NPDB\n"
            //    + "Environment: " + Environment + "\n"
            //    + "SiteId: " + SiteId + "\n"
            //    + "Server: " + Server + "\n"
            //    + "Component: " + Component + "\n");
        }

        private void LogServiceKeysChangeExceptionEvent(Exception e)
        {
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_SERVICE_KEYS_CHANGE,
                "A service keys change handler threw an exception! (details below)\n"
                + "Environment: " + Environment + "\n"
                + "SiteId: " + SiteId + "\n"
                + "Server: " + Server + "\n"
                + "Component: " + Component + "\n"
                + "Exception Message: " + e.Message + "\n"
                + "Exception Stack Trace: " + e.StackTrace + "\n");
        }

        private void LogNtEvent(ConfigEvent.Id eventId, string message)
        {
            if (HandleLogEvent != null)
            {
                HandleLogEvent((uint)eventId, message, ComponentName);
            }
            else
            {
                LogNtEvent(ComponentName, message, eventId);
            }
        }

        public static string CollectionToString(ICollection items)
        {
            if (items == null)
            {
                return "<null>";
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            foreach (Object o in items)
            {
                sb.Append(o.ToString());
                sb.Append(",");
            }
            // pop the last "," off the string, but only if there
            // was at least one element in the collection
            if (items.Count > 0)
            {
                sb.Remove(sb.Length - 1, 1);
            }
            sb.Append("}");
            return sb.ToString();
        }

        // note: do not use this method with a type of collection where
        // order is not deterministic. This method considers two collections
        // equal if, when you enumerate through each collection in lockstep,
        // each element of the collection compares equal. This will work fine
        // for objects of type Array, ArrayList, SortedList, Queue, and any
        // other class that implements ICollection where the order is 
        // deterministic in some fashion. For example, you may find that the
        // results of this method are unpredictable when used on Hashtable objects
        private static bool CollectionEquals(ICollection items1, ICollection items2)
        {
            // if both are null, then they are considered equal
            if (items1 == null && items2 == null)
            {
                return true;
            }

            // if either one by itself is null, they are not considered equal
            if (items1 == null || items2 == null)
            {
                return false;
            }

            // if they are not the same size, they are not considered equal
            if (items1.Count != items2.Count)
            {
                return false;
            }

            // if each corresponding element does compare equal (according to Object.Equals)
            // note, since we've already checked the length, this loop assumes the lengths
            // are equal
            IEnumerator enum1 = items1.GetEnumerator();
            IEnumerator enum2 = items2.GetEnumerator();
            while (enum1.MoveNext())
            {
                enum2.MoveNext();
                if (!enum1.Current.Equals(enum2.Current))
                {
                    return false;
                }
            }

            // if we get here, all the elements matched, so the collections are considered equal
            return true;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="server"></param>
        /// <param name="iface"></param>
        public void AddServerInterfaceConfiguration(
            string environment,
            string server,
            string iface)
        {
            //Parameter Validation
            ValidateParameterIsNull(environment, "environment", ConfigEvent.Id.COMMON_CONFIG_107);
            ValidateParameterIsNull(server, "server", ConfigEvent.Id.COMMON_CONFIG_108);
            ValidateParameterIsNull(iface, "interface", ConfigEvent.Id.COMMON_CONFIG_108);


            if (iface != "-")
            {
                //Inputs can be ; delimited
                char[] seperator = new char[] { ';' };
                string[] servers = server.Split(seperator, StringSplitOptions.RemoveEmptyEntries);
                string[] interfaces = iface.Split(seperator, StringSplitOptions.RemoveEmptyEntries);

                foreach (string aServer in servers)
                {
                    foreach (string anInterface in interfaces)
                    {
                        AddSingleServerInterface(environment, aServer, anInterface);
                    }
                }
            }
        }

        private void AddSingleServerInterface(string environment, string server, string iface)
        {
            //Check the cache if the (environment, server, iface) combo exists already
            // Issue: GetInterfaceFromDB() will THROW exception if there is no NPDB entry for that "interface on the given server"
            try
            {
                GetInterface(environment, server, iface);
            }
            catch (ApplicationException ae)
            {
                if (ae.Message.Contains("not present on server"))
                {
                    //If NOT EXIST - Create t-server_interface cache.

                    //Add entry in t_server_interfaces
                    IInterfaceInfo interfaceInfo = AddServerInterfaceToDB(environment, server, iface);

                    //Add to InterfaceCache
                    InterfaceKey key = new InterfaceKey(environment, server, iface);
                    AddToInterfaceCache(key, interfaceInfo);
                }
                else
                {
                    //Some other error, so just bubble it up
                    throw new ApplicationException(String.Format("Unable to add configuration for interface {0} on server {1}", iface, server)
                                                    , ae);
                }
            }
            return;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="server"></param>
        /// <param name="iface"></param>
        public void RemoveServerInterfaceConfiguration(string environment,
            string server,
        string iface)
        {

            //Parameter Validation
            ValidateParameterIsNull(environment, "environment", ConfigEvent.Id.COMMON_CONFIG_107);
            ValidateParameterIsNull(server, "server", ConfigEvent.Id.COMMON_CONFIG_108);
            ValidateParameterIsNull(iface, "interface", ConfigEvent.Id.COMMON_CONFIG_108);


            if (iface == "-") return;

            //Inputs can be ; delimited
            char[] separator = new char[] { ';' };
            string[] servers = server.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            string[] interfaces = iface.Split(separator, StringSplitOptions.RemoveEmptyEntries);

            foreach (string aServer in servers)
            {
                foreach (string anInterface in interfaces)
                {
                    RemoveSingleServerInterface(environment, aServer, anInterface);
                }
            }
        }


        private void RemoveSingleServerInterface(string environment, string server, string iface)
        {

            //Currently checks are done in the sproc
            //Check if Interface exists
            //Check if Server exists

            // Ignoring

            //Check the cache if the (environment, server, iface) combo exists already. If not GetInterface() throws exception
            //IInterfaceInfo interfaceInfo = GetInterface(environment, server, iface);

            //if (interfaceInfo != null)
            {
                //Remove From DB
                RemoveServerInterfaceFromDB(environment, server, iface);

                //Remove from Cache
                InterfaceKey key = new InterfaceKey(environment, server, iface);
                RemoveFromInterfaceCache(key);
            }


        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userrole"></param>
        /// <returns></returns>
        public IUserRole GetUserRole(string userrole)
        {
            return GetUserRole(Environment, userrole);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="userrole"></param>
        /// <returns></returns>
        public IUserRole GetUserRole(string environment, string userrole)
        {
            using (SqlConnection npdbConnection = new SqlConnection(NpdbConnectionString))
            {
                npdbConnection.Open();

                SqlCommand cmd = npdbConnection.CreateCommand();

                cmd.CommandText = "p_config_get_user_role";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_user_role", SqlDbType.NVarChar).Value = userrole;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader == null || !reader.Read())
                    {
                        ApplicationException ae =
                            new ApplicationException("user role " + userrole + " not found in npdb");
                        LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_171,
                                   ae + "\n" + System.Environment.StackTrace);
                        throw ae;
                    }

                    UserRole role = new UserRole();

                    role.Name = (string) reader["vc_user_role"];

                    if (reader["vc_username"] != DBNull.Value)
                    {
                        String userName = (string) reader["vc_username"];
                        role.FullUsername = userName.Replace("%COMPUTERNAME%", System.Environment.MachineName);
                    }
                    if (reader["vc_password"] != DBNull.Value)
                    {
                        role.Password = (string) reader["vc_password"];
                    }

                    return role;
                }
            }
        }

        #region Parameter Validation


        private void ValidateParameterIsNull(string value, string description, ConfigEvent.Id eventId)
        {
            if (value == null)
            {
                ArgumentNullException e = new ArgumentNullException(description);
                LogNtEvent(eventId, e + "\n" + System.Environment.StackTrace);
                throw e;
            }
        }

        #endregion Parameter Validation


        #region Data Access Methods


        private SqlDataReader GetServerInterfaceOverrides(SqlConnection npdbConnection, string server, string iface)
        {
            SqlCommand cmd = npdbConnection.CreateCommand();
            cmd.CommandText = "p_config_get_server_interface_overrides";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
            cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;
            cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = iface;
            SqlDataReader reader = cmd.ExecuteReader();

            return reader;
        }

        private SqlDataReader GetEnvironmentInterfaceOverrides(SqlConnection npdbConnection, string iface)
        {
            SqlCommand cmd = npdbConnection.CreateCommand();
            cmd.CommandText = "p_config_get_environment_interface_overrides";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
            cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = iface;
            SqlDataReader reader = cmd.ExecuteReader();

            return reader;
        }

        private SqlDataReader GetEnvironmentTypeInterfaceOverrides(SqlConnection npdbConnection, string iface)
        {
            SqlCommand cmd = npdbConnection.CreateCommand();
            cmd.CommandText = "p_config_get_environment_type_interface_overrides";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = Environment;
            cmd.Parameters.Add("@vc_interface", SqlDbType.NVarChar).Value = iface;
            SqlDataReader reader = cmd.ExecuteReader();

            return reader;
        }


        private static SqlDataReader AddServerInterface(SqlConnection npdbConnection, string environment, string server, string iface)
        {
            SqlCommand cmd = npdbConnection.CreateCommand();
            cmd.CommandText = "p_config_add_server_interface";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@environment", SqlDbType.NVarChar).Value = environment;
            cmd.Parameters.Add("@server", SqlDbType.NVarChar).Value = server;
            cmd.Parameters.Add("@interface", SqlDbType.NVarChar).Value = iface;
            SqlDataReader reader = cmd.ExecuteReader();

            return reader;
        }

        private static void RemoveServerInterface(SqlConnection npdbConnection, string environment, string server, string iface)
        {
            SqlCommand cmd = npdbConnection.CreateCommand();
            cmd.CommandText = "p_config_remove_server_interface";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@environment", SqlDbType.NVarChar).Value = environment;
            cmd.Parameters.Add("@server", SqlDbType.NVarChar).Value = server;
            cmd.Parameters.Add("@interface", SqlDbType.NVarChar).Value = iface;
            cmd.ExecuteNonQuery();
        }

        #endregion Data Access Methods


#if TEST
    private Hashtable _overrides = new Hashtable();

    public void SetSingleInterface(string iface, IInterfaceInfo info)
    {
        string[] servers = GetServerListByInterface(iface);
        if (servers.Length == 0)
        {
            ApplicationException ae = new ApplicationException("Could not find Interface '"
                + iface.ToString()
                + "' on any Server");
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_184, ae +"\n" + System.Environment.StackTrace);
            throw ae;
        }
        if (servers.Length > 1)
        {
            ApplicationException ae = new ApplicationException("More than one Server was found exposing Interface '"
                + iface.ToString()
                + "' when only one was expected");
            LogNtEvent(ConfigEvent.Id.COMMON_CONFIG_185, ae +"\n" + System.Environment.StackTrace);
            throw ae;
        }

        SetInterface(servers[0], iface, info);
    }

    public void SetInterface(string server, string iface, IInterfaceInfo info)
    {
        _overrides[server + "_" + iface.ToString()] = info;
    }
#endif

    }
} // end namespace
