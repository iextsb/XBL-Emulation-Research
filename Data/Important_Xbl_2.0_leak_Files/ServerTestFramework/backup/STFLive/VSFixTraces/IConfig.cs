using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7100")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IServerListChangeEventArgs
{
    string Environment { get; }
    string Interface { get; }
    string[] ValueOld { get; }
    string[] ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7101")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IInterfaceChangeEventArgs
{
    string Environment { get; }
    string Server { get; }
    string Interface { get; }
    IInterfaceInfo ValueOld { get; }
    IInterfaceInfo ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7102")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IInterfaceBucketChangeEventArgs
{
    string Environment { get; }
    uint TitleId { get; }
    uint Bucket { get; }
    string Interface { get; }
    IBucketServer ValueOld { get; }
    IBucketServer ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7103")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVirtualInterfaceChangeEventArgs
{
    string Environment { get; }
    int SiteId { get; }
    string VirtualInterface { get; }
    IVirtualInterfaceInfo ValueOld { get; }
    IVirtualInterfaceInfo ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7104")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVirtualInterfaceListChangeEventArgs
{
    string Environment { get; }
    int SiteId { get; }
    string[] ValueOld { get; }
    string[] ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7105")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISettingChangeEventArgs
{
    string Environment { get; }
    int SiteId { get; }
    string Server { get; }
    string Component { get; }
    string Setting { get; }
    string ValueOld { get; }
    string ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7106")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMultiSettingChangeEventArgs
{
    string Environment { get; }
    int SiteId { get; }
    string Server { get; }
    string Component { get; }
    string MultiSetting { get; }
    string[] ValueOld { get; }
    string[] ValueNew { get; }
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7107")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IConfigListener
{
    void ServerListChange(IServerListChangeEventArgs e);
    void InterfaceChange(IInterfaceChangeEventArgs e);
    void InterfaceBucketChange(IInterfaceBucketChangeEventArgs e);
    void VirtualInterfaceChange(IVirtualInterfaceChangeEventArgs e);
    void VirtualInterfaceListChange(IVirtualInterfaceListChangeEventArgs e);
    void SettingChange(ISettingChangeEventArgs e);
    void MultiSettingChange(IMultiSettingChangeEventArgs e);
    void GameConfigChange();
    void XdelaySettingsChange();
    void XrlMappingsChange();
}

[ComVisible(true)]
[Guid("EF8B1B06-3D19-4755-86E6-4F1B3B7A7108")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IConfig
{
    IConfigListener ConfigListener { set; }

    // C++ has no easy way to translate from an enum value to
    // the corresponding string the way C# does, so I'm providing
    // these utility functions in this interface so C++ code
    // can ask the C# code to do the translation. This can be
    // useful for event and log text.
    string InstallUnitToString(string installUnit);
    string ComponentToString(string component);
    string InterfaceToString(string iface);
    string VirtualInterfaceToString(string viface);
    string SettingToString(string setting);
    string MultiSettingToString(string multiSetting);

    string InstallerToString(Installer installer);
    string SiteToString(Site site);

    string Environment { get; }
    int SiteId { get; }
    string Server { get; }
    string ServerSet_TestOnly_DoNotUse { set; }
    string Component { get; }
    string ComponentName { get; set; }
    int ReportMessageComponentId { get; }
    string ReportMessageCleanserVirtualInterface { get; }

    void AddReportMessageComponentIdMapping(string component, int reportMessageId);

    void CheckForUpdates();

    void GetServerInfo(string server, out int siteId);
    string[] GetServerListByInterface(string iface);
    IInterfaceInfo GetInterface(string server, string iface);
    IInterfaceInfo GetInterface(string iface);
    IBucketServer GetBucketServer(string iface, uint bucket);
    IBucketServer GetTitleBucketServer(string iface, uint titleId, uint bucket);
    uint GetBucketNum(string iface, ulong hashValue);
    uint GetBucketCount(string iface);
    void CompleteMigration(string iface, uint bucket);
    void CompleteTitleMigration(string iface, uint titleId, uint bucket);
    IInterfaceInfo GetSingleInterface(string iface);
    string[]  GetVirtualInterfaceListBySite(Site site);
    string[]  GetVirtualInterfaceListBySite(int siteId);
    IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(Site site);
    IVirtualInterfaceInfo[] GetVirtualInterfaceInfoBySite(int siteId);
    IVirtualInterfaceInfo GetVirtualInterface(string virtualInterface, int siteId);
    bool GetBoolSetting(string setting);
    int GetIntSetting(string setting);
    uint GetUIntSetting(string setting);
    uint GetUIntIpSetting(string setting);
    long GetLongSetting(string setting);
    ulong GetULongSetting(string setting);
    double GetDoubleSetting(string setting);
    string GetSetting(string setting);    
    string[] GetMultiSetting(string multiSetting);
    string[] GetMultiSetting(string component, string multiSetting);
    string[] GetMultiSetting(
        string environment,
        int siteId,
        string server,
        string component,
        string multiSetting);
    string[] GetInstallUnitListByServer(string server);
    string[] GetInstallUnitListByServer(string environment, string server);
    IInstallUnitInfo[] GetInstallUnitInfoByServer(string server);
    IInstallUnitInfo[] GetInstallUnitInfoByServer(string environment, string server);
    IInstallUnitInfo GetInstallUnit(string installUnit);
    string[] GetComponentListByServer(string server);
    string[] GetComponentListByServer(string environment, string server);
    IComponentInfo[] GetComponentInfoByServer(string server);
    IComponentInfo[] GetComponentInfoByServer(string environment, string server);
    IComponentInfo GetComponent(string component);
    string[]  GetInterfaceListByServer(string server);
    string[]  GetInterfaceListByServer(string environment, string server);
    IInterfaceInfo[] GetInterfaceInfoByServer(string server);
    IInterfaceInfo[] GetInterfaceInfoByServer(string environment, string server);
    void DiscardCachedValues();
    string NpdbDatabase { get; }
    string NpdbServer { get; }
    string NpdbConnectionString { get; }

    void RegisterDynamicSetting(string setting);

    void VetoInterfaceBucketChange();
    void VetoInterfaceChange();
    void VetoMultiSettingChange();
    void VetoServerListChange();
    void VetoSettingChange();
    void VetoVirtualInterfaceChange();
    void VetoVirtualInterfaceListChange();
}

} // end namespace
