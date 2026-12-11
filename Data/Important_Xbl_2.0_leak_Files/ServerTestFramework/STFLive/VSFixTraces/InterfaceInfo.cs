using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(false)]
public class InterfaceInfo : ConfigEventLogger, IInterfaceInfo
{
    private string _interface = STF.common.config.Interface.None;
    private string _protocol = null;
    private IPAddress _ipAddress = null;
    private IPAddress _ipNetMask = null;
    private IPAddress _ipDefaultGateway = null;
    private int _port = 0;
    private int _portEnd = 0;
    private string _vsite = null;
    private int _vsiteid = 0;
    private string _vdir = null;
    private string _dbname = null;
    private string _sharename = null;
    private int _timeout = 0;
    private int _serviceId = 0;
    private string _serviceName = null;
    private string _mac = null;
    private IPAddress _sgIpAddressBegin = null;
    private IPAddress _sgIpAddressEnd = null;
    private int _sgPortBegin = 0;
    private int _sgPortEnd = 0;
    private bool _needSGInfo = false;
    private IPAddress _wiretapIpAddress = null;
    private bool _nicDisabled = false;
    private string _username = null;
    private string _password = null;
    private string _info1 = null;
    private string _info2 = null;
    private string _serverName = null;
    private int? _minConnectionPoolSize = null;
    private int? _maxConnectionPoolSize = null;
    private int? _loadBalanceTimeout = null;
    private int? _connectionTimeout = null;
    private Dictionary<string,string> _notificationUrls = null;
    private object _notificationLock = new object();

