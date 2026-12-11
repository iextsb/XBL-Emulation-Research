
using System;
using System.Web;
using System.Web.Configuration;
using System.Threading;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;

using STF.common.config;
using STF.common.mgmt;

namespace STF.common.service
{
    public interface IFrontEndAppCounters
    {
        IFrontEndAppCounters this[string xrl] { get; }

        PerformanceCounter TotalRequests { get; }

        PerformanceCounter RequestsInProgress { get; }

        PerformanceCounter RequestsPerSec { get; }

        PerformanceCounter AverageExecutionTime { get; }

        PerformanceCounter AverageExecutionTimeBase { get; }

        PerformanceCounter FailuresPerSecond { get; }

        PerformanceCounter FailuresTotal { get; }

        PerformanceCounter FailuresPercentage { get; }

        PerformanceCounter FailuresPercentageBase { get; }
    }

    public class FrontEndAppInternal : HttpApplication
    {
        // key used to access performance counters to be incremented by errors
        public const string FE_APP_COUNTERS      = "FeAppCounters";
        public const string FE_APP_GET_HR        = "FeAppGetHr";
        public const string FE_APP_LOGGED        = "FeAppLogged";
        public const string FE_APP_EXCEPTION     = "FeAppException";
        public const string FE_APP_CACHE_CONTROL = "FeAppCacheControl";
        public const string FE_APP_XRL_COUNTER_NAME      = "FeAppXrlName";

        private static int _keytag;

        // Should FEAPP handle the per-api perf counters, or not?
        private bool _fPerApiCounters;

        private static IFrontEndAppCounters _apiCounters;
        public static IFrontEndAppCounters FrontEndAppCounters
        {
            get { return _apiCounters; }
            set { _apiCounters = value; }
        }

        // set on application_start to signal success/failure
        private static bool _fInitialized = false;
        private static string _strLastInitError;

        // accessors for the above initialization members.
        public static bool fInitialized
        {
            get
            {
                return _fInitialized;
            }
        }

        public static string strLastInitError
            {
            get
            {
                return _strLastInitError;
            }
        }

        // Time spent in current request so far. Useful when writing to a log file.
        public static long MillisecondsElapsed
        {
            get
            {
                XomRequestTimeElapsed requestTimeElapsed
                    = (XomRequestTimeElapsed)(HttpContext.Current.Items["FeAppElapsedTime"]);
                return requestTimeElapsed == null ? 0 : requestTimeElapsed.MillisecondsElapsed;
            }
        }

        // Ticks spent in current request so far. Useful when writing to a log file.
        public static long TimeElapsed
        {
            get
            {
                XomRequestTimeElapsed requestTimeElapsed
                    = (XomRequestTimeElapsed)(HttpContext.Current.Items["FeAppElapsedTime"]);
                return requestTimeElapsed == null ? 0 : requestTimeElapsed.TimeElapsed;
            }
        }

        static FrontEndAppInternal()
        {
            //
            // Start the cache key tag at value 1.
            //
            _keytag = 1;
        }

        public FrontEndAppInternal()
            : this(true)
        {
        }

        public FrontEndAppInternal(bool fPerApiCounters)
        {
            _fPerApiCounters = fPerApiCounters;
        }

        public static IFrontEndAppCounters XrlCounters(HttpContext ctx)
        {
            string nameXrlCounter = GetXrlCounterName( ctx.Request.Path, ctx.Request.Headers["SOAPAction"] );

            ctx.Items[FE_APP_XRL_COUNTER_NAME] = nameXrlCounter;
            
            return FrontEndAppCounters[nameXrlCounter];
        }

        public static IFrontEndAppCounters XrlCounters(string nameXrlCounter)
        {
            return FrontEndAppCounters[nameXrlCounter];
        }

