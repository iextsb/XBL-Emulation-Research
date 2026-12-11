// VxFastThreadPool.cs
//
// Copyright (c) 2010 Microsoft Corporation. All Rights Reserved.
//
// A fast, low-overhead thread pool for all your needs. Spins up threads faster than 
// .Net's ThreadPool class. Uses no locks. Minimizes context switches if you are willing 
// to tolerate some latency. Queue size can be capped. Your callback method is expected to 
// catch all exceptions.
// 
// Author: mattchil (original FastThreadPool)
// Author: kgoodier 7/2010 (adapted from the new XCache FastThreadPool)
//

using System;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;

using xonline.common.mgmt;

namespace xonline.common.service
{

    public interface IThreadPool
    {
        bool QueueUserWorkItem(WaitCallback callback, object o);
    }

    public class DotNetThreadPool : IThreadPool
    {
        public static DotNetThreadPool Default = new DotNetThreadPool();

        public bool QueueUserWorkItem(WaitCallback callback, object o)
        {
            return ThreadPool.QueueUserWorkItem(callback, o);
        }
    }

    public class FastThreadPool : IThreadPool
    {
        public FastThreadPool(string instanceName, int poolSize, ThreadPriority priority)
            : this(instanceName, poolSize, poolSize, priority, 0, 0)
        {
        }

        public FastThreadPool(string instanceName, int poolSize, int maxPoolSize, ThreadPriority priority)
            : this (instanceName, poolSize, maxPoolSize, priority, 0, 0)
        {
        }

        public FastThreadPool(string instanceName, int poolSize, int maxPoolSize, ThreadPriority priority, int maxLatencyMs, int maxWorkItemQueueSize)
        {
            // Note: set maxLatencyMs to 0 to disable this feature, and return to "enqueue 
            // item and wake up a thread" model. set maxWorkItemQueueSize to 0 (or maxint) 
            // to allow unbounded growth.

            _counters = FastThreadPoolCounters.Total[instanceName];
            _queueWorkItems = new LockFreeQueue<WorkItem>();
            _event = new AutoResetEvent(false);
            _fAlive = true;
            _priority = priority;

            _numWaitingThreads = 0;
            _numAwakenings = 0;
            _numItemsProcessed = 0;

            // Use properties for setting these things
            MaxThreadCount = maxPoolSize;

            // This will create the threads
            _listThreads = new List<XboxLiveThread>(poolSize);
            ThreadCount = poolSize;

            // This will apply some safety checks
            MaxQueueCount = maxWorkItemQueueSize;

            // This will configure the timer as well
            MaxLatencyMs = maxLatencyMs;
        }

        // 
        // Read/write properties
        //

        public int MaxThreadCount
        {
            get { return _maxPoolSize; }
            set { _maxPoolSize = value; }
        }

        public int ThreadCount
        {
            get 
            { 
                return _listThreads.Count; 
            }
            set 
            {
                // Can't shrink, sorry.
                Grow(value - _listThreads.Count);
            }
        }

        public int MaxLatencyMs
        {
            get 
            { 
                return _maxLatencyMs; 
            }
            set 
            { 
                _maxLatencyMs = value; 
                ConfigureTimer();
            }
        }

        public int MaxQueueCount
        {
            get 
            { 
                return _maxWorkItemQueueSize; 
            }
            set 
            { 
                _maxWorkItemQueueSize = value > 0 ? value : int.MaxValue;
            }
        }

        //
        // Read-only properties
        //

        public int QueueCount
        {
            get { return _queueWorkItems.Count; }
        }

        public int ThreadsWaiting
        {
            get { return _numWaitingThreads; }
        }

        public long NumberOfAwakenings
        {
            get { return _numAwakenings; }
        }

        public long NumberOfItemsProcessed
        {
            get { return _numItemsProcessed; }
        }

        //
        // Public methods
        //

        public bool Grow(int threadCount)
        {
            for (int i = 0; i < threadCount; i++)
            {
                if (!AddThread())
                {
                    return false;
                }
            }
            return true;
        }

        public void Shutdown()
        {
            _fAlive = false;

            for (int iThread = 0; iThread < _listThreads.Count; iThread++)
            {
                _event.Set();
            }
            
            for (int iThread = 0; iThread < _listThreads.Count; iThread++)
            {
                _listThreads[iThread].Interrupt(); // not perfect, Abort() may be better (but meaner)
                _listThreads[iThread].Join();
            }
        }
        
        public bool QueueUserWorkItem(WaitCallback callback, object o)
        {
            if (_queueWorkItems.Count >= _maxWorkItemQueueSize)
            {
                return false;
            }

            WorkItem workItem = new WorkItem(callback, o);

            _queueWorkItems.Enqueue(workItem);
            _counters.QueueLength.Increment();
            if (_maxLatencyMs <= 0)
            {
                _event.Set();
            }
            
            return true;
        }

        // 
        // Private methods
        //

