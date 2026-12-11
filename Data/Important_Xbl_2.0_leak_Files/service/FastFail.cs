//------------------------------------------------------------------------------
// FastFail
//
// If you're going to time out anyway, why not do it faster?
//
// When a certain number of failures occur (ThresholdCount) within a certain amount of
// time (ThresholdInterval), then the resource is marked as unavailable for a certain
// amount of time (BlockInterval). Then, a small number of callees are allowed to proceed
// to check the resource again, and if it is found to be ok, the resource moves back to
// the available state. If the resource is found to be bad, then it moves back to the
// unavailable state for BlockInterval seconds again. If nothing happens, another
// BlockInterval will elapse and the resource moves back to the available state
// automatically.
//
// Usage:
//
// Before accessing a resource, call InFastFailState(). If it returns false, continue on.
// If it returns true, do not access the resource.
//
// After accessing the resource, call ReportFailure() if it timed out, or call
// ReportSuccess() if it succeeded. This is somewhat important and tricky to get right.
//
// So besides the constructors, the only functions you need are:
//   InFastFailState()
//   ReportFailure()
//   ReportSuccess()
//
// Walk-through:
//
// Let's say ThresholdCount = 2, ThresholdInterval = 30 seconds, and BlockInterval = 60.
//
// You're chugging along, calling InFastFailState() and getting FALSE back, but all of a
// sudden your database dies, so you end up calling ReportFailure() at least 2 times
// within 30 seconds.
//
// Now future threads call InFastFailState() and get TRUE back for the next 60 seconds.
// Then, the next caller to InFastFailState() will get FALSE back, but subsequent callers
// still get TRUE. This is the Recovery state where we "trickle" people out to the
// resource. If that one released caller calls ReportSuccess(), the resource becomes
// available and the cycle starts over. If ReportFailure() is called, the resource becomes
// unavailable for the next 60 seconds again.
//
// If that one released caller never calls either Report function, then another caller is
// "released" in 60 / 4 seconds (15), then another 15 seconds later, then another 15
// seconds later. After 60 seconds have elapsed in this Recovery state with no Report
// function all, the resource is moved to the available state and the whole cycle starts
// over.
//
// -kgoodier January 2008
//------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.CompilerServices;
using System.Data.SqlClient;

using xonline.common.mgmt;
using xonline.common.config;

// seemingly unnecessary, but stflive  rewrites
// this class under a different namespace


namespace xonline.common.service
{
    // This class implements per-resource fast fail semantics
    public class FastFailInternal
    {
        protected class FastFailTracker
        {
            public int FailureCount;
            public DateTime FirstFailureTime;
            public DateTime LastRecoveryTime;
            public FFState State;

            public FastFailTracker()
            {
                FailureCount = 0;
                FirstFailureTime = DateTime.MinValue;
                LastRecoveryTime = DateTime.MinValue;
                State = FFState.Ok;
            }
        }

        public enum FFState
        {
            Ok,
            Failure,
            Recovery
        };


        public const int c_defaultThresholdCount = 2;
        public const int c_defaultThresholdIntervalSeconds = 30;
        public const int c_defaultBlockIntervalSeconds = 60;
        public const int c_defaultMaxFailureExtensions = 2;
        public const XEvent.Id c_eventIdEnterFailure = XEvent.Id.FAIL_FAST_ENTER;
        public const XEvent.Id c_eventIdExitFailure = XEvent.Id.FAIL_FAST_EXIT;
        public const int c_numAttemptsAtRecovery = 4;

        protected virtual int ThresholdCount
        {
            get { return(m_thresholdCount); }
            set { m_thresholdCount = value; }
        }

        protected virtual int ThresholdIntervalSeconds
        {
            get { return(m_thresholdIntervalSeconds); }
            set { m_thresholdIntervalSeconds = value; }
        }

        protected virtual int BlockIntervalSeconds
        {
            get { return(m_blockIntervalSeconds); }
            set { m_blockIntervalSeconds = value; }
        }

        protected virtual XEvent.Id EventIdEnterFailure
        {
            get { return(m_eventIdEnterFailure); }
            set { m_eventIdEnterFailure = value; }
        }

        protected virtual XEvent.Id EventIdExitFailure
        {
            get { return(m_eventIdExitFailure); }
            set { m_eventIdExitFailure = value; }
        }

        // Private members

        protected int m_thresholdCount;
        protected int m_thresholdIntervalSeconds;
        protected int m_blockIntervalSeconds;
        protected XEvent.Id m_eventIdEnterFailure;
        protected XEvent.Id m_eventIdExitFailure;

