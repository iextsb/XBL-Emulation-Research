// 
// PerfCounters.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
// 
// Author: kgoodier 6/2007
//

using System.Diagnostics;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.activeauth.module
{
    [XomPerformanceCounterCategoryAttr( "ActiveAuth Module - Global", "Xbox Live Active Auth Module Performance Counters - Global counters" )]
    public class ModuleGlobalCounters : XomPerformanceCounterCategory
    {
        static public ModuleGlobalCounters Counters = new ModuleGlobalCounters();

        public virtual ModuleGlobalCounters this[string instance]
        {
            get
            {
                return (ModuleGlobalCounters) GetInstance(instance);
            }
        }

        [XomPerformanceCounterAttr(
             "Antidos: Active Clients", 
             "Number of current active clients contributing to the total requests in progress count",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ActiveClients;

        [XomPerformanceCounterAttr(
             "Antidos: Requests in Progress", 
             "Total requests in progress count",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ActiveRequests;

        [XomPerformanceCounterAttr(
             "Antidos: Average requests per active client", 
             "Average number of active requests per client, rounded down",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter AverageRequestsPerActiveClient;

        [XomPerformanceCounterAttr(
             "Antidos: Blocking Threshold Off", 
             "Threshold at which Blocking is disabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter BlockingThresholdOff;

        [XomPerformanceCounterAttr(
             "Antidos: Blocking Threshold On", 
             "Threshold at which Blocking is enabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter BlockingThresholdOn;

        [XomPerformanceCounterAttr(
             "Antidos: Current State", 
             "Current state of the RequestTracker. 0=Off, 1=Tracking, 2=Throttling, 3=Blocking",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter CurrentState;
        
        [XomPerformanceCounterAttr(
             "Antidos: Throttling Threshold Off", 
             "Threshold at which Throttling is disabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ThrottlingThresholdOff;

        [XomPerformanceCounterAttr(
             "Antidos: Throttling Threshold On", 
             "Threshold at which Throttling is enabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ThrottlingThresholdOn;

        [XomPerformanceCounterAttr(
             "Antidos: Tracking Threshold Off", 
             "Threshold at which Tracking is disabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter TrackingThresholdOff;

        [XomPerformanceCounterAttr(
             "Antidos: Tracking Threshold On", 
             "Threshold at which Tracking is enabled",
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter TrackingThresholdOn;


        [XomPerformanceCounterAttr(
             "Module: Total instances", 
             "Number of active instance of this Active Auth Module", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalInstances;

        [XomPerformanceCounterAttr(
             "Requests: Authenticated Per Sec", 
             "Number of authenticated (with Passport ticket) requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSecAuthenticated;
        
        [XomPerformanceCounterAttr(
             "Requests: Unauthenticated Per Sec", 
             "Number of unauthenticated (no Passport ticket) requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSecUnauthenticated;
        
        [XomPerformanceCounterAttr(
             "Requests: SSL Per Sec", 
             "Number of SSL requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSecSSL;

        [XomPerformanceCounterAttr(
             "Requests: Non-SSL Per Sec", 
             "Number of non-SSL requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSecNonSSL;
       


    } 

    [XomPerformanceCounterCategoryAttr( "ActiveAuth Module - Per-policy", "Xbox Live Active Auth Module Performance Counters - Per-policy counters", PerformanceCounterInstanceLifetime.Global)]
    public class ModulePerPolicyCounters : XomPerformanceCounterCategory
    {
        static public ModulePerPolicyCounters Counters = new ModulePerPolicyCounters();

        public virtual ModulePerPolicyCounters this[string instance]
        {
            get
            {
                return (ModulePerPolicyCounters) GetInstance(instance);
            }
        }

        [XomPerformanceCounterAttr(
             "Requests: In Progress", 
             "Number of requests currently in progress", 
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter RequestsInProgress;

        [XomPerformanceCounterAttr(
             "Requests: Total", 
             "Total number of requests", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalRequests;

        [XomPerformanceCounterAttr(
             "Requests: Total Blocked", 
             "Total number of requests that were blocked by the anti-dos system", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalBlockedRequests;

        [XomPerformanceCounterAttr(
             "Requests: Total Throttled", 
             "Total number of requests that were blocked by the per-api throttling system", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalThrottledRequests;

        [XomPerformanceCounterAttr(
             "Requests: Total Failed", 
             "Total number of requests that failed", 
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalFailedRequests;

        [XomPerformanceCounterAttr(
             "Requests: Blocked Per Sec", 
             "Number of total blocked (by anti-dos) requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter BlockedRequestsPerSec;

        [XomPerformanceCounterAttr(
             "Requests: Throttled Per Sec", 
             "Number of total blocked (by throttling) requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter ThrottledRequestsPerSec;

        [XomPerformanceCounterAttr(
             "Requests: Failed Per Sec", 
             "Number of total failed requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter FailedRequestsPerSec;

        [XomPerformanceCounterAttr(
             "Requests: Per Sec", 
             "Number of total requests completed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestsPerSec;


    }

    
}


