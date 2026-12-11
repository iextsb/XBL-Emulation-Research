/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * LiveInfo FD Service
 *
 * PerfCounters.cs
 *
 * Implementation of PerfCounters for LiveInfo FD Service
 *
 */

using System.Diagnostics;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.liveinfo.fd
{
    [XomPerformanceCounterCategoryAttr( "LiveInfo FD", "Xbox Live LiveInfo Service Performance Counters" )]
    public class LiveInfoCounters : XomPerformanceCounterCategory
    {
        static public LiveInfoCounters Counters = new LiveInfoCounters();

        public virtual LiveInfoCounters this[string instance]
        {
            get
            {
                return (LiveInfoCounters) GetInstance(instance);
            }
        }

        // Totals across all requests served by the gateway
        [XomPerformanceCounterAttr(
             "LoadFromNpdb: Total",
             "Total number of times reloaded from NPDB",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalLoadFromNpdb;

        [XomPerformanceCounterAttr(
             "LoadFromNpdb: Failed",
             "Failed number of times reloading from NPDB",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalFailedLoadFromNpdb;

        [XomPerformanceCounterAttr(
             "LoadFromNpdb: Succeeded",
             "Succeeded number of times reloading from NPDB",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter TotalSucceededLoadFromNpdb;

    }


} // namespace xonline.server.liveinfo.fd


