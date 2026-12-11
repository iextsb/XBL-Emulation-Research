using System;
using System.Net;
using System.Web;
using System.Web.Hosting;
using System.IO;
using System.Collections.Generic;

using xonline.common.diagnostics;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.stfutil;
using xonline.common.utilities2;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;

namespace ModuleDVT
{

class TestIpRecord : IIpRangeUserRecord
{
    public TestIpRecord()
    {
        _Threshold = 0;
    }

    public void SetParam(string paramName, string paramValue)
    {
        Global.RO.Debug("TestIpRecord.SetValue({0}, {1}) called",
                       paramName, paramValue);
        if (String.Compare(paramName, "threshold", true) == 0)
        {
            _Threshold = int.Parse(paramValue);
        }
    }

    public override string ToString()
    {
        return String.Format("({0})", _Threshold);
    }

    public int _Threshold;
}


[TestGroup, DVT, Owner("dvt"), TestFrequency("Regression")]
public class IpRangeListTests : ModuleDVTTestBaseGroup
{
    private static readonly string[] defaultSettings = new string[] {
        "ip=1.1.1.1",
        "ip=2.1.1.1;ipEnd=2.1.1.100",
        "ip=3.1.1.1;threshold=3",
        "ip=4.1.1.1;ipEnd=4.1.1.100;threshold=4"
    };
    
    private static readonly string[] defaultTypoSettings = new string[] {
        "ip=5.1.1.1;threshold2=6",
        "ip=1.1.1.1;",
        "ipEnd=2.1.1.100;ip=2.1.1.1",
        "threshold=2;ip=3.1.1.1;threshold = 4;",
        "threshold=5;ipEnd=4.1.1.100;ip=4.1.1.1"
    };
        
    IpRangeList<TestIpRecord> range;
   
    private void Populate(string[] settings)
    {
        range = new IpRangeList<TestIpRecord>(settings);
    }

    private void PopulateNegative(string[] settings)
    {
        try
        {
            range = new IpRangeList<TestIpRecord>(settings);
        }
        catch (Exception e)
        {
            Global.RO.Debug("Got exception (expected): {0}", e.Message);
            return;
        }
        throw new Exception("Expected exception when creating IpRangeList, but it succeeded");
    }

    private void VerifyRecord(string ip, int threshold)
    {
        VerifyRecord(ip, ip, threshold);
    }

    private void VerifyRecord(string ip, string ipMapped, int threshold)
    {
        IPAddress ipIn = IPAddress.Parse(ip);
        IPAddress ipMappedIn = IPAddress.Parse(ipMapped);
        IPAddress ipMappedOut;
        TestIpRecord record;
        Assert.IsTrue(range.Lookup(ipIn, out ipMappedOut, out record), "Lookup " + ip);
        Assert.IsTrue(ipMappedIn.Equals(ipMappedOut), "ipMapped " + ipMappedIn.ToString() + " != " + ipMappedOut.ToString());
        Assert.IsTrue(threshold == record._Threshold, "threshold " + threshold.ToString() + " != " + record._Threshold.ToString());
    }

    private void VerifyRecordNegative(string ip)
    {
        IPAddress ipIn = IPAddress.Parse(ip);
        IPAddress ipMappedOut;
        TestIpRecord record;
        Assert.IsTrue(!range.Lookup(ipIn, out ipMappedOut, out record), "Lookup " + ip);
    }

    private void Dump(string header, IpRangeList<TestIpRecord> range)
    {
        Global.RO.Debug(header + "\n" + range.ToString());
    }


    [TestCase]
    public void VerifyDefaultSettingsParsing()
    {
        Populate(defaultSettings);
       
        VerifyRecord("1.1.1.1", "1.1.1.1", 0);
        VerifyRecord("2.1.1.1", "2.1.1.1", 0);
        VerifyRecord("3.1.1.1", "3.1.1.1", 3);
        VerifyRecord("4.1.1.1", "4.1.1.1", 4);
        VerifyRecordNegative("5.1.1.1");
    }

    [TestCase]
    public void VerifyDefaultTypoSettingsParsing()
    {
        Populate(defaultTypoSettings);
       
        VerifyRecord("1.1.1.1", "1.1.1.1", 0);
        VerifyRecord("2.1.1.1", "2.1.1.1", 0);
        VerifyRecord("3.1.1.1", "3.1.1.1", 4);
        VerifyRecord("4.1.1.1", "4.1.1.1", 5);
        VerifyRecord("5.1.1.1", "5.1.1.1", 0);
    }

    [TestCase]
    public void VerifyReload()
    {
        Populate(defaultSettings);
        VerifyRecord("1.1.1.1", "1.1.1.1", 0);
        VerifyRecord("2.1.1.1", "2.1.1.1", 0);
        VerifyRecord("3.1.1.1", "3.1.1.1", 3);
        VerifyRecord("4.1.1.1", "4.1.1.1", 4);
        VerifyRecordNegative("5.1.1.1");

        range.Reload(defaultTypoSettings);
        VerifyRecord("1.1.1.1", "1.1.1.1", 0);
        VerifyRecord("2.1.1.1", "2.1.1.1", 0);
        VerifyRecord("3.1.1.1", "3.1.1.1", 4);
        VerifyRecord("4.1.1.1", "4.1.1.1", 5);
        VerifyRecord("5.1.1.1", "5.1.1.1", 0);
  
        range.Reload(defaultSettings);
        VerifyRecord("1.1.1.1", "1.1.1.1", 0);
        VerifyRecord("2.1.1.1", "2.1.1.1", 0);
        VerifyRecord("3.1.1.1", "3.1.1.1", 3);
        VerifyRecord("4.1.1.1", "4.1.1.1", 4);
        VerifyRecordNegative("5.1.1.1");
    }

