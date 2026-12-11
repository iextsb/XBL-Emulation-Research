using System;
using System.Runtime.InteropServices;
using System.Threading;


namespace STF.common.config
{

// This class exists for COM interop - it implements the IConfig interface
// which is exported by tlbexp and consumed by COM clients. These methods simply
// call the static Config methods.

// 
// Since this object is used by c++ components, any exceptions thrown by common
//  config are lost in the translation. To avoid this, the Interop methods all catch their
//  own exceptions and log NT events before re-throwing. 
//
    [ComVisible(true)]
[GuidAttribute("07623A8A-002E-4906-B931-DD31819A5812")] // fix the guid, so it doesn't change with each build
[ClassInterfaceAttribute(ClassInterfaceType.None)]  // force clients to use the IConfig interface
public class ConfigInterop : ConfigEventLogger, IConfig
{
    public ConfigInterop()
    {
        // create delegates to the change events that translate them
        // into calls to the ConfigListener
        _serverListChangeEventHandler           = new ServerListChangeEventHandler(this.ServerListChange);
        _interfaceChangeEventHandler            = new InterfaceChangeEventHandler(this.InterfaceChange);
        _interfaceBucketChangeEventHandler      = new InterfaceBucketChangeEventHandler(this.InterfaceBucketChange);
        _virtualInterfaceChangeEventHandler     = new VirtualInterfaceChangeEventHandler(this.VirtualInterfaceChange);
        _virtualInterfaceListChangeEventHandler = new VirtualInterfaceListChangeEventHandler(this.VirtualInterfaceListChange);
        _settingChangeEventHandler              = new SettingChangeEventHandler(this.SettingChange);
        _multiSettingChangeEventHandler         = new MultiSettingChangeEventHandler(this.MultiSettingChange);
        _gameConfigChangeEventHandler           = new GameConfigChangeEventHandler(this.GameConfigChange);
        _xdelaySettingsChangeEventHandler       = new XdelaySettingsChangeEventHandler(this.XdelaySettingsChange);
        _xrlMappingsChangeEventHandler          = new XrlMappingsChangeEventHandler(this.XrlMappingsChange);
    }

    private void ServerListChange(object sender, ServerListChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.ServerListChange(e);
        }
    }

