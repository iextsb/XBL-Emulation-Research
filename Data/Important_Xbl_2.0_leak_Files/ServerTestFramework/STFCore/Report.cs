using System;
using System.Text;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

using ServerTestFramework.Utilities;

#pragma warning disable 420 //CS0420: a reference to a volatile field will not be treated as volatile

namespace ServerTestFramework
{
    public class Report : InfiniteLifetimeMarshalByRefObject
    {
        /// <summary>
        /// Bit flags used for specifying the logging level of a report.
        /// </summary>
        public const uint DEBUG     = 0x1;
        public const uint INFO      = 0x2;
        public const uint WARN      = 0x4;
        public const uint ERROR     = 0x8;
        public const uint FATAL     = 0x10;
        public const uint SUCCESS   = 0x20;

        public const uint FILTER_ALL = DEBUG | INFO | WARN | ERROR | FATAL | SUCCESS;

        /// <summary>
        /// Interfaced needed to a log message sink.
        /// </summary>
        public interface Destination
        {
            void Log(uint level, string path, string message, string testName, System.DateTime date);
        }

        /// <summary>
        /// Interfaced to log many lines at once.  This interface is optional.
        /// </summary>
        public interface BulkDestination: Destination
        {
            void LogBulk(LinkedList<ReportLine> lines);
        }

        /// <summary>
        /// A single line stored from the report output
        /// </summary>
        [Serializable]
        public class ReportLine
        {
            public System.DateTime Date;
            public uint Level;
            public string Path;
            public string Message;
            public string TestName;

            public ReportLine()
            {
            }
            public ReportLine(uint level, string path, string message, string testName, System.DateTime date)
            {
                Date=date;
                Level=level;
                Path=path;
                Message=message;
                TestName=testName;
            }
        }

        /// <summary>
        /// This controls the prefix format of log lines.
        /// Example: "[%level%] [%date%] [%path%] "
        /// </summary>
        public static string GlobalCustomPrefixFormat
        {
            get { return customPrefixFormat; }
            set
            {
                customPrefixFormat=value;
                RecomputeCachedFormat();
            }
        }

        /// <summary>
        /// This controls the format of the date used in loglines, using the standard .NET date format specifiers.  Specifying null will use the system default.
        /// Example: "yyyy'-'M'-'d' 'H':'mm':'ss"
        /// </summary>
        public static string GlobalCustomPrefixDateFormat
        {
            get { return customPrefixDateFormat; }
            set
            {
                customPrefixDateFormat=value;
            }
        }

        //logline format data
        private static string customPrefixFormat="[%level% %date% %path%] ";
        private static string customPrefixDateFormat=null;
        private static string customFormatCached=null;
        private static bool customFormatConainsLevelPrefix=false;

        //converts the original format to a version usable by string.Format() in FormatLogLine().
        private static void RecomputeCachedFormat()
        {
            customFormatCached=customPrefixFormat.Replace("%level%", "{0}").Replace("%date%", "{1}").Replace("%path%", "{2}")+"{3}";
            customFormatConainsLevelPrefix=customPrefixFormat.Contains("%level%");
        }

        // create the root report
        static Report   _Root = new Report();

        Report          _Parent;
        string          _Name;
        LinkedList<Destination> _Destinations = new LinkedList<Destination>();
        object          _DestLock = new object();
        uint            _Filter;

        bool            _QueueToThread = false;
        bool            _QueueThreadEnd = false;
        object          _QueueLock = new object();
        LinkedList<ReportLine> _QueuedLines;
        AutoResetEvent  _QueueThreadBlocker;
        AutoResetEvent  _QueueThreadFinished;
        Thread          _QueueThread;
        volatile int    _QueueDataProcessing = 0;
        volatile int    _LogInProgress = 0;

        LinkedList<Thread> _AdderThreads=null; //threads currently waiting to add data
        object _AdderThreadsLock=null;
        AutoResetEvent _WaitYourTurn=null;

        public string Name
        {
            get {return _Name;}
        }

        public uint Filter
        {
            get {return _Filter;}
        }

        /// <summary>
        /// Get the global root reporting destination.
        /// </summary>
        public static Report GetRoot()
        {
            return _Root;
        }

        // Default constructor only to be called by the static initializer to create the root.
        protected Report()
        {
            _Parent = null;
            _Name = "";
            _Filter = FILTER_ALL;

            //the root queues things for a thread to process
            _QueueToThread = true;
            _QueuedLines = new LinkedList<ReportLine>();
            _QueueThreadBlocker = new AutoResetEvent(true);
            _QueueThreadFinished = new AutoResetEvent(true);
            _WaitYourTurn = new AutoResetEvent(true);
            _AdderThreads = new LinkedList<Thread>(); //only the root maintains a queue
            _AdderThreadsLock=new object();
            _QueueThread=ThreadMaker.CreateThread(LogThreadProc);
            _QueueThread.IsBackground=true;
            _QueueThread.Start();
        }