        public static string GetXrlCounterName(string url, string SOAPAction)
        {
            // set up XRL-specific perf counters
            // 1. "/" are bad in instance names
            // 2. instance must be <= 127 chars
            // 3. query strings are bad in instance names
            string instanceName = url.Replace('/', '\\');
            if (null != SOAPAction)
            {
                int start = SOAPAction.LastIndexOf( "/" ) + 1;
                if ( 0 < start ) // If parsing worked then append what should be the API name (omit the closing quote(")
                    instanceName += "\\" + SOAPAction.Substring( start, SOAPAction.Length - start - 1 );
            }
            if (instanceName.Length > 127)
            {
                instanceName = instanceName.Substring(0, 127);
            }
            return instanceName;
        }

        // Application_Start is not virtual, because we want derived classes to instead override
        // OnApplicationStart (which is called by Application_Start) so that they get the benefit
        // of this class's Application_Start exception handling.
        public virtual void Application_Start(object sender, EventArgs e)
        {
            try
            {
                if (BreakOnStart)
                {
                    System.Diagnostics.Debugger.Break();
                }

                XomLoggingControl.Init();
                XomPerformanceCounterCategory.InitPerfCtrs();

                XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(OnControlRequest);

                // prevent performance degradation when periods of slow activity alternate with periods of heavy activity
                // KB#827419 http://support.microsoft.com/default.aspx?scid=kb;en-us;827419
                int workerThreads = Config.GetIntSetting(Setting.feapp_workerThreads);;
                int completionPortThreads = Config.GetIntSetting(Setting.feapp_completionPortThreads);;
                int maxWorkerThreads, maxCompletionPortThreads = 0;

                ThreadPool. GetMaxThreads(out maxWorkerThreads, out maxCompletionPortThreads);
                workerThreads = Math.Min(maxWorkerThreads, workerThreads);
                completionPortThreads = Math.Min(maxCompletionPortThreads, completionPortThreads);

                ThreadPool.SetMinThreads(workerThreads, completionPortThreads);

                List<FrontEndAppInitializer> initializers = FrontEndAppInitializer.GetInitializers();
                initializers.ForEach(delegate(FrontEndAppInitializer initializer) { initializer.Invoke(); } );

                // we've done the base initialization -- now give derived classes an opportunity to
                // do their specific initialization, by calling OnApplicationStart.
                OnApplicationStart();

                // setting this to true means that the FEApp initialization health check will now be green.
                _fInitialized = true;

                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "\r\n" );
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "==================================");
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "New Application, started " + DateTime.Now);
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "==================================");

                Xom.NtEvent(XEvent.Id.MC_APPDOMAIN_STARTED, "App domain '{0}' has started successfully.", AppDomain.CurrentDomain.ToString());
            }
            catch (Exception ex)
            {
                _fInitialized = false;
                _strLastInitError = ex.ToString();
                Xom.NtEvent(XEvent.Id.FEAPP_INIT_FAILURE, ex, "Failed to start application domain '{0}'", AppDomain.CurrentDomain.FriendlyName);
            }
        }

        protected virtual void OnApplicationStart()
        {
            // no base implementation.  Derived classes should override this if they want any code run
            // on application_start.
        }

        public virtual void OnAudit(object sender, EventArgs eventArgs)
        {
            // no base implmentation. Derived front door classes should override this.
        }

        public virtual void Application_End(object sender, EventArgs e)
        {
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "\r\n");
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "==================================");
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Application End, " + DateTime.Now);
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "==================================");

            XomLoggingControl.Close();

          Xom.NtEvent(XEvent.Id.MC_APPDOMAIN_STARTED_1, "The app domain has ended.\r\n" + AppDomain.CurrentDomain.ToString());

            PerformanceCounter.CloseSharedResources();
        }

#if ICECAP
        int _mark = 0;
