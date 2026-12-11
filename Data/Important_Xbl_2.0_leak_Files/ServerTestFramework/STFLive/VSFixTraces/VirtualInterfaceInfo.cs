using System;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(false)]
public class VirtualInterfaceInfo : ConfigEventLogger, IVirtualInterfaceInfo
{
    private string _virtualInterface = STF.common.config.VirtualInterface.None;
    private string _interface = STF.common.config.Interface.None;
    private string _protocol = null;
    private string _ipAddress = null;
    private IPAddress _resolvedIp = null;
    private int _port = 0;
    private int _portEnd = 0;
    private string _vdir = null;
    private string _webstoreApp = null;
    private int _timeout = 0;
    private int _serviceId = 0; // 0 correpsonds to invalid service in another enum somewhere...
    private string _serviceName = null;
    private bool _needSGInfo = false;
    private int _internetPort = 0;
    private int _internetPortEnd = 0;
    private string _info1 = null;
    private string _info2 = null;
    private int? _minConnectionPoolSize = null;
    private int? _maxConnectionPoolSize = null;
    private int? _loadBalanceTimeout = null;
    private int? _connectionTimeout = null;
    private string _healthCheckUrl = null;
    private Dictionary<string,string> _notificationUrls = null;
    private object _notificationLock = new object();

    public override string ToString()
    {
        return "{{"
            +_virtualInterface.ToString()+","
            +_interface.ToString()+","
            +(_protocol == null ? "<null>" : _protocol)+","
            +(_ipAddress ?? "<null>")+","
            +_port.ToString()+","
            +_portEnd.ToString()+","
            +(_vdir== null ? "<null>" : _vdir)+","
            +(_webstoreApp== null ? "<null>" : _webstoreApp)+","
            +_timeout.ToString()+","
            +_serviceId.ToString()+","
            +(_serviceName== null ? "<null>" : _serviceName)+","
            +_needSGInfo.ToString()+","
            +_internetPort.ToString()+","
            +_internetPortEnd.ToString()+","
            +(_info1== null ? "<null>" : _info1)+","
            +(_info2== null ? "<null>" : _info2)+","
            +(_minConnectionPoolSize==null ? "<null>" : _minConnectionPoolSize.ToString())+","
            +(_maxConnectionPoolSize==null ? "<null>" : _maxConnectionPoolSize.ToString())+","
            +(_loadBalanceTimeout==null ? "<null>" : _loadBalanceTimeout.ToString())+","
            +(_connectionTimeout==null ? "<null>" : _connectionTimeout.ToString())+","
            +(_notificationUrls==null ? "<null>" : 
              "[" + string.Join(";", _notificationUrls.Select( u => u.Key + ":" + u.Value ).ToArray() ) +"]")
            +"}}";
    }

    public string VirtualInterface
    {
        get { return _virtualInterface; }
        set { _virtualInterface = value; }
    }

    public string Interface
    {
        get { return _interface; }
        set { _interface = value; }
    }

    public string Protocol
    {
        get { return _protocol; }
        set { _protocol = value; }
    }

//    [Obsolete]
    public IPAddress IPAddress
    {
        get
        {
            if (_resolvedIp == null)
            {
                foreach (IPAddress ip in Dns.GetHostAddresses(_ipAddress))
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        _resolvedIp = ip;
                    }
                }
                //_resolvedIp = Dns.GetHostAddresses(_ipAddress)
                //                .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
            }
            return _resolvedIp;
        }
        set { _ipAddress = value.ToString(); _resolvedIp = value; }
    }

    public string IPAddressString
    {
        get { return _ipAddress == null? null : _ipAddress.ToString(); }
        set { _ipAddress = value; _resolvedIp = null; }
    }

