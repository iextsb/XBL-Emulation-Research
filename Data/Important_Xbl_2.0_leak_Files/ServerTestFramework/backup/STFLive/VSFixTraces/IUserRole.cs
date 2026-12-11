using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[Guid("261263AA-2F3D-4740-9548-0D78EFA11AA1")]
[InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
public interface IUserRole
{
	string Name
    {
        get;
    }

	string FullUsername
	{
		get;
	}

	string Domainname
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
}

} // end namespace
