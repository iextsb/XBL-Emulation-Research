// 
// AntiDosUtils.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Collection of helper classes for the ModuleAntiDos implementation.
//
// Author: kgoodier 9/2007
//

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using System.Net;

using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.utilities2;

namespace xonline.server.activeauth.module
{

// -----------------------------------------------------------------------------------
// IpRecord
//
// This is the record we store in the IpRangeList data structure. Any data we want to 
// associate with an ip override should go in this class.
// -----------------------------------------------------------------------------------
internal class IpRecord : IIpRangeUserRecord
{
    public IpRecord()
    {
        _ThrottleLimit = 0;
    }

    public void SetParam(string paramName, string paramValue)
    {
        if (String.Compare(paramName, "count", true) == 0)
        {
            _ThrottleLimit = int.Parse(paramValue);
        }
        else
        {
            throw new ArgumentException("Unrecognized parameter name: " + paramName, "paramName");
        }
    }

    internal int ThrottleLimit
    {
        get { return _ThrottleLimit; }
        set { _ThrottleLimit = value; }
    }
    
    public override string ToString()
    {
        return String.Format("({0})", _ThrottleLimit);
    }

    private int _ThrottleLimit;
}


// -----------------------------------------------------------------------------------
// ClientRecord
//
// This is the record we store per-ip address to track the number of requests and event 
// throttling information. These are stored in the LimitedSizeDictionary, which is a 
// hashtable with a limited size.
//
// The template parameter is the dictionary key type. It's the IP address.
// -----------------------------------------------------------------------------------
internal class ClientRecord : ILimitedSizeDictionaryValue<IPAddress>
{
    public IPAddress Key 
    {
        get { return IpAddress; }
        set { IpAddress = value; }
    }

    public bool IsReusable 
    {
        get { return Count <= 0; }
    }

    public void Init(IPAddress key)
    {
        IpAddress           = key;
        Count               = 0;
        LastInfractionTime  = DateTime.MinValue;
    }

    public override string ToString()
    {
        return String.Format("Ip:{0} Cnt:{1} Time:{2})", 
                             IpAddress.ToString(), 
                             Count, 
                             LastInfractionTime.ToString());
    }

    public IPAddress    IpAddress;
    public int          Count;
    public DateTime     LastInfractionTime;

}




}

