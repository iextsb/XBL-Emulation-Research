/* FastFail using the thread throttling approach - Core Implementation
 * ----------------------------------------------------------------------------
 * BRIEF OVERVIEW:
 * The idea here is to cap the number of threads a resource may tie up in your
 * process.  The cap is dynamically adjusted based on its performance by a
 * specifiable throttling adjustment function.
 *
 * FULL OVERVIEW:
 * see: http://xblwiki/default.aspx/XboxLive/FastFailThreadsPerResource.html
 *
 * NPDB Settings:
 *   [system]
 *   fastfail_disableThrottling - indicates of throttle enabled [true/false]
 *   fastfail_bucketCount - bucket count for features - [natural numbers]
 *
 *   [resource configuration]
 *   #prefix#_fastFailMaxThreshold - threshold upper bound :num[%]
 *   #prefix#_fastFailMinThreshold - threshold lower bound : num[%]
 *   #prefix#_fastFailWindow - duration of expiration window (sec) : num[.num]
 *
 * current owner: jojohn
 */

namespace xonline.common.service
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.Serialization;
    using System.Security.Permissions;
    using System.Threading;

    using xonline.common.mgmt;
    using xonline.common.config;


    public class FastFailResourceConfig
    {
        public static FastFailResourceConfig CreateFromResource(
           FastFailResource resource,
           string prefix,
           bool optional)
        {
            FastFailResourceConfig config;

            config = new FastFailResourceConfig();

            if (!optional && null == prefix)
                throw new ArgumentNullException("prefix");
            if (optional && null == resource)
                throw new ArgumentNullException("resource");
            if (optional && null == resource.Statistics)
                throw new ArgumentException("npdb load optional but resource statistics is null", "resource.Statistics");

            if (null != resource)
            {
                lock (resource)
                {
                    config.ThrottlingSelector = resource.ThrottlingSelector;

                    if (optional)
                    {
                        config.MaximumThreshold = resource.MaximumThreshold;
                        config.MinimumThreshold = resource.MinimumThreshold;
                        config.CaptureTimeWindow = resource.Statistics.CaptureTimeWindow;
                    }
                }
            }

            if (null != prefix)
                config.ReadNpdbSettings(prefix, optional);

            return config;
        }

        public static FastFailResourceConfig CreateFromResource(
           FastFailResource resource)
        {
            return CreateFromResource(resource, null, true);
        }

        private static FastFailResourceConfig CreateFromConfig(
           FastFailResourceConfig target,
           FastFailResourceConfig config,
           string prefix,
           bool optional)
        {
            if (!optional && null == prefix)
                throw new ArgumentException("npdb load required but prefix is null", "prefix");
            if (optional && null == config)
                throw new ArgumentException("npdb load optional but config is null", "resource");

            if (optional)
            {
                target.MaximumThreshold = config.MaximumThreshold;
                target.MinimumThreshold = config.MinimumThreshold;
                target.CaptureTimeWindow = config.CaptureTimeWindow;
                target.ThrottlingSelector = config.ThrottlingSelector;
            }

            if (null != prefix)
                target.ReadNpdbSettings(prefix, optional);

            return target;
        }

        public static FastFailResourceConfig CreateFromConfig(
           FastFailResourceConfig config,
           string prefix,
           bool optional)
        {
            return CreateFromConfig(
               new FastFailResourceConfig(),
               config,
               prefix,
               optional);
        }

        public static FastFailResourceConfig CreateFromConfig(
           FastFailResourceConfig config)
        {
            return CreateFromConfig(config, null, true);
        }

        public FastFailResourceConfig(FastFailResourceConfig config, string prefix, bool optional)
        {
            CreateFromConfig(this, config, prefix, optional);
        }

        public FastFailResourceConfig()
        {
            maximumThreshold = 20;
            minimumThreshold = 20;
            captureTimeWindow = TimeSpan.FromSeconds(30);
            throttlingSelector = new FastFailThrottleSelector();
        }

        private uint GetThreadSetting(string name)
        {
            string Setting = Config.GetSetting(name).Trim();

            if (Setting.EndsWith("%"))
            {
                int Workers, Completion;
                float Percentage;

                System.Threading.ThreadPool.GetMaxThreads(out Workers, out Completion);
                Percentage = float.Parse(Setting.Substring(0, Setting.Length - 1)) / 100.0f;

                return (uint)(Workers * Percentage);
            }
            else
                return uint.Parse(Setting);
        }

        public void ReadNpdbSettings(string prefix, bool allowMissing)
        {
            if (null == prefix)
                throw new ArgumentNullException("prefix");

            try { maximumThreshold = GetThreadSetting(prefix + FastFail.Settings.Setting_ResourceMaxThr); }
            catch (ApplicationException)
            {
                if (!allowMissing)
                    throw;
            }

            try { minimumThreshold = GetThreadSetting(prefix + FastFail.Settings.Setting_ResourceMinThr); }
            catch (ApplicationException)
            {
                if (!allowMissing)
                    throw;
            }

            try { captureTimeWindow = TimeSpan.FromSeconds((uint)Config.GetIntSetting(prefix + FastFail.Settings.Setting_ResourceWindow)); }
            catch (ApplicationException)
            {
                if (!allowMissing)
                    throw;
            }
        }

        #region Properties
        public uint MaximumThreshold
        {
            get { return maximumThreshold; }
            set { maximumThreshold = value; }
        }

        public uint MinimumThreshold
        {
            get { return minimumThreshold; }
            set { minimumThreshold = value; }
        }

        public TimeSpan CaptureTimeWindow
        {
            get { return captureTimeWindow; }
            set { captureTimeWindow = value; }
        }

        public FastFailThrottleSelector ThrottlingSelector
        {
            get { return throttlingSelector; }
            set { throttlingSelector = value; }
        }
        #endregion

        private uint maximumThreshold;
        private uint minimumThreshold;
        private TimeSpan captureTimeWindow;
        private FastFailThrottleSelector throttlingSelector;
    }

    public partial class FastFailResource
    {
        public FastFailResource(string name, FastFailResourceConfig configuration)
        {
            if (null == name)
                throw new ArgumentNullException("name");

            this.name = name.ToLower();
            this.currentThresholdLock = new object();
            this.threadCount = 0;

            this.globalPerformance = FastFailPerformanceCategory.GetPerformanceCategory(this.name);
            if (null != this.globalPerformance)
                this.instancedPerformance = this.globalPerformance[Config.ComponentName];

            Configure(configuration);
        }

        public FastFailResource(string name)
            : this(name, new FastFailResourceConfig()) { }

        #region Exposed Methods
        public void InvalidateThreshold()
        {
            Interlocked.Exchange(ref currentThresholdValid, 0);
        }

        public void IngestEvent(DateTime start, DateTime end, FastFailResult result)
        {
            //Update performance counters
            AdjustEventCounters(start, end, result);

            lock (Statistics.IngestionLock)
            {
                //make sure we are writing to the correct bucket
                Statistics.AdvanceWindow();

                //write to the bucket
                Statistics.AggregatedFeatures.IngestEvent(start, end, result);
            }

            InvalidateThreshold();
        }

        public bool ClaimThread()
        {
            if (Interlocked.Increment(ref threadCount) > CurrentThreshold)
            {
                Interlocked.Decrement(ref threadCount);
                IncrementDenialCounter();
                return false;
            }
            else
            {
                IncrementThreadCounter();
                return true;
            }
        }

        public void ReleaseThread()
        {
            Interlocked.Decrement(ref threadCount);
            DecrementThreadCounter();
        }

        public void Configure(FastFailResourceConfig configuration)
        {
            if (null == configuration)
                throw new ArgumentNullException("configuration");
            if (null == configuration.ThrottlingSelector)
                throw new ArgumentNullException("configuration.ThrottlingSelector");

            // synchronization notes
            lock (this)
            { //only one configuration at a time simultaneously
                lock (currentThresholdLock)
                { //cannot configure and acquire simultaneously
                    object ingestionLock = statistics == null ? null : statistics.IngestionLock;

                    if (null != ingestionLock)
                        Monitor.Enter(ingestionLock); //cannot configure and ingest simultaneously

                    try
                    {
                        maximumThreshold = Math.Max(configuration.MaximumThreshold, configuration.MinimumThreshold);
                        minimumThreshold = Math.Min(configuration.MaximumThreshold, configuration.MinimumThreshold);
                        ThrottlingSelector = configuration.ThrottlingSelector;
                        statistics = new FastFailStatistics(configuration);
                    }
                    finally
                    {
                        if (null != ingestionLock)
                            Monitor.Exit(ingestionLock);
                    }
                }
            }
        }
        #endregion

        #region Private Methods
        private uint CalculateThreshold()
        {
            if (!ThrottlingDisabled)
            {
                float Adjustment;
                int Range;

                Adjustment = ThrottlingSelector.SelectThrottle(Statistics);

                if (float.IsNaN(Adjustment))
                { // invalid operation on NaN LSG:5961
                    throw new InvalidOperationException(
                       string.Format("throttling function {0} returned NaN", ThrottlingSelector.GetType().Name));
                }

                Adjustment = Math.Min(1.0f, Adjustment);
                Adjustment = Math.Max(0.0f, Adjustment);
                Range = (int)MaximumThreshold - (int)MinimumThreshold;

                return (uint)(MinimumThreshold + Range * Adjustment);
            }
            else
                return MaximumThreshold;
        }
        #endregion

        #region Properties
        public string Name
        {
            get { return name; }
        }

        public uint MaximumThreshold
        {
            get { return maximumThreshold; }
        }

        public uint MinimumThreshold
        {
            get { return minimumThreshold; }
        }

        public virtual bool ThrottlingDisabled
        {
            get { return FastFail.Settings.ThrottlingDisabled; }
        }

        public FastFailThrottleSelector ThrottlingSelector
        {
            get { return throttlingSelector; }
            set
            {
                Interlocked.Exchange(ref throttlingSelector, value);
                InvalidateThreshold();
            }
        }

        public FastFailStatistics Statistics
        {
            get { return statistics; }

        }

        public uint ThreadCount
        {
            get { return (uint)threadCount; }
        }

        public uint CurrentThreshold
        {
            get
            {
                uint result = 0;

                lock (currentThresholdLock)
                {
                    if ((0 == Interlocked.Exchange(ref currentThresholdValid, 1)) | statistics.AdvanceWindow())
                        currentThreshold = (int)CalculateThreshold();

                    result = (uint)currentThreshold;
                }

                ChangeUtilizationDenominator(result);

                return result;
            }
        }

        public FastFailPerformanceCategory GlobalPerformance
        {
            get { return globalPerformance; }
        }

        public FastFailPerformanceCategory InstancedPerformance
        {
            get { return instancedPerformance; }
        }
        #endregion

        private string name;
        private uint maximumThreshold;
        private uint minimumThreshold;
        private FastFailThrottleSelector throttlingSelector;
        private FastFailStatistics statistics;
        private int threadCount;
        private int currentThreshold;
        private int currentThresholdValid;
        private object currentThresholdLock;
        private FastFailPerformanceCategory globalPerformance;
        private FastFailPerformanceCategory instancedPerformance;
    }

    public class CriticalFastFailResource : FastFailResource
    {
        public CriticalFastFailResource(string name, FastFailResourceConfig configuration)
            : base(name, configuration) { }

        public CriticalFastFailResource(string name)
            : base(name) { }

        public override bool ThrottlingDisabled
        {
            get { return true; }
        }
    }

    public static class FastFail
    {
        public class FastFailResourceContext
        {
            public FastFailResourceContext(FastFailResource resource)
            {
                if (null == resource)
                    throw new ArgumentNullException("resource");

                _resource = resource;
                _pendingConfigPrefix = null;
            }

            public void InvalidateConfiguration(string prefix)
            {
                Interlocked.Exchange(ref _pendingConfigPrefix, prefix);
            }

            public string GetAndClearConfigPrefix()
            {
                return Interlocked.Exchange(ref _pendingConfigPrefix, null);
            }

            public FastFailResource Resource
            {
                get { return _resource; }
            }

            private FastFailResource _resource;
            private string _pendingConfigPrefix;
        }

        public static class Settings
        {
            public const string Setting_ResourceMaxThr = "_fastFailMaxThreshold";
            public const string Setting_ResourceMinThr = "_fastFailMinThreshold";
            public const string Setting_ResourceWindow = "_fastFailWindow";

            static Settings()
            {
                Config.SettingChange += new SettingChangeEventHandler(SettingChangeEventHandler);
            }

            private static void LoadSettings()
            {
                using (FastFailTracker Npdb = new FastFailTracker(FastFail.NpdbResource))
                {
                    // takes affect immediately
                    try { throttlingDisabled = Config.GetBoolSetting(Setting.fastfail_disableThrottling); }
                    catch (ApplicationException) { }

                    // resources needs to be reconfigured in order for this to take affect
                    try { FastFailFeature.BucketCount = Config.GetUIntSetting(Setting.fastfail_bucketCount); }
                    catch (ApplicationException) { }

                    Npdb.IndicateSuccess();
                }
            }

            private static void InvalidateResourceConfiguration(string resourceName, string prefix)
            {
                if (FastFail.IsResourcePresent(resourceName))
                {
                    FastFailResourceContext context;

                    context = FastFail.GetResourceContext(resourceName);
                    context.InvalidateConfiguration(prefix);
                }
            }

            private static void RegisterSettingListener(string setting, string resourceName, string prefix)
            {
                setting = setting.ToLower();

                if (!SettingMappings.ContainsKey(setting))
                    SettingMappings.Add(setting, new List<KeyValuePair<string, string>>());

                SettingMappings[setting].Add(new KeyValuePair<string, string>(resourceName, prefix));
            }

            public static void RegisterNpdbListener(string resourceName, string prefix)
            {
                if (null == prefix)
                    throw new ArgumentNullException("prefix");
                if (null == resourceName)
                    throw new ArgumentNullException("resourceName");

                if (!ConfiguredResources.ContainsKey(resourceName.ToLower()))
                {
                    ConfiguredResources.Add(resourceName.ToLower(), null);

                    RegisterSettingListener(prefix + Setting_ResourceMaxThr, resourceName, prefix);
                    RegisterSettingListener(prefix + Setting_ResourceMinThr, resourceName, prefix);
                    RegisterSettingListener(prefix + Setting_ResourceWindow, resourceName, prefix);
                }
            }

            private static void SettingChangeEventHandler(object sender, SettingChangeEventArgs args)
            {
                if (args.Setting == Setting.fastfail_bucketCount)
                    LoadSettings();
                else if (SettingMappings.ContainsKey(args.Setting.ToLower()))
                {
                    foreach (KeyValuePair<string, string> item in SettingMappings[args.Setting.ToLower()])
                        InvalidateResourceConfiguration(item.Key, item.Value);
                }
            }

            #region Properties
            public static string ComponentName
            {
                get { return Config.ComponentName; }
            }

            public static bool ThrottlingDisabled
            {
                get
                {
                    if (!throttlingDisabled.HasValue)
                        LoadSettings();

                    return throttlingDisabled.Value;
                }
            }

            private static Dictionary<string, List<KeyValuePair<string, string>>> SettingMappings
            {
                get { return settingMappings ?? (settingMappings = new Dictionary<string, List<KeyValuePair<string, string>>>()); }
            }

            private static Dictionary<string, object> ConfiguredResources
            {
                get { return configuredResources ?? (configuredResources = new Dictionary<string, object>()); }
            }

            private static object SyncObject
            {
                get { return syncObject ?? (syncObject = new object()); }
            }
            #endregion

            private static bool? throttlingDisabled = false;
            private static Dictionary<string, List<KeyValuePair<string, string>>> settingMappings;
            private static Dictionary<string, object> configuredResources;
            private static object syncObject;
        }

        private static readonly CriticalFastFailResource NpdbResource;

        static FastFail()
        {
            // intialize the performance counters (LSG: 6088)
            XomPerformanceCounterCategory.InitPerfCtrs();

            NpdbResource = new CriticalFastFailResource("safenpdb");
        }

        public static void RegisterNpdbListener(string resourceName, string prefix)
        {
            Settings.RegisterNpdbListener(resourceName, prefix);
        }

        public static FastFailResource ConfigureResource(string resourceName, FastFailResourceConfig configuration)
        {
            FastFailResource resource;

            if (null == resourceName)
                throw new ArgumentNullException("resourceName");
            if (null == configuration)
                throw new ArgumentNullException("configuration");

            resourceName = resourceName.ToLower();

            lock (TrackingCache)
            {
                if (TrackingCache.ContainsKey(resourceName))
                {
                    resource = TrackingCache[resourceName].Resource;
                    resource.Configure(configuration);
                }
                else
                {
                    resource = new FastFailResource(resourceName, configuration);
                    TrackingCache.Add(resourceName, new FastFailResourceContext(resource));
                }
            }

            return resource;
        }

        internal static bool IsResourcePresent(string resourceName)
        {
            if (null == resourceName)
                throw new ArgumentNullException("resourceName");

            resourceName = resourceName.ToLower();

            return TrackingCache.ContainsKey(resourceName);
        }

        public static FastFailResourceContext GetResourceContext(string resourceName)
        {
            if (null == resourceName)
                throw new ArgumentNullException("resourceName");

            resourceName = resourceName.ToLower();

            if (TrackingCache.ContainsKey(resourceName))
                return TrackingCache[resourceName];
            else
            {
                Xom.NtEvent(XEvent.Id.FAST_FAIL_MISSING_RESOURCE,
                   "FastFail - " + resourceName + " - " +
                   "resource is not found, may be caused by codebase failure to configure the resource."
                );

                throw new FastFailTrackerMissingException(resourceName);
            }
        }

        public static FastFailResource GetResource(string resourceName)
        {
            FastFailResourceContext context = GetResourceContext(resourceName);

            return context.Resource;
        }

        private static Dictionary<string, FastFailResourceContext> TrackingCache
        {
            get { return trackingCache != null ? trackingCache : trackingCache = new Dictionary<string, FastFailResourceContext>(); }
        }

        private static object SyncBlock
        {
            get { return syncBlock != null ? syncBlock : syncBlock = new object(); }
        }

        private static Dictionary<string, FastFailResourceContext> trackingCache;
        private static object syncBlock;
    }

    public class FastFailTracker : IDisposable
    {
        public FastFailTracker(FastFailResource resource)
        {
            InitializeTracker(resource, null);
        }

        public FastFailTracker(string resourceName)
        {
            FastFail.FastFailResourceContext context;

            context = FastFail.GetResourceContext(resourceName);

            InitializeTracker(
               context.Resource,
               context.GetAndClearConfigPrefix());
        }

        // when a non-null prefix is specified, the resource is configured before claiming a thread
        private void InitializeTracker(FastFailResource resource, string prefix)
        {
            this.result = null;
            this.tracker = resource;

            if (null != prefix)
            {
                resource.Configure(
                   FastFailResourceConfig.CreateFromResource(resource, prefix, true));
            }

            if (!this.tracker.ClaimThread())
                throw new FastFailException(this.tracker.Name);

            this.start = FastFailClock.Clock.Now;
        }

        #region Exposed Methods
        public void IndicateFailure()
        {
            if (result == null || !result.HasValue)
            {
                result = FastFailResult.Failure;
                tracker.IngestEvent(start, FastFailClock.Clock.Now, result.Value);
                tracker.ReleaseThread();
            }
        }

        public void IndicateSuccess()
        {
            if (result == null || !result.HasValue)
            {
                result = FastFailResult.Success;
                tracker.IngestEvent(start, FastFailClock.Clock.Now, result.Value);
                tracker.ReleaseThread();
            }
        }

        public void IndicateTimeout()
        {
            if (result == null || !result.HasValue)
            {
                result = FastFailResult.Timeout;
                tracker.IngestEvent(start, FastFailClock.Clock.Now, result.Value);
                tracker.ReleaseThread();
            }
        }

        public void Dispose()
        {
            IndicateFailure();
        }
        #endregion

        #region Properties
        public FastFailResource Tracker
        {
            get { return tracker; }
        }

        public DateTime StartTime
        {
            get { return this.start; }
        }

        public string ResourceName
        {
            get { return tracker.Name; }
        }
        #endregion

        private FastFailResource tracker;
        private DateTime start;
        private FastFailResult? result;
    }

    public class FastFailThrottleSelector
    {
        public FastFailThrottleSelector(float throttle)
        {
            this.throttle = throttle;
        }

        public FastFailThrottleSelector()
            : this(1.0f) { }

        public virtual float SelectThrottle(FastFailStatistics statistics)
        {
            return throttle;
        }

        private float throttle;
    }

    public class FastFailSquareThrottleSelector : FastFailThrottleSelector
    {
        public FastFailSquareThrottleSelector() : this(0.5f) { }
        public FastFailSquareThrottleSelector(float tolerance)
        {
            Tolerance = tolerance;
        }

        public override float SelectThrottle(FastFailStatistics statistics)
        {
            if (statistics.AggregatedFeatures.TimeoutRatio > tolerance)
                return 0.0f;

            return 1.0f;
        }

        public float Tolerance
        {
            get { return tolerance; }
            set
            {
                if (tolerance > 1 || tolerance < 0)
                    throw new ArgumentOutOfRangeException("value", tolerance, "range must be in [0, 1]");
                tolerance = value;
            }
        }

        private float tolerance;
    }

    [Serializable]
    public class BaseFastFailException : Exception
    {
        public BaseFastFailException() : base("") { }
        public BaseFastFailException(string resourceName) : this(resourceName, "") { }
        public BaseFastFailException(string resourceName, string message) : this(resourceName, message, null) { }
        public BaseFastFailException(string resourceName, string message, Exception inner)
            : base(message, inner)
        {
            this.resourceName = resourceName;
        }
        protected BaseFastFailException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            resourceName = info.GetString("resourceName");
        }

        [SecurityPermissionAttribute(SecurityAction.LinkDemand, Flags = SecurityPermissionFlag.SerializationFormatter)]
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("resourceName", resourceName);
        }

        public string ResourceName
        {
            get { return resourceName; }
        }

        protected virtual string DefaultMessage
        {
            get { return string.Format("Encountered error for resource '{0}'.", resourceName ?? "(unnamed)"); }
        }

        public override string Message
        {
            get
            {
                string BaseMessage = base.Message;

                if (string.IsNullOrEmpty(BaseMessage))
                    BaseMessage = DefaultMessage;

                return BaseMessage;
            }
        }

        private string resourceName;
    }

    [Serializable]
    public class FastFailException : BaseFastFailException
    {
        public FastFailException() : base("") { }
        public FastFailException(string resourceName) : this(resourceName, "") { }
        public FastFailException(string resourceName, string message) : this(resourceName, message, null) { }
        public FastFailException(string resourceName, string message, Exception inner) : base(resourceName, message, inner) { }

        protected FastFailException(SerializationInfo info, StreamingContext context)
            : base(info, context) { }

        protected override string DefaultMessage
        {
            get { return string.Format("Resource '{0}' has reached its thread threshold.", ResourceName ?? "(unnamed)"); }
        }
    }

    [Serializable]
    public class FastFailTrackerMissingException : BaseFastFailException
    {
        public FastFailTrackerMissingException() : base("") { }
        public FastFailTrackerMissingException(string resourceName) : this(resourceName, "") { }
        public FastFailTrackerMissingException(string resourceName, string message) : this(resourceName, message, null) { }
        public FastFailTrackerMissingException(string resourceName, string message, Exception inner) : base(resourceName, message, inner) { }

        protected FastFailTrackerMissingException(SerializationInfo info, StreamingContext context)
            : base(info, context) { }

        protected override string DefaultMessage
        {
            get { return string.Format("Configuration not performed for resource '{0}'.", ResourceName ?? "(unnamed)"); }
        }
    }
}
