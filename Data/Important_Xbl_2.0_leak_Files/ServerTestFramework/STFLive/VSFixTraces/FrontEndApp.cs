using System;
using System.Web;
using System.Reflection;
using System.Diagnostics;

using STF.common.config;
using STF.common.mgmt;

namespace STF.common.service 
{
    public class FrontEndApp : FrontEndAppInternal
    {
        public FrontEndApp() : this(true)
        {
        }

        public FrontEndApp(bool fPerApiCounters) : base(fPerApiCounters)
        {
            // Don't forget this, else FrontEndAppInternal will throw exceptions
            FrontEndAppInternal.FrontEndAppCounters = XrlPerfCounters.Counters;
        }

        public override void Application_Start(object sender, EventArgs e)
        {
            // This one line must run in assembly of the application
            // and must be  "included"  instead  of  linked  against

            Config.Assembly = Assembly.GetExecutingAssembly();
            base.Application_Start(sender, e);
	}
    }

    [XomComponentPerformanceCounterCategoryAttr( "XRL" , "Xbox Live Common Per-XRL Counters" )]
    public class XrlPerfCounters : XomPerformanceCounterCategory, IFrontEndAppCounters
    {
        public IFrontEndAppCounters this[string xrl]
        {
            get
            {
                return (XrlPerfCounters) GetInstance(xrl);
            }
        }

        static public XrlPerfCounters Counters = new XrlPerfCounters();

        [XomPerformanceCounterAttr(
             "Requests, Total",
             "Total number of requests",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter _TotalRequests;

        public PerformanceCounter TotalRequests { get { return _TotalRequests; } }

        [XomPerformanceCounterAttr(
             "Requests, In Progress",
             "Number of requests in progress",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter _RequestsInProgress;
        
        public PerformanceCounter RequestsInProgress { get { return _RequestsInProgress; } }

        [XomPerformanceCounterAttr(
             "Requests, Per Sec",
             "Number of requests completed per second",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter _RequestsPerSec;
        
        public PerformanceCounter RequestsPerSec { get { return _RequestsPerSec; } }

        [XomPerformanceCounterAttr(
             "Requests, Avg. Execution Time (in ms)",
             "Average request execution time in the current AppDomain (in ms)",
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter _AverageExecutionTime;

        public PerformanceCounter AverageExecutionTime { get { return _AverageExecutionTime; } }

        [XomPerformanceCounterAttr(
             "Requests, Avg. Execution Time Base",
             "Base for the average request execution time in the current AppDomain",
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter _AverageExecutionTimeBase;

        public PerformanceCounter AverageExecutionTimeBase { get { return _AverageExecutionTimeBase; } }

        [XomPerformanceCounterAttr(
             "Failures, Per Sec",
             "Number of failures per second",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter _FailuresPerSecond;

        public PerformanceCounter FailuresPerSecond { get { return _FailuresPerSecond; } }

        [XomPerformanceCounterAttr(
             "Failures, Total",
             "Total number of failures",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter _FailuresTotal;

        public PerformanceCounter FailuresTotal { get { return _FailuresTotal; } }

        [XomPerformanceCounterAttr(
             "Failures, Percentage",
             "Request failure percentage",
             PerformanceCounterType.SampleFraction)]
        public PerformanceCounter _FailuresPercentage;

        public PerformanceCounter FailuresPercentage { get { return _FailuresPercentage; } }

        [XomPerformanceCounterAttr(
             "Failures, Percentage Base",
             "Base for the prequest failure percentage",
             PerformanceCounterType.SampleBase)]
        public PerformanceCounter _FailuresPercentageBase;

        public PerformanceCounter FailuresPercentageBase { get { return _FailuresPercentageBase; } }

    }
}
