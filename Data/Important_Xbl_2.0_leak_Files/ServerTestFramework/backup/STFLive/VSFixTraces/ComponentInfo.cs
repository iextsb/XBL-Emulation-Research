using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(false)]
public class ComponentInfo : IComponentInfo
{
    private string _component = STF.common.config.Component.unknown;
    private string _executable = null;
    private Installer _installer = Installer.unspecified;
    private string _username = null;
    private string _password = null;
    private string _info1 = null;
    private string _info2 = null;

    public string Component
    {
        get { return _component; }
        set { _component = value; }
    }

    public string Executable
    {
        get { return _executable; }
        set { _executable = value; }
    }

    public Installer Installer
    {
        get { return _installer; }
        set { _installer = value; }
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
}

} // end namespace