        protected Dictionary<string, FastFailTracker> m_FastFailTrackers;

        // ----------------------------------------------------------------------
        // GetFastFailTracker
        //
        // Retrieves object from dictionary, creating it if necessary. To protect the
        // dictionary we're using a synchronous lock. This is faster than a
        // ReaderWriterLock for short-lived locks.
        //
        // TODO: The question remains whether we really need to lock reads, it may be that
        // we can get away with only locking writes.
        // ----------------------------------------------------------------------
        [MethodImpl(MethodImplOptions.Synchronized)]
        protected FastFailTracker GetFastFailTracker(string resourceName)
        {
            FastFailTracker s;
            resourceName = resourceName.ToLower();

            if (!m_FastFailTrackers.TryGetValue(resourceName, out s))
            {
                s = new FastFailTracker();
                m_FastFailTrackers[resourceName] = s;
            }

            return s;
        }


        //
        // PUBLIC STUFF BELOW HERE
        //


        // ----------------------------------------------------------------------
        // FastFailInternal constructor
        //
        // Useful for testing and internal uses. You probably want FastFailHelper for
        // "real" code.
        // ----------------------------------------------------------------------
        public FastFailInternal()
        {
            m_thresholdCount            = c_defaultThresholdCount;
            m_thresholdIntervalSeconds  = c_defaultThresholdIntervalSeconds;
            m_blockIntervalSeconds      = c_defaultBlockIntervalSeconds;
            m_eventIdEnterFailure       = XEvent.Id.FAIL_FAST_ENTER;
            m_eventIdExitFailure        = XEvent.Id.FAIL_FAST_EXIT;
            m_FastFailTrackers          = new Dictionary<string, FastFailTracker>();
        }

        // ----------------------------------------------------------------------
        // FastFailInternal constructor 2
        //
        // Let's you override all the settings with different hard-coded values.
        // ----------------------------------------------------------------------
        internal FastFailInternal(
            int thresholdCount,
            int thresholdIntervalSeconds,
            int blockIntervalSeconds,
            XEvent.Id eventIdEnter,
            XEvent.Id eventIdExit)

            : this()
        {
            m_thresholdCount            = thresholdCount;
            m_thresholdIntervalSeconds  = thresholdIntervalSeconds;
            m_blockIntervalSeconds      = blockIntervalSeconds;
            m_eventIdEnterFailure       = eventIdEnter;
            m_eventIdExitFailure        = eventIdExit;
        }

        // ----------------------------------------------------------------------
        // GetCurrentStatus
        //
        // Returns current state of a resource. Does not change anything. Useful for xmgmt
        // commands, etc.
        //
        // Maybe we could also return the timestamps?
        // ----------------------------------------------------------------------
        public FFState GetCurrentStatus(string resourceName)
        {
            FastFailTracker s = GetFastFailTracker(resourceName);
            return s.State;
        }

        // ----------------------------------------------------------------------
        // InFastFailState
        //
        // Call to check if a resource is in a failure state or not. If the answer is
        // TRUE, you should not try to access the resource in question. If the answer is
        // FALSE, you should access the resource and then call either ReportSuccess or
        // ReportFailure. Do not forget to call one of these!
        // ----------------------------------------------------------------------
        public bool InFastFailState(string resourceName)
        {
            FastFailTracker s = GetFastFailTracker(resourceName);

            // Mainline case avoids lock
            if (s.State == FFState.Ok)
            {
                return false;
            }

            lock (s)
            {
                switch (s.State)
                {
                case FFState.Ok:
                    {
                        return false;
                    }
                case FFState.Recovery:
                    {
                        DateTime now = DateTime.UtcNow;
                        TimeSpan timeInFailureAndRecovery = now.Subtract(s.FirstFailureTime);
                        TimeSpan timeSinceLastRelease = now.Subtract(s.LastRecoveryTime);

                        // If we spend 1 period in Failure and 1 period in Recovery, without
                        // hearing success OR failure, give up and set the resource to Ok.
                        // Maybe the caller forgot to call ReportSuccess.
                        if (timeInFailureAndRecovery.TotalSeconds > BlockIntervalSeconds * 2)
                        {
                            if (EventIdExitFailure != 0)
                            {
                                Xom.NtEvent(EventIdExitFailure, 
                                    "Moving out of fail fast for '{0}' due to time expiration. First failure was at {1}, {2} seconds ago.",
                                    resourceName, s.FirstFailureTime, timeInFailureAndRecovery.TotalSeconds
                                );
                            }

                            s.FirstFailureTime = DateTime.MinValue;
                            s.FailureCount = 0;
                            s.State = FFState.Ok;
                            return false;
                        }

                        // Release 1 thread periodically. The period is not configurable; it
                        // is 1/4 of the BlockIntervalSeconds.

                        if (timeSinceLastRelease.TotalSeconds <= BlockIntervalSeconds / c_numAttemptsAtRecovery)
                        {
                            // too short, still blocked
                            return true;
                        }
                        else
                        {
                            // long enough, release one and reset
                            s.LastRecoveryTime = now;
                            return false;
                        }
                    }
                case FFState.Failure:
                    {
                        // if we are in the fast-fail state, check to see if we should still be in it
                        DateTime now = DateTime.UtcNow;
                        TimeSpan timeSpan = now.Subtract(s.FirstFailureTime);
                        if (timeSpan.TotalSeconds <= BlockIntervalSeconds)
                        {
                            // we are still failing fast
                            return true;
                        }
                        else
                        {
                            // now we have blocked for the entire interval, so move out of fast fail
                            // and let 1 thread attempt to access the resource.
                            s.State = FFState.Recovery;
                            s.LastRecoveryTime = now;
                            return false;
                        }
                    }
                default:
                    throw new Exception("Invalid state " + s.State + " for FastFailTracker.");
                }
            }
        }