        /// <summary>
        /// Create a new report that inherits it's properties (minus filter) from
        /// a parent report. Name must be specified for every report seperately.
        /// </summary>
        /// <param name="parent">Report to inherit properties from</param>
        public Report(Report parent, string Name)
        {
            _Parent = parent;
            _Filter = FILTER_ALL;
            _Name = Name;
        }

        /// <summary>
        /// Create a new default style report with a given name and unspecified
        /// category. This report will automatically be attached to the root 
        /// reporting object.
        /// </summary>
        /// <param name="Name">Name of this report.</param>
        public Report(string Name)
        {
            _Parent = Report.GetRoot();
            _Filter = FILTER_ALL;
            _Name = Name;
        }

        /// <summary>
        /// Add a new reporting destination to the internal list of reporters.
        /// </summary>
        /// <param name="dest">Class conforming to abstract protocol Destination</param>
        public void AddReportDestination(Destination dest)
        {
            lock (_DestLock)
            {
                _Destinations.AddLast(dest);
            }
        }

        /// <summary>
        /// Removeo a new reporting destination by reference.
        /// </summary>
        /// <param name="dest">Class conforming to abstract protocol Destination</param>
        public void RemoveReportDestination(Destination dest)
        {
            lock (_DestLock)
            {
                _Destinations.Remove(dest);
            }
        }

        /// <summary>
        /// Returns true if this object contains a reference to a specific reporting destination 
        /// </summary>
        /// <param name="dest">Class conforming to abstract protocol Destination</param>
        public bool ContainsReportDestination(Destination dest)
        {
            if (dest == null)
                return false;

            lock (_DestLock)
            {
                return _Destinations.Contains(dest);
            }
        }

        /// <summary>
        /// Remove all reporting destinations.
        /// </summary>
        public void ResetDestinations()
        {
            lock (_DestLock)
            {
                _Destinations.Clear();
            }
        }

        /// <summary>
        /// Change the level of reporting that will be written.
        /// </summary>
        /// <param name="filter">Log level bitflags</param>
        public void SetLevelFilter(uint filter)
        {
            _Filter = filter;
        }

        /// <summary>
        /// Shortcut to enable only a specific set of filters
        /// </summary>
        /// <param name="filter">Log level bitflags</param>
        public void EnableFilter(uint filter)
        {
            _Filter |= filter;
        }

        /// <summary>
        /// Shortcut to disable only a specific set of filters
        /// </summary>
        /// <param name="filter">Log level bitflags</param>
        public void DisableFilter(uint filter)
        {
            _Filter &= ~filter;
        }

