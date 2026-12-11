using System;
using System.Text;
using System.Collections;

using xonline.common.config;
using xonline.common.mgmt;

namespace xonline.common.service
{
    public class EventThrottler
    {

        private const ulong HNS_PER_SECOND = 10000000;

        enum ALLOW_TYPE
        {
            UNKNOWN         = 0,
            ALWAYS_ALLOW    = 1,    // This event will always occur, and isn't tracked
            SOMETIMES_ALLOW = 2,    // This event will sometimes occur (based on other params)
            NEVER_ALLOW     = 3     // This event has been squelched
        };

        class EventTrackingStuff               // sizeof() == 28
        {
            public ulong LastTime         = 0;
            public ulong FirstTimeThisSec = 0;
            public uint  NumSkips         = 0;
            public uint  UnitsLastSec     = 0;
            public uint  UnitsThisSec     = 0;
        };

        class PerEventStuff
        {
            public EventTrackingStuff evt = new EventTrackingStuff();

            public string[] Text = null;
            public ushort EventId = 0;

            public ALLOW_TYPE AllowType = ALLOW_TYPE.UNKNOWN;

            public ulong EventInterval = 0;       // Interval between allowed events in 100-nanosecond units
            public uint AlertUnitsPerSec = 0;     // either events/packets or bytes, depending on fRateUnitsAreBytes
            public uint Reserved = 0;
            
            public bool EventFired(out uint numSkips)
            {
                numSkips = 0;
                bool fireIt = true;
                
                if (AllowType == ALLOW_TYPE.ALWAYS_ALLOW)
                {
                    // always let this thru
                    return true;
                }
                    
                if (AllowType == ALLOW_TYPE.NEVER_ALLOW)
                {
                    return false;
                }


                //
                // Handle any rate tracking on second-aligned boundaries; gather an approximation
                // of the current rate when the trigger threshold is crossed in the current second.
                //
                ulong hnsNow = (ulong) DateTime.Now.ToFileTime();
    
                if( AlertUnitsPerSec > 0 )
                {
                    ulong ulNowSecs = hnsNow / HNS_PER_SECOND;
                    ulong ulThenSecs = evt.FirstTimeThisSec / HNS_PER_SECOND;
    
                    if( ulNowSecs != ulThenSecs )
                    {
                        evt.UnitsLastSec = ( ulNowSecs == ulThenSecs + 1 ) ? evt.UnitsThisSec : 0;
                        evt.UnitsThisSec = 0;
                        evt.FirstTimeThisSec = hnsNow;
                    }
                }
    
                evt.UnitsThisSec++;
    
                if( ( evt.UnitsThisSec >= AlertUnitsPerSec ) &&
                    ( ( 0 == evt.LastTime ) ||
                    ( hnsNow >= evt.LastTime + EventInterval ) ) )
                {
    
                    //
                    // We're going to allow this event; indicate how many similar ones have been skipped
                    //
                    numSkips = evt.NumSkips;
                    evt.NumSkips = 0;
    
                    evt.UnitsThisSec = 0;
                    evt.LastTime = hnsNow;
                    fireIt = true;
                }
                else
                {
                    //
                    // Make sure we track recent rate properly by resetting our counter each second when we would
                    // have alerted if it had been long enough since the last alert
                    //
                    if( ( evt.UnitsThisSec >= AlertUnitsPerSec ) &&
                        ( hnsNow >= evt.FirstTimeThisSec + HNS_PER_SECOND ) )
                    {
                        evt.UnitsThisSec = 0;
                    }
    
                    //
                    // We're suppressing this event because the outside world doesn't want to know about this kind
                    // of thing until we reach our configured rate (globally or per-IP) and it has been 'a while'
                    // since the last time we alerted
                    //
                    evt.NumSkips++;
                    fireIt = false;
                }
                
                return( fireIt );
            }
            
        };


        private static Hashtable _eventThrottlesById = new Hashtable();
        private static ArrayList _eventThrottlesByText = new ArrayList();
        private static bool _reloadConfig = true;

        static EventThrottler()
        {
            Config.MultiSettingChange += new MultiSettingChangeEventHandler(EventThrottler.MultiSettingsChanged);
            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(EventThrottler.OnControlRequest);
        }