        private void ConfigureTimer()
        {
            if (_maxLatencyMs > 0)
            {
                // Start or change timer
                if (_freshnessTimer == null)
                {
                    _freshnessTimer = new Timer(
                        new TimerCallback(FreshnessCallback),
                        null,
                        _maxLatencyMs,
                        _maxLatencyMs);
                }
                else
                {
                    _freshnessTimer.Change(_maxLatencyMs, _maxLatencyMs);
                }
            }
            else
            {
                // Stop timer
                if (_freshnessTimer != null)
                {
                    _freshnessTimer.Dispose();
                    _freshnessTimer = null;
                }
            }
        }

        private void FreshnessCallback(object state)
        {
            try
            {
                if (_queueWorkItems.Count > 0)
                {
                    _event.Set();
                }
            }
            catch (Exception)
            {
                // Really shouldn't fail, but just in case we don't want this to go
                // unhandled.
            }
        }

        private bool AddThread()
        {
            if (_listThreads.Count >= _maxPoolSize)
            {
                return false;
            }

            XboxLiveThread thread;
            thread = new XboxLiveThread(new ThreadStart(ThreadProc));
            thread.Priority = _priority;
            thread.Start();
            _listThreads.Add(thread);
            return true;
        }


        private class WorkItem
        {
            public WorkItem(WaitCallback callback, object o)
            {
                _callback = callback;
                _o = o;
                _elapsed = new XomRequestTimeElapsed();
            }
            
            public WaitCallback _callback;
            public object _o;
            public XomRequestTimeElapsed _elapsed;
        }
        
        private void ThreadProc()
        {
            while (_fAlive)
            {
                try
                {
                    WorkItem item = null;
                    long processCount = 0;

                    _counters.ThreadsActive.Increment();
                    while (_queueWorkItems.TryDequeue(out item))
                    {
                        processCount++;

                        _counters.QueueLength.Decrement();
                        _counters.WaitTimeAvg.IncrementBy(item._elapsed.MillisecondsElapsed);
                        _counters.WaitTimeAvgBase.Increment();
                        try
                        {
                            item._callback(item._o);
                        }
                        catch (Exception)
                        {
                            // this should never happen.  the callback is expected to catch 
                            // all exceptions.  we're going to swallow it to avoid xmgmt and 
                            // events.
                        }
                        _counters.CompletionRate.Increment();
                    }

                    Interlocked.Increment(ref _numAwakenings);
                    Interlocked.Add(ref _numItemsProcessed, processCount);

                    // nothing on the queue.  go to sleep.
                    Interlocked.Increment(ref _numWaitingThreads);
                    _counters.ThreadsActive.Decrement();
                    _counters.ThreadsIdle.Increment();
                    try
                    {
                        _event.WaitOne();
                    }
                    catch (Exception e)
                    {
                        if (!(e is ThreadInterruptedException))
                        {
                            Xom.NtEvent(XEvent.Id.THREADPOOL_THREAD_EXCEPTION, e, "FastThreadPool::ThreadProc() threw an exception.");
                        }
                    }
                    finally
                    {
                        _counters.ThreadsIdle.Decrement();
                        Interlocked.Decrement(ref _numWaitingThreads);
                    }
                }
                catch (ThreadAbortException)
                {
                }
                catch (ThreadInterruptedException)
                {
                }
                // We use XboxLiveThreads, which will catch and log unhandled exceptions.  Let 
                // it go so we don't have to have an event defined here or take an xmgmt 
                // dependency.
            }
        }

        private List<XboxLiveThread> _listThreads;
        private LockFreeQueue<WorkItem> _queueWorkItems;
        private AutoResetEvent _event;
        private int _maxPoolSize;
        private int _maxLatencyMs;
        private  ThreadPriority _priority;
        private int _maxWorkItemQueueSize;
        private bool _fAlive;
        private Timer _freshnessTimer;
        private FastThreadPoolCounters _counters;

        private int _numWaitingThreads;
        private long _numAwakenings;
        private long _numItemsProcessed;
    }

    [XomPerformanceCounterCategoryAttr( "FastThreadPool", "XBox Live Thread Pool" )]
    public class FastThreadPoolCounters : XomPerformanceCounterCategory
    {
        public FastThreadPoolCounters() : base(true)
        {
        }
        
        public virtual FastThreadPoolCounters this[string instanceName]
        {
            get
            {
                return (FastThreadPoolCounters) GetInstance(instanceName);
            }
        }

        static public FastThreadPoolCounters Total = new FastThreadPoolCounters();
        
        [XomPerformanceCounterAttr(
            "Completion Rate", 
            "Total number of all contexts per second processed by the threadpool.", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter CompletionRate;

        [XomPerformanceCounterAttr(
            "Threads Active", 
            "Total number of threads in use.", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter ThreadsActive;
        
        [XomPerformanceCounterAttr(
            "Threads Idle", 
            "Total number of threads idle.", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter ThreadsIdle;

        [XomPerformanceCounterAttr(
            "Queue Length", 
            "Total number of work items waiting to be started.", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter QueueLength;

        [XomPerformanceCounterAttr(
            "Context Wait Time (ms)", 
            "Average time (in milliseconds) a context waits to be processed.", 
             PerformanceCounterType.AverageCount64)]
        public PerformanceCounter WaitTimeAvg;
        
        [XomPerformanceCounterAttr(
            "Average Wait Time Base", 
            "Average time (in milliseconds) a context waits to be processed.", 
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter WaitTimeAvgBase;

    }    

}