    [TestCase]
    public void VerifyRanges()
    {
        Populate(defaultSettings);
       
        VerifyRecord("2.1.1.1",   "2.1.1.1", 0);
        VerifyRecord("2.1.1.2",   "2.1.1.1", 0);
        VerifyRecord("2.1.1.99",  "2.1.1.1", 0);
        VerifyRecord("2.1.1.100", "2.1.1.1", 0);

        VerifyRecord("4.1.1.1",   "4.1.1.1", 4);
        VerifyRecord("4.1.1.2",   "4.1.1.1", 4);
        VerifyRecord("4.1.1.99",  "4.1.1.1", 4);
        VerifyRecord("4.1.1.100", "4.1.1.1", 4);
        
        VerifyRecordNegative("2.1.1.0");
        VerifyRecordNegative("2.1.1.101");
        VerifyRecordNegative("4.1.1.0");
        VerifyRecordNegative("4.1.1.101");
        
        VerifyRecordNegative("1.1.1.0");
        VerifyRecordNegative("1.1.1.2");
        VerifyRecordNegative("3.1.1.0");
        VerifyRecordNegative("3.1.1.2");

    }

    [TestCase]
    public void VerifySorting_Singles()
    {
        string[] settings = new string[] {
            "ip=3.1.1.1;threshold=1",
            "ip=1.1.1.2;threshold=2",
            "ip=1.1.1.1;threshold=3",
            "ip=2.1.1.1;threshold=4",
            "ip=2.1.1.2;threshold=5",
            "ip=1.1.1.4;threshold=6"
        };

        Populate(settings);
        Dump("These should be sorted", range);

        VerifyRecord("3.1.1.1", 1);
        VerifyRecord("2.1.1.2", 5);
        VerifyRecord("2.1.1.1", 4);
        VerifyRecord("1.1.1.4", 6);
        VerifyRecord("1.1.1.2", 2);
        VerifyRecord("1.1.1.1", 3);

        VerifyRecordNegative("4.1.1.1");
        VerifyRecordNegative("1.1.1.3");
    }

    [TestCase]
    public void VerifySorting_Ranges()
    {
        string[] settings = new string[] {
            "ip=3.1.1.1;ipEnd=3.1.1.5;threshold=1",
            "ip=1.1.1.2;ipEnd=1.1.1.2;threshold=2",
            "ip=1.1.1.1;ipEnd=1.1.1.1;threshold=3",
            "ip=2.1.1.1;ipEnd=2.1.1.1;threshold=4",
            "ip=2.1.1.2;ipEnd=2.1.1.5;threshold=5",
            "ip=1.1.1.4;ipEnd=1.1.1.5;threshold=6"
        };

        Populate(settings);
        Dump("These should be sorted", range);

        VerifyRecord("3.1.1.1", 1);
        VerifyRecord("2.1.1.2", 5);
        VerifyRecord("2.1.1.1", 4);
        VerifyRecord("1.1.1.4", 6);
        VerifyRecord("1.1.1.2", 2);
        VerifyRecord("1.1.1.1", 3);
        
        VerifyRecord("3.1.1.5", "3.1.1.1", 1);
        VerifyRecord("2.1.1.5", "2.1.1.2", 5);
        VerifyRecord("1.1.1.5", "1.1.1.4", 6);

        VerifyRecordNegative("4.1.1.1");
        VerifyRecordNegative("3.1.1.6");
        VerifyRecordNegative("2.1.1.6");
        VerifyRecordNegative("1.1.1.6");
        VerifyRecordNegative("1.1.1.3");

    }

    [TestCase]
    public void VerifyOverlap_Negative()
    {
        string[] settings;
        
        settings = new string[] {
            "ip=1.1.1.1;threshold=1",
            "ip=1.1.1.1;threshold=2"
        };
        Global.RO.Info("  Duplicate ips");
        PopulateNegative(settings);
        
        settings = new string[] {
            "ip=1.1.1.15;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Duplicate ip inside range");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.1;ipEnd=1.1.1.10;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges low-low");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.9;ipEnd=1.1.1.11;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges low-mid");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.10;ipEnd=1.1.1.19;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges mid-low");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.11;ipEnd=1.1.1.19;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges mid-mid");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.11;ipEnd=1.1.1.20;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges mid-high");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.19;ipEnd=1.1.1.21;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges high-mid");
        PopulateNegative(settings);

        settings = new string[] {
            "ip=1.1.1.20;ipEnd=1.1.1.30;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.20;threshold=2"
        };
        Global.RO.Info("  Overlapping ranges high-high");
        PopulateNegative(settings);
        
        settings = new string[] {
            "ip=1.1.1.20;ipEnd=1.1.1.30;threshold=1",
            "ip=1.1.1.10;ipEnd=1.1.1.40;threshold=2"
        };
        Global.RO.Info("  Engulfing");
        PopulateNegative(settings);
    }



}



}




