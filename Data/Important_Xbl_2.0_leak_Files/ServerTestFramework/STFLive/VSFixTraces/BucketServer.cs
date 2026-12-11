using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{

[ComVisible(false)]
public class BucketServer : IBucketServer
{
    public BucketServer(string iface)
    {
        _iface = iface;
    }

    public IInterfaceInfo CurrentServer
    {
        get { return Config.GetInterface(_currentServerName, _iface); }
    }

    public string CurrentServerName
    {
        get { return _currentServerName; }
        set { _currentServerName = value; } 
    }

    public IInterfaceInfo NextServer
    {
        get { return Config.GetInterface(_nextServerName, _iface); }
    }

    public string NextServerName
    {
        get { return _nextServerName; }
        set { _nextServerName = value; } 
    }    

    public DateTime NextServerStart
    {
        get { return _nextServerStart; }
        set { _nextServerStart = value; }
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

    public override string ToString()
    {
        return "{"
            +_iface.ToString()+","
            +(_currentServerName == null ? "<null>" : _currentServerName)+","
            +(_nextServerName == null ? "<null>" : _nextServerName)+","
            +_nextServerStart.ToString()+","
            +(_info1 == null ? "<null>" : _info1)+","
            +(_info2 == null ? "<null>" : _info2)+","
            +(_info3 == null ? "<null>" : _info3)+","
            +(_info4 == null ? "<null>" : _info4)+"}";
    }

    private string _iface;

    private string _currentServerName;
    private string _nextServerName;
    private DateTime _nextServerStart;
    private string _info1;
    private string _info2;
    private string _info3;
    private string _info4;
}

} // end namespace