        // ----------------------------------------------------------------------
        // ReportFailure
        //
        // Call this to report a resource failure.  errorMessage should provide extended
        // error information. The text of the exception for the failure is a good
        // suggestion.
        // ----------------------------------------------------------------------
        public void ReportFailure(string resourceName, string errorMessage)
        {
            FastFailTracker s = GetFastFailTracker(resourceName);

            lock (s)
            {
                switch (s.State)
                {
                case FFState.Ok:
                    {
                        DateTime now = DateTime.UtcNow;
                        TimeSpan timeSpan = now.Subtract(s.FirstFailureTime);

                        if (timeSpan.TotalSeconds <= ThresholdIntervalSeconds)
                        {
                            // it hasn't been that long since the last failure, so increment the count

                            s.FailureCount++;
                        }
                        else
                        {
                            // it's been a while since we got a failure, so treat this as the first failure

                            s.FirstFailureTime = now;
                            s.FailureCount = 1;
                        }

                        if (s.FailureCount >= ThresholdCount)
                        {
                            s.State = FFState.Failure;

                            // now the last failure time becomes how we measure the fast fail duration
                            s.FirstFailureTime = now;

                            if (EventIdEnterFailure != 0)
                            {
                                Xom.NtEvent(EventIdEnterFailure, 
                                    "Moving to fast fail for '{0}', after receiving {1} failures, each within {2} seconds of each other.\r\n" + 
                                    "The resource will be fast-failed for {3} seconds (max {4} seconds, pending resource success).\r\n" +
                                    "The extended error message is: \r\n{5}",
                                    resourceName, s.FailureCount, ThresholdIntervalSeconds,
                                    BlockIntervalSeconds, BlockIntervalSeconds * 2,
                                    errorMessage == null ? "n/a" : errorMessage
                                );
                            }
                        }
                    }
                    break;
                case FFState.Recovery:
                    {
                        // Uh oh, take a step back
                        s.State = FFState.Failure;
                        s.FirstFailureTime = DateTime.UtcNow;
                        // leave s.FailureCount alone (above threshold)
                    }
                    break;
                case FFState.Failure:
                    {
                        // already failing, nothing to do
                    }
                    break;
                default:
                    throw new Exception("Invalid state " + s.State + " for FastFailTracker.");
                }

            }
        }

        // ----------------------------------------------------------------------
        // ReportSuccess
        //
        // Call this to report a resource success.
        // ----------------------------------------------------------------------
        public void ReportSuccess(string resourceName)
        {
            FastFailTracker s = GetFastFailTracker(resourceName);

            // Mainline case avoids lock
            if (s.State == FFState.Ok)
            {
                return;
            }

            lock (s)
            {
                switch (s.State)
                {
                case FFState.Ok:
                    {
                        // yay, more successes!
                    }
                    break;
                case FFState.Recovery:
                    {
                        DateTime now = DateTime.UtcNow;
                        TimeSpan timeSpan = now.Subtract(s.FirstFailureTime);
                        if (EventIdExitFailure != 0)
                        {
                            Xom.NtEvent(EventIdExitFailure, 
                                "Moving out of fail fast for '{0}' due to success report.  First failure was at {1}, {2} seconds ago.",
                                resourceName, s.FirstFailureTime, timeSpan.TotalSeconds
                            );
                        }

                        s.FirstFailureTime = DateTime.MinValue;
                        s.FailureCount = 0;
                        s.State = FFState.Ok;
                    }
                    break;
                case FFState.Failure:
                    {
                        // hmm.. shouldn't happen, maybe there were some straggler threads.
                        // we're going to stay in Failure mode. Have to move to Recovery state
                        // first.
                    }
                    break;
                default:
                    throw new Exception("Invalid state " + s.State + " for FastFailTracker.");
                }
            }
        }

    }