        public static void MultiSettingsChanged(object sender, MultiSettingChangeEventArgs e)
        {
            if(e.MultiSetting != MultiSetting.xmgmt_eventThrottles)
                return;

            LoadEventSettings(e.ValueNew);
        }


        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            try
            {
                switch (args.Command)
                {
                    case "help":
                        XomControlConnection.SendMessage(
                            "EventThrottler help:\r\n" +
                            " listevents (le) -- lists all currently throttled events.\r\n" +
                            " addevent (ae) -- adds (or updates) event throttling settings.   settings are \r\n" +
                            "       separated by ';'.   They can be:\r\n" +
                            "       id=<event id> (0 if all events)\r\n" +
                            "       text=<search text>\r\n" +
                            "       freq=<always|sometimes|never>\r\n" +
                            "       intervalsecs=<seconds between events>\r\n" +
                            "       alertrate=<# of events per second>\r\n" +
                            "\r\n" +
                            "  For example, to turn off the event thrown from a missing achievement:\r\n" +
                            "   text=Achievement not found;freq=never\r\n" +
                            "  or to limit it to every 5 seconds:\r\n" +
                            "   text=Achievement not found;intervalsecs=5\r\n" +
                            "  or to allow event id 2 up to twenty times per second:\r\n" +
                            "   id=2;alertrate=20\r\n" +
                            "\r\n" +
                            "  NOTE: Events configured via xmgmt will be overwritten if the\r\n" +
                            "   xmgmt_eventThrottles setting changes!\r\n\r\n",
                            args.RequestId);
                        args.Handled = true;
                        break;

                    case "listevents":
                    case "le":
                        XomControlConnection.SendMessage(ProcessListEvents(args), args.RequestId);
                        args.Handled = true;
                        break;

                    case "addevent":
                    case "ae":
                        XomControlConnection.SendMessage(ProcessAddEvent(args), args.RequestId);
                        args.Handled = true;
                        break;
                }
            }
            catch(Exception e)
            {
                XomControlConnection.SendMessage("Error: " + e.ToString() + "\r\n\r\n", args.RequestId);
            }
        }

        public static string ProcessListEvents(ControlRequestEventArgs args)
        {
            if (_eventThrottlesById.Keys.Count == 0 &&
                _eventThrottlesByText.Count == 0)
            {
                return "No events are currently throttled.\r\n";
            }

            StringBuilder bldr = new StringBuilder();

            foreach (object key in _eventThrottlesById.Keys)
            {
                PerEventStuff eventConfig = (PerEventStuff)_eventThrottlesById[key];
                bldr.Append("EventID: " + key.ToString() + "\r\n");
                bldr.Append("  Frequency:     " + eventConfig.AllowType.ToString() + "\r\n");
                bldr.Append("  Interval (hns):" + eventConfig.EventInterval + "\r\n");
                bldr.Append("  Rate:          " + eventConfig.AlertUnitsPerSec + "\r\n");
            }


            foreach (PerEventStuff eventConfig in _eventThrottlesByText)
            {
                bldr.Append("EventText: " + String.Join("*", eventConfig.Text) + "\r\n");
                bldr.Append("  Frequency:     " + eventConfig.AllowType.ToString() + "\r\n");
                bldr.Append("  Interval (hns):" + eventConfig.EventInterval + "\r\n");
                bldr.Append("  Rate:          " + eventConfig.AlertUnitsPerSec + "\r\n");
            }

            return bldr.ToString();
        }

        public static string ProcessAddEvent(ControlRequestEventArgs args)
        {
            PerEventStuff eventConfig;
            string error;

            eventConfig = GetPerEventConfig(args.CommandArgs[0], out error);
            if (error != null)
            {
                return error + "\r\n";
            }
            
            if (eventConfig.Text == null || eventConfig.Text.Length == 0)
            {
                _eventThrottlesById[eventConfig.EventId] = eventConfig;
            }
            else
            {
                _eventThrottlesByText.Add(eventConfig);    
            }
            
            return "OK";
        }

        private static void LoadEventSettings(string[] eventThrottles)
        {
            //
            // Load any pre-configured event settings
            //
            PerEventStuff eventConfig;
            string error;   
            ArrayList eventConfigsByText = new ArrayList();
            Hashtable eventConfigsById = new Hashtable();

            // since we log events in this method, make sure those calls don't recursively call back in
            _reloadConfig = false;

            if (eventThrottles == null)
            {
                eventThrottles = Config.GetMultiSetting(MultiSetting.xmgmt_eventThrottles);
            }

            if (eventThrottles != null && eventThrottles.Length != 0)
            {
                foreach (string throttle in eventThrottles)
                {
                    eventConfig = GetPerEventConfig(throttle, out error);
                    if (error != null)
                    {
                        EventBuilder.LogEvent(XEvent.Id.COMMON_CONFIG_274, error, null);
                        continue;
                    }
                    
                    if (eventConfig.Text == null || eventConfig.Text.Length == 0)
                    {
                        eventConfigsById[eventConfig.EventId] = eventConfig;
                    }
                    else
                    {
                        eventConfigsByText.Add(eventConfig);
                    }
                }
            }
            
            _eventThrottlesById = eventConfigsById;
            _eventThrottlesByText = eventConfigsByText;
        }
        
