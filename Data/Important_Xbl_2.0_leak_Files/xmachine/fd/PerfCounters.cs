//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// PerfCtrs.cs
//
// Implementation of Performance Counters for XMachine FD
//
// Jan-09-2011 - Initial Revision
//

using System.Diagnostics;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.xmachine.fd
{
    //
    // Note that private\common\core\feapp.cs handles the standard
    // performance counters. These include:
    // * Execution Time
    // * Requests Totals
    // * Requests Per Second
    // * Failures Totals
    // * Failures Per Second
    // * Failure Percentage
    // 
    // So the above performance counters should not be repeated here
    // 

    //
    // A custom performance counter (example)
    // 
    // Category Name Definition
    // [XomPerformanceCounterCategoryAttr( "XMachine FD", "Xbox Online Machine Service" )]
    // Category Class Definition
    // public class XMachineCounters : XomPerformanceCounterCategory
    // {
    //     // Publicly visible static instance
    //     static public XMachineCounters Counters = new XMachineCounters();
    //
    //     // Public visible getter
    //     public virtual XMachineCounters this[string instance]
    //     {
    //         get
    //         {
    //             return (XMachineCounters) GetInstance(instance);
    //         }
    //     }
    //
    //     // Number of Example Events that have occured
    //     [XomPerformanceCounterAttr(
    //         "Total Example Events", 
    //         "Total Example events that have occured", 
    //         PerformanceCounterType.NumberOfItems64)]
    //     public PerformanceCounter TotalExampleEvents;
    //
    //     [XomPerformanceCounterAttr(
    //         "Example Events per Second", 
    //         "Example events that have occured per second", 
    //         PerformanceCounterType.RateOfCountsPerSecond32)]
    //     public PerformanceCounter ExampleEventsPerSecond;
    //
    //    // See various other Front Doors for more examples
    // }

} // namespace xonline.server.xmachine.fd


