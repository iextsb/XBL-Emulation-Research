using System.Collections.Generic;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace STF.common.config
{
    [ComVisible(true)]
    public enum Installer
    {
        unspecified,
        installutil,    // identifies a component as one that installutil can be run on
        xblsvc          // identifies a component as one that can be run with the -install parameter
    }

    [ComVisible(true)]
    public enum Site
    {
        // This is used to get a virtual interface for the "main" site, defined as the site
        // that contains NPDB, since NPDB is guaranteed to be a singleton
        main,

        // This is used to get a virtual interface for the same site as the server
        // that is making the request
        same,

        // This is used to get the only instance of a virtual interface in the service,
        // no matter what site it's in
        only
    }

    // No explicit initialization is required by the component
    // to get configuration information. The current environment name, siteid, server name,
    // and component name are detected automatically by the class. The current
    // component name is set to the current assembly name for C# components. Non-C#
    // components or C# components that need or want to specify a different component name
    // (e.g. shared code) may use one of the GetSetting overrides.
    [ComVisible(false)]
    public class Config : ConfigEventLogger
    {
        private static ConfigInstance _defaultInstance = null;
        private static readonly List<ConfigInstance> _instances = new List<ConfigInstance>();
        // Event fowarder delegates
        // EtxManifestChange
        private static void ForwardEtxManifestChange(
            object sender,
            EventArgs e)
        {
            OnEtxManifestChange(e);
        }

        private static readonly EtxManifestChangeEventHandler forwardEtxManifestChange = ForwardEtxManifestChange;

        // Event forwarder delegates.
        // ServerListChange
        private static void ForwardServerListChange(
            object sender,
            ServerListChangeEventArgs e)
        {
            OnServerListChange(e);
        }

        private static readonly ServerListChangeEventHandler forwardServerListChange = ForwardServerListChange;

        // InterfaceChange
        private static void ForwardInterfaceChange(
            object sender,
            InterfaceChangeEventArgs e)
        {
            OnInterfaceChange(e);
        }

        private static readonly InterfaceChangeEventHandler forwardInterfaceChange = ForwardInterfaceChange;

        // InterfaceBucketChange
        private static void ForwardInterfaceBucketChange(
            object sender,
            InterfaceBucketChangeEventArgs e)
        {
            OnInterfaceBucketChange(e);
        }

        private static readonly InterfaceBucketChangeEventHandler forwardInterfaceBucketChange = ForwardInterfaceBucketChange;

        // VirtualInterfaceChange
        private static void ForwardVirtualInterfaceChange(
            object sender,
            VirtualInterfaceChangeEventArgs e)
        {
            OnVirtualInterfaceChange(e);
        }

        private static readonly VirtualInterfaceChangeEventHandler forwardVirtualInterfaceChange = ForwardVirtualInterfaceChange;

        // VirtualInterfaceListChange
        private static void ForwardVirtualInterfaceListChange(
            object sender,
            VirtualInterfaceListChangeEventArgs e)
        {
            OnVirtualInterfaceListChange(e);
        }

        private static readonly VirtualInterfaceListChangeEventHandler forwardVirtualInterfaceListChange = ForwardVirtualInterfaceListChange;

        // SettingChange
        private static void ForwardSettingChange(
            object sender,
            SettingChangeEventArgs e)
        {
            OnSettingChange(e);
        }

        private static readonly SettingChangeEventHandler forwardSettingChange = ForwardSettingChange;

        // MultiSettingChange
        private static void ForwardMultiSettingChange(
            object sender,
            MultiSettingChangeEventArgs e)
        {
            OnMultiSettingChange(e);
        }

        private static readonly MultiSettingChangeEventHandler forwardMultiSettingChange = ForwardMultiSettingChange;

        // GameConfigChange
        private static void ForwardGameConfigChange(
            object sender,
            EventArgs e)
        {
            OnGameConfigChange(e);
        }

        private static readonly GameConfigChangeEventHandler forwardGameConfigChange = ForwardGameConfigChange;

        // XdelaySettingsChange
        private static void ForwardXdelaySettingsChange(
            object sender,
            EventArgs e)
        {
            OnXdelaySettingsChange(e);
        }

        private static readonly XdelaySettingsChangeEventHandler forwardXdelaySettingsChange = ForwardXdelaySettingsChange;

        // XrlMappingsChange
        private static void ForwardXrlMappingsChange(
            object sender,
            EventArgs e)
        {
            OnXrlMappingsChange(e);
        }

        private static readonly XrlMappingsChangeEventHandler forwardXrlMappingsChange = ForwardXrlMappingsChange;

        // HealthMappingsChange
        private static void ForwardHealthMappingsChange(
            object sender,
            EventArgs e)
        {
            OnHealthMappingsChange(e);
        }

        private static readonly HealthMappingsChangeEventHandler forwardHealthMappingsChange = ForwardHealthMappingsChange;

        // LiveRegistrySettingsChange
        private static void ForwardLiveRegistrySettingsChange(
            object sender,
            EventArgs e)
        {
            OnLiveRegistrySettingsChange(e);
        }

        private static readonly LiveRegistrySettingsChangeEventHandler forwardLiveRegistrySettingsChange = ForwardLiveRegistrySettingsChange;

        // LiveRegistrySettingsChange
        private static void ForwardServiceKeysChange(
            object sender,
            EventArgs e)
        {
            OnServiceKeysChange(e);
        }

        private static readonly ServiceKeysChangeEventHandler forwardServiceKeysChange = ForwardServiceKeysChange;

        // _npdbRefreshNotification
        private static void ForwardNpdbRefreshNotification(NpdbRefreshTypes npdbRefreshType)
        {
            OnNpdbRefresh(npdbRefreshType);
        }
        private static readonly RefreshTypeEventHandler forwardNpdbRefreshNotification = ForwardNpdbRefreshNotification;

        // We need the reader writer lock to be initialized before any
        // member is called, so we initialize it in a static constructor.
        // We also use this opportunity to attach our global change
        // event handlers.
        private static object _initLock = new object();
        private static void InitializeDefault()
        {
            lock (_initLock)
            {
                if (_defaultInstance != null)
                    return;

                _defaultInstance = ConfigInstance.Create();
                _instances.Add(_defaultInstance);

                _defaultInstance.ServerListChange += forwardServerListChange;
                _defaultInstance.InterfaceChange += forwardInterfaceChange;
                _defaultInstance.InterfaceBucketChange += forwardInterfaceBucketChange;
                _defaultInstance.VirtualInterfaceChange += forwardVirtualInterfaceChange;
                _defaultInstance.VirtualInterfaceListChange += forwardVirtualInterfaceListChange;
                _defaultInstance.SettingChange += forwardSettingChange;
                _defaultInstance.MultiSettingChange += forwardMultiSettingChange;
                _defaultInstance.GameConfigChange += forwardGameConfigChange;
                _defaultInstance.XdelaySettingsChange += forwardXdelaySettingsChange;
                _defaultInstance.XrlMappingsChange += forwardXrlMappingsChange;
                _defaultInstance.HealthMappingsChange += forwardHealthMappingsChange;
                _defaultInstance.LiveRegistrySettingsChange += forwardLiveRegistrySettingsChange;
            _defaultInstance.EtxManifestChange += forwardEtxManifestChange;
                _defaultInstance.ServiceKeysChange += forwardServiceKeysChange;
                _defaultInstance._npdbRefreshNotification += forwardNpdbRefreshNotification;
            }
        }

        // this is relative to HKLM

        public static ConfigInstance DefaultInstance
        {
            get
            {
                if (_defaultInstance == null)
                    InitializeDefault();

                return _defaultInstance;
            }
        }

        public static Int64 LatestChangeId
        {
            get
            {
                return DefaultInstance.LatestChangeId;
            }
        }

        public static TimeSpan MinEventInterval
        {
            get
            {
                return DefaultInstance.MinEventInterval;
            }
        }

        public static int CacheRefreshInterval
        {
            get
            {
                return DefaultInstance.CacheRefreshInterval;
            }
        }

        //While this could be use for other things, it is currently planned to be used for testing
        #region NPDB Refresh Type Notification

        public static event RefreshTypeEventHandler _npdbRefreshNotification = null;
        protected static void OnNpdbRefresh(NpdbRefreshTypes npdbRefreshType)
        {
            if (null != _npdbRefreshNotification)
            {
                _npdbRefreshNotification(npdbRefreshType);
            }
        }

        #endregion

        public static void CheckForUpdates()
        {
            DefaultInstance.CheckForUpdates();
        }


        public static string NpdbServer
        {
            get
            {
                return DefaultInstance.NpdbServer;
            }
            set
            {
                DefaultInstance.NpdbServer = value;
            }
        }

        public static string NpdbDatabase
        {
            get
            {
                return DefaultInstance.NpdbDatabase;
            }
            set
            {
                DefaultInstance.NpdbDatabase = value;
            }
        }

        public static System.Reflection.Assembly Assembly
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            get
            {
                return DefaultInstance.Assembly;
            }

            set {
                DefaultInstance.Assembly = value;
            }
        }

        public static string AssemblyPath
        {
            get
            {
                return DefaultInstance.AssemblyPath;
            }
        }

        public static string AssemblyDirectory
        {
            get
            {
                return DefaultInstance.AssemblyDirectory;
            }
        }

        public static string SqlApplicationName
        {
            get
            {
                return DefaultInstance.SqlApplicationName;
            }

            set
            {
                DefaultInstance.SqlApplicationName = value;
            }
        }
        public static string ComponentName
        {
            get
            {
                return DefaultInstance.ComponentName;
            }

            // This set method is provided for C++ clients accessing
            // config through COM interop. For these components,
            // GetCallingAssembly().GetName().Name resolves to
            // CommonConfig, instead of the caller's executable.
            // this results in the Component property resolving to
            // Component.unknown, which means that component specific
            // overrides don't work. It also means that the NT events
            // are written with ComponentName "CommonConfig" which gets
            // very confusing because it's hard to tell which NT events
            // came from which C++ components. Allowing C++ compoents
            // to set their Component name will resolve both of these
            // difficulties.
            set
            {
                DefaultInstance.ComponentName = value;
            }
        }
        
        public static int NpdbConnectionTimeout
        {
            get
            {
                return DefaultInstance.NpdbConnectionTimeout;
            }
            set
            {
                DefaultInstance.NpdbConnectionTimeout = value;
            }
        }
        
        public static string NpdbConnectionStringWithTimeout(int timeout)
        {
            return DefaultInstance.NpdbConnectionStringWithTimeout(timeout);
        }        

        public static string NpdbConnectionString
        {
            get
            {
                return DefaultInstance.NpdbConnectionString;
            }
        }

        public static string NativeNpdbConnectionString
        {
            get
            {
                return DefaultInstance.NativeNpdbConnectionString;
            }
        }

        public static string Environment
        {
            get
            {
                return DefaultInstance.Environment;
            }
        }

        public static string EnvironmentType
        {
            get
            {
                return DefaultInstance.EnvironmentType;
            }
        }

        // Some features are only allowed in test environments.  Encapsulate what
        // constitutes a test environment here
        public static bool IsTestEnvironment()
        {
            return DefaultInstance.IsTestEnvironment();
        }

        public static int SiteId
        {
            get
            {
                return DefaultInstance.SiteId;
            }
        }

        public static int MainSiteId
        {
            get
            {
                return DefaultInstance.MainSiteId;
            }
        }

        public static string Server
        {
            get
            {
                return DefaultInstance.Server;
            }
        }

        /// <summary>
        /// DO NOT USE!!!  SERIOUSLY!!!  WHAT ARE YOU THINKING???
        /// This is a Test Only Method.
        /// DO NOT USE!!!  SERIOUSLY!!!
        /// </summary>
        public static string ServerSet_TestOnly_DoNotUse
        {
            set
            {
                DefaultInstance.ServerSet_TestOnly_DoNotUse = value;
            }
        }

        /// <summary>
        /// Gets the ID used by the cleanser's ReportMessage protocol based on the current component.
        /// 0 is returned if no mapping for the current component has been defined.
        /// </summary>
        public static int ReportMessageComponentId
        {
            get
            {
                return DefaultInstance.ReportMessageComponentId;
            }
        }

        public static string ReportMessageCleanserVirtualInterface
        {
            get
            {
                return DefaultInstance.ReportMessageCleanserVirtualInterface;
            }
        }

        // Allows components to add additional mappings without having to modify the default mappings in
        // the Component class.
        public static void AddReportMessageComponentIdMapping(string component, int reportMessageId)
        {
            DefaultInstance.AddReportMessageComponentIdMapping(component, reportMessageId);
        }

        public static void RemoveReportMessageComponentIdMapping(string component)
        {
            DefaultInstance.RemoveReportMessageComponentIdMapping(component);
        }

        // This method discards all cached configuration information,
        // forcing it to be reread from the source. Services can use this
        // in response to an xmgmt command asking them to reread configuration data.
        public static void DiscardCachedValues()
        {
            DefaultInstance.DiscardCachedValues();
        }

        public static void GetServerInfo(string server, out int siteId)
        {
            DefaultInstance.GetServerInfo(server, out siteId);
        }

        // Gets a list of server names that are exposing a particular interface name
        public static string[] GetServerListByInterface(string iface)
        {
            return DefaultInstance.GetServerListByInterface(iface);
        }

        // attach ServerListChangeEventHandler delegates to this event to be notified
        // when server lists change in NPDB
        public static event ServerListChangeEventHandler ServerListChange;
        protected static void OnServerListChange(ServerListChangeEventArgs e)
        {
            if (ServerListChange != null)
            {
                ServerListChange(null, e);
            }
            else
            {
                // This is ok to do because DefaultInstance is NEVER exposed
                // in any way other than through the Config static methods i.e.
                // no one except the Config class will ever register event handlers.
                // So, an empty delegate list here should have the same behavior 
                // as an empty delegate list on the ConfigInstance class, which will
                // never be the case for DefaultInstance since Config always registers
                // its handlers.
                VetoServerListChange();
            }
        }

        // if the ServerListChangeHandler wants to veto the change, it calls
        // VetoServerListChange, which sets the _approveServerListChange flag to false
        public static void VetoServerListChange()
        {
            // ServerListChangeEventHandlers call this method if they
            // need to indicate that the server list change indicated by
            // the ServerListChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoServerListChange();
        }

        public static IInterfaceInfo GetInterface(
            string iface)
        {
            return DefaultInstance.GetInterface(iface);
        }


        public static IInterfaceInfo GetInterface(
            string server,
            string iface)
        {
            return DefaultInstance.GetInterface(server, iface);
        }


        public static IInterfaceInfo GetInterface(
            string environment,
            string server,
            string iface)
        {
            return DefaultInstance.GetInterface(environment, server, iface);
        }



        // attach InterfaceChangeEventHandler delegates to this event to be notified
        // when interface info changes in NPDB
        public static event InterfaceChangeEventHandler InterfaceChange;
        protected static void OnInterfaceChange(InterfaceChangeEventArgs e)
        {
            if (InterfaceChange != null)
            {
                InterfaceChange(null, e);
            }
            else
            {
                // This is ok to do because DefaultInstance is NEVER exposed
                // in any way other than through the Config static methods i.e.
                // no one except the Config class will ever register event handlers.
                // So, an empty delegate list here should have the same behavior 
                // as an empty delegate list on the ConfigInstance class, which will
                // never be the case for DefaultInstance since Config always registers
                // its handlers.
                VetoInterfaceChange();
            }
        }

        // if the InterfaceChangeHandler wants to veto the change, it calls
        // VetoInterfaceChange, which sets the _approveInterfaceChange flag to false
        public static void VetoInterfaceChange()
        {
            // InterfaceChangeEventHandlers call this method if they
            // need to indicate that the interface change indicated by
            // the InterfaceChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoInterfaceChange();
        }

        // Retrieves the information required to reach a particular interface,
        // when the caller expects only one server to expose that interface.
        // A good example of when this might be used is when querying for
        // a non-partitioned database interface. The interface is not virtual,
        // but there will still only be one instance of that interface because
        // the data is not partitioned. If more than one server exposes the
        // specified interface, then an ApplicationException will be thrown
        public static IInterfaceInfo GetSingleInterface(string iface)
        {
            return DefaultInstance.GetSingleInterface(iface);
        }

        public static IBucketServer GetBucketServer(string iface, uint bucket)
        {
            return DefaultInstance.GetBucketServer(iface, bucket);
        }

        public static IBucketServer GetTitleBucketServer(
            string iface,
            uint titleId,
            uint bucket)
        {
            return DefaultInstance.GetTitleBucketServer(iface, titleId, bucket);
        }

        // attach InterfaceBucketChangeEventHandler delegates to this event to be notified
        // when interface bucket info changes in NPDB
        public static event InterfaceBucketChangeEventHandler InterfaceBucketChange;
        protected static void OnInterfaceBucketChange(InterfaceBucketChangeEventArgs e)
        {
            if(InterfaceBucketChange != null)
            {
                InterfaceBucketChange(null, e);
            }
            else
            {
                // This is ok to do because DefaultInstance is NEVER exposed
                // in any way other than through the Config static methods i.e.
                // no one except the Config class will ever register event handlers.
                // So, an empty delegate list here should have the same behavior 
                // as an empty delegate list on the ConfigInstance class, which will
                // never be the case for DefaultInstance since Config always registers
                // its handlers.
                VetoInterfaceBucketChange();
            }
        }

        // if the InterfaceBucketChangeHandler wants to veto the change, it calls
        // VetoInterfaceBucketChange, which sets the _approveInterfaceBucketChange
        // flag to false
        public static void VetoInterfaceBucketChange()
        {
            // InterfaceBucketChangeEventHandlers call this method if they
            // need to indicate that the interface change indicated by
            // the InterfaceBucketChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoInterfaceBucketChange();
        }


        public static uint GetBucketNum(string iface, ulong hashValue)
        {
            return DefaultInstance.GetBucketNum(iface, hashValue);
        }

        public static uint GetRandomBucketNum(string iface)
        {
            return DefaultInstance.GetRandomBucketNum(iface);
        }


        public static uint GetBucketCount(string iface)
        {
            return DefaultInstance.GetBucketCount(iface);
        }


        public static bool TryGetBucketCount(string iface, out uint bucketCount)
        {
            return DefaultInstance.TryGetBucketCount(iface, out bucketCount);
        }

        public static void CompleteMigration(string iface, uint bucket)
        {
            DefaultInstance.CompleteMigration(iface, bucket);
        }

        // this method does not modify the interface bucket cache - we rely on the usual
        // detection and notification procedure to take care of that
        public static void CompleteTitleMigration(string iface, uint titleId, uint bucket)
        {
            DefaultInstance.CompleteTitleMigration(iface, titleId, bucket);
        }

        public static string[] GetVirtualInterfaceListBySite(Site site)
        {
            return DefaultInstance.GetVirtualInterfaceListBySite(site);
        }

        public static string[] GetVirtualInterfaceListBySite(int siteId)
        {
            return DefaultInstance.GetVirtualInterfaceListBySite(siteId);
        }

        // attach VirtualInterfaceListChangeEventHandler delegates to this event to be notified
        // when virtual interface lists change in NPDB
        public static event VirtualInterfaceListChangeEventHandler VirtualInterfaceListChange;
        protected static void OnVirtualInterfaceListChange(VirtualInterfaceListChangeEventArgs e)
        {
            if (VirtualInterfaceListChange != null)
            {
                VirtualInterfaceListChange(null, e);
            }
            else
            {
                // This is ok to do because DefaultInstance is NEVER exposed
                // in any way other than through the Config static methods i.e.
                // no one except the Config class will ever register event handlers.
                // So, an empty delegate list here should have the same behavior 
                // as an empty delegate list on the ConfigInstance class, which will
                // never be the case for DefaultInstance since Config always registers
                // its handlers.
                VetoVirtualInterfaceListChange();
            }
        }

        // if the VirtualInterfaceListChangeHandler wants to veto the change, it calls
        // VetoVirtualInterfaceListChange, which sets the _approveVirtualInterfaceListChange flag to false
        public static void VetoVirtualInterfaceListChange()
        {
            // VirtualInterfaceListChangeEventHandlers call this method if they
            // need to indicate that the virtual interface list change indicated by
            // the VirtualInterfaceListChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoVirtualInterfaceListChange();
        }

        public static IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(Site site)
        {
            return DefaultInstance.GetVirtualInterfaceInfoBySite(site);
        }

        public static IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(int siteId)
        {
            return DefaultInstance.GetVirtualInterfaceInfoBySite(siteId);
        }

        // Retrieves the information required to reach a virtual interface.
        public static bool TryGetVirtualInterface(string virtualInterface, out IVirtualInterfaceInfo virtualInterfaceInfo)
        {
            return DefaultInstance.TryGetVirtualInterface(virtualInterface, out virtualInterfaceInfo);
        }

        // Retrieves the information required to reach a virtual interface.
        public static IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface)
        {
            return DefaultInstance.GetVirtualInterface(virtualInterface);
        }

        public static IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, Site site)
        {
            return DefaultInstance.GetVirtualInterface(virtualInterface, site);
        }

        public static IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, int siteId)
        {
            return DefaultInstance.GetVirtualInterface(virtualInterface, siteId);
        }

        // attach VirtualInterfaceChangeEventHandler delegates to this event to be notified
        // when virtual interface info changes in NPDB
        public static event VirtualInterfaceChangeEventHandler VirtualInterfaceChange;
        protected static void OnVirtualInterfaceChange(VirtualInterfaceChangeEventArgs e)
        {
            if (VirtualInterfaceChange != null)
            {
                VirtualInterfaceChange(null, e);
            }
            else
            {
                // This is ok to do because DefaultInstance is NEVER exposed
                // in any way other than through the Config static methods i.e.
                // no one except the Config class will ever register event handlers.
                // So, an empty delegate list here should have the same behavior 
                // as an empty delegate list on the ConfigInstance class, which will
                // never be the case for DefaultInstance since Config always registers
                // its handlers.
                VetoVirtualInterfaceChange();
            }
        }

        // if the VirtualInterfaceChangeHandler wants to veto the change, it calls
        // VetoVirtualInterfaceChange, which sets the _approveVirtualInterfaceChange flag to false
        public static void VetoVirtualInterfaceChange()
        {
            // VirtualInterfaceChangeEventHandlers call this method if they
            // need to indicate that the virtual interface change indicated by
            // the VirtualInterfaceChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoVirtualInterfaceChange();
        }

        // use this API to retrieve the value for a boolean setting for the
        // current component on the current server
        public static bool GetBoolSetting(string setting)
        {
            return DefaultInstance.GetBoolSetting(setting);
        }

        // use this API to convert the value for a boolean setting
        // for instance, when the string value is given in a SettingChangeEventArgs
        public static bool ConvertBoolSetting(string settingValue)
        {
            string val = (settingValue ?? "").ToLower();
            return (val == "1" || val == "yes" || val == "true" || val == "on");
        }

        // use this API to retrieve the value for a signed integer setting for the
        // current component on the current server
        public static int GetIntSetting(string setting)
        {
            return DefaultInstance.GetIntSetting(setting);
        }

        // use this API to retrieve the value for an unsigned integer setting for the
        // current component on the current server
        public static uint GetUIntSetting(string setting)
        {
            return DefaultInstance.GetUIntSetting(setting);
        }

        // use this API to retrieve the value for an IP address as an unsigned integer setting for the
        // current component on the current server
        public static uint GetUIntIpSetting(string setting)
        {
            return DefaultInstance.GetUIntIpSetting(setting);
        }

        // use this API to retrieve the value for a signed integer setting for the
        // current component on the current server
        public static long GetLongSetting(string setting)
        {
            return DefaultInstance.GetLongSetting(setting);
        }

        // use this API to retrieve the value for an unsigned integer setting for the
        // current component on the current server
        public static ulong GetULongSetting(string setting)
        {
            return DefaultInstance.GetULongSetting(setting);
        }

        // use this API to retrieve the value for a double precision floating point setting for the
        // current component on the current server
        public static double GetDoubleSetting(string setting)
        {
            return DefaultInstance.GetDoubleSetting(setting);
        }

        // use this API to retrieve the value for a setting for the
        // current component on the current server
        public static string GetSetting(string setting)
        {
            return DefaultInstance.GetSetting(setting);
        }

        // Gets a setting from the blob table
        public static byte[] GetBlobSetting(string setting)
        {
            return DefaultInstance.GetBlobSetting(setting);
        }

        // attach SettingChangeEventHandler delegates to this event to be notified
        // when settings change in NPDB
        public static event SettingChangeEventHandler SettingChange;
        protected static void OnSettingChange(SettingChangeEventArgs e)
        {
            if (SettingChange != null)
            {
                SettingChange(null, e);
            }
        }

        // if the SettingChangeEventHandler wants to veto the change, it calls
        // VetoSetingChange, which sets the _approveSettingsChange flag to false
        public static void VetoSettingChange()
        {
            // SettingChangeEventHandlers call this method if they
            // need to indicate that the setting change indicated by
            // the SettingChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoSettingChange();
        }

        public static void TryCacheSettings(
            params string[] settings)
        {
            DefaultInstance.TryCacheSettings(settings);
        }


        public static void RegisterDynamicSetting(string setting)
        {
            DefaultInstance.RegisterDynamicSetting(setting);
        }

        public static void UnRegisterDynamicSetting(string setting)
        {
            DefaultInstance.UnRegisterDynamicSetting(setting);
        }

        // use this API to retrieve the values for a multisetting for the
        // current component on the current server
        public static string[] GetMultiSetting(
            string multiSetting)
        {
            return DefaultInstance.GetMultiSetting(multiSetting);
        }

        // this API provides a way to explicitly specify the component name
        // may be useful for shared code
        public static string[] GetMultiSetting(
            string multiSetting,
            string component)
        {
            return DefaultInstance.GetMultiSetting(multiSetting, component);
        }

        // this API provides a way to explicitly specify the environment, siteid, server, and component
        public static string[] GetMultiSetting(
            string environment,
            int siteId,
            string server,
            string component,
            string multiSetting)
        {
            return DefaultInstance.GetMultiSetting(environment, siteId, server, component, multiSetting);
        }

        // attach MultiSettingChangeEventHandler delegates to this event to be notified
        // when multi settings change in NPDB
        public static event MultiSettingChangeEventHandler MultiSettingChange;
        protected static void OnMultiSettingChange(MultiSettingChangeEventArgs e)
        {
            if (MultiSettingChange != null)
            {
                MultiSettingChange(null, e);
            }
        }

        // if the MultiSettingChangeEventHandler wants to veto the change, it calls
        // VetoMultiSettingChange, which sets the _approveMultiSettingChange flag to false
        public static void VetoMultiSettingChange()
        {
            // MultiSettingChangeEventHandlers call this method if they
            // need to indicate that the multi setting change indicated by
            // the MultiSettingChangeEventArgs should not be committed
            // to the cache
            DefaultInstance.VetoMultiSettingChange();
        }


        // the following methods are intended for use by Setup and not services
        public static string[] GetInstallUnitListByServer(
            string server)
        {
            return DefaultInstance.GetInstallUnitListByServer(server);
        }

        public static InstallUnitInfo[] GetInstallUnitInfoByServer(
            string server)
        {
            return DefaultInstance.GetInstallUnitInfoByServer(server);
        }

        public static string[] GetInstallUnitListByServer(
            string environment,
            string server)
        {
            return DefaultInstance.GetInstallUnitListByServer(environment, server);
        }

        public static InstallUnitInfo[] GetInstallUnitInfoByServer(
            string environment,
            string server)
        {
            throw new Exception("not yet implemented");
        }

        public static IInstallUnitInfo GetInstallUnit(string installUnit)
        {
            return DefaultInstance.GetInstallUnit(installUnit);
        }

        public static string[] GetComponentListByServer(
            string server)
        {
            return DefaultInstance.GetComponentListByServer(server);
        }

        public static ComponentInfo[] GetComponentInfoByServer(
            string server)
        {
            return DefaultInstance.GetComponentInfoByServer(server);
        }

        public static string[] GetComponentListByServer(
            string environment,
            string server)
        {
            return DefaultInstance.GetComponentListByServer(environment, server);
        }


        public static bool CheckServerConfiguration(string environment, string server, string component)
        {
            return DefaultInstance.CheckServerConfiguration(environment, server, component);
        }

        public static ComponentInfo[] GetComponentInfoByServer(
            string environment,
            string server)
        {
            return DefaultInstance.GetComponentInfoByServer(environment, server);
        }

        public static IComponentInfo GetComponent(string component)
        {
            return DefaultInstance.GetComponent(component);
        }

        public static string[] GetInterfaceListByServer(
            string server)
        {
            return DefaultInstance.GetInterfaceListByServer(server);
        }

        public static InterfaceInfo[] GetInterfaceInfoByServer(
            string server)
        {
            return DefaultInstance.GetInterfaceInfoByServer(server);
        }

        public static string[] GetInterfaceListByServer(
            string environment,
            string server)
        {
            return DefaultInstance.GetInterfaceListByServer(environment, server);
        }

        // also used by SG, in addition to setup
        public static InterfaceInfo[] GetInterfaceInfoByServer(
            string environment,
            string server)
        {
            return DefaultInstance.GetInterfaceInfoByServer(environment, server);
        }

        // attach GameConfigChangeEventHandler delegates to this event to be notified
        // when t_game_config is modified in NPDB
        public static event GameConfigChangeEventHandler GameConfigChange;
        protected static void OnGameConfigChange(EventArgs e)
        {
            if (GameConfigChange != null)
            {
                GameConfigChange(null, e);
            }
        }

        // attach XdelaySettingsChangeEventHandler delegates to this event to be notified
        // when t_xdelay_settings is modified in NPDB
        public static event XdelaySettingsChangeEventHandler XdelaySettingsChange;
        protected static void OnXdelaySettingsChange(EventArgs e)
        {
            if (XdelaySettingsChange != null)
            {
                XdelaySettingsChange(null, e);
            }
        }

        // attach XrlMappingsChangeEventHandler delegates to this event to be notified
        // when t_xdelay_settings is modified in NPDB
        public static event XrlMappingsChangeEventHandler XrlMappingsChange;
        protected static void OnXrlMappingsChange(EventArgs e)
        {
            if (XrlMappingsChange != null)
            {
                XrlMappingsChange(null, e);
            }
        }

        // attach HealthMappingsChangeEventHandler delegates to this event to be notified
        // when t_health_mappings is modified in NPDB
        public static event HealthMappingsChangeEventHandler HealthMappingsChange;
        protected static void OnHealthMappingsChange(EventArgs e)
        {
            if (HealthMappingsChange != null)
            {
                HealthMappingsChange(null, e);
            }
        }


        // attach LiveRegistrySettingsChangeEventHandler delegates to this event to be notified
        // when t_live_registry_settings is modified in NPDB
        public static event LiveRegistrySettingsChangeEventHandler LiveRegistrySettingsChange;
        protected static void OnLiveRegistrySettingsChange(EventArgs e)
        {
            if (LiveRegistrySettingsChange != null)
            {
                LiveRegistrySettingsChange(null, e);
            }
        }

        // attach SeviceKeyChangeEventHandler delegates to this event to be notified
        // when t_service_keys is modified in NPDB
        public static event ServiceKeysChangeEventHandler ServiceKeysChange;
        protected static void OnServiceKeysChange(EventArgs e)
        {
            if (ServiceKeysChange != null)
            {
                ServiceKeysChange(null, e);
            }
        }

        // attach EtxManifestChangeEventHandler delegates to this event to be notified
        // when an etx manifest table is modified in NPDB
        public static event EtxManifestChangeEventHandler EtxManifestChange;
        protected static void OnEtxManifestChange(EventArgs e)
        {
            if (EtxManifestChange != null)
            {
                EtxManifestChange(null, e);
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="server"></param>
        /// <param name="iface"></param>
        public static void AddServerInterfaceConfiguration(
            string environment,
            string server,
            string iface)
        {
            DefaultInstance.AddServerInterfaceConfiguration(environment, server, iface);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="server"></param>
        /// <param name="iface"></param>
        public static void RemoveServerInterfaceConfiguration(
            string environment,
            string server,
            string iface)
        {
            DefaultInstance.RemoveServerInterfaceConfiguration(environment, server, iface);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userrole"></param>
        /// <returns></returns>
        public static IUserRole GetUserRole(string userrole)
        {
            return DefaultInstance.GetUserRole(userrole);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="environment"></param>
        /// <param name="userrole"></param>
        /// <returns></returns>
        public static IUserRole GetUserRole(string environment, string userrole)
        {
            return DefaultInstance.GetUserRole(environment, userrole);
        }


#if TEST
    public static void SetSingleInterface(string iface, IInterfaceInfo info)
    {
        DefaultInstance.SetSingleInterface(iface, info);
    }

    public static void SetInterface(string server, string iface, IInterfaceInfo info)
    {
        DefaultInstance.SetInterface(server, iface, info);
    }
#endif

    }

} // end namespace