    // ------------------------------------------------------------------------------
    // FastFailHelper
    //
    // Extends the FastFailInternal class with handy NPDB setting wrappers. You probably
    // want to use this in "real" server code.
    // ------------------------------------------------------------------------------
    public class FastFailHelper : FastFailInternal
    {
        // Config setting names
        protected string m_thresholdCountSettingName;
        protected string m_thresholdIntervalSecondsSettingName;
        protected string m_blockIntervalSecondsSettingName;

        // This object tracks internal failures reading the config settings
        private FastFailInternal m_fastFailConfig;
        private const string c_configResourceName = "FastFailHelper NPDB";

        protected override int ThresholdCount
        {
            get
            {
                if (null != m_thresholdCountSettingName &&
                    !m_fastFailConfig.InFastFailState(c_configResourceName))
                {
                    try
                    {
                        m_thresholdCount = Config.GetIntSetting(m_thresholdCountSettingName);
                        m_fastFailConfig.ReportSuccess(c_configResourceName);
                    }
                    catch (Exception e)
                    {
                        m_fastFailConfig.ReportFailure(c_configResourceName, e.ToString());
                    }
                }

                return (m_thresholdCount);
            }
        }

        protected override int ThresholdIntervalSeconds
        {
            get
            {
                if (null != m_thresholdIntervalSecondsSettingName &&
                    !m_fastFailConfig.InFastFailState(c_configResourceName))
                {
                    try
                    {
                        m_thresholdIntervalSeconds = Config.GetIntSetting(m_thresholdIntervalSecondsSettingName);
                        m_fastFailConfig.ReportSuccess(c_configResourceName);
                    }
                    catch (Exception e)
                    {
                        m_fastFailConfig.ReportFailure(c_configResourceName, e.ToString());
                    }
                }

                return (m_thresholdIntervalSeconds);
            }
        }

        protected override int BlockIntervalSeconds
        {
            get
            {
                if (null != m_blockIntervalSecondsSettingName &&
                    !m_fastFailConfig.InFastFailState(c_configResourceName))
                {
                    try
                    {
                        m_blockIntervalSeconds = Config.GetIntSetting(m_blockIntervalSecondsSettingName);
                        m_fastFailConfig.ReportSuccess(c_configResourceName);
                    }
                    catch (Exception e)
                    {
                        m_fastFailConfig.ReportFailure(c_configResourceName, e.ToString());
                    }
                }

                return (m_blockIntervalSeconds);
            }
        }

        //----------------------------------------------------------------------
        // FastFailHelper constructor
        //
        // The setting names may be null, in which case the default values will be used.
        //----------------------------------------------------------------------
        public FastFailHelper(
            string thresholdCountSettingName,
            string thresholdIntervalSecondsSettingName,
            string blockIntervalSecondsSettingName)

            : base()
        {
            m_thresholdCountSettingName = thresholdCountSettingName;
            m_thresholdIntervalSecondsSettingName = thresholdIntervalSecondsSettingName;
            m_blockIntervalSecondsSettingName = blockIntervalSecondsSettingName;

            m_fastFailConfig = new FastFailInternal();
        }

        //----------------------------------------------------------------------
        // FastFailHelper constructor
        //
        // The setting names may be null, in which case the default values will be used.
        // Extra options to allow you to specify unique event ids for the "resource
        // entered fail state" and "resource exited fail state" events.  Highly
        // recommended.
        //----------------------------------------------------------------------
        public FastFailHelper(
            string thresholdCountSettingName,
            string thresholdIntervalSecondsSettingName,
            string blockIntervalSecondsSettingName,
            XEvent.Id eventIdEnterFailure,
            XEvent.Id eventIdExitFailure)

            : this(thresholdCountSettingName,
                   thresholdIntervalSecondsSettingName,
                   blockIntervalSecondsSettingName)

        {
            EventIdEnterFailure = eventIdEnterFailure;
            EventIdExitFailure = eventIdExitFailure;
        }

