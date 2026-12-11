using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(false)]
public class InstallUnitInfo : IInstallUnitInfo
{
    private string _installUnit = "";
    private string _info1 = null;
    private string _info2 = null;
    private string _info3 = null;
    private string _info4 = null;

    public string InstallUnit
    {
        get { return _installUnit; }
        set { _installUnit = value; }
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

    public string Info3
    {
        get { return _info3; }
        set { _info3 = value; }
    }

    public string Info4
    {
        get { return _info4; }
        set { _info4 = value; }
    }
}

} // end namespace