#endif

        public virtual void Application_BeginRequest(object sender, EventArgs e)
        {
            HttpContext context = HttpContext.Current;
            HttpRequest request = context.Request;

            context.Items["FeAppElapsedTime"] = new XomRequestTimeElapsed();

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "---------" + DateTime.Now.ToString() + "--------" );
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "BeginRequest(" + request.RawUrl + ")" );
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "" );

            RequestHeaderBehaviorInjectionMgr.AddBehaviorInjections(request.Headers);

            if (_fPerApiCounters)
            {
                IFrontEndAppCounters xrlCounters = XrlCounters(context);
                xrlCounters.RequestsInProgress.Increment();
            }

            FrontEndAppCounters.RequestsInProgress.Increment();

            // Reset context logging status for this thread.
            XomLogArea.ResetContextLogging();

#if ICECAP
            IceCap.StartProfile(IceCap.PROFILE_THREADLEVEL, IceCap.PROFILE_CURRENTID);
            IceCap.CommentMarkProfile(++_mark, url);
#endif
        }

        public virtual void Application_EndRequest(object sender, EventArgs e)
        {
            HttpContext context = HttpContext.Current;
            HttpRequest request = context.Request;

            // null-op for most front doors (unless the override)
            OnAudit(sender, e);

            XomRequestTimeElapsed requestTimeElapsed = null;
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "EndRequest(" + context.Request.RawUrl + ")" );
            if (context != null && context.Items["FeAppElapsedTime"] != null)
            {
                requestTimeElapsed = (XomRequestTimeElapsed)(context.Items["FeAppElapsedTime"]);
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "Elapsed Time (ms): " + requestTimeElapsed != null ? requestTimeElapsed.MillisecondsElapsed.ToString() : "0");
            }
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "---------" + DateTime.Now.ToString() + "--------" );
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "" );

            long elapsed = requestTimeElapsed != null ? requestTimeElapsed.TimeElapsed : 0;
            if (_fPerApiCounters)
            {
                IFrontEndAppCounters xrlCounters = XrlCounters(context);

                xrlCounters.TotalRequests.Increment();
                xrlCounters.RequestsPerSec.Increment();
                xrlCounters.RequestsInProgress.Decrement();
                xrlCounters.FailuresPercentageBase.Increment();

                // Only add succeses into the average execution time.
                if (GetErrorFromContext(context) == null)
                {
                    xrlCounters.AverageExecutionTime.IncrementBy(elapsed * 1000);
                    xrlCounters.AverageExecutionTimeBase.Increment();
                }
            }

            RequestHeaderBehaviorInjectionMgr.ClearBehaviorInjections();

            FrontEndAppCounters.TotalRequests.Increment();
            FrontEndAppCounters.RequestsPerSec.Increment();
            FrontEndAppCounters.RequestsInProgress.Decrement();
            FrontEndAppCounters.FailuresPercentageBase.Increment();

            FrontEndAppCounters.AverageExecutionTime.IncrementBy(elapsed * 1000);
            FrontEndAppCounters.AverageExecutionTimeBase.Increment();

            // if this request has logged an event, then copy the id
            // into the response header so caller  knows  we  logged

            if ((context.Items["XEvent"] != null) && (context.Response.Headers["X-Event"] == null))
            {
                context.Response.AppendHeader("X-Event", (string) context.Items["XEvent"]);
            }

            // and now for some utterly gross magic.  if this is a post
            // or get, and there was an error we reformat the  response

            ReformatResponse(context);
            CacheControl(context);
#if ICECAP
            IceCap.StopProfile(IceCap.PROFILE_THREADLEVEL, IceCap.PROFILE_CURRENTID);
