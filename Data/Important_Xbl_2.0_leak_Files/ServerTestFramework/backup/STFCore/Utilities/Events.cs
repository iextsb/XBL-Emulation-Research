using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Works with event logs on multiple servers.  Primary use is searching for specific
    /// events withing logs since the last checkpoint.
    /// </summary>
    /// <example>
    /// // Set up checking event log for the kdc xmacs...
    /// string[] servers = Global.XEnv.GetServerListByInterface(xonline.common.config.Interface.kdcsvc);
    /// Events logs = new Events(servers);
    /// logs.Source = "XMACS"; //optional
    /// logs.Init();
    /// // Run tests...
    /// ...
    /// // Check for events by search string in new events.
    /// if (change.TestForChange("execution failed"))
    /// ...
    /// </example>
    public class Events
    {
        private Dictionary<string, int> _serverLastCheck;
        private string _log = "Application";
        private string _source="";
        private string[] _servers;

        public Events()
        {
        }

        public Events(string[] servers)
        {
            _servers = servers;
        }

        /// <summary>
        /// List of servers to check for events.
        /// </summary>
        public string[] Servers
        {
            get { return _servers; }
            set { _servers = value; }
        }
    
        /// <summary>
        /// Source of the events.  ie. 'xmatchfd'
        /// </summary>
        public string Source
        {
            get { return _source; }
            set { _source = value; }
        }

        /// <summary>
        /// Name of the Log to access.  Default 'Application'
        /// </summary>
        public string Log
        {
            get { return _log; }
            set { _log = value; }
        }

        /// <summary>
        /// Run before your operation to get a base for the log.
        /// </summary>
        /// <returns>True if all servers listed responded; false if any did not.</returns>
        public bool Init()
        {
            bool allGood=true;
            if (_serverLastCheck == null)
            {
                _serverLastCheck = new Dictionary<string, int>();
            }

            _serverLastCheck.Clear();

            foreach(string server in _servers)
            {
                try
                {
                    //get the latest index in the log
                    EventLog eventLog = new EventLog(Log, server, Source);
                    EventLogEntry entry = eventLog.Entries[eventLog.Entries.Count-1];

                    //add server
                    _serverLastCheck.Add(server, entry.Index);
                }
                catch (Exception e)
                {
                    allGood=false;
                    CoreGlobal.RO.Warn("Machine \""+server+"\" did not respond to event log request, so we won't be able to check it: "+e.Message);
                }
            }

            return allGood;
        }

        #region Member TestForChange*

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called.
        /// </summary>
        /// <param name="search">String to look for in the log.</param>
        /// <returns>True if Search string is found in any log since the last advancement.</returns>
        public bool TestForChange (string search)
        {
            return TestForChange(search, true);
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called with advance == true.
        /// </summary>
        /// <param name="search">String to look for in the log.</param>
        /// <param name="advance">If true, advances the search index; if false, does not.</param>
        /// <returns>True if Search string is found in any log since the last advancement.</returns>
        public bool TestForChange (string search, bool advance)
        {
            // check each server
            foreach(string server in _servers)
            {
                if (_serverLastCheck.ContainsKey(server)) //except ones we couldn't connect to
                {
                    int lastChecked;
                    bool isChanged = TestServerForEvents(server, _log, _source, search, _serverLastCheck[server], 
                        out lastChecked);

                    if (advance)
                    {
                        _serverLastCheck[server] = lastChecked;
                    }
                    
                    if (isChanged)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called.
        /// </summary>
        /// <param name="id">The event id to search for.</param>
        /// <returns>True if event id is found in any log since the last advancement.</returns>
        public bool TestForChange (long id)
        {
            return TestForChange(id, null, true);
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called.
        /// </summary>
        /// <param name="id">The event id to search for.</param>
        /// <param name="eventData">The event data to check events for.</param>
        /// <returns>True if event id is found in any log since the last advancement.</returns>
        public bool TestForChange (long id, byte[] eventData)
        {
            return TestForChange(id, eventData, true);
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called with advance == true.
        /// </summary>
        /// <param name="id">The event id to search for.</param>
        /// <param name="advance">If true, advances the search index; if false, does not.</param>
        /// <returns>True if event id is found in any log since the last advancement.</returns>
        public bool TestForChange (long id, bool advance)
        {
            return TestForChange(id, null, advance);
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called with advance == true.
        /// </summary>
        /// <param name="id">The event id to search for.</param>
        /// <param name="eventData">The event data to check events for.</param>
        /// <param name="advance">If true, advances the search index; if false, does not.</param>
        /// <returns>True if event id is found in any log since the last advancement.</returns>
        public bool TestForChange (long id, byte[] eventData, bool advance)
        {
            // check each server
            foreach (string server in _servers)
            {
                if (_serverLastCheck.ContainsKey(server)) //except ones we couldn't connect to
                {
                    int lastChecked;
                    bool isChanged = TestServerForEvents(server, _log, _source, id, eventData, _serverLastCheck[server],
                        out lastChecked);

                    if (advance)
                    {
                        _serverLastCheck[server] = lastChecked;
                    }

                    if (isChanged)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called.
        /// </summary>
        /// <param name="search">The string to search for.</param>
        /// <param name="expect">True if the string is expected; false if it is not.</param>
        /// <returns>
        /// If expect is true: Returns true if the string is found on all servers; false if it is missing from one or more.
        /// If expect is false: Returns true if the string is not found on all servers; false if it is found on one or more.
        /// </returns>
        public bool TestForChangeAll (string search, bool expect)
        {
            return TestForChangeAll(search, expect, true);
        }

        /// <summary>
        /// Searches new entries since Init() or the last TestForChange* was called with advance == true.
        /// </summary>
        /// <param name="search">The string to search for.</param>
        /// <param name="expect">True if the string is expected; false if it is not.</param>
        /// <param name="advance">If true, advances the last time; if false, does not.</param>
        /// <returns>
        /// If expect is true: Returns true if the string is found on all servers; false if it is missing from one or more.
        /// If expect is false: Returns true if the string is not found on all servers; false if it is found on one or more.
        /// </returns>
        public bool TestForChangeAll (string search, bool expect, bool advance)
        {
            foreach (string server in _servers)
            {
                if (_serverLastCheck.ContainsKey(server))
                {
                    int lastChecked;
                    bool isChanged = TestServerForEvents(server, _log, _source, search, _serverLastCheck[server], 
                        out lastChecked);

                    if (advance)
                    {
                        _serverLastCheck[server] = lastChecked;
                    }

                    if (isChanged != expect)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        #endregion

        #region Static TestServerForEvents

        /// <summary>
        /// Searches the server log for the search string that occured in an event after begin.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="search">The string to search for.</param>
        /// <param name="begin">The earliest the event could occur to be relevant.</param>
        /// <param name="outLastTime">Output param: The last time value that was checked for events in the log.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, string search, 
            DateTime begin, out DateTime outLastTime)
        {
            EventLog eventLog = new EventLog(log, server, source);
            EventLogEntry[] entries = GetEventsAfter(eventLog, begin);

            // this means that no events happened after begin, has to be false
            if (entries.Length == 0)
            {
                outLastTime = eventLog.Entries[eventLog.Entries.Count - 1].TimeGenerated;
                return false;
            }

            outLastTime = entries[entries.Length - 1].TimeGenerated;

            for (int i = entries.Length - 1; i >= 0; --i)
            {
                EventLogEntry entry = entries[i];

                if (source!=null && source.Length>0 && entry.Source!=source)
                {
                    continue;
                }

                if (entry.Message.ToLower().Contains(search.ToLower()))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Searches the server log for the search string that occured in an event after the given index.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="search">The string to search for.</param>
        /// <param name="index">The search will begin after the event with this index.</param>
        /// <param name="outLastIndex">Output param: The index of the last event that was checked in the log.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, string search,
            int index, out int outLastIndex)
        {
            EventLog eventLog = new EventLog(log, server, source);
            EventLogEntry[] entries = GetEventsAfter(eventLog, index);

            // this means that no events happened after index, has to be false
            if (entries.Length == 0)
            {
                outLastIndex = eventLog.Entries[eventLog.Entries.Count - 1].Index;
                return false;
            }

            outLastIndex = entries[entries.Length - 1].Index;

            for (int i = entries.Length - 1; i >= 0; --i)
            {
                EventLogEntry entry = entries[i];

                if (source != null && source.Length > 0 && entry.Source != source)
                {
                    continue;
                }

                if (entry.Message.ToLower().Contains(search.ToLower()))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Searches the server log for the event id after begin.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="id">The event id to search for.</param>
        /// <param name="begin">The earliest the event could occur to be relevant.</param>
        /// <param name="end">The latest the event could occur to be relevant.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, long id, DateTime begin,
            DateTime end)
        {
            EventLog eventLog = new EventLog(log, server, source);
            EventLogEntry[] entries = GetEventsAfter(eventLog, begin);

            for (int i = entries.Length - 1; i >= 0; --i)
            {
                EventLogEntry entry = entries[i];

                if (end < entry.TimeGenerated)
                {
                    continue;
                }

                if (source != null && source.Length > 0 && entry.Source != source)
                {
                    continue;
                }

                // because of the fact that InstanceId includes extra information, we let the bottom 30 bits match as well
                if (entry.InstanceId == id || (entry.InstanceId & 0x3FFFFFFF) == (id & 0x3FFFFFFF))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Searches the server log for the event id that occured after the given index.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="id">The event id to search for.</param>
        /// <param name="index">The search will begin after the event with this index.</param>
        /// <param name="outLastIndex">Output param: The index of the last event that was checked in the log.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, long id,
            int index, out int outLastIndex)
        {
            return TestServerForEvents(server, log, source, id, null, index, out outLastIndex);
        }

        /// <summary>
        /// Searches the server log for the event id that occured after the given index.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="id">The event id to search for.</param>
        /// <param name="eventData">The binary data that should be included in the event.</param>
        /// <param name="index">The search will begin after the event with this index.</param>
        /// <param name="outLastIndex">Output param: The index of the last event that was checked in the log.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, long id, byte[] eventData,
            int index, out int outLastIndex)
        {
            EventLog eventLog = new EventLog(log, server, source);
            EventLogEntry[] entries = GetEventsAfter(eventLog, index);

            // this means that no events happened after index, has to be false
            if (entries.Length == 0)
            {
                outLastIndex = eventLog.Entries[eventLog.Entries.Count - 1].Index;
                return false;
            }

            outLastIndex = entries[entries.Length - 1].Index;

            for (int i = entries.Length - 1; i >= 0; --i)
            {
                EventLogEntry entry = entries[i];

                if (source != null && source.Length > 0 && entry.Source != source)
                {
                    continue;
                }

                // because of the fact that InstanceId includes extra information, we let the bottom 30 bits match as well
                if (entry.InstanceId == id || (entry.InstanceId & 0x3FFFFFFF) == (id & 0x3FFFFFFF))
                {
                    // if we need to check event data
                    if (eventData != null)
                    {
                        byte[] entryData = entry.Data;

                        // event has no data, so it can't be right
                        // or the length is wrong
                        if (entryData == null || eventData.Length != entryData.Length)
                        {
                            continue;
                        }

                        // check the bytes
                        bool bytesBad = false;

                        for (int j = 0, k = eventData.Length; j < k; ++j)
                        {
                            if (eventData[j] != entryData[j])
                            {
                                bytesBad = true;
                                break;
                            }
                        }

                        if (bytesBad)
                        {
                            continue;
                        }
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Searches the server log for the event id after begin.
        /// </summary>
        /// <param name="server">The server to search.</param>
        /// <param name="log">The log to search.</param>
        /// <param name="source">The source of events.</param>
        /// <param name="id">The event id to search for.</param>
        /// <param name="search">The string to search for.</param>
        /// <param name="begin">The earliest the event could occur to be relevant.</param>
        /// <param name="end">The latest the event could occur to be relevant.</param>
        /// <returns>True if a matching event is found; false if it is not.</returns>
        public static bool TestServerForEvents (string server, string log, string source, long id, string search, 
            DateTime begin, DateTime end)
        {
            EventLog eventLog = new EventLog(log, server, source);
            EventLogEntry[] entries = GetEventsAfter(eventLog, begin);

            for (int i = entries.Length - 1; i >= 0; --i)
            {
                EventLogEntry entry = entries[i];

                if (end < entry.TimeGenerated)
                {
                    continue;
                }

                if (source != null && source.Length > 0 && entry.Source != source)
                {
                    continue;
                }

                // because of the fact that InstanceId includes extra information, we let the bottom 30 bits match as well
                if ((entry.InstanceId == id || (entry.InstanceId & 0x3FFFFFFF) == (id & 0x3FFFFFFF)) && entry.Message.Contains(search))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TestServerForEvents(string server, string log, string source, string search, DateTime begin)
        {
            DateTime lastTimeWaste=new DateTime();
            return TestServerForEvents(server, log, source, search, begin, out lastTimeWaste);
        }

        #endregion

        #region Protected

        /// <summary>
        /// Gets all of the events after a certain time.  Attempts to compensate for a moving log target.
        /// </summary>
        /// <param name="eventLog">The log to get from.</param>
        /// <param name="begin">The time to start getting events.</param>
        /// <returns>An array of events from the log after the time.</returns>
        /// <remarks>
        /// The change to make this copy out the timed list of entries was due to the fact that when the event log
        /// becomes too large, it will automatically truncate.  This would cause the end of the list to drop out
        /// from under the index, throwing an exception.
        /// 
        /// We now do a binary search to find the oldest entry we care about, then copy out the entries from that
        /// one to the end.  If the oldest entry in the log hasn't changed, then we continue on.
        /// </remarks>
        protected static EventLogEntry[] GetEventsAfter (EventLog eventLog, DateTime begin)
        {
            EventLogEntry first = null;
            EventLogEntry[] entries = null;
            int tries_left = 10;

            while (tries_left > 0)
            {
                --tries_left;

                first = eventLog.Entries[0];
                int pos = FindFirstGTE(eventLog, begin);

                // although this could still not be perfect, its all we can do
                if (first.Equals(eventLog.Entries[0]))
                {
                    // this means that no events happened after begin, has to be empty
                    if (pos == -1)
                    {
                        return new EventLogEntry[0];
                    }

                    entries = new EventLogEntry[eventLog.Entries.Count - pos];

                    // hopefully we do this fast enough...
                    try
                    {
                        for (int i = 0; i < entries.Length; ++i)
                        {
                            entries[i] = eventLog.Entries[pos + i];
                        }

                        // check again for good measure
                        if (first.Equals(eventLog.Entries[0]))
                        {
                            break;
                        }
                    }
                    catch (Exception e)
                    {
                        CoreGlobal.RO.Debug("Got an exception when copying the entries over: " + e.Message);
                    }

                    // oh well, fail back around
                    entries = null;
                }
            }

            // ran out of tries
            if (entries == null)
            {
                throw new Exception("The event log that you are attempting to check is moving to fast to " +
                    "correctly analyze.");
            }

            return entries;
        }

        /// <summary>
        /// Does a binary search to find the first entry whose time is >= the time passed in.
        /// </summary>
        /// <param name="log">The log to search.</param>
        /// <param name="time">The time to search for.</param>
        /// <returns>The index of the entry, or -1 if it all entries are earlier than time.</returns>
        protected static int FindFirstGTE (EventLog log, DateTime time)
        {
            EventLogEntryCollection elec = log.Entries;
            int low = 0, high = -1;
            int pos = elec.Count / 2;

            while (true)
            {
                if (elec[pos].TimeGenerated < time)
                {
                    if (pos + 1 >= elec.Count)
                    {
                        return -1;
                    }
                    else if (elec[pos + 1].TimeGenerated >= time)
                    {
                        return pos + 1;
                    }
                    else
                    {
                        low = pos;
                        pos += ((high == -1 ? elec.Count : high) - pos) / 2;
                    }
                }
                else
                {
                    if (pos == 0)
                    {
                        return 0;
                    }
                    else if (elec[pos - 1].TimeGenerated < time)
                    {
                        return pos;
                    }
                    else
                    {
                        high = pos;
                        pos = low + (pos - low) / 2;
                    }
                }
            }
        }

        /// <summary>
        /// Gets all of the events after a certain index.  Attempts to compensate for a moving log target.
        /// </summary>
        /// <param name="eventLog">The log to get from.</param>
        /// <param name="index">The index after which to start getting events.</param>
        /// <returns>An array of events from the log after the index..</returns>
        protected static EventLogEntry[] GetEventsAfter (EventLog eventLog, int index)
        {
            EventLogEntry first = null;
            EventLogEntry[] entries = null;
            int tries_left = 10;

            while (tries_left > 0)
            {
                --tries_left;

                first = eventLog.Entries[0];

                List<EventLogEntry> ans = new List<EventLogEntry>();

                // hopefully we do this fast enough...
                try
                {
                    EventLogEntryCollection elec = eventLog.Entries;
                    int pos = elec.Count - 1;

                    while (pos >= 0 && elec[pos].Index > index)
                    {
                        ans.Add(elec[pos--]);
                    }

                    // check again for good measure
                    if (first.Equals(eventLog.Entries[0]))
                    {
                        ans.Reverse();
                        entries = ans.ToArray();
                        break;
                    }
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Debug("Got an exception when copying the entries over: " + e.Message);
                }
            }

            // ran out of tries
            if (entries == null)
            {
                throw new Exception("The event log that you are attempting to check is moving to fast to " +
                    "correctly analyze.");
            }

            return entries;
        }

        /// <summary>
        /// Does a binary search to find the first entry whose index is > the index passed in.
        /// </summary>
        /// <param name="log">The log to search.</param>
        /// <param name="index">The index to search for.</param>
        /// <returns>The index of the entry, or -1 if it all entries are earlier than index.</returns>
        protected static int FindFirstGT (EventLog log, int index)
        {
            EventLogEntryCollection elec = log.Entries;
            int low = 0, high = -1;
            int pos = elec.Count / 2;

            for (int i = 0, j = elec.Count; i < j; ++i)
            {
                if (elec[pos].Index <= index)
                {
                    if (pos + 1 >= elec.Count)
                    {
                        return -1;
                    }
                    else if (elec[pos + 1].Index > index)
                    {
                        return pos + 1;
                    }
                    else
                    {
                        low = pos;
                        pos += ((high == -1 ? elec.Count : high) - pos + 1) / 2;
                    }
                }
                else
                {
                    if (pos == 0)
                    {
                        return 0;
                    }
                    else if (elec[pos - 1].Index <= index)
                    {
                        return pos;
                    }
                    else
                    {
                        high = pos;
                        pos = low + (pos - low) / 2;
                    }
                }
            }

            throw new Exception(string.Format("Unable to find event index: low[{0}], high[{1}], pos[{2}], elec.Count[{3}]", 
                low, high, pos, elec.Count));
        }

        #endregion
    }

    /// <summary>
    /// Monitors an eventlog for a list of events.
    /// </summary>
    public class EventMonitor
    {
        public EventMonitor(string []serverList, string []eventStringList, string optionalSource, string optionalLogFileName)
        {
            servers=(string[])serverList.Clone();
            events=(string[])eventStringList.Clone();
            logFile=optionalLogFileName;
            source=optionalSource;

            ResetWatcher();
        }

        /// <summary>
        /// Checks eventChecker for an occurance of any event in eventStringList.
        /// If a logfile was provided, the event will be saved to that file.
        /// If another Poll on the object is already in progress, it returns immediately with null.
        /// </summary>
        /// <returns>A list of events that occured, or null if none (or failure trying to check).</returns>
        public string[] Poll()
        {
            if (inProgress) return null;
            if (watcher==null) ResetWatcher();
            if (watcher==null) return null;

            lock (pollLock)
            {
                try
                {
                    inProgress=true;

                    System.Collections.Generic.List<string> hits=new System.Collections.Generic.List<string>();

                    for (int i=0; i<events.Length; ++i)
                    {
                        bool adv=(i==events.Length-1?true:false);

                        if (watcher.TestForChange(events[i],adv))
                        {
                            //TODO: ideally we could grab the full event text here
                            LogString("Event string detected: "+events[i]);
                            hits.Add(events[i]);
                        }
                    }

                    if (hits.Count==0) return null;
                    else return hits.ToArray();
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Warn("Exception trying to check event log (we will try to resync to it): "+e.Message);
                    LogString("Event Monitor: Exception trying to check events.  We will resync: "+e.Message);
                    ResetWatcher();
                    return null;
                }
                finally
                {
                    inProgress=false;
                }
            }
        }

        // --

        private void ResetWatcher()
        {
            watcher=new Events(servers);
            if (source!=null && source.Length>0) watcher.Source=source;

            try
            {
                watcher.Init();
                LogString("Initialized event watcher.");
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Warn("Exception in EventMonitor ResetWatcher: "+e.Message);
                LogString("Failed to initialize event watcher: "+e.Message);
                watcher=null;
            }
        }

        private void LogString(string str)
        {
            if (logFile==null || logFile.Length==0) return;

            //build the string into a byte array
            string logstr=System.DateTime.Now+": "+str+"\r\n";

            //write it
            try
            {
                System.IO.StreamWriter sw=System.IO.File.AppendText(logFile);
                sw.Write(logstr);
                sw.Close();
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Warn("Failed to log event to file: "+e.Message);
            }
        }

        private string []servers;
        private string logFile=null;
        private string []events;
        private string source;

        private object pollLock=new object();
        private bool inProgress=false;

        private Events watcher;
    }
}
