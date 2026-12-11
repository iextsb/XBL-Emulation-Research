using System;
using System.Net;
using System.Runtime.InteropServices;

namespace STF.common.config
{
[ComVisible(true)]
[Guid("D8FE4B71-D23C-444A-B044-CC64AE4B5337")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IInterfaceInfo
{
    string Interface
    {
        get;
    }

    string Protocol
    {
        get;
    }

    IPAddress IPAddress
    {
        get;
    }

    string IPAddressString
    {
        get;
    }

    uint IPAddressDword
    {
        get;
    }

    IPAddress IPNetMask
    {
        get;
    }

    string IPNetMaskString
    {
        get;
    }

    uint IPNetMaskDword
    {
        get;
    }

    IPAddress IPDefaultGateway
    {
        get;
    }

    string IPDefaultGatewayString
    {
        get;
    }

    uint IPDefaultGatewayDword
    {
        get;
    }

    int Port
    {
        get;
    }

    int PortEnd
    {
        get;
    }

    string VSite
    {
        get;
    }

    int VSiteId
    {
        get;
    }

    string VDir
    {
        get;
    }

    string DBName
    {
        get;
    }

    string Sharename
    {
        get;
    }

    int Timeout
    {
        get;
    }

    int ServiceId
    {
        get;
    }

    string ServiceName
    {
        get;
    }

    string Mac
    {
        get;
    }

    IPAddress SgIpAddressBegin
    {
        get;
    }

    string SgIpAddressBeginString
    {
        get;
    }

    uint SgIpAddressBeginDword
    {
        get;
    }

    IPAddress SgIpAddressEnd
    {
        get;
    }

    string SgIpAddressEndString
    {
        get;
    }

    uint SgIpAddressEndDword
    {
        get;
    }

    int SgPortBegin
    {
        get;
    }

    int SgPortEnd
    {
        get;
    }

    bool NeedSGInfo
    {
        get;
    }

    IPAddress WiretapIpAddress
    {
        get;
    }

    string WiretapIpAddressString
    {
        get;
    }

    uint WiretapIpAddressDword
    {
        get;
    }

    bool NicDisabled
    {
        get;
    }

    string Username
    {
        get;
    }

    string Password
    {
        get;
    }

    string Info1
    {
        get;
    }

    string Info2
    {
        get;
    }

    string ServerName
    {
        get;
    }

    [ComVisible(false)]
    int? MinConnectionPoolSize
    {
        get;
    }

    [ComVisible(false)]
    int? MaxConnectionPoolSize
    {
        get;
    }

    [ComVisible(false)]
    int? LoadBalanceTimeout
    {
        get;
    }

    [ComVisible(false)]
    int? ConnectionTimeout
    {
        get;
    }

    Uri Url
    {
        get;
    }

    string SqlConnectionString
    {
        get;
    }

    string GetNotificationUrl(string notification);

    string ToString();
}

} // end namespace
