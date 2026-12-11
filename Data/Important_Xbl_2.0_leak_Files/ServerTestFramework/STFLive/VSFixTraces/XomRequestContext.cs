/*==========================================================================
 *
 *  XomRequestContext.cs
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.Collections;
using System.Diagnostics;

using STF.common.service;

namespace STF.common.mgmt
{
    public interface IXomRequestPerfCounters
    {
        PerformanceCounter ExecPerSecond         { get; }
        PerformanceCounter ExecTotal             { get; }
        PerformanceCounter ExecFailedPerSecond   { get; }
        PerformanceCounter ExecFailedTotal       { get; }
        PerformanceCounter ExecTime              { get; }
        PerformanceCounter ExecTimeBase          { get; }
    }

    public class XomRequestPerfCounters
    {
        public static void AddRequestPerfCounters(string api, IXomRequestPerfCounters rpc)
        {
            _requestCountersTable.Add(api, rpc);
        }

        public static IXomRequestPerfCounters GetCounters(string api)
        {
            return (IXomRequestPerfCounters) _requestCountersTable[api];
        }

        private static Hashtable _requestCountersTable = new Hashtable();
    }

    public class XomRequestContext : IDisposable
    {
        public XomRequestContext(string apiName): this(apiName, null)
        {
        }

        public XomRequestContext(string apiName, XomLogArea traceArea)
        {
            _apiName = apiName;
            _hr = HResult.E_FAIL;
            _traceArea = traceArea;

            if ( _traceArea != null )
            {
                string msg = _apiName + ": entering...";
                _traceArea.Log(new XomLogTargetContext(Floken.Current), XomLogLevel.Low, 0, null, null, msg);
            }

            _timeElapsed = new XomRequestTimeElapsed();
        }

        public virtual void Close()
        {
            Dispose();
        }

        public virtual void Dispose()
        {
            if ( _traceArea != null )
            {
                string msg = _apiName + ": hr = " + _hr + ": completed in " + _timeElapsed.MillisecondsElapsed + " ms.";
                _traceArea.Log(new XomLogTargetContext(Floken.Current), XomLogLevel.Low, 0, null, null, msg);
            }
        }

        public string ApiName
        {
            get { return _apiName; }
        }

        public HResult HResult
        {
            get { return _hr; }
            set { _hr = value; }
        }

        protected string _apiName;
        protected HResult _hr;
        protected XomRequestTimeElapsed _timeElapsed = null;
        protected XomLogArea _traceArea = null;
    }
}
