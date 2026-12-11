using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{
    // The delegate for being notified of changes to server lists,
    // and it's EventArgs class

    [ComVisible(false)]
    public delegate void ServerListChangeEventHandler(
        object sender,
        ServerListChangeEventArgs e);

    [ComVisible(false)]
    public class ServerListChangeEventArgs :
        EventArgs,
        IServerListChangeEventArgs
    {
        private readonly string _environment;
        private readonly string _iface;
        private readonly string[] _valueOld;
        private readonly string[] _valueNew;

        public ServerListChangeEventArgs(
            string environment,
            string iface,
            string[] valueOld,
            string[] valueNew)
        {
            _environment = environment;
            _iface = iface;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public string Interface
        {
            get
            {
                return _iface;
            }
        }

        public string[] ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public string[] ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to Interfaces,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void InterfaceChangeEventHandler(
        object sender,
        InterfaceChangeEventArgs e);

    [ComVisible(false)]
    public class InterfaceChangeEventArgs :
        EventArgs,
        IInterfaceChangeEventArgs
    {
        private readonly string _environment;
        private readonly string _server;
        private readonly string _iface;
        private readonly IInterfaceInfo _valueOld;
        private readonly IInterfaceInfo _valueNew;

        public InterfaceChangeEventArgs(
            string environment,
            string server,
            string iface,
            IInterfaceInfo valueOld,
            IInterfaceInfo valueNew)
        {
            _environment = environment;
            _server = server;
            _iface = iface;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public string Server
        {
            get
            {
                return _server;
            }
        }

        public string Interface
        {
            get
            {
                return _iface;
            }
        }

        public IInterfaceInfo ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public IInterfaceInfo ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to Interface Buckets,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void InterfaceBucketChangeEventHandler(
        object sender,
        InterfaceBucketChangeEventArgs e);

    [ComVisible(false)]
    public class InterfaceBucketChangeEventArgs :
        EventArgs,
        IInterfaceBucketChangeEventArgs
    {
        private readonly string _environment;
        private readonly uint _titleId;
        private readonly uint _bucket;
        private readonly string _iface;
        private readonly IBucketServer _valueOld;
        private readonly IBucketServer _valueNew;

        public InterfaceBucketChangeEventArgs(
            string environment,
            uint titleId,
            uint bucket,
            string iface,
            IBucketServer valueOld,
            IBucketServer valueNew)
        {
            _environment = environment;
            _titleId = titleId;
            _bucket = bucket;
            _iface = iface;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public uint TitleId
        {
            get
            {
                return _titleId;
            }
        }

        public uint Bucket
        {
            get
            {
                return _bucket;
            }
        }

        public string Interface
        {
            get
            {
                return _iface;
            }
        }

        public IBucketServer ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public IBucketServer ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }


    // The delegate for being notified of changes to VirtualInterfaces,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void VirtualInterfaceChangeEventHandler(
        object sender,
        VirtualInterfaceChangeEventArgs e);

    [ComVisible(false)]
    public class VirtualInterfaceChangeEventArgs :
        EventArgs,
        IVirtualInterfaceChangeEventArgs
    {
        private readonly string _environment;
        private readonly int _siteId;
        private readonly string _virtualInterface;
        private readonly IVirtualInterfaceInfo _valueOld;
        private readonly IVirtualInterfaceInfo _valueNew;

        public VirtualInterfaceChangeEventArgs(
            string environment,
            int siteId,
            string virtualInterface,
            IVirtualInterfaceInfo valueOld,
            IVirtualInterfaceInfo valueNew)
        {
            _environment = environment;
            _siteId = siteId;
            _virtualInterface = virtualInterface;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public int SiteId
        {
            get
            {
                return _siteId;
            }
        }

        public string VirtualInterface
        {
            get
            {
                return _virtualInterface;
            }
        }

        public IVirtualInterfaceInfo ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public IVirtualInterfaceInfo ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to virtual interface lists,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void VirtualInterfaceListChangeEventHandler(
        object sender,
        VirtualInterfaceListChangeEventArgs e);

    [ComVisible(false)]
    public class VirtualInterfaceListChangeEventArgs :
        EventArgs,
        IVirtualInterfaceListChangeEventArgs
    {
        private readonly string _environment;
        private readonly int _siteId;
        private readonly string[] _valueOld;
        private readonly string[] _valueNew;

        public VirtualInterfaceListChangeEventArgs(
            string environment,
            int siteId,
            string[] valueOld,
            string[] valueNew)
        {
            _environment = environment;
            _siteId = siteId;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public int SiteId
        {
            get
            {
                return _siteId;
            }
        }

        public string[] ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public string[] ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to Settings,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void SettingChangeEventHandler(
        object sender,
        SettingChangeEventArgs e);

    [ComVisible(false)]
    public class SettingChangeEventArgs :
        EventArgs,
        ISettingChangeEventArgs
    {
        private readonly string _environment;
        private readonly int _siteId;
        private readonly string _server;
        private readonly string _component;
        private readonly string _setting;
        private readonly string _valueOld;
        private readonly string _valueNew;

        public SettingChangeEventArgs(
            string environment,
            int siteId,
            string server,
            string component,
            string setting,
            string valueOld,
            string valueNew)
        {
            _environment = environment;
            _siteId = siteId;
            _server = server;
            _component = component;
            _setting = setting;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public int SiteId
        {
            get
            {
                return _siteId;
            }
        }

        public string Server
        {
            get
            {
                return _server;
            }
        }

        public string Component
        {
            get
            {
                return _component;
            }
        }

        public string Setting
        {
            get
            {
                return _setting;
            }
        }

        public string ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public string ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to MultiSettings,
    // and it's EventArgs class
    [ComVisible(false)]
    public delegate void MultiSettingChangeEventHandler(
        object sender,
        MultiSettingChangeEventArgs e);

    [ComVisible(false)]
    public class MultiSettingChangeEventArgs :
        EventArgs,
        IMultiSettingChangeEventArgs
    {
        private readonly string _environment;
        private readonly string _server;
        private readonly int _siteId;
        private readonly string _component;
        private readonly string _multiSetting;
        private readonly string[] _valueOld;
        private readonly string[] _valueNew;

        public MultiSettingChangeEventArgs(
            string environment,
            int siteId,
            string server,
            string component,
            string multiSetting,
            string[] valueOld,
            string[] valueNew)
        {
            _environment = environment;
            _siteId = siteId;
            _server = server;
            _component = component;
            _multiSetting = multiSetting;
            _valueOld = valueOld;
            _valueNew = valueNew;
        }

        public string Environment
        {
            get
            {
                return _environment;
            }
        }

        public int SiteId
        {
            get
            {
                return _siteId;
            }
        }

        public string Server
        {
            get
            {
                return _server;
            }
        }

        public string Component
        {
            get
            {
                return _component;
            }
        }

        public string MultiSetting
        {
            get
            {
                return _multiSetting;
            }
        }

        public string[] ValueOld
        {
            get
            {
                return _valueOld;
            }
        }

        public string[] ValueNew
        {
            get
            {
                return _valueNew;
            }
        }
    }

    // The delegate for being notified of changes to t_game_config table.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void GameConfigChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to t_xdelay_settings.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void XdelaySettingsChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to t_xdelay_settings.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void XrlMappingsChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to t_health_mappings.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void HealthMappingsChangeEventHandler(
        object sender,
        EventArgs e);


    // The delegate for being notified of changes to t_live_registry_settings.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void LiveRegistrySettingsChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to t_service_keys.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void ServiceKeysChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to t_config_blobs.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void ConfigBlobChangeEventHandler(
        object sender,
        EventArgs e);

    // The delegate for being notified of changes to the etx manifest.
    // This event uses the default EventArgs class, since
    // no information is passed
    [ComVisible(false)]
    public delegate void EtxManifestChangeEventHandler(
        object sender,
        EventArgs e);

    // General npdb notification event handler.  Used only for testing.
    [ComVisible(false)]
    public delegate void RefreshTypeEventHandler(NpdbRefreshTypes npdbRefreshType);
}