    public override string ToString()
    {
        return "{{"
            +_interface.ToString()+","
            +(_protocol == null ? "<null>" : _protocol)+","
            +(_ipAddress== null ? "<null>" : _ipAddress.ToString())+","
            +(_ipNetMask== null ? "<null>" : _ipNetMask.ToString())+","
            +(_ipDefaultGateway== null ? "<null>" : _ipDefaultGateway.ToString())+","
            +_port.ToString()+","
            +_portEnd.ToString()+","
            +(_vsite== null ? "<null>" : _vsite)+","
            +_vsiteid.ToString()+","
            +(_vdir== null ? "<null>" : _vdir)+","
            +(_dbname== null ? "<null>" : _dbname)+","
            +(_sharename== null ? "<null>" : _sharename)+","
            +_timeout.ToString()+","
            +_serviceId.ToString()+","
            +(_serviceName== null ? "<null>" : _serviceName)+","
            +(_mac== null ? "<null>" : _mac)+","
            +(_sgIpAddressBegin== null ? "<null>" : _sgIpAddressBegin.ToString())+","
            +(_sgIpAddressEnd== null ? "<null>" : _sgIpAddressEnd.ToString())+","
            +_sgPortBegin.ToString()+","
            +_sgPortEnd.ToString()+","
            +_needSGInfo.ToString()+","
            +(_wiretapIpAddress== null ? "<null>" : _wiretapIpAddress.ToString())+","
            +_nicDisabled.ToString()+","
            +(_username== null ? "<null>" : _username)+","
            +(_password== null ? "<null>" : _password)+","
            +(_info1== null ? "<null>" : _info1)+","
            +(_info2== null ? "<null>" : _info2)+","
            +(_serverName== null ? "<null>" : _serverName)+","
            +(_minConnectionPoolSize==null ? "<null>" : _minConnectionPoolSize.ToString())+","
            +(_maxConnectionPoolSize==null ? "<null>" : _maxConnectionPoolSize.ToString())+","
            +(_loadBalanceTimeout==null ? "<null>" : _loadBalanceTimeout.ToString())+","
            +(_connectionTimeout==null ? "<null>" : _connectionTimeout.ToString())+","
            +(_notificationUrls==null ? "<null>" : 
              "[" + string.Join(";", _notificationUrls.Select( u => u.Key + ":" + u.Value ).ToArray() ) +"]")
            +"}}";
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

    public IPAddress IPAddress
    {
        get { return _ipAddress; }
        set { _ipAddress = value; }
    }

    public string IPAddressString
    {
        get { return _ipAddress == null ? null : _ipAddress.ToString(); }
    }

    public uint IPAddressDword
    {
        get { return _ipAddress == null ? 0 : ConfigUtil.IpAddressToDword( _ipAddress ); }
    }

    public IPAddress IPNetMask
    {
        get { return _ipNetMask; }
        set { _ipNetMask = value; }
    }

    public string IPNetMaskString
    {
        get { return _ipNetMask == null ? null : _ipNetMask.ToString(); }
    }

    public uint IPNetMaskDword
    {
        get { return _ipNetMask == null ? 0 : ConfigUtil.IpAddressToDword( _ipNetMask ); }
    }

    public IPAddress IPDefaultGateway
    {
        get { return _ipDefaultGateway; }
        set { _ipDefaultGateway = value; }
    }

    public string IPDefaultGatewayString
    {
        get { return _ipDefaultGateway == null ? null : _ipDefaultGateway.ToString(); }
    }

    public uint IPDefaultGatewayDword
    {
        get { return _ipDefaultGateway == null ? 0 : ConfigUtil.IpAddressToDword( _ipDefaultGateway ); }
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

    public string VSite
    {
        get { return _vsite; }
        set { _vsite = value; }
    }

    public int VSiteId
    {
        get { return _vsiteid; }
        set { _vsiteid = value; }
    }

    public string VDir
    {
        get { return _vdir; }
        set { _vdir = value; }
    }

    public string DBName
    {
        get { return _dbname; }
        set { _dbname = value; }
    }

    public string Sharename
    {
        get { return _sharename; }
        set { _sharename= value; }
    }

    public int Timeout
    {
        get { return (_connectionTimeout ?? _timeout); }
        set { _timeout = value; }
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

    public string Mac
    {
        get { return _mac; }
        set { _mac = value; }
    }

    public IPAddress SgIpAddressBegin
    {
        get { return _sgIpAddressBegin; }
        set { _sgIpAddressBegin = value ; }
    }

    public string SgIpAddressBeginString
    {
        get { return _sgIpAddressBegin == null ? null : _sgIpAddressBegin.ToString(); }
    }

    public uint SgIpAddressBeginDword
    {
        get { return _sgIpAddressBegin == null ? 0 : ConfigUtil.IpAddressToDword( _sgIpAddressBegin ); }
    }

    public IPAddress SgIpAddressEnd
    {
        get { return _sgIpAddressEnd; }
        set { _sgIpAddressEnd = value ; }
    }

    public string SgIpAddressEndString
    {
        get { return _sgIpAddressEnd == null ? null : _sgIpAddressEnd.ToString(); }
    }

    public uint SgIpAddressEndDword
    {
        get { return _sgIpAddressEnd == null ? 0 : ConfigUtil.IpAddressToDword( _sgIpAddressEnd ); }
    }

    public int SgPortBegin
    {
        get { return _sgPortBegin; }
        set { _sgPortBegin = value; }
    }

    public int SgPortEnd
    {
        get { return _sgPortEnd; }
        set { _sgPortEnd = value; }
    }

    public bool NeedSGInfo
    {
        get { return _needSGInfo; }
        set { _needSGInfo = value; }
    }

    public IPAddress WiretapIpAddress
    {
        get { return _wiretapIpAddress; }
        set { _wiretapIpAddress = value ; }
    }

    public string WiretapIpAddressString
    {
        get { return _wiretapIpAddress == null ? null : _wiretapIpAddress.ToString(); }
    }

    public uint WiretapIpAddressDword
    {
        get { return _wiretapIpAddress == null ? 0 : ConfigUtil.IpAddressToDword( _wiretapIpAddress ); }
    }

    public bool NicDisabled
    {
        get { return _nicDisabled; }
        set { _nicDisabled = value; }
    }

    public string Username
    {
        get { return _username; }
        set { _username = value; }
    }

    public string Password
    {
        get { return _password; }
        set { _password = value; }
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

    public string ServerName
    {
        get { return _serverName; }
        set { _serverName = value; }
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
        if (_notificationUrls == null || 
            String.IsNullOrEmpty(notification))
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
        if (String.IsNullOrEmpty(notification))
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

    public string SqlConnectionString
    {
        get
        {
            // only makes sense if the protocol is sql
            if (Protocol == null || Protocol != "sql")
            {
                string message = String.Format(
                    "InterfaceInfo.SqlConnectionString: Interface {0} does not have a Protocol of 'sql'.",
                    Interface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_240);
                throw ae;
            }

            // need an IPAddress
            if ((IPAddress == null) || (IPAddress == System.Net.IPAddress.None))
            {
                string message = String.Format(
                    "InterfaceInfo.SqlConnectionString: Interface {0} does not have a valid IP address.",
                    Interface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_241);
                throw ae;
            }

            // need a DBName
            if ((DBName == null) || (DBName.Length == 0))
            {
                string message = String.Format(
                    "InterfaceInfo.SqlConnectionString: Interface {0} does not have a database name specified.",
                    Interface.ToString());

                ApplicationException ae = new ApplicationException(message);
                LogNtEvent("XblConfig", message + "\r\n\r\n" + System.Environment.StackTrace, ConfigEvent.Id.COMMON_CONFIG_242);
                throw ae;
            }

            SqlConnectionStringBuilder  scsb = new SqlConnectionStringBuilder();

            scsb.DataSource = IPAddressString;
            scsb.InitialCatalog = DBName;
            scsb.IntegratedSecurity=true;
            scsb.ApplicationName = Config.ComponentName;

            // Calculate the timeout of the connection. The value in NPDB is
            // stored in millisecs, but seconds is needed for the builder
            scsb.ConnectTimeout = Timeout / 1000;

            // optional fields
            if (_minConnectionPoolSize != null)
            {
                scsb.MinPoolSize = _minConnectionPoolSize.Value;
            }
            if (_maxConnectionPoolSize != null)
            {
                scsb.MaxPoolSize = _maxConnectionPoolSize.Value;
            }
            if (_loadBalanceTimeout != null)
            {
                // Calculate the load balance timeout. The value in NPDB is
                // stored in millisecs, but seconds is needed for the builder
                int loadBalanceTimeout = _loadBalanceTimeout.Value / 1000;

                if (loadBalanceTimeout > 0)
                {
                    scsb.LoadBalanceTimeout = loadBalanceTimeout;
                }
            }

            return scsb.ToString().Replace("Integrated Security=True", "Integrated Security=SSPI");
        }
    }

}

[ComVisible(false)]
public class InterfaceInfoServerComparer : IComparer
{
    public int Compare ( object x, object y )
    {
        InterfaceInfo iiA = x as InterfaceInfo;
        InterfaceInfo iiB = y as InterfaceInfo;

        if( null != iiA && null != iiB )
        {
            return string.Compare( iiA.ServerName, iiB.ServerName );
        }
        else
        {
            throw new ArgumentException();
        }
    }
}

} // end namespace