//    [Obsolete]
    public uint IPAddressDword
    {
#pragma warning disable 612
        get { return String.IsNullOrEmpty(_ipAddress) ? 0 : ConfigUtil.IpAddressToDword( IPAddress ); }
#pragma warning restore 612
    }

    public int Port
    {
        get { return _port; }
        set { _port = value; }
    }

    public int PortEnd
    {
        get { return _portEnd; }
        set { _portEnd = value; }
    }

    public string VDir
    {
        get { return _vdir; }
        set { _vdir = value; }
    }

    public int Timeout
    {
        get { return (_connectionTimeout ?? _timeout); }
        set { _timeout = value; }
    }

    public string WebstoreApp
    {
        get { return _webstoreApp; }
        set { _webstoreApp = value; }
    }

    public int ServiceId
    {
        get { return _serviceId; }
        set { _serviceId = value; }
    }

    public string ServiceName
    {
        get { return _serviceName; }
        set { _serviceName = value; }
    }

    public bool NeedSGInfo
    {
        get { return _needSGInfo; }
        set { _needSGInfo = value; }
    }

    public int InternetPort
    {
        get { return _internetPort; }
        set { _internetPort = value; }
    }

    public int InternetPortEnd
    {
        get { return _internetPortEnd; }
        set { _internetPortEnd = value; }
    }

    public string Info1
    {
        get { return _info1; }
        set { _info1 = value; }
    }

    public string Info2
    {
        get { return _info2; }
        set { _info2 = value; }
    }

    public int? MinConnectionPoolSize
    {
        get { return _minConnectionPoolSize; }
        set { _minConnectionPoolSize = value; }
    }

    public int? MaxConnectionPoolSize
    {
        get { return _maxConnectionPoolSize; }
        set { _maxConnectionPoolSize = value; }
    }

    public int? LoadBalanceTimeout
    {
        get { return _loadBalanceTimeout; }
        set { _loadBalanceTimeout = value; }
    }

    public int? ConnectionTimeout
    {
        get { return _connectionTimeout; }
        set { _connectionTimeout = value; }
    }

    public Uri Url
    {
        get
        {
            if (Protocol == null || IPAddressString == null)
            {
                return null;
            }

            UriBuilder b = new UriBuilder();
            b.Scheme = Protocol;
            b.Host = IPAddressString;

            // Port == 0 means port was not specified, so leave it out
            // of the Uri
            if (Port != 0)
            {
                b.Port = Port;
            }

            return b.Uri;
        }
    }

    public string GetNotificationUrl(string notification)
    {
        if (_notificationUrls == null || String.IsNullOrEmpty(notification))
        {
            return null;
        }
        notification = notification.ToLower();

        lock( _notificationLock )
        {
            string value = null;

            _notificationUrls.TryGetValue(notification, out value);
            return value;
        }
    }

    public void AddNotificationUrl(string notification, string url)
    {
        if (String.IsNullOrEmpty(notification) == true)
        {
            return;
        }
        notification = notification.ToLower();

        lock( _notificationLock )
        {
            if (_notificationUrls == null)
            {
                _notificationUrls = new Dictionary<string,string>();
            }
            _notificationUrls[notification] = url;
        }
    }

    public string[] NotificationUrls
    {
        get
        {
            lock( _notificationLock )
            {
                if (_notificationUrls == null)
                {
                    return new string[0];
                }
                return _notificationUrls.Keys.ToArray();
            }
        }
    }

    public string HealthCheckUrl
    {
        get { return _healthCheckUrl; }
        set { _healthCheckUrl = value; }
    }

    public string SqlConnectionString
    {
        get
        {
            // only makes sense if the protocol is sql
            if (Protocol == null || Protocol != "sql")
            {
                string message = String.Format(
                    "VirtualInterfaceInfo.SqlConnectionString: VirtualInterface {0} does not have a Protocol of 'sql'.",
                    VirtualInterface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_240);
                throw ae;
            }

            // need an IPAddress
            if (String.IsNullOrEmpty(IPAddressString))
            {
                string message = String.Format(
                    "VirtualInterfaceInfo.SqlConnectionString: VirtualInterface {0} does not have a valid address.",
                    VirtualInterface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_241);
                throw ae;
            }

            // need a DBName
            if ((WebstoreApp == null) || (WebstoreApp.Length == 0))
            {
                string message = String.Format(
                    "VirtualInterfaceInfo.SqlConnectionString: VirtualInterface {0} does not have a database name specified.",
                    VirtualInterface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_242);
                throw ae;
            }

            SqlConnectionStringBuilder  scsb = new SqlConnectionStringBuilder();

            scsb.DataSource = IPAddressString;
            scsb.InitialCatalog = WebstoreApp;
            scsb.IntegratedSecurity=true;
            scsb.ApplicationName = Config.ComponentName;

            // Calculate the timeout of the connection. The value in NPDB is
            // stored in millisecs, but seconds is needed for the builder
            scsb.ConnectTimeout = Timeout / 1000;

            // Calculate the load balance timeout. The value in NPDB is
            // stored in millisecs, but seconds is needed for the builder
            int loadBalanceTimeout = 0;
            if (_loadBalanceTimeout != null)
            {
                loadBalanceTimeout = _loadBalanceTimeout.Value / 1000;
            }
            else if ((Info1 != null) && (Info1.Length > 0))
            {
                loadBalanceTimeout = (int.Parse(Info1)) / 1000;
            }
            if (loadBalanceTimeout > 0)
            {
                scsb.LoadBalanceTimeout = loadBalanceTimeout;
            }

            // optional fields
            if (_minConnectionPoolSize != null)
            {
                scsb.MinPoolSize = _minConnectionPoolSize.Value;
            }
            if (_maxConnectionPoolSize != null)
            {
                scsb.MaxPoolSize = _maxConnectionPoolSize.Value;
            }

            return scsb.ToString();
        }
    }

}

} // end namespace