        //
        void Log(uint level, string name, string message, System.DateTime date)
        {
            //we may need to just discard it
            if ((((uint)level&_Filter)==0) || (_Destinations.Count==0 && _Parent==null))
            {
                return;
            }

            try
            {
                System.Threading.Interlocked.Increment(ref _LogInProgress);
                System.Threading.Interlocked.Increment(ref _QueueDataProcessing);

                //fill in the automatic values
                if (date==System.DateTime.MinValue)
                {
                    date=System.DateTime.Now;
                }

                string testName;
                ThreadTracker.GetTest(out testName);
                Thread currentThread=Thread.CurrentThread;

                //we may be able te queue it to a thread and be done with it
                if (_QueueToThread)
                {
                    //put me in line to add my data
                    bool isMyTurn=false;
                    string unexpectedError=null;
                    try
                    {
                        lock (_AdderThreadsLock)
                        {
                            _AdderThreads.AddLast(currentThread);
                            if (_AdderThreads.First.Value==currentThread)
                            {
                                isMyTurn=true;
                            }
                        }

                        //do the add work
                        while (true)
                        {
                            if (isMyTurn)
                            {
                                lock (_QueueLock)
                                {
                                    if (_QueuedLines.Count>250) //if there's already 250 queued, wait for the thread to catch up
                                    {
                                        _QueueThreadBlocker.Set();
                                    }
                                    else //there's room in the queue, so add it
                                    {
                                        _QueuedLines.AddLast(new ReportLine(level, name, message, testName, date));
                                        if (unexpectedError!=null)
                                        {
                                            _QueuedLines.AddLast(new ReportLine(ERROR,"*Report Internal*", unexpectedError, "_", System.DateTime.Now));
                                        }
                                        break;
                                    }
                                }

                                _QueueThreadFinished.WaitOne();
                            }
                            else
                            {
                                lock (_AdderThreadsLock)
                                {
                                    if (_AdderThreads.First.Value==currentThread)
                                    {
                                        isMyTurn=true;
                                    }

                                    if (!_AdderThreads.First.Value.IsAlive)
                                    {
                                        unexpectedError="First thread in the waiting adder queue is not alive.  This should never happen.  Removing it.";
                                        _AdderThreads.RemoveFirst();
                                    }
                                }

                                if (!isMyTurn)
                                {
                                    _WaitYourTurn.WaitOne(new System.TimeSpan(0,0,0,0,5), false);
                                }
                            }
                        }
                    }
                    finally
                    {
                        //next in queue can go now
                        lock (_AdderThreadsLock)
                        {
                            if (_AdderThreads.Count>0)
                            {
                                if (_AdderThreads.First.Value==currentThread)
                                {
                                    _AdderThreads.RemoveFirst();
                                }
                            }
                        }
                        _WaitYourTurn.Set();
                    }

                    //poke the worker
                    _Root._QueueThread.IsBackground=false;
                    _QueueThreadBlocker.Set();
                }
                else
                {
                    //it wasn't queue'd, so we need to handle the line normally
                    if (_Destinations.Count>0)
                    {
                        lock (_DestLock)
                        {
                            foreach (Destination dest in _Destinations)
                            {
                                DoSingleLog(level, Name, message, testName, date, dest);
                            }
                        }
                    }
                }

                //send to parent
                if(_Parent!=null)
                {
                    _Parent.Log(level, name, message, date);
                }
            }
            finally
            {
                System.Threading.Interlocked.Decrement(ref _LogInProgress);
            }
        }

        //handle processing a single line for a single destination
        private void DoSingleLog(uint level, string path, string message, string testName, DateTime date, Destination dest)
        {
            try
            {
                dest.Log(level, path, message, testName, date);
            }
            catch (Exception e)
            {
                string errmsg="Error logging to Report destination "+dest.GetType().ToString()+": "+e;

                //log an error to any debugger, since we can't send a line to the report and recurse on the problem till we blow up
                System.Diagnostics.Debugger.Log(0, "ReportError", errmsg);
            }
        }

        //handle processing a bulk of logs for the Root object
        private void DoBulkLog(LinkedList<ReportLine> lines, BulkDestination dest)
        {
            try
            {
                dest.LogBulk(lines);
            }
            catch (Exception e)
            {
                string errmsg="Error logging to Report bulk destination "+dest.GetType().ToString()+": "+e;

                //log an error to any debugger, since we can't send a line to the report and recurse on the problem till we blow up
                System.Diagnostics.Debugger.Log(0, "ReportError", errmsg);
            }
        }

        //
        public void LogThreadProc()
        {
            LinkedList<ReportLine> localLines=new LinkedList<ReportLine>();

            while (!_QueueThreadEnd)
            {
                _Root._QueueThread.IsBackground=false;
                System.Threading.Interlocked.Increment(ref _QueueDataProcessing);

                //swap our buffer with the main buffer
                lock (_QueueLock)
                {
                    LinkedList<ReportLine> temp=_QueuedLines;
                    _QueuedLines=localLines;
                    localLines=temp;
                }

                //copy the dest list to a local list so we don't have to lock on the list
                //also sort them into bulk destinations and single destinations
                LinkedList<Destination> singleDests=new LinkedList<Destination>();
                LinkedList<BulkDestination> bulkDests=new LinkedList<BulkDestination>();
                lock (_DestLock)
                {
                    foreach(Destination dest in _Destinations)
                    {
                        if (dest is BulkDestination)
                        {
                            bulkDests.AddLast((BulkDestination)dest);
                        }
                        else
                        {
                            singleDests.AddLast(dest);
                        }
                    }
                }

                //process the lines for single targets
                foreach (ReportLine line in localLines)
                {
                    foreach (Destination dest in singleDests)
                    {
                        DoSingleLog(line.Level, line.Path, line.Message, line.TestName, line.Date, dest);
                    }
                }

                //process the lines for bulk targets
                foreach (BulkDestination bdest in bulkDests)
                {
                    DoBulkLog(localLines, bdest);
                }

                localLines.Clear();

                //delay a moment so we don't totally slam targets that do things like steal/lockout the gui thread to do output
                System.Threading.Thread.Sleep(50);

                //go back to sleep
                _QueueThreadFinished.Set();
                _WaitYourTurn.Set();

                lock (_QueueLock)
                {
                    //more could have been added as I did work
                    if (_QueuedLines.Count>0)
                    {
                        continue;
                    }
                    else
                    {
                        _Root._QueueThread.IsBackground=true;
                    }
                }

                _QueueDataProcessing=0;
                _QueueThreadBlocker.WaitOne();
                _QueueThreadBlocker.Reset();
            }
        }

