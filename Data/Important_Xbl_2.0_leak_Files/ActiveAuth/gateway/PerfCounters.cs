// 
// PerfCounters.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Gateway Service
// Xbox Online Service
// 
// Author: kgoodier 6/2007
//

using System.Diagnostics;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.activeauth.gateway
{
    [XomPerformanceCounterCategoryAttr( "ActiveAuth Gateway FD", "Xbox Active Auth Gateway Server Performance Counters - Global counters" )]
    public class GatewayGlobalCounters : XomPerformanceCounterCategory
    {
        static public GatewayGlobalCounters Counters = new GatewayGlobalCounters();

        public virtual GatewayGlobalCounters this[string instance]
        {
            get
            {
                return (GatewayGlobalCounters) GetInstance(instance);
            }
        }

        [XomPerformanceCounterAttr(
             "Bytes: Received Per Sec", 
             "Number of bytes received from the Internet per second", 
             PerformanceCounterType.RateOfCountsPerSecond64)]
        public PerformanceCounter BytesRecvPerSec;

        [XomPerformanceCounterAttr(
             "Bytes: Sent Per Sec", 
             "Number of bytes sent to the Internet per second", 
             PerformanceCounterType.RateOfCountsPerSecond64)]
        public PerformanceCounter BytesSentPerSec;

        // Totals across all requests served by the gateway
        [XomPerformanceCounterAttr(
             "Requests: Total", 
             "Total number of requests", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalRequests;

        [XomPerformanceCounterAttr(
             "Requests: In Progress", 
             "Number of requests in progress", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter RequestsInProgress;

        [XomPerformanceCounterAttr(
             "Requests: Per Sec", 
             "Number of requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSec;

        [XomPerformanceCounterAttr(
             "Requests: Avg. Execution Time", 
             "Average request execution time in milliseconds", 
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter AverageExecutionTime;

        [XomPerformanceCounterAttr(
             "Requests: Avg. Execution Time Base", 
             "Base for the average request excution time", 
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter AverageExecutionTimeBase;
    } 

    
} // namespace xonline.server.activeauth.gateway


