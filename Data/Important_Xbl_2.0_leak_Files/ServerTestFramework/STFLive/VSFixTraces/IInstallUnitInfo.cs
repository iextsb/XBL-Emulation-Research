using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(true)]
[Guid("497FC85F-6415-4C02-9E13-E6AC77B80D52")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IInstallUnitInfo
{
    string InstallUnit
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

    string Info3
    {
        get;
    }

    string Info4
    {
        get;
    }
}

} // end namespace
