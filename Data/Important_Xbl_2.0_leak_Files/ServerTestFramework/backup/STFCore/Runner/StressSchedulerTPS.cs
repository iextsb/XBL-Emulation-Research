using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml;
using System.IO;
using System.Threading;
using System;

using ServerTestFramework;
using ServerTestFramework.Utilities;

#pragma warning disable 0420 //a reference to a volatile field will not be treated as volatile

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Settings and Status for the TPS based scheduler.
    /// </summary>
    public class StressSettingsTPS: StressSettingsCommon
    {
        //Settings - all times are in seconds
        public int MaxThreads=100;
        public double ScaleTPS=1.0f;
        public int HangTime=120; //time until a thread is considered "hung"
        public float ReserveHighTPSThreadRatio=0.05f; //portion of the threads that are reserved for running non-slow tests
        public float StartRampTime=5.0f;

        //Settings for sin wave scaling
        /// <summary>
        /// Period of the sine wave, in seconds.
        /// </summary>
        /// <remarks>
        /// Should be a factor of 60*60*24; in other words an integral number of periods should pass in a 
        /// single day.  Thus, 24 hours, 12 hours, 8 hours, 6 hours, etc.  If this assumption is not held,
        /// the wave will not stay consistent when the day resets (midnight).
        /// </remarks>
        public float SinWavePeriod=60*60*24; //24 hour by default
        public float SinWavePhase=(float)System.Math.PI/2; //peek at midnight GMT by default
        public float SinWaveMagnitude=0.5f;
        public bool SinWaveEnabled=false;

        //Current Status (updated by the scheduler regularly)
        public int Status_CurrentThreads=0;
        public float Status_CurrentSinScalar=1.0f;
        public float Status_StartRampScale=1.0f;
        public System.DateTime Status_Last_CPU_Bottleneck=System.DateTime.MinValue; //last time we couldn't run fast enough

        //Scheduler behavior, mainly for debugging spikies issue
        public int SchedulerSleepTimeMs=0;
        public int SchedulerDelayTimeUs=0;
    }

    /// <summary>
    /// The TPS based stress scheduler.
    /// </summary>
    public class StressSchedulerTPS: StressTestScheduler
    {
#if INSTRUMENTED_SCHEDULER
        private List<string> _TraceStrings;
        private StreamWriter _TraceFile; 
        private long         _LastTraceTime;
#endif

        // -- interface implementation

        //Called to set up the scheduler.
        public virtual void Initialize(StfXmlDoc config, StressJobList jobListReference, StressSettingsCommon initialCommonSettings)
        {
            jobList=jobListReference;

            if (initialCommonSettings==null)
            {
                Settings=new StressSettingsTPS();
            }
            else
            {
                if (initialCommonSettings is StressSettingsTPS)
                {
                    Settings=(StressSettingsTPS)initialCommonSettings;
                }
                else
                {
                    Settings=new StressSettingsTPS();
                    Settings.CopyFrom(initialCommonSettings);
                }
            }
        }

        public StressSettingsCommon GetSettings()
        {
            return Settings;
        }

        private void StartTrace()
        {
#if INSTRUMENTED_SCHEDULER
            // Maybe append a unique number onto the end?  or a timestamp?
            string fn = "StressSchedulerTPS.log";
            _TraceStrings = new List<string>();
            _TraceFile = new StreamWriter(fn);
            _LastTraceTime = Timing.QueryPerformanceCounter();
#endif
        }

        private void StopTrace()
        {
#if INSTRUMENTED_SCHEDULER
            FlushTrace(true);
            _TraceFile.Close();
#endif
        }

        private void Trace(string fmt, params object[] args)
        {
#if INSTRUMENTED_SCHEDULER
            long now = Timing.QueryPerformanceCounter();
            lock (_TraceStrings)
            {
                double ms = Timing.CalculatePerformanceDelta(_LastTraceTime, now) * 1000.0;
                _TraceStrings.Add(ms.ToString("f3") + "|" + String.Format(fmt, args));
            }
            _LastTraceTime = now;
#endif
        }

        private void FlushTrace(bool fForceDiskFlush)
        {
#if INSTRUMENTED_SCHEDULER
            lock (_TraceStrings)
            {
                for (int i = 0; i < _TraceStrings.Count; i++)
                {
                    _TraceFile.WriteLine(_TraceStrings[i]);
                }
                _TraceStrings.Clear();
            }

            if (fForceDiskFlush)
            {
                _TraceFile.Flush();
            }
#endif
        }

        //Shuts down the scheduler.
        public virtual void Shutdown()
        {
            Stop();
        }

        //This call should block and run tests and block until someone calls Stop.
        public virtual void Run()
        {
            StartTrace();
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;

            running=true;

            // - prepare to run

            // set async callback function
            AsyncStressTestNode.AsyncFinish = TestCallback;

            //setup the initial trigger time on each job
            System.Random rand=new System.Random();
            foreach (StressJob job in jobList)
            {
                if (job.TargetTPS<1) job.TriggerTimeLeft=(float)rand.NextDouble();
                else job.TriggerTimeLeft=job.TargetTPS * (float)rand.NextDouble();
            }

            // - main loop
            long startTime, lastTime, lastIterationTime;
            startTime = lastTime = lastIterationTime = Timing.QueryPerformanceCounter();

            while (running)
            {
                double sleepTime=MaxLagTime/2; //time in seconds the time we'll end up sleeping after this pass

                //calc the number of threads reserved for non-slow cases and the average threads-per-case assuming even distribution
                int reservedFastThreads=(int)(Settings.ReserveHighTPSThreadRatio*Settings.MaxThreads);
                if (reservedFastThreads<1) reservedFastThreads=1;
                if (Settings.ReserveHighTPSThreadRatio==0.0f || Settings.MaxThreads<=1) reservedFastThreads=0;

                int totalActiveJobs=0;
                foreach (StressJob job in jobList)
                {
                    if (job.TargetTPS>0.0f) ++totalActiveJobs;
                }
                if (totalActiveJobs<=1)
                {
                    totalActiveJobs=1;
                    reservedFastThreads=0;
                }
                float evenThreadsPerJob=(float)Settings.MaxThreads/totalActiveJobs;

                //calc the sin wave tps scalar
                float sinTPSScalar=1.0f;
                if (Settings.SinWaveEnabled)
                {
                    //calc seconds since midnight
                    System.DateTime now=System.DateTime.UtcNow;
                    System.DateTime dayStart=now-new System.TimeSpan(0,now.Hour,now.Minute,now.Second,now.Millisecond);
                    float seconds=(float)((now-dayStart).TotalSeconds);

                    //
                    sinTPSScalar=1.0f + (float)System.Math.Sin(Settings.SinWavePhase+(1/Settings.SinWavePeriod)*seconds*System.Math.PI*2)*Settings.SinWaveMagnitude;
                }

                Settings.Status_CurrentSinScalar=sinTPSScalar;

                //calc the start ramp up scalar
                long dtNow = Timing.QueryPerformanceCounter();
                double secsSinceStart = Timing.CalculatePerformanceDelta(startTime, dtNow);

                if (Settings.StartRampTime==0 || secsSinceStart>=Settings.StartRampTime)
                {
                    Settings.Status_StartRampScale=1.0f;
                }
                else
                {
                    Settings.Status_StartRampScale=(float)(secsSinceStart/Settings.StartRampTime);
                }

                //check for hung threads
                lock (activeThreads)
                {
                    try
                    {
                        foreach (TPSWorker worker in activeThreads)
                        {
                            double threadTime = Timing.CalculatePerformanceDelta(worker.startTime, dtNow);
                            if (threadTime>Settings.HangTime)
                            {
                                if (worker.job!=null)
                                {
                                    CoreGlobal.RO.Warn("Aborting stuck("+(int)threadTime+"s) thread: "+worker.job.Name);
                                    worker.job.Results.Deadlock();
                                }

                                //totally get rid of the thread to be on the safe side
                                if (worker.node!=null) activeThreads.Remove(worker.node);
                                DestroyWorker(worker);
                                System.Threading.Interlocked.Decrement(ref totalWorkersCount);
                                sleepTime=0;
                                break;
                            }
                        }
                    }
                    catch (System.Exception e)
                    {
                        CoreGlobal.RO.Warn("Scheduler error while checking for hung threads: "+e.Message);
                    }
                }

                //sort the jobs so that the most-starved jobs are first in the list
                System.Collections.Generic.List<StressJob> sortedJobs=new List<StressJob>();
                foreach (StressJob job in jobList)
                {
                    sortedJobs.Add(job);
                }
                sortedJobs.Sort(SortStressJobsByTriggerTime);

                //figure out how much time has really passed since the last pass
                dtNow = Timing.QueryPerformanceCounter();
                double timePassed=Timing.CalculatePerformanceDelta(lastTime, dtNow);
                lastTime=dtNow;

                //go through each job
                foreach (StressJob job in sortedJobs)
                {
                    if (!running) break;

                    //if it's disabled, don't process it
                    float jobTPS=(float)(job.TargetTPS * Settings.ScaleTPS * sinTPSScalar * Settings.Status_StartRampScale);

                    if (jobTPS<=0.0f)
                    {
                        continue;
                    }

                    if (jobTPS>50000000) //50 million sanity cap
                    {
                        jobTPS=50000000;
                    }

                    double iterTime=1/jobTPS; //time required for a single case run

                    //pass time
                    job.TriggerTimeLeft-=timePassed;

                    //if there are fewer threads available than the number reserved for non-slow jobs
                    int availableThreads=Settings.MaxThreads-activeThreads.Count;
                    if (availableThreads<0) availableThreads=0;
                    if (job.TriggerTimeLeft<0 && availableThreads<reservedFastThreads)
                    {
                        //if this job is hogging more than its share of threads, it is not allowed to run
                        float consumedThreads=job.Results.Threads;
                        if (consumedThreads>evenThreadsPerJob*2)
                        {
                            job.TriggerTimeLeft=0;

                            //warn about it, but no more than once per 2 seconds
                            if (System.DateTime.UtcNow-lastOutOfFastThreadsWarnTime >= new System.TimeSpan(0,0,2))
                            {
                                lastOutOfFastThreadsWarnTime=System.DateTime.UtcNow;
                                CoreGlobal.RO.Warn("Scheduler warning: A thread-heavy job is being skipped because the reserve thread limit was reached ("+availableThreads+" threads are available)");
                            }

                            continue;
                        }
                    }

                    //don't lag behind if we can't keep up
                    if (job.TriggerTimeLeft<-MaxLagTime)
                    {
                        job.TriggerTimeLeft=-MaxLagTime;

                        //warn about it
                        if (System.DateTime.UtcNow-lastOutOfCPUWarnTime >= new System.TimeSpan(0,0,2))
                        {
                            lastOutOfCPUWarnTime=System.DateTime.UtcNow;
                            CoreGlobal.RO.Warn("Scheduler warning: Not enough CPU time to run jobs at the desired speed.");
                            Settings.Status_Last_CPU_Bottleneck=System.DateTime.UtcNow;
                        }

                        //wiggle the exact wait time to help mix up the list so 1 case doesn't steal it all
                        job.TriggerTimeLeft+=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(MaxLagTime/5);
                    }

                    //verify preruns steps were executed and run them if they have not
                    if (StressSchedulerHelpers.VerifyOrPerformPreRun(job.BaseNode, Settings))
                    {
                        //spawn instances of this job until we've made as many as we need since the last iteration
                        System.DateTime jobSpawnStartTime=System.DateTime.UtcNow;

                        while (job.TriggerTimeLeft<0 && running)
                        {
                            //if we have too many of it made for the reserve limit, don't make anymore; next cycle will catch and warn about it if needed
                            if (job.Results.Threads>=Settings.MaxThreads-reservedFastThreads)
                            {
                                //If reserved is set to 0%, don't ever block
                                if (reservedFastThreads!=0)
                                {
                                    job.TriggerTimeLeft+=MaxLagTime/4;
                                    break;
                                }
                            }

                            //don't ever spend more than .5 seconds in one pass on spawning a single job
                            if (System.DateTime.UtcNow-jobSpawnStartTime > new System.TimeSpan(0,0,0,0,500))
                            {
                                break;
                            }

                            //for very fast jobs, it's more effecient to have a thread do several tasks, so calculate how many we should do each
                            double maxJobsForTime=-job.TriggerTimeLeft/iterTime;
                            uint jobCount=(uint)(maxJobsForTime/System.Environment.ProcessorCount);
                            if (jobCount<1) jobCount=1;
                            if (jobCount>1000) jobCount=1000;

                            bool spawnSucceeded=true;

                            if (!SpawnJob(job,jobCount)) //out of threads
                            {
                                System.Threading.Thread.Sleep(0); //yield in case we just tried to do too much at once on a uniprocessor system, then try again
                                if (!SpawnJob(job,jobCount)) //out of threads
                                {
                                    spawnSucceeded=false;

                                    if (job.TriggerTimeLeft<-MaxLagTime/2) //only try to back off if it is clear we are starting to fall behind
                                    {
                                        //back it off just a little, but try again sooner
                                        job.TriggerTimeLeft+=MaxLagTime/4;
                                        if (job.TriggerTimeLeft<-MaxLagTime/2) job.TriggerTimeLeft=-MaxLagTime/2;
                                        sleepTime/=2;

                                        //warn about it, but no more than once per 2 seconds
                                        if (System.DateTime.UtcNow-lastOutOfThreadsWarnTime >= new System.TimeSpan(0,0,2))
                                        {
                                            lastOutOfThreadsWarnTime=System.DateTime.UtcNow;
                                            CoreGlobal.RO.Warn("Scheduler warning: Not enough threads available to spawn another instance of a job.");
                                        }
                                    }

                                    break;
                                }
                            }

                            if (spawnSucceeded)
                            {
                                job.TriggerTimeLeft+=iterTime*jobCount;
                            }

    #if INSTRUMENTED_SCHEDULER
                            long now = Timing.QueryPerformanceCounter();
                            for (int j = 0; j < jobCount; j++)
                            {
                                Trace("{0:f4}|{1:f3}",
                                    Timing.CalculatePerformanceDelta(startTime, now),
                                    job.TriggerTimeLeft * 1000);
                            }
    #endif
                        }
                    }
                    else //prerun isn't ready yet, so clear any time accumulated
                    {
                        job.TriggerTimeLeft=0;
                    }

                    if (job.TriggerTimeLeft<sleepTime) sleepTime=job.TriggerTimeLeft;

                    //if the user updated any jobs, their next trigger time will be too high, so fix that up if it's unreasonable
                    if (job.TriggerTimeLeft>iterTime*2) job.TriggerTimeLeft=iterTime*2;
                }

                //update status and nap
                Settings.Status_CurrentThreads=activeThreads.Count;

                FlushTrace(false);

                if (Settings.SchedulerDelayTimeUs > 0)
                {
                    while ((Timing.SecondsElapsedSince(lastIterationTime) * 1000000) < Settings.SchedulerDelayTimeUs)
                    {
                        // bake a pie? crochet? feed the llama?
                        System.Threading.Thread.Sleep(0);
                    }
                }
                lastIterationTime = Timing.QueryPerformanceCounter();

                // 0 is the best value to avoid a case of the spikies

#if INSTRUMENTED_SCHEDULER
                System.Threading.Thread.Sleep(Settings.SchedulerSleepTimeMs);
#else

                // On Win2K3, it is impossible to sleep for less than 15ms, since that is 
                // the clock interrupt frequency. It is vitally important that we not get 
                // synched to that period, since the Win2k3 thread cpu accounting will get 
                // thrown off and we'll see the odd spikes in cpu time.
                //
                // so, if our next action is over 15ms, we will sleep. But then we'll spin 
                // loop to achieve any wait between 0ms and 15ms, because we don't want to 
                // overshoot it.
                int msSleep = (int)(sleepTime*1000);
                if (msSleep > 15)
                {
                    int msToSleep = 15 * (int)(msSleep / 15);
                    System.Threading.Thread.Sleep(msToSleep);
                }
                else 
                {
                    // just yield briefly and keep on chugging, we don't want to get in 
                    // lock-step with the system timer.
                    System.Threading.Thread.Sleep(0);
                }
#endif
            }

            //wait for all threads to end then clean them up
            CoreGlobal.RO.Debug("Waiting on stress threads to return...");
            int tries=50; // 5 seconds before we just abort them
            while ((activeThreads.Count > 0 || IsInProgress) && tries > 0)
            {
                System.Threading.Thread.Sleep(100);
                Settings.Status_CurrentThreads=activeThreads.Count;
                --tries;
            }

            WipeThreadLists();

            //at this point there might still be async tests in progress, so wait for them
            if (IsInProgress)
            {
                CoreGlobal.RO.Debug("Waiting on async stress cases to finish running...");
                while (IsInProgress)
                {
                    System.Threading.Thread.Sleep(100);
                }
            }

            //we should have 0 threads now
            Settings.Status_CurrentThreads=activeThreads.Count;
            if (Settings.Status_CurrentThreads!=0)
            {
                CoreGlobal.RO.Warn("Exiting scheduler, but we have threads still alive.  This should never happen.");
            }

            StressSchedulerHelpers.PerformPostRun(jobList, Settings);
        }

        //Stop running tests.
        public virtual void Stop()
        {
            running=false;
            StopTrace();
        }

        /// <summary>
        /// Checks the job list for in progress tests, if there are any, return true.
        /// </summary>
        public bool IsInProgress
        {
            get
            {
                foreach (StressJob job in jobList)
                {
                    if (job.Results.InProgress > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Gets the StressSchedulerTPSControl.
        /// </summary>
        public virtual Control SchedulerControl
        {
            get
            {
                if (control == null)
                {
                    lock (control_lock)
                    {
                        if (control == null)
                        {
                            control = new StressSchedulerTPSControl();
                            if (Settings == null) { Settings = new StressSettingsTPS(); }
                            control.Settings = Settings;
                        }
                    }
                }

                return control;
            }
        }

        /// <summary>
        /// Timer services provided by our owner.
        /// </summary>
        public virtual void Tick()
        {
            if (SchedulerControl!=null && SchedulerControl is StressSchedulerTPSControl)
            {
                ((StressSchedulerTPSControl) SchedulerControl).SyncWithSettingsStatus();
            }
        }

        /// <summary>
        /// Gets a scale value from a stress job.
        /// </summary>
        /// <param name="job">The job to get from.</param>
        /// <returns>The scale value from the stress job.</returns>
        public virtual float GetScaleValue (StressJob job)
        {
            return job.TargetTPS;
        }

        /// <summary>
        /// Sets a scale value on a stress job.
        /// </summary>
        /// <param name="job">The job to set on.</param>
        /// <param name="val">The scale value to set.</param>
        public virtual void SetScaleValue (StressJob job, float val)
        {
            job.TargetTPS = val;
        }

        /// <summary>
        /// The name of the scale value used by this scheduler.  Displayed on GUI elements.
        /// </summary>
        public virtual string ScaleName
        {
            get
            {
                return "Target";
            }
        }

        /// <summary>
        /// Load settings from an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        public virtual void LoadSettings(XmlNode node)
        {
            if (Settings == null) { Settings = new StressSettingsTPS(); }

            Settings.MaxThreads = XmlUtil.GetChildNodeValue(node, "MaxThreads", Settings.MaxThreads);
            Settings.HangTime = XmlUtil.GetChildNodeValue(node, "HangTime", Settings.HangTime);

            XmlNode sine_wave = XmlUtil.GetGroupNode(node, "SineScaling");
            Settings.SinWaveEnabled = XmlUtil.GetAttributeValue(sine_wave, "Enabled", Settings.SinWaveEnabled);
            Settings.SinWaveMagnitude = XmlUtil.GetAttributeValue(sine_wave, "Magnitude", Settings.SinWaveMagnitude);
            Settings.SinWavePeriod = XmlUtil.GetAttributeValue(sine_wave, "Period", Settings.SinWavePeriod);
            Settings.SinWavePhase = XmlUtil.GetAttributeValue(sine_wave, "Phase", Settings.SinWavePhase);

            Settings.ReserveHighTPSThreadRatio = 
                XmlUtil.GetChildNodeValue(node, "ReservedThreads", Settings.ReserveHighTPSThreadRatio);
            Settings.ScaleTPS = XmlUtil.GetChildNodeValue(node, "ScaleTPS", (float)Settings.ScaleTPS);
            Settings.StartRampTime = XmlUtil.GetChildNodeValue(node, "RampUpTime", (float)Settings.StartRampTime);

            // make sure the UI is showing everything properly
            if (SchedulerControl!=null && SchedulerControl is StressSchedulerTPSControl)
            {
                ((StressSchedulerTPSControl)SchedulerControl).Settings = Settings;
            }
        }

        /// <summary>
        /// Save settings to an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        public virtual void SaveSettings(XmlNode node)
        {
            // suppose we will not save anything if we are just using the defaults anyway
            if (Settings == null)
            {
                node.RemoveAll();
                return;
            }

            XmlUtil.SetChildNodeValue(node, "MaxThreads", Settings.MaxThreads);
            XmlUtil.SetChildNodeValue(node, "HangTime", Settings.HangTime);

            XmlNode sine_wave = XmlUtil.GetGroupNode(node, "SineScaling");
            XmlUtil.SetAttributeValue(sine_wave, "Enabled", Settings.SinWaveEnabled);
            XmlUtil.SetAttributeValue(sine_wave, "Magnitude", Settings.SinWaveMagnitude);
            XmlUtil.SetAttributeValue(sine_wave, "Period", Settings.SinWavePeriod);
            XmlUtil.SetAttributeValue(sine_wave, "Phase", Settings.SinWavePhase);

            XmlUtil.SetChildNodeValue(node, "ReservedThreads", Settings.ReserveHighTPSThreadRatio);
            XmlUtil.SetChildNodeValue(node, "ScaleTPS", (float)Settings.ScaleTPS);
            XmlUtil.SetChildNodeValue(node, "RampUpTime", (float)Settings.StartRampTime);
        }

        // -- private helpers

        //spawns a new thread to run a job
        private bool SpawnJob(StressJob job, uint count)
        {
            //if over max, bad
            if (activeThreads.Count>=Settings.MaxThreads) return false;

            //find a worker, or make one if needed
            TPSWorker worker=null;
            if (idleThreads.Count>0)
            {
                lock (idleThreads)
                {
                    //pull from idle pool
                    if (idleThreads.Count>0)
                    {
                        worker=idleThreads.First.Value;
                        idleThreads.RemoveFirst();
                    }
                }

                lock (activeThreads)
                {
                    worker.node=activeThreads.AddFirst(worker);
                }
            }

            if (worker==null)
            {
                if (totalWorkersCount>=Settings.MaxThreads) return false;

                System.Threading.Interlocked.Increment(ref totalWorkersCount);
                worker=new TPSWorker();
                lock (activeThreads)
                {
                    worker.node=activeThreads.AddFirst(worker);
                }
            }

            //set up the worker
            worker.job=job;
            worker.startTime=Timing.QueryPerformanceCounter();
            worker.count=count;

            if (worker.thread!=null)
            {
                worker.are.Set();
            }
            else //we need to setup the thread
            {
                worker.thread=ThreadMaker.CreateThread(SpawnThreadProc, worker);
                worker.thread.Start();
            }
            return true;
        }

        //procedure to run a test
        private void SpawnThreadProc(object o)
        {
            TPSWorker worker=(TPSWorker)o;
            try
            {
                while (true)
                {
                    //see if we have a job
                    if (!running) break;

                    if (worker.job==null)
                    {
                        worker.are.WaitOne();
                        continue;
                    }

                    StressJob job=worker.job;
                    job.Results.AddThread();

                    try
                    {
                        //get the test, and run it (CreateInstance will return a shared instance if it should)
                        for (uint number=0; number<worker.count; ++number)
                        {
                            if (!running) break;

                            TestNode tb=job.CreateInstance();

                            System.DateTime startDateTime=System.DateTime.UtcNow;
                            if (tb is AsyncStressTestNode)
                            {
                                AsyncStressTestNode astb = (AsyncStressTestNode)tb;

                                long dtStart=Timing.QueryPerformanceCounter();
                                try
                                {
                                    job.Results.BeginInProgress();
                                    astb.Begin(job);
                                }
                                catch (System.Exception e)
                                {
                                    float elapsedTime=(float)Timing.CalculatePerformanceDelta(dtStart, Timing.QueryPerformanceCounter());
                                    job.Results.CountLatencyMeasure(elapsedTime);
                                    job.Results.EndInProgress();
                                    job.Results.Fail();
                                    CoreGlobal.RO.Error(job.Name + " failed:\n" + e.ToString());
                                }
                            }
                            else
                            {
                                job.Results.BeginInProgress();
                                long dtStart=Timing.QueryPerformanceCounter();
                                long dtEnd;
                                System.DateTime endDateTime=System.DateTime.UtcNow;

                                try
                                {
                                    tb.Run(RUN_TYPE.STRESS);
                                    job.Results.Pass();
                                }
                                catch (DidNotExecuteException)
                                {
                                    job.Results.Skip();
                                }
                                catch (System.Exception e)
                                {
                                    job.Results.FailTrace(startDateTime, endDateTime, e);
                                    CoreGlobal.RO.Error(job.Name + " failed" + (e == null ? "." : ":\n" + e.ToString()));
                                }
                                finally
                                {
                                    dtEnd=Timing.QueryPerformanceCounter();
                                    job.Results.EndInProgress();
                                    float elapsedTime=(float)Timing.CalculatePerformanceDelta(dtStart, dtEnd);
                                    job.Results.CountLatencyMeasure(elapsedTime);
                                }
                            }
                        }
                    }
                    finally
                    {
                        job.Results.SubtractThread();
                    }

                    //move us from the active to the idle list
                    lock (activeThreads)
                    {
                        activeThreads.Remove(worker.node);
                    }

                    worker.job=null;

                    lock (idleThreads)
                    {
                        worker.node=idleThreads.AddFirst(worker);
                    }

                    //time to nap
                    if (!running) break;
                    worker.are.WaitOne();
                }
            }
            finally
            {
                //remove us from any list we belong to
                if (worker!=null && worker.node!=null && worker.node.List!=null)
                {
                    lock (worker.node.List)
                    {
                        worker.node.List.Remove(worker.node);
                    }
                }
            }
        }

        /// <summary>
        /// The callback used by async tests to report success or failure.
        /// </summary>
        /// <param name="state">The state object that was passed to Begin.</param>
        /// <param name="result">The result of running the test.</param>
        /// <param name="exc">The exception, if any, that occured during the asynchronous portions of the test.</param>
        /// <param name="startTime">Time the test started (from QueryPerformanceCounter).</param>
        private void TestCallback (object state, System.Exception exc, long startTime)
        {
            float elapsedTime=(float)Timing.CalculatePerformanceDelta(startTime, Timing.QueryPerformanceCounter());

            StressJob job = (StressJob) state;

            job.Results.EndInProgress();
            job.Results.CountLatencyMeasure(elapsedTime);

            // handle the results of the run
            if (exc==null)
            {
                job.Results.Pass();
            }
            else if (exc is DidNotExecuteException)
            {
                job.Results.Skip();
            }
            else
            {
                job.Results.Fail();
                CoreGlobal.RO.Error(job.Name + " failed" + (exc == null ? "." : ": " + exc));
            }
        }

        //clears out thread lists
        void WipeThreadLists()
        {
            lock (activeThreads)
            {
                lock (idleThreads)
                {
                    while (activeThreads.Count>0)
                    {
                        if (activeThreads.First!=null)
                        {
                            activeThreads.First.Value.node=null;
                            DestroyWorker(activeThreads.First.Value);
                        }
                        else
                        {
                            CoreGlobal.RO.Warn("Scheduler anomaly: activeThreads list has a null entry.");
                        }
                        activeThreads.RemoveFirst();
                    }

                    while (idleThreads.Count>0)
                    {
                        if (idleThreads.First!=null)
                        {
                            idleThreads.First.Value.node=null;
                            DestroyWorker(idleThreads.First.Value);
                        }
                        else
                        {
                            CoreGlobal.RO.Warn("Scheduler anomaly: idleThreads list has a null entry.");
                        }
                        idleThreads.RemoveFirst();
                    }
                }
            }

            totalWorkersCount=0;
        }

        //Destroys a worker thread
        void DestroyWorker(TPSWorker w)
        {
            if (w.are!=null)
            {
                w.are.Set();
                if (w.thread!=null && !running) System.Threading.Thread.Sleep(1); //that might have been enough to end them.. give them a little chance.
            }

            if (w.thread!=null)
            {
                w.thread.Abort();
            }

            //clear contents to help out the evil garbage collector
            w.thread=null;
            w.are=null;
            w.node=null;
            w.job=null;
        }

        //Used to sort stress jobs
        public static int SortStressJobsByTriggerTime(StressJob x, StressJob y)
        {
            if (x.TriggerTimeLeft<y.TriggerTimeLeft) return -1;
            else if (x.TriggerTimeLeft>y.TriggerTimeLeft) return 1;
            else
            {
                //this breaks C#'s sorter... grr
                //if they are the same, randomly choose a direction, to help mix them up more
                //if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<50) return -1;
                //else return 1;
                return 0;
            }
        }

        // -- private members

        //
        protected StressSettingsTPS _settings;
        protected virtual StressSettingsTPS Settings
        {
            get { return _settings; }
            set
            {
                _settings = value;
                if (control != null)
                {
                    control.Settings = _settings;
                }
            }
        }

        protected StressJobList jobList;

        protected object control_lock = new object();
        protected StressSchedulerTPSControl control = null;

        System.DateTime lastOutOfThreadsWarnTime=System.DateTime.UtcNow;
        System.DateTime lastOutOfFastThreadsWarnTime=System.DateTime.UtcNow;
        System.DateTime lastOutOfCPUWarnTime=System.DateTime.UtcNow;

        //switch to cause us to stop running
        volatile protected bool running;

        //list of threads
        class TPSWorker
        {
            public long startTime;
            public System.Threading.Thread thread;
            public volatile StressJob job;
            public uint count; //number of times the worker should execute this job

            public LinkedListNode<TPSWorker> node; //node in the list that I'm currently in

            public System.Threading.AutoResetEvent are=new System.Threading.AutoResetEvent(true);
        }

        LinkedList<TPSWorker> activeThreads=new LinkedList<TPSWorker>(); //running threads
        LinkedList<TPSWorker> idleThreads=new LinkedList<TPSWorker>(); //idle threads
        volatile int totalWorkersCount=0;

        public int ActiveThreads
        {
            get
            {
                return activeThreads.Count;
            }
        }

        //maximum lag time for test case spawning
        public const float MaxLagTime=0.5f;
    }
}