        // ----------------------------------------------------------------------
        // ConsiderExceptionAsFailure
        //
        // This function takes an Exception and determines if it qualifies as a "FastFail"
        // level of failure. Only certain classes of SqlException, XRLException, and
        // WebException apply. If the exception type is not one of the above, it is
        // optimistically considered a success, since we don't want potentially
        // user-generated exceptions (bad input) being considered for FastFail.
        // ----------------------------------------------------------------------
        public static bool ConsiderExceptionAsTimeout(Exception e)
        {
            if (e is SqlException)
            {
                foreach (SqlError error in (e as SqlException).Errors)
                {
                    if (SQLDefs.ERROR_LOGIN_TIMEOUT == error.Number ||
                        SQLDefs.ERROR_LOGIN_NETWORK_ERROR == error.Number ||
                        SQLDefs.ERROR_NETWORK_TIMEOUT == error.Number ||
                        SQLDefs.ERROR_SQLCLIENT_TIMEOUT == error.Number ||
                        SQLDefs.ERROR_SQLCLIENT_CONNECTION_FAILED == error.Number ||
                        SQLDefs.ERROR_SQLCLIENT_CONNECTION_FAILED2 == error.Number ||
                        SQLDefs.ERROR_CANNOT_OPEN_DATABASE == error.Number)
                    {
                        return true;
                    }
                }
            }
            else if (e is XRLException)
            {
                SqlException se = (e as XRLException).InnerException as SqlException;
                if (null != se)
                {
                    return ConsiderExceptionAsTimeout(se);
                }
            }
            else if (e is TimeoutException)
            {
                return true;
            }
            else if (e is WebException)
            {
                WebException we = (WebException) e;
                WebExceptionStatus status = we.Status;

                if (status == WebExceptionStatus.ReceiveFailure ||
                    status == WebExceptionStatus.RequestCanceled ||
                    status == WebExceptionStatus.ServerProtocolViolation ||
                    status == WebExceptionStatus.Timeout ||
                    status == WebExceptionStatus.UnknownError ||
                    status == WebExceptionStatus.ConnectionClosed ||
                    status == WebExceptionStatus.KeepAliveFailure ||
                    status == WebExceptionStatus.PipelineFailure
                   )
                {
                    return true;
                }

                // 504 - Gateway timeout doesn't come back in the
                // WebExceptionStatus so we have to hand check it

                else {
                    HttpWebResponse response = (HttpWebResponse) ((WebException) e).Response;
                    if ((response != null) && (response.StatusCode == HttpStatusCode.GatewayTimeout)) return true;
                }
            }
            return false;
        }

        public static bool ConsiderWebExceptionAsTimeout(WebException e)
        {
            return ConsiderExceptionAsTimeout(e);
        }

        private class SQLDefs
        {
            // These errors are not from SQL Server, they must be from the data access layer, SqlClient.
            public const int ERROR_SQLCLIENT_TIMEOUT = -2;              // "Timeout expired.  The timeout period elapsed prior to completion of the operation or the server is not responding."
            public const int ERROR_SQLCLIENT_CONNECTION_FAILED = 2;     // "An error has occurred while establishing a connection to the server.  When connecting to SQL Server 2005, this failure may be caused by the fact that under the default settings SQL Server does not allow remote connections. (provider: Named Pipes Provider, error: 40 - Could not open a connection to SQL Server)"
            public const int ERROR_SQLCLIENT_CONNECTION_FAILED2 = 53;  // same as above, but this is the error code I see. argh.

            // These errors are from SQL Server (sysmessages)
            public const int ERROR_PARAM_MISSING = 201;
            public const int ERROR_COULD_NOT_CONTINUE_SCAN_WITH_NOLOCK = 601;
            public const int ERROR_DEADLOCKED_PROCESS_KILLED = 1205;
            public const int ERROR_PRIMARY_KEY_VIOLATION = 2627;
            public const int ERROR_COULD_NOT_FIND_STORED_PROC = 2812;
            public const int ERROR_TOO_MANY_PARAM = 8144;
            public const int ERROR_INVALID_PARAM_NAME = 8145;
            public const int ERROR_PARAMETER_PROVIDED_MULTIPLE_TIMES = 8143;
            public const int ERROR_DATA_TRUNCATED = 8152;
            public const int ERROR_LOGIN_TIMEOUT = 17197;
            public const int ERROR_LOGIN_NETWORK_ERROR = 17829;
            public const int ERROR_NETWORK_TIMEOUT = 17830;
            public const int ERROR_CANNOT_OPEN_DATABASE = 4060;
        }



    }
}