#endif
        }

        public static void CacheControl(HttpContext context)
        {
            // cache-control - TODO make this configurable

            if (context.Items[FE_APP_CACHE_CONTROL] != null)
            {
                int seconds;
                HttpResponse response = context.Response;

                if (int.TryParse((string) context.Items[FE_APP_CACHE_CONTROL], out seconds))
                {
                    // we don't set cache-control. .NET overwrites it.
                    // add a header telling XRL scan to overwrite  it

                    response.Cache.SetExpires(DateTime.Now.AddSeconds(seconds));
                    response.Cache.SetNoServerCaching();

                    response.AddHeader("X-Cache-Control", string.Format("public, must-revalidate, max-age={0}", seconds));
                }
            }
        }

        public static void ReformatResponse(HttpContext context)
        {
            HttpResponse response = context.Response;
            HttpApplicationState state = context.Application;

            // we only reformat errors. and then only if it is not XON.

            if (response.StatusCode != 500 && response.StatusCode != 400) return;
            if (context.Request.ContentType.StartsWith("xon/")) return;

            // figure out what error we will write  into  the  response.
            // if there's none, then they just get the current response

            Exception e = GetErrorFromContext(context);
            if (e == null) return;

            // the xbox client is looking for the hresult in a specific
            // header (part of the XRL protocol actually). put it there

            GetHrDelegate GetHr = (GetHrDelegate) state.Get(FE_APP_GET_HR);
            if (GetHr == null) GetHr = XRLException.ToHResult;

            // the X-Err header is hex but does not have a  leading  0x
            response.AppendHeader("X-Err", GetHr(e, HResult.XONLINE_E_SERVER_ERROR).ToString());

            // we added the X-Err header for SOAP, but we do not modify
            // the actual response.  return if this is a  SOAP  request

            if (context.Request.Headers["SOAPAction"] != null) return;

            // IIS looks at the Context.Error and if it sees  one  will
            // reformat  our reformatting.  if we use it, then clear it

            if (e == context.Error) context.ClearError();

            // construct an XML  response.  there is no schema,  but it
            // is well formed so the caller can parse  the  information

            response.ClearContent();
            response.ContentType = "text/xml";
            response.Headers.Remove("Content-Encoding");

            response.Write(FormatException(
                e, false, (! context.IsCustomErrorEnabled) || Config.IsTestEnvironment(), GetHr
            ));
        }

        private static string FormatException(Exception e, bool isInner, bool IsVerbose, GetHrDelegate GetHr)
        {
            StringBuilder sb = new StringBuilder();

            if (isInner)
                sb.AppendLine("<InnerException>");
            else
            {
                sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
                sb.AppendLine("<Exception>");
            }

            // all that information comes from the exception.  some are
            // richer than others.  use everything  that  we  can  find

            sb.AppendFormat("<Type>{0}</Type>\r\n", e.GetType().ToString());

            if (IsVerbose) {
                sb.AppendFormat("<Message>{0}</Message>\r\n", HttpUtility.HtmlEncode(e.Message));
            }

            sb.AppendFormat("<HResult>{0}</HResult>\r\n", GetHr(e, HResult.XONLINE_E_SERVER_ERROR).ToString());

            if (e is ExceptionWithEvent) {
                sb.AppendFormat("<EventId>{0}</EventId>\r\n", ((uint) ((ExceptionWithEvent) e).EventId) & 0xFFFF);
            }

            // if custom errors are not enablged, then we recurse
            // to include all of the inner exception  information

            if (IsVerbose) {
                sb.AppendFormat("<StackTrace>{0}</StackTrace>\r\n", HttpUtility.HtmlEncode(e.StackTrace));

                if (e.InnerException != null)
                {
                    sb.AppendFormat("{0}\r\n", FormatException(e.InnerException, true, IsVerbose, GetHr));
                }
            }

            if (isInner)
                sb.AppendLine("</InnerException>");
            else {
                sb.AppendLine("</Exception>");
            }

            return sb.ToString();
        }


        public virtual void Application_OnError(object sender, EventArgs ea)
        {
            LogException(
                Context, Context == null ? null : Context.Error, true
            );
        }

        public static void LogException(Exception e)
        {
            HttpContext context = HttpContext.Current;
            LogException(context, e, false);
        }


        public static void LogException(
            HttpContext           context,
            Exception             e,
            bool                  generateXrlResponse
        )
        {
            // this should never (ever) happen, but if/when it does ...

            if (context == null)
            {
                string eventString = String.Format("No HTTP Context found\r\n\r\n{0}", Environment.StackTrace);
              Xom.NtEvent(XEvent.Id.MC_APPLICATION_ERROR, eventString);
                return;
            }

            // get and set some stuff in context cache for this request

            string errCtrsName;
            GetHrDelegate GetHr;
            PerformanceCounter[] errCtrs = null;

            // this guy here is to prevent SOAPExtensions  from  double
            // logging and double incrementing the performance counters

            context.Items[FE_APP_LOGGED] = "true";

            // and put the exception in the cache so we have  it  later
            // if we want to reformat the  exception  for  post and get

            context.Items[FE_APP_EXCEPTION] = e;

            // we have a delegate to get the HResult because  different
            // apps get the HResult and translate it in different  ways

            HttpApplicationState state = context.Application;

            if (state.Get(FE_APP_GET_HR) == null)
                GetHr = XRLException.ToHResult;
            else
            {
                GetHr = (GetHrDelegate) state.Get(FE_APP_GET_HR);
            }

            // webcache apps use a different set of  error  performance
            // counters, get the name of the counters we will increment

            if (state.Get(FE_APP_COUNTERS) != null)
                errCtrsName = (string) state.Get(FE_APP_COUNTERS);
            else
            {
                errCtrsName = XOn.ERROR_PERF_COUNTERS;
            }

            // and take that name and use it find the  actual  counters

            if (context.Items[errCtrsName] != null)
            {
                errCtrs = (PerformanceCounter[]) context.Items[errCtrsName];
            }


            // dredge through any exception they passed us for hresults
            // events ids, etc, and then send it off to the  event  log

            if (e != null)
            {
                string msg = null;
                bool fireEvent = true;
                XEvent.Id eventId = XEvent.Id.MC_APPLICATION_ERROR;


                try
                {
                    if (e is ExceptionWithoutEvent)
                    {
                        fireEvent = false;
                    }
                    else
                    {
                        // grab an event id and message
                        msg = e.Message;

                        if (e is ExceptionWithEvent)
                        {
                            eventId = ((ExceptionWithEvent)e).EventId;
                        }
                    }

                    if (generateXrlResponse)
                    {
                        uint titleId = 0;

                        try
                        {
                            titleId = SGInfo.Current.TitleId;
                        }
                        catch
                        {
                            // couldn't get title id, leave it at 0.
                        }

                        XRLUtil.SetXRLResponse(context.Response, XRLUtil.GetServiceID(context.Request), titleId, GetHr(e, HResult.XONLINE_E_SERVER_ERROR));
                    }
                }
                catch (Exception ex)
                {
                    StringBuilder eventText = new StringBuilder(fireEvent ? msg : null);

                    eventText.Append("\r\n*********\r\n");
                    eventText.Append("A new exception was thrown in the global event handler!\r\n");
                    eventText.Append(ex.ToString());

                    // Just add or set this to the event that will get fired below
                    msg = eventText.ToString();
                    fireEvent = true;
                }
                finally
                {
                    if (fireEvent)
                    {
                        Xom.NtDataDynEvent(eventId, e, null, msg);
                    }
                }
            }

            // if they provided us with a set of  error  counters  then
            // we need to increment them.  keep trucking if this  fails

            try
            {
                string xrlCounterName = (string)context.Items[FE_APP_XRL_COUNTER_NAME];
                if (!String.IsNullOrEmpty(xrlCounterName))
                {
                    IFrontEndAppCounters xrlCounters = XrlCounters(xrlCounterName);
                    xrlCounters.FailuresPerSecond.Increment();
                    xrlCounters.FailuresTotal.Increment();
                    xrlCounters.FailuresPercentage.Increment();
                }

                FrontEndAppCounters.FailuresPerSecond.Increment();
                FrontEndAppCounters.FailuresTotal.Increment();
                FrontEndAppCounters.FailuresPercentage.Increment();

                if (errCtrs != null)
                {
                    for (int i = 0; i < errCtrs.Length; i++)
                    {
                        errCtrs[i].Increment();
                    }
                }
            }
            catch(Exception ePerfCtr)
            {
                Debug.Assert(false, "Failure in incrementing error perf counters!  " + ePerfCtr.ToString());
            }


#if DEBUG
            if (!XRLUtil.IsFromBrowser())
            {
#endif
                if (generateXrlResponse)
                {
                    context.Response.End();
                }
#if DEBUG
            }
#endif
        }

        public delegate HResult GetHrDelegate(Exception e, HResult hr);

        //
        // event callback stuff
        //
        public delegate void FlushCacheEventHandler (object sender, EventArgs args);

        public static event FlushCacheEventHandler FlushCacheEvent;

        public static void OnFlushCache(EventArgs args)
        {

        }


        //
        // Control stuff
        //

        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            try
            {
                switch (args.Command)
                {
                    case "help":
                        XomControlConnection.SendMessage("FrontEndApp help:\r\n" +
                            " CacheFlush -- effectively flushes the application cache of all persistant data\r\n" +
                            "               that could be changed in the underlying database, thus forcing\r\n" +
                            "               the front door to go back to the database where appropriate the\r\n" +
                            "                next time through.\r\n" +
                            " ForceGC -- forces a garbage collection by calling GC.WaitForPendingFinalizers,\r\n" +
                            "            GC.Collect(). WARNING: will stop all threads on the service while\r\n" +
                            "            executing.  Should only be used when absoutely necessary!!\r\n\r\n", args.RequestId);
                        args.Handled = true;
                        break;

                    case "forcegc":
                        XomControlConnection.SendMessage(ProcessForceGCRequest(args), args.RequestId);
                        args.Handled = true;
                        break;

                    case "cacheflush":
                        XomControlConnection.SendMessage(ProcessCacheFlush(args), args.RequestId);
                        args.Handled = true;
                        break;
                }
            }
            catch(Exception e)
            {
                XomControlConnection.SendMessage("Error: " + e.ToString() + "\r\n\r\n", args.RequestId);
            }
        }

        public static string ProcessForceGCRequest(ControlRequestEventArgs args)
        {
            long bytes = GC.GetTotalMemory(true);
            return "Collection complete.   Bytes currently allocated: " + bytes + " (approximate)\r\n";
        }


        public static string ProcessCacheFlush(ControlRequestEventArgs args)
        {
            Interlocked.Increment(ref _keytag);

            if (FlushCacheEvent != null)
            {
                FlushCacheEvent(null, args);
            }

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "***Management command issued to flush cache. Completed.***");

            return "Cache version flush complete. (Old entries will expire silently.)\r\n";
        }

        public static int CacheTag()
        {
            return _keytag;
        }

        private static Exception GetErrorFromContext(HttpContext context)
        {
            Exception e = (Exception) context.Items[FE_APP_EXCEPTION];
            if (e == null)
            {
                e = context.Error;
            }
            return e;
        }

        /* Want to break in the debugger as FeApp starts up? Add the following to web.config,
         * directly in the configuration section (not in the system.web section):
              <appSettings>
                <add key="BreakOnApplicationStart" value="true" />
              </appSettings>
         */
        private static bool BreakOnStart
        {
            get
            {
                string breakOnStartSetting = WebConfigurationManager.AppSettings["BreakOnApplicationStart"];
                bool breakOnStart;
                if (Boolean.TryParse(breakOnStartSetting, out breakOnStart))
                {
                    return breakOnStart;
                }
                else
                {
                    return false;
                }
            }
        }
    }
}


