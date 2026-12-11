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

class TestRecord : ILimitedSizeDictionaryValue<string>
{
    public string Key 
    {
        get { return _Key; }
        set { _Key = value; }
    }

    public bool IsReusable
    {
        get { return _Count <= 0; }
    }

    public void Init(string key)
    {
        _Key = key;
        _Count = 0;
    }

    public int      _Count;
    public string   _Key;

    public override string ToString()
    {
        return String.Format("({0}, {1})", _Key, _Count);
    }
}


[TestGroup, DVT, Owner("dvt"), TestFrequency("Regression")]
public class LimitedSizeDictionary : ModuleDVTTestBaseGroup
{
    LimitedSizeDictionary<string, TestRecord> dict;

    private void Reset()
    {
        dict = new LimitedSizeDictionary<string, TestRecord>(20);
    }

    private void Dump(string header)
    {
        Global.RO.Debug(header + "\n" + dict.ToString());
    }

    private void Populate(int start, int count)
    {
        for (int i = start; i < start + count; i++)
        {
            string key = "Key " + i.ToString();
            TestRecord record = dict.Get(key);
            record._Count = i + 1;
        }
    }

    private void Clear(int start, int count)
    {
        for (int i = start; i < start + count; i++)
        {
            string key = "Key " + i.ToString();
            TestRecord record = dict.Get(key);
            record._Count = 0;
        }
    }

    private void Verify(int start, int count)
    {
        Verify(start, count, 0);
    }

    private void Verify(int start, int count, int offset)
    {
        for (int i = start; i < start + count; i++)
        {
            string key = "Key " + i.ToString();
            TestRecord record;
            bool fOk = dict.TryGetWithoutUpdate(key, out record);
            Assert.IsTrue(fOk, "fOk for " + key);
            Assert.IsTrue(record._Count == i + 1 + offset);
        }
    }

    private void VerifyNegative(int start, int count)
    {
        for (int i = start; i < start + count; i++)
        {
            string key = "Key " + i.ToString();
            TestRecord record;
            bool fOk = dict.TryGetWithoutUpdate(key, out record);
            //Assert.IsTrue(record._Count == 0);
            Assert.IsTrue(!fOk, "!fOk for " + key);
        }
    }
    
    [TestCase]
    public void VerifyLru()
    {
        Reset();
        Populate(0, 20);
        Populate(0, 1);
        Populate(1, 19);
        Populate(0, 1);
        Dump("After populate 0 to 19, 0, 1 to 19, 0");
        Verify(0, 20);
        Clear(1, 20);

        Populate(40, 19);
        Dump("After populate 40 to 58");
        Verify(40, 19);
        Verify(0, 1);
        VerifyNegative(1, 19);
    }

    [TestCase]
    public void VerifyLruSlam()
    {
        Reset();

        for (int iter = 0; iter < 100; iter++)
        {
            Populate(0, 1);
            for (int i = 0; i < 19; i++)
            {
                Populate(iter * 100 + i, 1);
            }
            Verify(iter * 100, 19);
            Verify(0, 1);
            Clear(iter * 100, 19);
            Clear(0, 1);
        }
        Dump("After 100 iterations");
    }

    [TestCase]
    public void VerifyLru_OneInUse()
    {
        Reset();
        Populate(0, 20);
        Verify(0, 20);
        Clear(0, 20);

        // Get 1 record, don't release it
        Populate(10, 1);

        Populate(20, 19);
        Populate(20, 19);
        
        Dump("20-38, 10 remains");
        Verify(10, 1);
        Verify(20, 19);
    }


    [TestCase]
    public void VerifyLru_AllInUse()
    {
        Reset();
        Populate(0, 20);
        Verify(0, 20);

        try
        {
            Populate(20, 1);
        }
        catch (Exception e)
        {
            Global.RO.Info("Got exception (expected): " + e.ToString());
            return;
        }
        finally
        {
            Dump("All records in use 0-19");
        }
        throw new Exception("Expected exception, didn't get one");
    }

    [TestCase]
    public void VerifyRepurposingOldest()
    {
        Reset();

        Populate(0, 1);
        Clear(0, 1);
        Populate(1, 19);
        Verify(0, 1, -1);
        Verify(1, 19);
        Populate(20, 1); 

        Dump("1-20");
        Verify(1, 20);
    }

    [TestCase]
    public void VerifyRepurposingNewest()
    {
        Reset();

        Populate(0, 20);
        Clear(19, 1);
        Verify(0, 19);
        Verify(19, 1, -20);
        Populate(20, 1); 

        Dump("0-18, 20");
        Verify(0, 19);
        Verify(20, 1);
    }

    [TestCase]
    public void MeasureTime_Growing()
    {
        const int dictSize = 400000;
        const int innerIter = 50000;
        Random rand = new Random();

        Global.RO.Info("Creating {0} entry dictionary", dictSize);
        LimitedSizeDictionary<string, TestRecord> d;
        d = new LimitedSizeDictionary<string, TestRecord>(dictSize);

        DateTime startTime = DateTime.Now;
        int totalOperations = (dictSize / 10000) * innerIter;

        Global.RO.Info("Performing {0} operations...", totalOperations);

        DateTime lastTime;
        for (int j = 0; j < dictSize + innerIter; j += 10000)
        {
            lastTime = DateTime.Now;

            for (int i = 0; i < innerIter; i++)
            {
                int idx = j + (rand.Next() % innerIter);
                string key = "Key" + idx.ToString();
                TestRecord r = d.Get(key);
                r._Count = rand.Next() % 2;
            }
            
            TimeSpan e = DateTime.Now - lastTime;
            Global.RO.Debug(": {0} ops in {1} ms [{2} tps, {3} spt]  NumRecords: {4}", 
                            innerIter, 
                            e.TotalMilliseconds,
                            (int)(innerIter / e.TotalSeconds),
                            (e.TotalSeconds / innerIter),
                            d.Count);

        }

        TimeSpan elapsedTime = DateTime.Now - startTime;

        Global.RO.Info("Total elapsed time for {0} operations: {1}", totalOperations, elapsedTime.ToString());
    }

    [TestCase]
    public void MeasureTime_Reusing()
    {
        const int dictSize = 400000;
        const int innerIter = 50000;
        Random rand = new Random();

        Global.RO.Info("Creating {0} entry dictionary", dictSize);
        LimitedSizeDictionary<string, TestRecord> d;
        d = new LimitedSizeDictionary<string, TestRecord>(dictSize);

        DateTime startTime = DateTime.Now;
        int totalOperations = (dictSize * 2 / 10000) * innerIter;

        Global.RO.Info("Performing {0} operations...", totalOperations);

        DateTime lastTime;
        for (int j = 0; j < dictSize * 2; j += 10000)
        {
            lastTime = DateTime.Now;

            for (int i = 0; i < innerIter; i++)
            {
                int idx = (rand.Next() % dictSize);
                string key = "Key" + idx.ToString();
                TestRecord r = d.Get(key);
                r._Count = rand.Next() % 2;
            }
            
            TimeSpan e = DateTime.Now - lastTime;
            Global.RO.Debug(": {0} ops in {1} ms [{2} tps, {3} spt]  NumRecords: {4}", 
                            innerIter, 
                            e.TotalMilliseconds,
                            (int)(innerIter / e.TotalSeconds),
                            (e.TotalSeconds / innerIter),
                            d.Count);

        }

        TimeSpan elapsedTime = DateTime.Now - startTime;

        Global.RO.Info("Total elapsed time for {0} operations: {1}", totalOperations, elapsedTime.ToString());
    }


}




}




