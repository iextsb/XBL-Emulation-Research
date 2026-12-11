using System;
using System.Collections.Generic;

namespace ServerTestFramework
{
    /// <summary>
    /// Thread static storage for data that should be used across an individual test case run.
    /// For use and managed by the framework.
    /// </summary>
    public static class ThreadTracker
    {
        // -- Public

        #region Test Case Name Legacy

        //sets which suite/group/case the caller thread belongs to
        public static void SetTest(string fullName)
        {
            Set(TestCaseNameKey, fullName);
        }

        //gets the current test this thread belongs to
        public static void GetTest(out string fullName)
        {
            //if not initialized yet, set to default
            if (!TryGet<string>(TestCaseNameKey, out fullName) || string.IsNullOrEmpty(fullName))
            {
                fullName = DefaultFullName;
            }
        }

        /// <summary>The dictionary key for the current test case full name.</summary>
        public const string TestCaseNameKey = "TestCaseFullName";

        //default name to place unknown threads in
        public static string DefaultFullName="_";

        #endregion

        #region Generic Thread Data

        /// <summary>
        /// Sets a value within the thread tracking data container.
        /// </summary>
        /// <param name="key">The key to use for the value.</param>
        /// <param name="value">The value to associate with the key.</param>
        public static void Set (string key, object value)
        {
            Dictionary<string, object> data = ThreadTrackData;

            lock (data)
            {
                data[key] = value;
            }

            VerboseOutput(key, value);
        }

        /// <summary>
        /// Attempts to get a value out of the thread tracking data container.
        /// </summary>
        /// <typeparam name="T">The type of value that is expected.</typeparam>
        /// <param name="key">The key to use when looking in the container.</param>
        /// <param name="value">The value will be set to this out parameter.</param>
        /// <returns>True if the container has the key; false if it does not.</returns>
        public static bool TryGet<T> (string key, out T value)
        {
            Dictionary<string, object> data = ThreadTrackData;
            bool isThere = false;
            object inThere = null;

            lock (data)
            {
                isThere = data.TryGetValue(key, out inThere);
            }

            // dictionary doesn't have the key
            if (!isThere)
            {
                value = default(T);
                return false;
            }

            // has the key, just doesn't have any data
            if (inThere == null)
            {
                value = default(T);
                return true;
            }

            // check for type compatability
            if (typeof(T).IsAssignableFrom(inThere.GetType()))
            {
                value = (T)inThere;
                return true;
            }

            // value was wrong type
            throw new InvalidCastException("Cannot cast " + inThere.GetType().FullName + " to " + typeof(T).FullName);
        }

        /// <summary>
        /// Attempts to get a value out of the thread tracking data container; if it does not contain the key, 
        /// add it (atomically) using the default value provided.
        /// </summary>
        /// <typeparam name="T">The type of value that is expected.</typeparam>
        /// <param name="key">The key to use when looking in the container.</param>
        /// <param name="value">The value will be set to this out parameter.</param>
        /// <param name="defaultValue">The default value to use if the key is not present in the container.</param>
        /// <returns>True if the container already had the key; false if it did not.</returns>
        public static bool TryGetSetDefault<T> (string key, out T value, T defaultValue)
        {
            Dictionary<string, object> data = ThreadTrackData;
            object inThere = null;

            lock (data)
            {
                if (!data.TryGetValue(key, out inThere))
                {
                    // dictionary doesn't have the key, add it with the default value
                    data.Add(key, defaultValue);
                    value = defaultValue;
                    return false;
                }
            }

            // has the key, just doesn't have any data
            if (inThere == null)
            {
                value = default(T);
                return true;
            }

            // check for type compatability
            if (typeof(T).IsAssignableFrom(inThere.GetType()))
            {
                value = (T)inThere;
                return true;
            }

            // value was wrong type
            throw new InvalidCastException("Cannot cast " + inThere.GetType().FullName + " to " + typeof(T).FullName);
        }

        /// <summary>
        /// Resets the thread tracking data.
        /// </summary>
        public static void Reset ()
        {
            lock (_threadDataCreationLock)
            {
                _threadTrackData = null;
            }
        }

        /// <summary>
        /// Gets the thread tracking data container, for use in passing data to another thread.
        /// </summary>
        /// <returns>The thread tracking data object.</returns>
        public static object GetThreadTrackerData ()
        {
            return ThreadTrackData;
        }

        /// <summary>
        /// Sets the thread tracking data, for use in passing data to another thread.
        /// </summary>
        /// <param name="data">The thread tracking data object.</param>
        public static void SetThreadTrackerData (object data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }

            if (typeof(Dictionary<string, object>) != data.GetType())
            {
                throw new ArgumentException("Argument is the wrong type", "data");
            }

            lock (_threadDataCreationLock)
            {
                if (_threadTrackData != null)
                {
                    throw new InvalidOperationException("Cannot set the thread tracking data, it has already been initialized.");
                }

                _threadTrackData = (Dictionary<string, object>)data;
            }
        }

        #endregion

        // -- Internal

        /// <summary>Keeps dictionary creation thread safe.</summary>
        private static object _threadDataCreationLock = new object();

        /// <summary>Backing for ThreadTrackData.</summary>
        [ThreadStatic]
        private static Dictionary<string, object> _threadTrackData;

        /// <summary>
        /// The thread tracking data dictionary.
        /// </summary>
        private static Dictionary<string, object> ThreadTrackData
        {
            get
            {
                Dictionary<string, object> ans = _threadTrackData;

                if (ans == null)
                {
                    lock (_threadDataCreationLock)
                    {
                        ans = _threadTrackData;

                        if (ans == null)
                        {
                            _threadTrackData = ans = new Dictionary<string, object>();
                        }
                    }
                }

                return ans;
            }
        }

        //Output any changes to debug
        private static void VerboseOutput (string key, object value)
        {
#if false
            Global.RO.Debug(key + " set to: " + value.ToString());
#endif
        }
    };

};
