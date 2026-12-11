using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(true)]
[Guid("FFF88330-DB97-428A-B61D-B857F4FE30CB")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IBucketServer
{
    IInterfaceInfo CurrentServer { get; }
    IInterfaceInfo NextServer  { get; }
    string CurrentServerName { get; }
    string NextServerName  { get; }
    DateTime NextServerStart  { get; }
    string Info1 { get; }
    string Info2 { get; }
    string Info3 { get; }
    string Info4 { get; }

    string ToString();
}

} // end namespace
