using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace STF.common.config
{

// This class implements a couple of static methods to log stuff to the
// NT event log. Both the ConfigInterop and Config classes inherit these methods.
// We don't use the xmgmt event logging stuff because xmgmt needs to use
// Config during it's startup. We're putting this stuff in a base class
// so we can make it protected. We don't want non-Config code calling these
// methods directly - we want non-config code to go through xmgmt.
[ComVisible(false)]
public class ConfigEventLogger
{
    public const int MaxEventLength = 32000;

    private static EventLogEntryType XEventIdToEventLogEntryType(ConfigEvent.Id eventId)
    {
        if (ConfigEvent.SeverityFromId(eventId) == ConfigEvent.Severity.Info)
        {
            return EventLogEntryType.Information;
        }

        if (ConfigEvent.SeverityFromId(eventId) == ConfigEvent.Severity.Warning)
        {
            return EventLogEntryType.Warning;
        }

        return EventLogEntryType.Error;
    }

    private static UInt16 XEventIdToEventLogEventId(ConfigEvent.Id eventId)
    {
        return (UInt16) ConfigEvent.MessageFromId(eventId);
    }

    internal static void LogNtEvent(string component, string msg, ConfigEvent.Id eventId)
    {
        StringBuilder eventText = new StringBuilder();
        eventText.Append("\r\n\r\n----- CommonConfig -----\r\n");
        eventText.Append(msg);
        eventText.Append("\r\n");

        int start;
        int len;
        int maxIndex = eventText.Length - 1;

        for( start = 0; start < maxIndex; start += len ) { // event string must be < 32766 characters
            len = Math.Min(eventText.Length - start, ConfigEventLogger.MaxEventLength);
            EventLog.WriteEntry(
                component,
                eventText.ToString( start, len ),
                XEventIdToEventLogEntryType( eventId ),
                XEventIdToEventLogEventId( eventId ),
                0,
                null );
        }
    }

    internal static void LogNtEvent(string component, Exception e, string stackTrace, ConfigEvent.Id eventId)
    {
        StringBuilder eventText = new StringBuilder();
        eventText.Append("\r\n\r\n----- Exception in CommonConfig -----\r\n");
        eventText.Append(e.GetType().ToString() + ": " + e.Message + "\r\n");
        eventText.Append(stackTrace);
        eventText.Append("\r\n");

        int start;
        int len;
        int maxIndex = eventText.Length - 1;

        for( start = 0; start < maxIndex; start += len ) { // event string must be < 32766 characters
            len = Math.Min( eventText.Length - start, ConfigEventLogger.MaxEventLength );
            EventLog.WriteEntry(
                component,
                eventText.ToString( start, len ),
                XEventIdToEventLogEntryType( eventId ),
                XEventIdToEventLogEventId( eventId ),
                0,
                null );
        }
    }
}

} // end namespace
