using System;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// All stats-related variables and calculations for stress testing should go in this class.
    /// </summary>
    public class TestResult
    {
        public struct FailureTrace
        {
            public DateTime StartTime;
            public DateTime EndTime;
            public Exception Reason;
        }

        // Member vars
        private int             passed;
        private int             failed;
        private int             deadlocked;
        private int             skipped;
        private int             in_progress;
        private int             threads;
        private TimeSpan        elapsed;
        private DateTime        startTime;
        private DateTime        endTime;
        private bool            isInStartEndBlock=false; //has Start() been called, but not End() yet?
        private object          threadLock = new object();
        private string          name = "";

        private float           tps;
        private RunningAverage  avgShortTps;
        private RunningAverage  avgTps;
        private RunningAverage  avgTps120;
        private RunningAverage  avgPrivateTps;
        private RunningAverage  avgPass30;
        private RunningAverage  avgFail30;
        private int             lastTotal = 0;
        private int             lastSkipped = 0;
        private int             lastPassed = 0;
        private int             lastFailed = 0;
        private int             lastStucked = 0;
        private float           lastTime = 0;
        private float           targetTps = 0;

        private float           newMinLatency; //all latency values are in seconds of time
        private float           currentMinLatency;
        private float           newMaxLatency;
        private float           currentMaxLatency;
        private float           newTotalLatency;
        private int             newTotalLatencySamples;
        private float           currentAvgLatency;

        private int maxFailureTraces = 500;
        private List<FailureTrace> failureTraces = new List<FailureTrace>();

        // Accessors
        public int              Passed              {get {return passed;}}
        public int              Failed              {get {return failed;}}
        public int              Deadlocked          {get {return deadlocked;}}
        public int              Skipped             {get {return skipped;}}
        public int              InProgress          {get {return in_progress;}}
        public int              Threads             {get {return threads;}}
        public int              Total               {get {return passed + failed + deadlocked;}}
        public double           PassRate            {get { int tot = Total; return (tot == 0 ? 0.0 : (double) passed / Total); } }
        public DateTime         StartTime           {get {return startTime;}}
        public DateTime         EndTime             {get {return endTime;}}
        public TimeSpan         Elapsed             {get {return elapsed;}}
        public TimeSpan         ElapsedTime         {get {return DateTime.Now - startTime;}}
        public float            TotalTime           {get {return (float)(DateTime.Now - startTime).TotalSeconds;}}
        public string           Name                {get {return name;} set {name = value;}}
        public float            TargetTps           {get {return targetTps;} set {targetTps = value;}}

        public float            TotalTPS            { get { return ((float) Total / TotalTime); } }
        public float            TotalPrivateTPS     { get { return ((float) (Total + Skipped) / TotalTime); } }
        public float            TPS                 { get { return (tps); } }
        public float            RunningShortTPS     { get { return ((float) avgShortTps.Get()); } }
        public float            RunningTPS          { get { return ((float) avgTps.Get()); } }
        public float            RunningTPS120       { get { return ((float) avgTps120.Get()); } }
        public float            RunningPrivateTPS   { get { return ((float) avgPrivateTps.Get()); } }
        public float            RunningPasses30     { get { return ((float) avgPass30.Get()); } }
        public float            RunningFails30      { get { return ((float) avgFail30.Get()); } } //fail or stuck

        public float            MinLatencyMs        { get { return currentMinLatency*1000.0f; } }
        public float            AvgLatencyMs        { get { return currentAvgLatency*1000.0f; } }
        public float            MaxLatencyMs        { get { return currentMaxLatency*1000.0f; } }

        public IList<FailureTrace> FailureTraces    { get { lock (failureTraces) { return failureTraces.AsReadOnly(); } } }

        public TestResult() : this("<NoName>")
        {
        }

        public TestResult(string testName)
        {
            name = testName;
            Reset();
        }

        /// <summary>
        /// Start counting elapsed time.  The counter is stopped when End is called.  The Elapsed time is cumulative through Start/End pairs.
        /// </summary>
        public void Start()
        {
            startTime = DateTime.Now;
            isInStartEndBlock=true;
        }

        public void End()
        {
            endTime = DateTime.Now;

            //check that Start was actually called
            if (!isInStartEndBlock)
            {
                CoreGlobal.RO.Warn("TestResult.End() was called without a matching TestResult.Start(), time of run will be wrong");
                startTime = DateTime.Now;
            }

            //
            elapsed += endTime - startTime;
            isInStartEndBlock=false;
        }

        public void Reset()
        {
            passed=0;
            failed=0;
            deadlocked=0;
            skipped=0;
            in_progress=0;
            threads=0;
            elapsed=TimeSpan.Zero;
            startTime=DateTime.Now;
            endTime=startTime;
            isInStartEndBlock=false;
            tps=0;

            avgShortTps=new RunningAverage(5);
            avgTps=new RunningAverage(20);
            avgTps120=new RunningAverage(120);
            avgPrivateTps=new RunningAverage(20);
            avgPass30=new RunningAverage(30);
            avgFail30=new RunningAverage(30);

            lastTotal=0;
            lastSkipped=0;
            lastPassed=0;
            lastFailed=0;
            lastStucked=0;
            lastTime=0;
            targetTps=0;

            newMinLatency=0;
            currentMinLatency=0;
            newMaxLatency=0;
            currentMaxLatency=0;
            newTotalLatency=0;
            newTotalLatencySamples=0;
            currentAvgLatency=0;
        }

        public void Pass()
        {
            Interlocked.Increment(ref passed);
        }

        public void Fail()
        {
            Interlocked.Increment(ref failed);
        }

        public void FailTrace(DateTime start, DateTime end, Exception reason)
        {
            Fail();

            if (failureTraces.Count < maxFailureTraces)
            {
                lock (failureTraces)
                {
                    if (failureTraces.Count < maxFailureTraces)
                    {
                        FailureTrace trace;
                        trace.StartTime = start;
                        trace.EndTime = end;
                        trace.Reason = reason;
                        failureTraces.Add(trace);
                    }
                }
            }
        }

        public int MaxFailureTraces
        {
            get { return maxFailureTraces; }
            set
            {
                lock (failureTraces)
                {
                    maxFailureTraces = value;

                    if (failureTraces.Count > value)
                    {
                        failureTraces.RemoveRange(failureTraces.Count, failureTraces.Count - value);
                    }
                }
            }
        }

        public void UnFail() //for a test that failed on the first try, but succeeded later
        {
            Interlocked.Decrement(ref failed);
        }
        
        public void Deadlock()
        {
            Interlocked.Increment(ref deadlocked);
        }

        public void Skip()
        {
            Interlocked.Increment(ref skipped);
        }

        /// <summary>
        /// Increases the count of in progress test runs.
        /// </summary>
        public void BeginInProgress ()
        {
            Interlocked.Increment(ref in_progress);
        }

        /// <summary>
        /// Decreases the count of in progress test runs.
        /// </summary>
        public void EndInProgress ()
        {
            int init, calc;

            do
            {
                init = in_progress;

                if (init == 0)
                {
                    break;
                }
                else if (init < 0)
                {
                    calc = 0;
                }
                else
                {
                    calc = init - 1;
                }
            } while (init != Interlocked.CompareExchange(ref in_progress, calc, init));
        }

        public void AddThread()
        {
            Interlocked.Increment(ref threads);
        }

        public void SubtractThread()
        {
            Interlocked.Decrement(ref threads);
        }

        public void CountLatencyMeasure(float timeInSeconds)
        {
            //update min latency
            while (timeInSeconds<newMinLatency)
            {
                Interlocked.CompareExchange(ref newMinLatency, timeInSeconds, newMinLatency);
            }

            //update max latency
            while (timeInSeconds>newMaxLatency)
            {
                Interlocked.CompareExchange(ref newMaxLatency, timeInSeconds, newMaxLatency);
            }

            //update total latency
            while (true)
            {
                float curF=newTotalLatency;
                if (curF==Interlocked.CompareExchange(ref newTotalLatency, curF+timeInSeconds, curF))
                {
                    break;
                }
            }
            Interlocked.Increment(ref newTotalLatencySamples);
        }

        //This es expected to be called once per second (no more, no less)
        public void TakeSample()
        {
            lock (threadLock)
            {
                float secondsTotal = TotalTime - lastTime;

                if (secondsTotal > 0)
                {
                    int transactions = Total - lastTotal;
                    int totaltransactions = (Skipped - lastSkipped) + transactions;
                    tps = (float)transactions / secondsTotal;
                    float tpsTotal = (float)totaltransactions / secondsTotal;
                    int passes=Passed-lastPassed;
                    int fails=Failed-lastFailed;
                    int stucks=Deadlocked-lastStucked;

                    avgShortTps.Add(tps);
                    avgTps.Add(tps);
                    avgTps120.Add(tps);
                    avgPrivateTps.Add(tpsTotal);
                    avgPass30.Add(passes);
                    avgFail30.Add(fails+stucks);

                    lastTotal = Total;
                    lastSkipped = Skipped;
                    lastPassed = Passed;
                    lastFailed = Failed;
                    lastStucked=Deadlocked;
                    lastTime = TotalTime;

                    if (newMinLatency!=float.MaxValue)
                    {
                        currentMinLatency=newMinLatency;
                        newMinLatency=float.MaxValue;
                    }
                    if (newMaxLatency!=float.MinValue)
                    {
                        currentMaxLatency=newMaxLatency;
                        newMaxLatency=float.MinValue;
                    }
                    if (newTotalLatencySamples>0)
                    {
                        currentAvgLatency=newTotalLatency/newTotalLatencySamples;
                        newTotalLatency=0;
                        newTotalLatencySamples=0;
                    }
                }
            }
        }

        public string GetStatusLine()
        {
            TimeSpan elapsedSpan = ElapsedTime;
            string elapsedTime=
                elapsedSpan.Days.ToString()+"d"+
                elapsedSpan.Hours.ToString("D2")+":"+
                elapsedSpan.Minutes.ToString("D2")+":"+
                elapsedSpan.Seconds.ToString("D2");
            System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
            sb.Append("[" + Name + "]");
            sb.Append(" | Pass: " + Passed.ToString().PadLeft(7));
            sb.Append(" | Fail: " + Failed.ToString().PadLeft(4));
            sb.Append(" | Dead: " + Deadlocked.ToString().PadLeft(2));
            sb.Append(" | Skip: " + Skipped.ToString().PadLeft(3));
            sb.Append(" | Time: " + elapsedTime);
            sb.Append(" | Tps10: " + RunningTPS.ToString("F2").PadLeft(6));
            sb.Append(" | Rate: " + (PassRate*100).ToString("F1"));
            sb.Append(" | TpsPriv: " + RunningPrivateTPS.ToString("F2").PadLeft(6));
            return sb.ToString();
        }

        public string GetStatusHtmlRow()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
            sb.Append("<tr>\r\n");
            sb.Append("  <td>" + Name + "</td>\r\n");
            sb.Append("  <td>" + Total + "</td>\r\n");
            sb.Append("  <td>" + (PassRate*100).ToString("F1") + "</td>\r\n");
            sb.Append("  <td><font color=");
            if (this.RunningTPS >= TargetTps)
                sb.Append("green>");
            else
                sb.Append("red>");
            sb.Append(this.RunningTPS.ToString("f2")+"</font></td>\r\n");
            sb.Append("  <td>" + TargetTps.ToString("f2") + "</td>\r\n");
            sb.Append("  <td>" + this.RunningPrivateTPS.ToString("f2")+"</td>\r\n");
            sb.Append("</tr>\r\n");
            return sb.ToString();
        }

    }

    /// <summary>
    /// Represents a collection of TestResult objects and provides methods for calculating summary values
    /// </summary>
    public class TestResultCollection : CollectionBase, IEnumerable
    {
        private DateTime    startTime;
        private bool        bStarted = false;

        public TimeSpan     ElapsedTime { get { return DateTime.Now - startTime;}}

        /// <summary>
        /// Creates a new TestResult and adds it to the collection
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public TestResult CreateTestResult(string name)
        {
            if (!bStarted)
            {
                Start();
            }
                
            TestResult r = new TestResult(name);
            List.Add(r);
            return r;
        }

        /// <summary>
        /// Add existing TestResult to collection
        /// </summary>
        /// <param name="r"></param>
        public void AddTestResult(TestResult r)
        {
            if (!bStarted)
            {
                Start();
            }
            List.Add(r);
        }

        public void Start()
        {
            startTime = DateTime.Now;
            bStarted = true;
        }

        public int TotalPassed 
        { 
            get 
            {
                int v = 0;
                foreach (TestResult r in List)
                {
                    v += r.Passed;
                }
                return v;
            }
        }
                
        public int TotalFailed
        { 
            get 
            {
                int v = 0;
                foreach (TestResult r in List)
                {
                    v += r.Failed;
                }
                return v;
            }
        }
                
        public int TotalDeadlocked
        { 
            get 
            {
                int v = 0;
                foreach (TestResult r in List)
                {
                    v += r.Deadlocked;
                }
                return v;
            }
        }
                        
        public int TotalSkipped
        { 
            get 
            {
                int v = 0;
                foreach (TestResult r in List)
                {
                    v += r.Skipped;
                }
                return v;
            }
        }
                
        public int Total
        { 
            get 
            {
                int v = 0;
                foreach (TestResult r in List)
                {
                    v += r.Total;
                }
                return v;
            }
        }
                
        public float TotalPassRate
        { 
            get 
            {
                return (float)TotalPassed / Total;
            }
        }

        public float TotalTPS()
        {
            float v = 0;
            foreach (TestResult r in List)
            {
                v += r.TotalTPS;
            }
            return v;
        }

        public float TotalRunningTPS()
        {
            float v = 0;
            foreach (TestResult r in List)
            {
                v += r.RunningTPS;
            }
            return v;
        }

        // Does this make sense?
        public float TotalRunningPrivateTPS()
        {
            float v = 0;
            foreach (TestResult r in List)
            {
                v += r.RunningPrivateTPS;
            }
            return v;
        }

        public string GetStatusLine()
        {
            TimeSpan elapsedSpan = ElapsedTime;
            string elapsedTime=
                elapsedSpan.Days.ToString()+"d"+
                elapsedSpan.Hours.ToString("D2")+":"+
                elapsedSpan.Minutes.ToString("D2")+":"+
                elapsedSpan.Seconds.ToString("D2");
            string status = "Pass: " + TotalPassed.ToString().PadLeft(7)+
                " | Fail: " + TotalFailed.ToString().PadLeft(4)+
                " | Dead: " + TotalDeadlocked.ToString().PadLeft(2)+
                " | Skip: " + TotalSkipped.ToString().PadLeft(3)+
                " | Time: " + elapsedTime +
                " | Tps10: " + TotalRunningTPS().ToString("F2").PadLeft(6)+
                " | Rate: " + TotalPassRate.ToString("F1") +
                " | TpsPriv: " + TotalRunningPrivateTPS().ToString("F2").PadLeft(6);
            return status;
        }

        public string GetStatusHtmlTable_Summary()
        {
            TimeSpan elapsed = ElapsedTime;
            string shortElapsed=elapsed.Days+"."+elapsed.Hours+":"+elapsed.Minutes+":"+elapsed.Seconds;

            System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
            sb.Append("<p>Total Summary<br>\r\n");
            sb.Append("<table border=1 cellspacing=0 cellpadding=2>\r\n");
            sb.Append("<tr><td>Passed</td><td>"+TotalPassed+"</td></tr>\r\n");
            sb.Append("<tr><td>Failed</td><td>"+TotalFailed+"</td></tr>\r\n");
            sb.Append("<tr><td>Total transactions</td><td>"+Total+"</td></tr>\r\n");
            sb.Append("<tr><td>Time</td><td>"+shortElapsed+"</td></tr>\r\n");
            sb.Append("<tr><td>TPS</td><td>"+TotalRunningTPS().ToString("F2")+"</td></tr>\r\n");
            sb.Append("<tr><td>Pass rate</td><td>"+(TotalPassRate*100).ToString("F2")+"%</td></tr>\r\n");
            sb.Append("<tr><td>Private TPS</td><td>"+TotalRunningPrivateTPS().ToString("F2")+"</td></tr>\r\n");
            sb.Append("</table></p>\r\n");

            return sb.ToString();
        }

        public string GetStatusHtmlTable_Detail()
        {            
            double totalTargetTPS = 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
            sb.Append("<p>Details<br>\r\n");
            sb.Append("<table border=1 cellspacing=0 cellpadding=2>\r\n");
            sb.Append("<tr><td>API name</td><td>Transactions</td><td>Pass rate</td><td>TPS</td><td>Target TPS</td><td>Private TPS</td></tr>\r\n");
            foreach (TestResult result in List)
            {
                totalTargetTPS += result.TargetTps;

                if (result.Total == 0)
                    continue; // If this API test has not been executed, I don't want it cluttering the result file

                sb.Append(result.GetStatusHtmlRow());
            }
            sb.Append("</table>\r\n");
            
            return sb.ToString();
        }
        
        public string GetStatusHtmlTable()
        {
            return GetStatusHtmlTable_Summary() + "\r\n" + GetStatusHtmlTable_Detail();
        }

    }

}