    private void InterfaceChange(object sender, InterfaceChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.InterfaceChange(e);
        }
    }

    private void InterfaceBucketChange(object sender, InterfaceBucketChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.InterfaceBucketChange(e);
        }
    }

    private void VirtualInterfaceChange(object sender, VirtualInterfaceChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.VirtualInterfaceChange(e);
        }
    }

    private void VirtualInterfaceListChange(object sender, VirtualInterfaceListChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.VirtualInterfaceListChange(e);
        }
    }

    private void SettingChange(object sender, SettingChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.SettingChange(e);
        }
    }

    private void MultiSettingChange(object sender, MultiSettingChangeEventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.MultiSettingChange(e);
        }
    }

    private void GameConfigChange(object sender, EventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.GameConfigChange();
        }
    }

    private void XdelaySettingsChange(object sender, EventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.XdelaySettingsChange();
        }
    }

    private void XrlMappingsChange(object sender, EventArgs e)
    {
        if (ConfigListener != null)
        {
            ConfigListener.XrlMappingsChange();
        }
    }

    public void VetoInterfaceBucketChange()
    {
        Config.VetoInterfaceBucketChange(); ;
    }

    public void VetoInterfaceChange()
    {
        Config.VetoInterfaceChange();
    }

    public void VetoMultiSettingChange()
    {
        Config.VetoMultiSettingChange();
    }

    public void VetoServerListChange()
    {
        Config.VetoServerListChange();
    }

    public void VetoSettingChange()
    {
        Config.VetoSettingChange();
    }

    public void VetoVirtualInterfaceChange()
    {
        Config.VetoVirtualInterfaceChange();
    }

    public void VetoVirtualInterfaceListChange()
    {
        Config.VetoVirtualInterfaceListChange();
    }
    
    public string InstallUnitToString(string installUnit)
    {
        return installUnit;
    }

    public string ComponentToString(string component)
    {
        return component;
    }

    public string InterfaceToString(string iface)
    {
        return iface;
    }

    public string VirtualInterfaceToString(string viface)
    {
        return viface;
    }

    public string SettingToString(string setting)
    {
        return setting;
    }

    public string MultiSettingToString(string multiSetting)
    {
        return multiSetting;
    }

    public string InstallerToString(Installer installer)
    {
        return installer.ToString();
    }

    public string SiteToString(Site site)
    {
        return site.ToString();
    }

    public void CheckForUpdates()
    {
        Config.CheckForUpdates();
    }

    private IConfigListener _configListener = null;

    private ServerListChangeEventHandler           _serverListChangeEventHandler           = null;
    private InterfaceChangeEventHandler            _interfaceChangeEventHandler            = null;
    private InterfaceBucketChangeEventHandler      _interfaceBucketChangeEventHandler      = null;
    private VirtualInterfaceChangeEventHandler     _virtualInterfaceChangeEventHandler     = null;
    private VirtualInterfaceListChangeEventHandler _virtualInterfaceListChangeEventHandler = null;
    private SettingChangeEventHandler              _settingChangeEventHandler              = null;
    private MultiSettingChangeEventHandler         _multiSettingChangeEventHandler         = null;
    private GameConfigChangeEventHandler           _gameConfigChangeEventHandler           = null;
    private XdelaySettingsChangeEventHandler       _xdelaySettingsChangeEventHandler       = null;
    private XrlMappingsChangeEventHandler          _xrlMappingsChangeEventHandler          = null;

    public IConfigListener ConfigListener
    {
        set
        {
            if (_configListener != null)
            {
                Marshal.ReleaseComObject(_configListener);
            }
            
            _configListener = value;

            if (null != _configListener) 
            {
                // attach delegates
                Config.ServerListChange           += _serverListChangeEventHandler;
                Config.InterfaceChange            += _interfaceChangeEventHandler;
                Config.InterfaceBucketChange      += _interfaceBucketChangeEventHandler;
                Config.VirtualInterfaceChange     += _virtualInterfaceChangeEventHandler;
                Config.VirtualInterfaceListChange += _virtualInterfaceListChangeEventHandler;
                Config.SettingChange              += _settingChangeEventHandler;
                Config.MultiSettingChange         += _multiSettingChangeEventHandler;
                Config.GameConfigChange           += _gameConfigChangeEventHandler;
                Config.XdelaySettingsChange       += _xdelaySettingsChangeEventHandler;
                Config.XrlMappingsChange          += _xrlMappingsChangeEventHandler;
            }
            else 
            {
                // detach delegates
                Config.ServerListChange           -= _serverListChangeEventHandler;
                Config.InterfaceChange            -= _interfaceChangeEventHandler;
                Config.InterfaceBucketChange      -= _interfaceBucketChangeEventHandler;
                Config.VirtualInterfaceChange     -= _virtualInterfaceChangeEventHandler;
                Config.VirtualInterfaceListChange -= _virtualInterfaceListChangeEventHandler;
                Config.SettingChange              -= _settingChangeEventHandler;
                Config.MultiSettingChange         -= _multiSettingChangeEventHandler;
                Config.GameConfigChange           -= _gameConfigChangeEventHandler;
                Config.XdelaySettingsChange       -= _xdelaySettingsChangeEventHandler;
                Config.XrlMappingsChange          -= _xrlMappingsChangeEventHandler;
            }
        }
        get
        {
            return _configListener;
        }
    }

    public string Environment
    {
        get
        {
            string environment = null;

            try
            {
                environment = Config.Environment;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_186);
                throw;
            }

            return environment;
        }
    }

    public int SiteId
    {
        get
        {
            int siteId = 0;

            try
            {
                siteId = Config.SiteId;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_187);
                throw;
            }

            return siteId;
        }
    }

    public string Server
    {
        get
        {
            string server = null;

            try
            {
                server = Config.Server;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_188);
                throw;
            }

            return server;
        }
    }

    public string ServerSet_TestOnly_DoNotUse
    {
        set
        {
            try
            {
                Config.ServerSet_TestOnly_DoNotUse = value;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_189);
                throw;
            }
        }
    }

    public string NpdbDatabase
    {
        get
        {
            try
            {
                return Config.NpdbDatabase;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_190);
                throw;
            }
        }
    }

    public string NpdbServer
    {
        get
        {
            try
            {
                return Config.NpdbServer;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_190);
                throw;
            }
        }
    }

    public string NpdbConnectionString
    {
        get
        {
            try
            {
                return Config.NativeNpdbConnectionString;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_190);
                throw;
            }
        }
    }
    
    public string Component
    {
        get
        {
            string component = STF.common.config.Component.unknown;

            try
            {
                component = Config.ComponentName;
            }
            catch (Exception e)
            {
                Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_191);
                throw;
            }

            return component;
        }
    }

    public string ComponentName
    {
        get
        {
            string componentName = null;

            try
            {
                componentName = Config.ComponentName;
            }
            catch (Exception e)
            {
                Config.LogNtEvent("CommonConfig", e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_192);
                throw;
            }

            return componentName;
        }
        set
        {
            try
            {
                Config.ComponentName = value;
            }
            catch (Exception e)
            {
                Config.LogNtEvent("CommonConfig", e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_193);
                throw;
            }
        }
    }

    public int ReportMessageComponentId 
    { 
        get
        {
            int componentId = 0;

            try
            {
                componentId = Config.ReportMessageComponentId;
            }
            catch (Exception e)
            {
                Config.LogNtEvent("CommonConfig", e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_INTEROP_REPORTMESSAGECOMPONENTID_FAILURE);
                throw;
            }

            return componentId;
        }
    }

    public string ReportMessageCleanserVirtualInterface 
    { 
        get
        {
            string virtInt = "";

            try
            {
                virtInt = Config.ReportMessageCleanserVirtualInterface;
            }
            catch (Exception e)
            {
                Config.LogNtEvent("CommonConfig", e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_INTEROP_REPORTMESSAGECLEANSERVIRTUALINTERFACE_FAILURE);
                throw;
            }

            return virtInt;
        }
    }

    public void AddReportMessageComponentIdMapping(string component, int reportMessageId)
    {
        try
        {
            Config.AddReportMessageComponentIdMapping(component, reportMessageId);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_INTEROP_ADDREPORTMESSAGECOMPONENTIDMAPPING_FAILURE);
            throw;
        }

        return;
    }

    public void GetServerInfo(string server, out int siteId)
    {
        try
        {
            Config.GetServerInfo(server, out siteId);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_194);
            throw;
        }

        return;
    }

    public string[] GetServerListByInterface(string iface)
    {
        string[] serverList = null;
        
        try
        {
            serverList = Config.GetServerListByInterface(iface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_195);
            throw;
        }

        return serverList;
    }

    public IInterfaceInfo GetInterface(string server, string iface)
    {
        IInterfaceInfo interfaceInfo = null;
        
        try
        {
            interfaceInfo = Config.GetInterface(server, iface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_196);
            throw;
        }

        return interfaceInfo;
    }

    public IInterfaceInfo GetInterface(string iface)
    {
        IInterfaceInfo interfaceInfo = null;
        
        try
        {
            interfaceInfo = Config.GetInterface(iface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_196);
            throw;
        }

        return interfaceInfo;
    }

    public IInterfaceInfo GetSingleInterface(string iface)
    {
        IInterfaceInfo interfaceInfo = null;
        
        try
        {
            interfaceInfo = Config.GetSingleInterface(iface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_197);
            throw;
        }

        return interfaceInfo;
    }

    public IBucketServer GetBucketServer(string iface, uint bucket)
    {
        IBucketServer bucketServer = null;

        try
        {
            bucketServer = Config.GetBucketServer(iface, bucket);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_198);
            throw;
        }
        return bucketServer;
    }

    public IBucketServer GetTitleBucketServer(string iface, uint titleId, uint bucket)
    {
        IBucketServer bucketServer = null;

        try
        {
            bucketServer = Config.GetTitleBucketServer(iface, titleId, bucket);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_199);
            throw;
        }
        return bucketServer;
    }

    public uint GetBucketNum(string iface, ulong hashValue)
    {
        uint bucketNum = 0;

        try
        {
            bucketNum = Config.GetBucketNum(iface, hashValue);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_200);
            throw;
        }
        return bucketNum;
    }

    public uint GetBucketCount(string iface)
    {
        uint bucketCount = 0;

        try
        {
            bucketCount = Config.GetBucketCount(iface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_201);
            throw;
        }
        return bucketCount;
    }

    public void CompleteMigration(string iface, uint bucket)
    {
        try
        {
            Config.CompleteMigration(iface, bucket);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_202);
            throw;
        }
        return;
    }

    public void CompleteTitleMigration(string iface, uint titleId, uint bucket)
    {
        try
        {
            Config.CompleteTitleMigration(iface, titleId, bucket);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_203);
            throw;
        }
        return;
    }

    public string[] GetVirtualInterfaceListBySite(Site site)
    {
        string[] virtualInterface = null;
        
        try
        {
            virtualInterface = Config.GetVirtualInterfaceListBySite(site);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_204);
            throw;
        }

        return virtualInterface;
    }

    public string[] GetVirtualInterfaceListBySite(int siteId)
    {
        string[] virtualInterface = null;
        
        try
        {
            virtualInterface = Config.GetVirtualInterfaceListBySite(siteId);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_205);
            throw;
        }

        return virtualInterface;
    }

    public IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(Site site)
    {        
        IVirtualInterfaceInfo[] virtualInterfaceInfo = null;
        
        try
        {
            virtualInterfaceInfo = Config.GetVirtualInterfaceInfoBySite(site);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_206);
            throw;
        }

        return virtualInterfaceInfo;
    }

    public IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(int siteId)
    {
        IVirtualInterfaceInfo[] virtualInterfaceInfo = null;
        
        try
        {
            virtualInterfaceInfo = Config.GetVirtualInterfaceInfoBySite(siteId);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_207);
            throw;
        }

        return virtualInterfaceInfo;
    }

    public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface)
    {
        IVirtualInterfaceInfo virtualInterfaceInfo = null;
        
        try
        {
             virtualInterfaceInfo = Config.GetVirtualInterface(virtualInterface);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_208);
            throw;
        }

        return virtualInterfaceInfo;
    }

    public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, Site site)
    {
        IVirtualInterfaceInfo virtualInterfaceInfo = null;
        
        try
        {
             virtualInterfaceInfo = Config.GetVirtualInterface(virtualInterface, site);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_209);
            throw;
        }

        return virtualInterfaceInfo;
    }

    public IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, int siteId)
    {
        IVirtualInterfaceInfo virtualInterfaceInfo = null;
        
        try
        {
             virtualInterfaceInfo = Config.GetVirtualInterface(virtualInterface, siteId);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_210);
            throw;
        }

        return virtualInterfaceInfo;
    }

    public bool GetBoolSetting(string setting)
    {
        bool    value;
        
        try
        {
            value = Config.GetBoolSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_211);
            throw;
        }

        return value;
    }

    public int GetIntSetting(string setting)
    {
        int    value;
        
        try
        {
            value = Config.GetIntSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_212);
            throw;
        }

        return value;
    }

    public uint GetUIntSetting(string setting)
    {
        uint    value;
        
        try
        {
            value = Config.GetUIntSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_213);
            throw;
        }

        return value;
    }

    public uint GetUIntIpSetting(string setting)
    {
        uint    value;
        
        try
        {
            value = Config.GetUIntIpSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_214);
            throw;
        }

        return value;
    }

    public long GetLongSetting(string setting)
    {
        long    value;
        
        try
        {
            value = Config.GetLongSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_215);
            throw;
        }

        return value;
    }

    public ulong GetULongSetting(string setting)
    {
        ulong    value;
        
        try
        {
            value = Config.GetULongSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_216);
            throw;
        }

        return value;
    }
   
    public double GetDoubleSetting(string setting)
    {
        double    value;
        
        try
        {
            value = Config.GetDoubleSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_217);
            throw;
        }

        return value;
    }
    
    public string GetSetting(string setting)
    {
        string    value;
        
        try
        {
            value = Config.GetSetting(setting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_218);
            throw;
        }

        return value;
    }

    public void RegisterDynamicSetting(string setting)
    {
        try
        {
            Config.RegisterDynamicSetting(setting);
        }
        catch(Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_REGISTER_DYNAMIC_SETTING_FAILURE);
        }
    }

    public string[] GetMultiSetting(string multiSetting)
    {
        string[] values;
        
        try
        {
            values = Config.GetMultiSetting(multiSetting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_221);
            throw;
        }

        return values;
    }

    public string[] GetMultiSetting(
        string component,
        string multiSetting)
    {
        string[] values;
        
        try
        {
            values = Config.GetMultiSetting(multiSetting, component);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_222);
            throw;
        }

        return values;
    }

    public string[] GetMultiSetting(
        string environment,
        int siteId,
        string server,
        string component,
        string multiSetting)
    {
        string[] values;

        try
        {
            values = Config.GetMultiSetting(
                environment,
                siteId,
                server,
                component,
                multiSetting);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_223);
            throw;
        }

        return values;
    }

    public string[] GetInstallUnitListByServer(
        string server)
    {
        string[] installUnitList = null;
        
        try
        {
            installUnitList = Config.GetInstallUnitListByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_224);
            throw;
        }

        return installUnitList;
    }

    public IInstallUnitInfo[] GetInstallUnitInfoByServer(
        string server)
    {
        IInstallUnitInfo[] installUnitInfo = null;
        
        try
        {
            installUnitInfo = Config.GetInstallUnitInfoByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_225);
            throw;
        }

        return installUnitInfo;
    }

    public string[] GetInstallUnitListByServer(
        string environment,
        string server)
    {
        string[] installUnitList = null;
        
        try
        {
            installUnitList = Config.GetInstallUnitListByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_226);
            throw;
        }

        return installUnitList;
    }

    public IInstallUnitInfo[] GetInstallUnitInfoByServer(
        string environment,
        string server)
    {
        IInstallUnitInfo[] installUnitInfo = null;
        
        try
        {
            installUnitInfo = Config.GetInstallUnitInfoByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_227);
            throw;
        }

        return installUnitInfo;
    }

    public IInstallUnitInfo GetInstallUnit(string installUnit)
    {
        IInstallUnitInfo installUnitInfo = null;
        
        try
        {
            installUnitInfo = Config.GetInstallUnit(installUnit);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_228);
            throw;
        }

        return installUnitInfo;
    }

    public string[] GetComponentListByServer(
        string server)
    {
        string[] componentList = null;
        
        try
        {
            componentList = Config.GetComponentListByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_229);
            throw;
        }

        return componentList;
    }

    public IComponentInfo[] GetComponentInfoByServer(
        string server)
    {
        IComponentInfo[] componentInfo = null;
        
        try
        {
            componentInfo = Config.GetComponentInfoByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_230);
            throw;
        }

        return componentInfo;
    }

    public string[] GetComponentListByServer(
        string environment,
        string server)
    {
        string[] componentList = null;
        
        try
        {
            componentList = Config.GetComponentListByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_231);
            throw;
        }

        return componentList;
    }

    public IComponentInfo[] GetComponentInfoByServer(
        string environment,
        string server)
    {
        IComponentInfo[] componentInfo = null;
        
        try
        {
            componentInfo = Config.GetComponentInfoByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_232);
            throw;
        }

        return componentInfo;
    }

    public IComponentInfo GetComponent(string component)
    {
        IComponentInfo componentInfo = null;
        
        try
        {
            componentInfo = Config.GetComponent(component);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_233);
            throw;
        }

        return componentInfo;
    }

    public string[] GetInterfaceListByServer(
        string server)
    {
        string[] interfaceList = null;
        
        try
        {
            interfaceList = Config.GetInterfaceListByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_234);
            throw;
        }

        return interfaceList;
    }

    public IInterfaceInfo[] GetInterfaceInfoByServer(
        string server)
    {
        IInterfaceInfo[] interfaceInfoList = null;
        
        try
        {
            interfaceInfoList = Config.GetInterfaceInfoByServer(server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_235);
            throw;
        }

        return interfaceInfoList;
    }

    public string[] GetInterfaceListByServer(
        string environment,
        string server)
    {
        string[] iface = null;
        
        try
        {
            iface = Config.GetInterfaceListByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_236);
            throw;
        }

        return iface;
    }

    public IInterfaceInfo[] GetInterfaceInfoByServer(
        string environment,
        string server)
    {
        IInterfaceInfo[] interfaceInfoList = null;
        
        try
        {
            interfaceInfoList = Config.GetInterfaceInfoByServer(environment, server);
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_237);
            throw;
        }

        return interfaceInfoList;
    }

    public void DiscardCachedValues()
    {
        try
        {
            Config.DiscardCachedValues();
        }
        catch (Exception e)
        {
            Config.LogNtEvent(Config.ComponentName, e, e.StackTrace, ConfigEvent.Id.COMMON_CONFIG_238);
            throw;
        }
    }
}

} // end namespace
