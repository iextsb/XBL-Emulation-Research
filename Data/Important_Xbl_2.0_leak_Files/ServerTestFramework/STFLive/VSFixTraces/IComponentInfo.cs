using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(true)]
[Guid("058EE87C-C7AD-4342-A769-B99A055F1DC4")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IComponentInfo
{
    string Component
    {
        get;
    }

    string Executable
    {
        get;
    }

    Installer Installer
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

}

} // end namespace
