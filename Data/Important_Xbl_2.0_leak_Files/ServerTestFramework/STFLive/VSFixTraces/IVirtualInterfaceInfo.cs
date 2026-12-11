using System;
using System.Net;
using System.Runtime.InteropServices;

namespace STF.common.config
{
    [ComVisible(true)]
[Guid("9625F602-A1C4-4F5C-ABF9-0CD504203A3A")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVirtualInterfaceInfo
{
    string VirtualInterface
    {
        get;
    }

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

    int Port
    {
        get;
    }

    int PortEnd
    {
        get;
    }

    string VDir
    {
        get;
    }

    string WebstoreApp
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

    bool NeedSGInfo
    {
        get;
    }

    int InternetPort
    {
        get;
    }

    int InternetPortEnd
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

    Uri Url
    {
        get;
    }

    string SqlConnectionString
    {
        get;
    }

    string GetNotificationUrl(string notification);

    string[] NotificationUrls
    {
        get;
    }

    string HealthCheckUrl
    {
        get;
    }

    string ToString();
}

} // end namespace
