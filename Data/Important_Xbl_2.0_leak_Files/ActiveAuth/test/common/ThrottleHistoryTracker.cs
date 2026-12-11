using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using ServerTestFramework.LiveService.Auth;

namespace PirateSGTest
{
    /// <summary>
    /// Used for tracking the call history for ActiveAuth throttling.
    /// Is both the data container and the static entry point for use.
    /// </summary>
    class ThrottleHistoryTracker
    {
        #region Static

        public static readonly Dictionary<string, ActiveAuthHttpConfig.PolicyEntry> TEST_POLICIES =
            new Dictionary<string, ActiveAuthHttpConfig.PolicyEntry>();

        public const uint HttpResponseGood = 200;
        public const uint HttpResponseBlocked = 503;

        /// <summary>
        /// The tracking data.
        /// </summary>
        protected static Dictionary<string, ThrottleHistoryTracker> _tracked = 
            new Dictionary<string, ThrottleHistoryTracker>();

        /// <summary>
        /// Gets the tracker for the given values, or null if no tracking.
        /// </summary>
        public static ThrottleHistoryTracker Get (string id, string url)
        {
            string key = CreateKey(id, url);
            lock (_tracked)
            {
                if (_tracked.ContainsKey(key))
                {
                    return _tracked[key];
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the tracker for the given values, or creates one if none exists.
        /// </summary>
        public static ThrottleHistoryTracker GetOrCreate (string id, string url)
        {
            string key = CreateKey(id, url);
            lock (_tracked)
            {
                if (_tracked.ContainsKey(key))
                {
                    return _tracked[key];
                }
                else
                {
                    ThrottleHistoryTracker tht = new ThrottleHistoryTracker(id, url);
                    _tracked.Add(key, tht);
                    return tht;
                }
            }
        }

        /// <summary>
        /// Creates a key from the given values.
        /// </summary>
        protected static string CreateKey (string id, string url)
        {
            return (id + "|" + url);
        }

        /// <summary>
        /// Clears the history.  Don't do this without good reason...
        /// </summary>
        public static void Clear ()
        {
            _tracked.Clear();
        }

        #endregion

        #region Instance

        /// <summary>The id (usually passport puid, can be ip) that is being tracked.</summary>
        protected string _id = null;
        /// <summary>The policy/url that is throttled.</summary>
        protected ActiveAuthHttpConfig.PolicyEntry _policy = null;
        /// <summary>The value we expect will be used to throttle us.</summary>
        protected double _val = 0.0;
        /// <summary>The last time that the tracker was updated.</summary>
        protected DateTime _lastupdate = DateTime.MinValue;

        public ThrottleHistoryTracker (string id, string url)
        {
            _id = id;
            _policy = TEST_POLICIES[url];
        }

        /// <summary>
        /// Increments and decays the value.  Essentially does lock(this) for synchronization.
        /// </summary>
        /// <returns>A value indicating what the HTTP response code should be based on the policy.</returns>
        [MethodImpl(MethodImplOptions.Synchronized)]
        public uint Increment ()
        {
            // check to see if we have ever been incremented
            if (_val == 0.0 && _lastupdate == DateTime.MinValue)
            {
                _val = 1.0;
                _lastupdate = DateTime.UtcNow;
                return (_policy.ThrottleThreshold <= 1 ? HttpResponseBlocked : HttpResponseGood);
            }

            // compute decay
            DateTime now = DateTime.UtcNow;
            double elapsed = (now - _lastupdate).TotalSeconds;
            double hl = (double)_policy.ThrottleHalflifeSeconds;
            double decay = Math.Pow(2.0, -(elapsed / hl));

            // compute new value
            _val *= decay;
            _val += 1;
            _lastupdate = now;

            return (((int)_val) >= _policy.ThrottleThreshold ? HttpResponseBlocked : HttpResponseGood);
        }

        /// <summary>
        /// The amount of time before we could safely not be throttled.
        /// </summary>
        public double PenaltyTime
        {
            get
            {
                double val;
                DateTime lastupdate;

                lock (this)
                {
                    val = _val;
                    lastupdate = _lastupdate;
                }

                double decay = val / (((double)_policy.ThrottleThreshold) - 1.1);
                // can call now!
                if (decay < 1.0) { return 0.0; }

                double seconds_to_decay = Math.Log(decay, 2) * ((double)_policy.ThrottleHalflifeSeconds);
                double seconds_left = seconds_to_decay - (DateTime.UtcNow - lastupdate).TotalSeconds;

                return Math.Max(seconds_left, 0.0);
            }
        }

        #endregion
    }
}