        private static PerEventStuff GetPerEventConfig(string throttle, out string error)
        {
            string[] settings = throttle.Split(new char[] { ';' });
            
            PerEventStuff evtSettings = new PerEventStuff();
            error = null;
            
            // collapse any ;'s that were preceeded by \
            for (int i = 0; i < settings.Length - 1; i++)
            {
                if (settings[i].EndsWith("\\"))
                {
                    // get rid of the escape character, and concatonate the subsequent ';'
                    settings[i] = settings[i].Substring(0, settings[i].Length-1) + ";" + settings[i+1];
                    settings[i+1] = "";
                }
            }
            
            foreach (string setting in settings)
            {
                if (setting == "")
                    continue;
                
                int eqidx = setting.IndexOf('=');
                if (eqidx == -1)
                {
                    error =  "One of the settings for xmgmt_eventThrottler contains an invalid string '" + throttle + "'";
                    evtSettings = null;
                    break;
                }
                
                string name = setting.Substring(0, eqidx).ToLower().Trim();
                string value = setting.Substring(eqidx + 1);
                
                switch (name)
                {
                case "id":
                    try
                    {
                        evtSettings.EventId = Convert.ToUInt16(value);
                    }
                    catch
                    {
                        error = "One of the settings for xmgmt_eventThrottler contains an invalid value for EventId: '" + throttle + "'";
                        evtSettings = null;
                        goto leave;
                    }    
                    break;
                    
                case "text":
                    evtSettings.Text = value.Split('*');
                    for (int i = 0; i< evtSettings.Text.Length - 1; i++)
                    {
                        if (evtSettings.Text[i] != null && evtSettings.Text[i].EndsWith("\\"))
                        {
                            // get rid of the escape character, and concatonate the subsequent '*'
                            evtSettings.Text[i] = evtSettings.Text[i].Substring(0, evtSettings.Text[i].Length-1) + "*" + evtSettings.Text[i+1];
                            evtSettings.Text[i+1] = null;
                        }
                    }        
                    break;

                case "freq":
                    switch( value.ToLower() )
                    {
                    case "maybe":
                    case "some":
                    case "sometimes":
                        evtSettings.AllowType = ALLOW_TYPE.SOMETIMES_ALLOW;
                        break;

                    case "all":
                    case "always":
                    case "yes":
                        evtSettings.AllowType = ALLOW_TYPE.ALWAYS_ALLOW;
                        break;

                    case "no":
                    case "none":
                    case "never":
                        evtSettings.AllowType = ALLOW_TYPE.NEVER_ALLOW;
                        break;

                    default:
                        error = "One of the settings for xmgmt_eventThrottler contains an invalid freq setting: '" + throttle + "'";
                        goto leave;
                    }
                    break;

                case "alertrate":
                    evtSettings.AlertUnitsPerSec = Convert.ToUInt32( value );
                    if (evtSettings.AllowType == ALLOW_TYPE.UNKNOWN)
                        evtSettings.AllowType  = ALLOW_TYPE.SOMETIMES_ALLOW;
                    break;

                case "intervalsecs":
                    evtSettings.EventInterval = Convert.ToUInt64( value );
                    evtSettings.EventInterval *= HNS_PER_SECOND;
                    if (evtSettings.AllowType == ALLOW_TYPE.UNKNOWN)
                        evtSettings.AllowType  = ALLOW_TYPE.SOMETIMES_ALLOW;
                    break;

                case "intervalhns":
                    evtSettings.EventInterval = Convert.ToUInt64( value );
                    if (evtSettings.AllowType == ALLOW_TYPE.UNKNOWN)
                        evtSettings.AllowType  = ALLOW_TYPE.SOMETIMES_ALLOW;
                    break;

                case "rateunits":
                case "trackperip":
                case "comment":
                    //
                    // Quietly ignore these
                    //
                    break;

                default:
                    error = "Unknown parameter '" + name + " in multisetting configuration '" + throttle + "'";
                    evtSettings = null;
                    goto leave;
                }

            }

            if (evtSettings.EventId == 0 && evtSettings.Text == null)
            {
                error = "multisetting configuration '" + throttle + " is invalid.  Either a non-zero eventid or a text search string must be specified!";
                evtSettings = null;
                goto leave;
            }
            
leave:            
            return evtSettings;
        }        


        //////////////////////////////////////////////////////////////////////////////
        public static bool FireEvent(
            uint eventid,
            out uint uiNumSkips )
        {
            uiNumSkips = 0;
            PerEventStuff eventConfig;


            if (_reloadConfig)
            {
                LoadEventSettings(null);
            }

            eventConfig = (PerEventStuff)_eventThrottlesById[(ushort)eventid];
            if (eventConfig == null)
            {
                // nothing configured for this event id
                return true;
            }
            
            return eventConfig.EventFired(out uiNumSkips);
        }
        
        
                
        
        
        //////////////////////////////////////////////////////////////////////////////
        public static bool FireEvent(
            ushort eventid,
            string eventText,
            out uint uiNumSkips )        // How many have been skipped since last allowed event
        {
            bool fFireIt = true;
            uiNumSkips = 0;


            if (_reloadConfig)
            {
                LoadEventSettings(null);
            }

            foreach (PerEventStuff eventConfig in _eventThrottlesByText)
            {
                if (eventConfig.EventId != 0 && eventConfig.EventId != eventid)
                    continue;
            
                bool match = true;
                
                // see if the text matches
                if (eventConfig.Text != null)
                {
                    int idx = 0;
                    
                    for (int i = 0; i < eventConfig.Text.Length; i++)
                    {
                        idx = eventText.IndexOf(eventConfig.Text[i], idx);
                        if (idx == -1)
                        {
                            match = false;
                            break;
                        }
                    }
                }
                
                if (match == true)
                {
                    return eventConfig.EventFired(out uiNumSkips);
                }    
            }    

            return( fFireIt );
        }

    }
}