        /// <summary>
        /// Log a message at debug priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Debug(string message)
        {
            Log(DEBUG, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at debug priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Debug(string format, params object[] args)
        {
            Log(DEBUG, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at info priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Info(string message)
        {
            Log(INFO, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at info priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Info(string format, params object[] args)
        {
            Log(INFO, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at warning priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Warn(string message)
        {
            Log(WARN, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at warning priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Warn(string format, params object[] args)
        {
            Log(WARN, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at error priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Error(string message)
        {
            Log(ERROR, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at error priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Error(string format, params object[] args)
        {
            Log(ERROR, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at fatal priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Fatal(string message)
        {
            Log(FATAL, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at fatal priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Fatal(string format, params object[] args)
        {
            Log(FATAL, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// Log a message at success priority.
        /// </summary>
        /// <param name="message">String to send to logs.</param>
        public void Success(string message)
        {
            Log(SUCCESS, _Name, message, System.DateTime.MinValue);
        }

        /// <summary>
        /// Log a message at success priority.
        /// </summary>
        /// <param name="format">Format string applied to objets.</param>
        /// <param name="arguments">Object paramaters to use in format string.</param>
        public void Success(string format, params object[] args)
        {
            Log(SUCCESS, _Name, String.Format(format, args), System.DateTime.MinValue);
        }

        /// <summary>
        /// Formats and timestamps a log line nicely.
        /// </summary>
        public static string FormatLogLine(uint level, string path, string message)
        {
            return FormatLogLine(DateTime.MinValue, level, path, message);
        }
        public static string FormatLogLine(System.DateTime date, uint level, string path, string message)
        {
            if (path==null)
            {
                path="";
            }

            if (message==null)
            {
                message="";
            }

            //build the cached the formater if needed
            if (customFormatCached==null)
            {
                RecomputeCachedFormat();
            }

            //get the level name, if used
            string levelName="";
            if (customFormatConainsLevelPrefix)
            {
                switch(level)
                {
                    case Report.DEBUG:
                        levelName="DBG";
                        break;
                    case Report.INFO:
                        levelName="INF";
                        break;
                    case Report.WARN:
                        levelName="WRN";
                        break;
                    case Report.ERROR:
                        levelName="ERR";
                        break;
                    case Report.FATAL:
                        levelName="FTL";
                        break;
                    case Report.SUCCESS:
                        levelName="SUC";
                        break;
                    default:
                        levelName="???";
                        break;
                }
            }

            //get a string for the date
            string dateString="";
            if (date!=System.DateTime.MinValue)
            {
                if (customPrefixDateFormat==null) //use system default
                {
                    dateString=date.ToString();
                }
                else //custom format
                {
                    dateString=date.ToString(customPrefixDateFormat);
                }
            }

            //format the whole logline.  the cached format uses: 0=level, 1=date, 2=path, 3=message
            string logLine=string.Format(customFormatCached, levelName,  dateString, path, message);
            return logLine;
        }

        /// <summary> Blocks until all loglines currently queued up have been processed. </summary>
        public void BlockUntilQueuedLinesAreProcessed()
        {
            if (this!=GetRoot())
            {
                GetRoot().BlockUntilQueuedLinesAreProcessed();
            }
            else
            {
                const int DeadlockBreakSeconds=10;
                System.DateTime startWaitTime=System.DateTime.UtcNow;

                do
                {
                    if (System.DateTime.UtcNow-startWaitTime>new System.TimeSpan(0, 0, DeadlockBreakSeconds))
                    {
                        CoreGlobal.RO.Warn("BlockUntilQueuedLinesAreProcessed: Still blocked after "+DeadlockBreakSeconds+" seconds, possibly deadlocked.  Aborting block.  A processing count may be wrong, this is unexpected.");
                        break;
                    }

                    _QueueThreadBlocker.Set();
                    WaitHandle.WaitAny(new WaitHandle[]{_QueueThreadFinished, _QueueThreadBlocker}, new System.TimeSpan(0, 0, 0, 0, 50), false);
                } while (_QueueDataProcessing!=0 || _LogInProgress!=0);
            }
        }
    }
}
