// 
// IpRangeList.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// IpRangeList class
// Xbox Online Service
//
//
// Author: kgoodier 9/2007
//

using System;
using System.Text;
using System.Collections.Generic;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;


// "a reference to a volatile field will not be treated as volatile"
#pragma warning disable 420

namespace STF.common.utilities2
{


// -----------------------------------------------------------------------------------
// IpRangeList
//
// Provides a mapping of IP addresses to some record. Also maps a range of ips to a single 
// base IP.  
// -----------------------------------------------------------------------------------
[ComVisible(false)]
public class IpRangeList<TValue> 
    where TValue : IIpRangeUserRecord, new()
{
    public IpRangeList()
    {
    }

    public IpRangeList(string[] ipOverrideSettings)
    {
        Reload(ipOverrideSettings);
    }


    // -------------------------------------------------------------------------------
    // Lookup - maps a given ip to a record, taking into consideration ip ranges. Returns 
    // true if record was found, or false if not. If false is returned, ipMapped will be 
    // set to ip.
    // -------------------------------------------------------------------------------
    internal bool Lookup(IPAddress ip, out IPAddress ipMapped, out TValue userRecord)
    {

        // Get local copy of list in case it gets swapped out on us
        List<IpRangeListRecord<TValue> > ipList = _IpList;

        IpRangeListRecord<TValue> dummyRecord = new IpRangeListRecord<TValue>(ip);
        int index = ipList.BinarySearch(dummyRecord);

        if (index < 0)
        {
            ipMapped = ip;
            userRecord = default(TValue);
            return false;
        }

        ipMapped = new IPAddress(ipList[index].IpBase);
        userRecord = ipList[index].UserRecord;
        return true;
    }


    // -------------------------------------------------------------------------------
    // Reload - given an array of ip override settings, configures the internal data 
    // structure.
    //
    // Format for each setting. "ip" is required. "ipEnd" is optional and allows an 
    // inclusive range to be defined. Any other parameters are passed directly to the 
    // IIpRangeUserRecord "SetParam" method.
    //
    //   ip=<ip address>;[ipEnd=<ip address>;][param1=value1;][param2=value2;]...
    //
    // Examples:
    //   ip=10.198.102.210;throttle=2
    //   ip=10.198.102.220;ipEnd=10.198.102.230;throttle=10
    // -------------------------------------------------------------------------------
    internal void Reload(string[] ipOverrideSettings)
    {
        // Local copy!
        List<IpRangeListRecord<TValue> > ipList = new List<IpRangeListRecord<TValue> >();

        // Add them all
        foreach (string setting in ipOverrideSettings)
        {
            IpRangeListRecord<TValue> record = new IpRangeListRecord<TValue>(setting);
            ipList.Add(record);
        }

        // Sort 'em
        ipList.Sort();

        // Validate no illegal ranges. Easy to do by walking through the now-sorted list.
        IpRangeListRecord<TValue> prevRecord = null;
        foreach (IpRangeListRecord<TValue> record in ipList)
        {
            if (prevRecord != null)
            {
                if (prevRecord.OverlapsWith(record))
                {
                    throw new ArgumentException(String.Format(
                            "Range {0} overlaps with {1}",
                            prevRecord,
                            record));
                }
            }
            prevRecord = record;
        }

        // Swap in new one. Interlocked.Exchange will ensure a memory barrier.
        Interlocked.Exchange(ref _IpList, ipList);
    }
   
    public override string ToString()
    {
        // Local copy!
        List<IpRangeListRecord<TValue> > ipList = _IpList;
        StringBuilder sb = new StringBuilder();

        foreach (IpRangeListRecord<TValue> record in ipList)
        {
            sb.Append(record + "\r\n");
        }
        return sb.ToString();
    }

    private volatile List<IpRangeListRecord<TValue> > _IpList = null;
    
}


// -----------------------------------------------------------------------------------
// IIpRangeUserRecord
//
// This is to be implemented by any consumers of the IpRangeList class. 
//
// -----------------------------------------------------------------------------------
[ComVisible(false)]
public interface IIpRangeUserRecord 
{
    void SetParam(string paramName, string paramValue);
}



// -----------------------------------------------------------------------------------
// IpRangeListRecord
//
// Internal class that gets plopped into our List.
// -----------------------------------------------------------------------------------
internal class IpRangeListRecord<TValue> : IComparable
    where TValue : IIpRangeUserRecord, new()
{

    // -------------------------------------------------------------------------------
    // Default constructor
    // -------------------------------------------------------------------------------
    internal IpRangeListRecord()
    {
        IpBase = 0;
        IpEnd  = 0;
        UserRecord = default(TValue);
    }

    // -------------------------------------------------------------------------------
    // Constructor for generic config strings
    // Sample format:
    //   ip=<ip address>;[ipEnd=<ip address>;][param1=value1;][param2=value2;]...
    // -------------------------------------------------------------------------------
    internal IpRangeListRecord(string configString)
        : this()
    {
        char[] majorSep = new char[] { ';', ',' };
        char[] minorSep = new char[] { '=' };

        UserRecord = new TValue();

        string[] majorTokens = configString.Split(majorSep);

        foreach (string nameValuePair in majorTokens)
        {
            if (String.IsNullOrEmpty(nameValuePair))
            {
                // Something like "ip=1.1.1.1;" would cause this
                continue;
            }

            string[] minorTokens = nameValuePair.Split(minorSep);
            if (minorTokens.Length != 2)
            {
                throw new ArgumentException("Token format must be <name>=<value>, \"" + nameValuePair + "\" is invalid");
            }
           
            string paramName = minorTokens[0].Trim();
            string paramValue = minorTokens[1].Trim();
           
            // Note: we store the IP in big-endian format, so that something like 1.2.3.4 
            // becomes 0x01020304. This makes our ranges work a whole lot better.

            if (String.Compare(paramName, "ip", true) == 0 ||
                String.Compare(paramName, "ipBase", true) == 0)
            {
                IpBase = ByteOrder.IpStringToUInt32(paramValue);
            }
            else if (String.Compare(paramName, "ipEnd", true) == 0)
            {
                IpEnd = ByteOrder.IpStringToUInt32(paramValue);
            }
            else
            {
                UserRecord.SetParam(paramName, paramValue);
            }
        }

        if (IpEnd == 0)
        {
            IpEnd = IpBase;
        }

        // Comparisons must use internal members
        if (_IpEnd < _IpBase)
        {
            throw new ArgumentException("Invalid ip range " + this.ToString());
        }

    }

    // -------------------------------------------------------------------------------
    // Constructor for searching
    // -------------------------------------------------------------------------------
    internal IpRangeListRecord(IPAddress ip)
        : this()
    {
        IpBase  = ByteOrder.IpAddressToUInt32(ip);
        IpEnd   = IpBase;
    }

    // -------------------------------------------------------------------------------
    // CompareTo - implements the IComparable interface. See ascii art below for how this 
    // works..
    // -------------------------------------------------------------------------------
    public int CompareTo(object o)
    {
        // Note: use the big-endian format (the internal, non-accessor format) for 
        // accurate range comparisons. 

        if (!(o is IpRangeListRecord<TValue>))
        {
            throw new ArgumentException("Comparison object is not an IpRangeListRecord");
        }

        IpRangeListRecord<TValue> r = (IpRangeListRecord<TValue>)o;
    
        //  [ASCII Art Extraordinaire]
        //      IpBase <--> IpEnd
        //
        // Us:           |===========|    
        //       |   | |   | |   | |   | |   |
        //  o:   ----- |   | |   | |   | |   |   : return +2
        //  o:         ----- |   | |   | |   |   : return +1
        //  o:               ----- |   | |   |   : return  0
        //  o:                     ----- |   |   : return -1
        //  o: |                         ----- | : return -2 
        //  o: --------------------------------- : return  0
        //

        if (_IpEnd < r._IpEnd)
        {
            // This instance is less than o, or maybe engulfing
            if (_IpBase > r._IpBase)
                return 0;
            else if (_IpEnd >= r._IpBase)
                return -1;
            else
                return -2;
        }
        else if (_IpBase > r._IpBase)
        {
            // This instance is greater than o
            if (_IpBase <= r._IpEnd)
                return 1;
            else
                return 2;
        }
        else
        {
            // Just right
            return 0;
        }

    }

    // -------------------------------------------------------------------------------
    // OverlapsWith - does this record overlap another one?
    // -------------------------------------------------------------------------------
    public bool OverlapsWith(IpRangeListRecord<TValue> r)
    {
        // -2 or +2 mean no overlap
        int c = CompareTo(r);
        return (c >= -1 && c <= 1);
    }

    public override string ToString()
    {
        return String.Format(
            "[{0} - {1}, {2}]", 
            new IPAddress(IpBase),
            new IPAddress(IpEnd),
            UserRecord);
    }


    // Handles little-endian format
    internal UInt32 IpBase
    {
        get { return ByteOrder.Revert(_IpBase); }
        set { _IpBase = ByteOrder.Revert(value); }
    }

    internal UInt32 IpEnd
    {
        get { return ByteOrder.Revert(_IpEnd); }
        set { _IpEnd = ByteOrder.Revert(value); }
    }

    internal TValue UserRecord
    {
        get { return _UserRecord; }
        set { _UserRecord = value; }
    }


    // Stored in big-endian format for accurate range comparisons. We want "2.1.1.1" to be 
    // 0x02010101 and "1.1.1.2" to be 0x01010102, not the other way around.

    private UInt32     _IpBase;
    private UInt32     _IpEnd;
    private TValue     _UserRecord;
}

}






