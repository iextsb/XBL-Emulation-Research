//this is the old priority based schedular

using System;
using System.Collections;
using System.Diagnostics;
using System.Xml;
using System.Threading;
using System.Windows.Forms;
using System.IO;

using ServerTestFramework;
using ServerTestFramework.Runner;
using ServerTestFramework.Utilities;
using ServerTestFramework.Core.Utilities;

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Settings for the ancient scheduler.
    /// </summary>
    public class StressSettingsPriority: StressSettingsCommon
    {
        private XmlDocument config;

        public int Threads;
        public bool UseResultsHtml;
        public bool UseThrottling;
        public volatile int ThrottlingTps;
        public bool VerboseExceptions;

        public StressSettingsPriority(XmlDocument config)
        {
            this.config = config;

            Threads = GetInt32OptionDefault("initialthreads", 1);
            UseResultsHtml = GetBoolOptionDefault("resultshtml", false);
            UseThrottling = GetBoolOptionDefault("usethrottling", false);
            ThrottlingTps = GetInt32OptionDefault("throttlingtps", 10);
            VerboseExceptions = GetBoolOptionDefault("verboseexceptions", true);
        }

        private string LookupXmlOption(string name)
        {
            try
            {
                XmlNode xn = config.SelectSingleNode("/stf/config/stress/option[@name='" + name + "']");
                if (xn == null)
                    return null;

                XmlAttribute xa = xn.Attributes["value"];
                if (xa == null)
                    return null;

                return xa.Value;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private int GetInt32OptionDefault(string option, int def)
        {
            string s = LookupXmlOption(option);
            if (s == null)
                return def;
            return Convert.ToInt32(s);
        }
        
        private bool GetBoolOptionDefault(string option, bool def)
        {
            string s = LookupXmlOption(option);
            if (s == null)
                return def;

            if (s != "true" && s != "false")
                throw new ArgumentException("Xml boolean values must be 'true' or 'false'.");

            return s == "true";
        }

        private void WriteOptionToXml(StfXmlDoc doc, string name, string val)
        {
            XmlNode option = doc.AddPath("/stf/config/stress/option");

            XmlAttribute attrName = doc.CreateAttribute("name");
            attrName.Value = name;
            option.Attributes.Append(attrName);

            XmlAttribute attrValue = doc.CreateAttribute("value");
            attrValue.Value = val;
            option.Attributes.Append(attrValue);
        }

        private void WriteToXmlDoc(StfXmlDoc doc)
        {
            WriteOptionToXml(doc, "initialthreads", Threads.ToString());
            WriteOptionToXml(doc, "resultshtml", UseResultsHtml.ToString());
            WriteOptionToXml(doc, "usethrottling", UseThrottling.ToString());
            WriteOptionToXml(doc, "throttlingtps", ThrottlingTps.ToString());
            WriteOptionToXml(doc, "verboseexceptions", VerboseExceptions.ToString());
        }
    }

    /// <summary>
    /// Ye Aulde stress schedular apparently uses this.
    /// </summary>
    public class StressThread
    {
        private StressSchedulerPriority scheduler;
        private Thread thread = null;
        private bool running = false;
        public bool Running {get {return running;}}
        private DateTime updated = DateTime.UtcNow; // last update time
        public DateTime Updated {get {return updated;}}
        private StressJob currentJob = null;

        public System.Threading.ThreadState ThreadState {get {return thread.ThreadState;}}
        public StressJob CurrentJob {get {return currentJob;}}

        public StressThread(StressSchedulerPriority scheduler)
        {
            this.scheduler = scheduler;
        }

        /// <summary>
        /// Sets the terminate flag, the thread will stop after the current job is complete.
        /// </summary>
        public void SoftTerminate()
        {
            running = false;
        }

        /// <summary>
        /// Kills the thread.
        /// </summary>
        public void Terminate()
        {
            thread.Abort();
        }

        public Thread Start()
        {
            running = true;
            updated = DateTime.UtcNow;

            thread = new Thread(new ThreadStart(StressThreadFunc));
            thread.Start();

            return thread;
        }

        public bool Join()
        {
            // Wait 10 seconds for thread to abort
            return thread.Join(10000);
        }

        virtual protected void StressThreadFunc()
        {
            TestNode tb = null;
            float elapsedTime = 0;
            try
            {
                while (Running)
                {
                    try
                    {
                        currentJob = scheduler.PickTest();
                        if (currentJob==null)
                        {
                            System.Threading.Thread.Sleep(100);
                            continue;
                        }

                        if (!StressSchedulerHelpers.VerifyOrPerformPreRun(currentJob.BaseNode, scheduler.GetSettings()))
                        {
                            continue;
                        }

                        tb = currentJob.CreateInstance();

                        elapsedTime = 0;
                        currentJob.Results.AddThread();
                        currentJob.Results.BeginInProgress();
                        updated = DateTime.UtcNow;
                        long instanceRunStart=Timing.QueryPerformanceCounter();
                        try
                        {
                            tb.Run(RUN_TYPE.STRESS);
                        }
                        finally
                        {
                            elapsedTime = (float)Timing.CalculatePerformanceDelta(instanceRunStart, Timing.QueryPerformanceCounter());
                            currentJob.Results.CountLatencyMeasure(elapsedTime);
                            currentJob.Results.SubtractThread();
                            currentJob.Results.EndInProgress();
                        }

                        Pass(1);
                    }
                    catch (DidNotExecuteException)
                    {
                        Skip(1);
                    }
                    catch (ThreadAbortException)
                    {
                        throw;  // This is to make sure the outer handler catches this instead of the general one below
                    }
                    catch (Exception e)
                    {
                        Fail(e, 1);
                    }
                }
            }
            catch (ThreadAbortException)
            {
                running = false;
            }
        }

        protected void Pass(int count)
        {
            for (int i = 0; i < count; i++)
            {
                currentJob.Results.Pass();
            }
        }

        protected void Fail(Exception e, int count)
        {
            if (count <= 0)
                return;

            DateTime dtNow = DateTime.UtcNow;
            for (int i = 0; i < count; i++)
            {
                currentJob.Results.FailTrace(updated, dtNow, e);
            }

            bool emptyException = e == null || e.Message == null || e.Message == "";
            string execTime="("+Convert.ToInt32((dtNow-updated).TotalSeconds*1000)+" msecs)";
            if (!emptyException)
            {
                CoreGlobal.RO.Error("  Test " + currentJob.Name + " failed (" + count + ") "+execTime+" - " + e.GetType().Name + ": " + e.Message);
                if (scheduler.ShowDetailedExceptions)
                    CoreGlobal.RO.Error("  " + e.ToString().Replace("\n", "\n  "));
            }
            else
            {
                CoreGlobal.RO.Error("  Test " + currentJob.Name + " failed (" + count + ") "+execTime);
            }
        }

        protected void Skip(int count)
        {
            for (int i = 0; i < count; i++)
            {
                currentJob.Results.Skip();
            }
        }
    }

    /// <summary>
    /// The ancient priority-based stress scheduler.
    /// </summary>
    public class StressSchedulerPriority: StressTestScheduler
    {
        public StressSettingsPriority Settings;
        protected StressJobList stressJobs;
        public bool ShowDetailedExceptions = true;
        public int DeadlockSeconds = 120;

        protected static RandomEx RandGen = new RandomEx();
        protected bool running = false;
        protected DateTime startTime = DateTime.UtcNow;
        protected int initThreads;

        private ArrayList threads = new ArrayList();
        private ArrayList terminationList = new ArrayList();
        private object throttleLock = new object();
        private bool throttlingEnabled = false;
        public double ThrottlingDelay = 100;

        private TestResultCollection AllResults = new TestResultCollection();

        private StfXmlDoc Config;

        public bool ThrottlingEnabled
        {
            get{return throttlingEnabled;}
            set{throttlingEnabled=value; Settings.UseThrottling=value;}
        }

        //eh?
        public Control SchedulerControl
        {
            get
            {
                if (control == null)
                {
                    lock (control_lock)
                    {
                        if (control == null)
                        {
                            control = new StressSchedulerPriControl();
                            control.Scheduler = this;
                        }
                    }
                }

                return control;
            }
        }

        protected object control_lock = new object();
        protected StressSchedulerPriControl control = null;

        //so...
        public void Tick()
        {
            if (control != null)
            {
                control.SyncWithScheduler();
            }
        }

        /// <summary>
        /// Gets a scale value from a stress job.
        /// </summary>
        /// <param name="job">The job to get from.</param>
        /// <returns>The scale value from the stress job.</returns>
        public float GetScaleValue (StressJob job)
        {
            return job.Priority;
        }

        /// <summary>
        /// Sets a scale value on a stress job.
        /// </summary>
        /// <param name="job">The job to set on.</param>
        /// <param name="val">The scale value to set.</param>
        public void SetScaleValue (StressJob job, float val)
        {
            job.Priority = val;
        }

        /// <summary>
        /// The name of the scale value used by this scheduler.  Displayed on GUI elements.
        /// </summary>
        public string ScaleName
        {
            get
            {
                return "Priority";
            }
        }

        /// <summary>
        /// Load settings from an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        public void LoadSettings(XmlNode node)
        {
            int temp = XmlUtil.GetChildNodeValue(node, "MaxThreads", -1);

            if (temp >= 0)
            {
                MaxThreads = temp;
            }
        }

        /// <summary>
        /// Save settings to an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        public void SaveSettings(XmlNode node)
        {
            XmlUtil.SetChildNodeValue(node, "MaxThreads", MaxThreads);
        }

        public int NumThreads {get {return threads.Count + terminationList.Count;}}
        public bool Running {get {return running;}}

        public int ActiveThreads
        {
            get
            {
                return NumUnstoppedThreads;
            }
        }
        
        public int NumUnstoppedThreads
        {
            get
            {
                int num = 0;

                foreach (StressThread thread in threads)
                    if (thread.ThreadState != System.Threading.ThreadState.Stopped)
                        num++;

                foreach (StressThread thread in terminationList)
                    if (thread.ThreadState != System.Threading.ThreadState.Stopped)
                        num++;

                return num;
            }
        }

        public TimeSpan GetElapsed()
        {
            return DateTime.UtcNow-startTime;
        }

        public int MaxThreads
        {
            get
            {
                lock (threads)
                {
                    if (!running)
                        return initThreads;

                    return threads.Count;
                }
            }
            set
            {
                lock (threads)
                {
                    Settings.Threads = value;

                    if (!running)
                    {
                        initThreads = value;
                        return;
                    }

                    int numNewThreads = value - threads.Count;
                    if (numNewThreads >= 0)
                    {
                        // Need to create additional threads
                        for (int i = 0; i < numNewThreads; i++)
                        {
                            StressThread st = new StressThread(this);
                            threads.Add(st);
                            st.Start();
                        }
                    }
                    else
                    {
                        // Need to kill some threads
                        TerminateThreads(-numNewThreads);
                    }
                }
            }
        }

        private object waitTimeLastChangeLock = new object();
        private DateTime waitTimeLastChange = DateTime.UtcNow;
        private bool WaitTimeChangeAllowed()
        {
            if ((DateTime.UtcNow - startTime).TotalSeconds < 20)
            {
                return(false);
            }
            lock(waitTimeLastChangeLock)
            {
                if ((DateTime.UtcNow - waitTimeLastChange).TotalSeconds >= 1)
                {
                    return(true);
                }
            }
            return(false);
        }

        private volatile bool _waitTimeMsInited = false;
        private object _waitTimeMsLock = new object();
        private volatile int _waitTimeMs = 0;
        private int waitTimeMs
        {
            get
            {
                lock(_waitTimeMsLock)
                {
                    // Initialize the waitTimeMs if it hasn't already been
                    if (_waitTimeMsInited == false)
                    {
                        if (Settings.ThrottlingTps <= 0)
                        {
                            throw new Exception("Throttling TPS cannot be equal to or less than 0");
                        }
                        _waitTimeMs = (int)Math.Ceiling(1000.0 / Settings.ThrottlingTps * NumThreads);
                        _waitTimeMsInited = true;
                        CoreGlobal.RO.Debug("_waitTimeMs initialized to {0}", _waitTimeMs);
                    }
                    return(_waitTimeMs);
                }
            }
            set
            {
                lock(_waitTimeMsLock)
                {
                    if (WaitTimeChangeAllowed())
                    {
                        _waitTimeMs = value;
                        lock(waitTimeLastChangeLock)
                        {
                            waitTimeLastChange = DateTime.UtcNow;
                        }
                    }
                }
            }
        }

        private const int waitMsStep = 1;

        virtual public StressJob PickTest()
        {
            try
            {
                while (stressJobs.TotalPriority == 0)
                    Thread.Sleep(200);

                float testToRun = RandGen.Next(stressJobs.TotalPriority);

                foreach (StressJob job in stressJobs)
                {
                    testToRun -= job.Priority;
                    if (job.Priority > 0f && testToRun <= 0)
                        return job;
                }

            }
            catch (Exception e)
            {
                CoreGlobal.RO.Error("Caught exception {0}", e.ToString());
            }

            CoreGlobal.RO.Error("StressScheduler.PickTest didn't find a test to run!");
            return null;
        }

        //
        public void Initialize(StfXmlDoc config, StressJobList jobListReference, StressSettingsCommon initialCommonSettings)
        {
            Settings=new StressSettingsPriority(config);

            if (initialCommonSettings!=null)
            {
                Settings.CopyFrom(initialCommonSettings);
            }

            Config = config;
            stressJobs=jobListReference;

            //
            MaxThreads = Settings.Threads;
            ThrottlingDelay=1000.0/(double)Settings.ThrottlingTps;
        }

        public StressSettingsCommon GetSettings()
        {
            return Settings;
        }

        //Shuts down the scheduler.
        public void Shutdown()
        {
            
        }

        //This call should block and run tests and block until someone calls Stop.
        public void Run()
        {
            if (stressJobs.Count == 0)
            {
                CoreGlobal.RO.Warn("Stress can not start because no stress jobs are set to run.");
                return;
            }

            BeginStress();
        }

        //Stop running tests.
        public void Stop()
        {
            running = false;
        }

        public bool ValidateParameters()
        {
            return true;
        }

        /// <summary>
        /// Called by AsyncButtonClickAction when Start button is clicked. This is when we
        /// actually start doing the stress test work.
        /// </summary>
        protected void BeginStress()
        {
            startTime = DateTime.UtcNow;

            // Create threads. By setting MaxThreads, it will create all of the threads, but
            // it will only do this if running=true.  Convoluted.
            lock (threads)
            {
                running = true;
                MaxThreads = initThreads;
            }

            // Main loop
            while (running)
            {
                Thread.Sleep(1000);

                HandleDeadlocks();

                CleanTerminationList();

                //VerifyThreadsAreRunning(); //hrm

                if (stressJobs.TotalPriority == 0)
                {
                    CoreGlobal.RO.Warn("No jobs are scheduled to run.  Please check your priorities.");
                    Thread.Sleep(500);
                }
            }

            CoreGlobal.RO.Debug("Stopping stress threads...");
            TerminateAllThreads();
            CoreGlobal.RO.Debug("Threads stopped.");

            StressSchedulerHelpers.PerformPostRun(stressJobs, Settings);
        }


        /// <summary>
        /// Terminate some number of threads gently. 
        /// </summary>
        /// <param name="count"></param>
        protected void TerminateThreads(int count)
        {
            lock (threads)
            {
                ArrayList removalList = new ArrayList();

                for (int i = 0; i < count; i++)
                {
                    ((StressThread)threads[i]).SoftTerminate();
                    removalList.Add(threads[i]);
                }

                foreach (StressThread thread in removalList)
                {
                    terminationList.Add(thread);
                    threads.Remove(thread);
                }
            }
        }

        /// <summary>
        /// Terminate all threads, used when stopping stress run.
        /// </summary>
        protected void TerminateAllThreads()
        {
            lock (threads)
            {
                // Softly abort all threads
                TerminateThreads(threads.Count);

                // Then wait a bit for them to stop executing
                int waitTime = 10;
                bool threadsStillRunning = true;
                for (int termSecs = 0; termSecs < waitTime && threadsStillRunning; termSecs++)
                {
                    // TODO: put in a ticker here
                    System.Threading.Thread.Sleep(1000);

                    threadsStillRunning = false;
                    foreach (StressThread thread in terminationList)
                        if (thread.ThreadState != System.Threading.ThreadState.Stopped)
                            threadsStillRunning = true;
                }

                foreach (StressThread thread in terminationList)
                {
                    // We've given the thread some time to shut itself down. It hasn't.
                    // So let's force it to terminate. MSDN says this technique will
                    // "usually" terminate a thread.
                    if (thread.ThreadState != System.Threading.ThreadState.Stopped)
                        thread.Terminate();
                }

                // After aborting the threads, we're going to call Join() which 
                // will wait for them to abort.  
                // TODO: It appears this will happen sequentially, which probably
                // isn't desirable.
                foreach (StressThread thread in terminationList)
                {
                    if (!thread.Join())
                    {
                        CoreGlobal.RO.Warn("Failed to forcefully terminate thread {0}", thread.ToString());
                    }
                }

                CleanTerminationList();
            }
        }

        protected void HandleDeadlocks()
        {
            lock (threads)
            {
                for (int i = 0; i < threads.Count; i++)
                {
                    StressThread thread = (StressThread)threads[i];
                    if (DateTime.UtcNow > thread.Updated + new TimeSpan(0, 0, DeadlockSeconds))
                    {
                        thread.Terminate();

                        if (thread.CurrentJob != null)
                            thread.CurrentJob.Results.Deadlock();

                        thread = new StressThread(this);
                        thread.Start();
                        threads[i] = thread;
                    }
                }
            }
        }

        protected void CleanTerminationList()
        {
            lock (threads)
            {
                bool itemRemovedFromTerminationList = true;
                while (itemRemovedFromTerminationList)
                {
                    itemRemovedFromTerminationList = false;
                    foreach (StressThread thread in terminationList)
                    {
                        if (thread.ThreadState != System.Threading.ThreadState.Running)
                        {
                            terminationList.Remove(thread);
                            itemRemovedFromTerminationList = true;
                            break;
                        }
                    }
                }
            }
        }
    }
}
