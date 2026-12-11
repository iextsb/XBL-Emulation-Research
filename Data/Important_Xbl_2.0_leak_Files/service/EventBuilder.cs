using System;
using System.Diagnostics;
using System.IO;

using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web;
using System.Xml;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;

// error CS0420: Warning as Error: a reference to a volatile field will not be treated as 
// volatile
#pragma warning disable 420

namespace xonline.common.service
{
    [ComVisible(false)]
    public class EventBuilder
    {
        private static bool _showSGInfo = true;

        public static bool ShowSGInfo
        {
            get {return _showSGInfo;}
            set {_showSGInfo = value;}
        }

        private static EventLogEntryType[] _typeMapping = {
                                                              EventLogEntryType.Information,
                                                              EventLogEntryType.Information,
                                                              EventLogEntryType.Warning,
                                                              EventLogEntryType.Error
                                                          };

        // Log an NT event, bypassing xmgmt codegen
        //
        // WARNING: Avoid calling this directly where possible.   Xmgmt
        // brings all sorts of goodness, including event throttling by
        // file and line #.   Calling this directly will bypass all that goodness,
        // leaving OPs powerless against this event.
        //
        // Are you SURE you want to call this?
        // consider this instead (without the space in Xom Nt..):
        //  Xom NtEvent(YOUR_EVENT_ID, "Your Message\r\n" + EventBuilder.ExceptionToString(e));

        public static void LogEvent(XEvent.Id eventId, string message, Exception e)
        {
            LogEvent(
                XomLogTargetContext.Empty,
                Config.ComponentName,
                (sbyte)(((uint) eventId)>>30),
                (ushort) XEvent.MessageFromId(eventId),
                null,
                message,
                e);
        }

        // Do not touch this variable outside of the LogEvent method. It's important that 
        // it maintains its integrity.
        [ThreadStatic]
        private static int _logEventCallDepth = 0;

        public static void LogEvent( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e )
        {
            try
            {
                // Prevent infinite recursion - if something in LogEvent tries to log an 
                // event using Xom NtEvent (or EventBulder.LogEvent), detect that and bail 
                // out.
                //
                // Also, we don't need to use Interlocked functions nor mark it "volatile" 
                // since this is a thread static variable.
                if (++_logEventCallDepth > 1)
                {
                    // Bypass all the fancy stuff
                    string fullMessage = "[Bypassing event builder. Call depth = " + _logEventCallDepth + ", Thread id = " + Thread.CurrentThread.ManagedThreadId + "]\r\n\r\n" + message;
                    if (e != null)
                    {
                        fullMessage += "\r\n\r\n" + XblException.Format(e);
                    }
                    LogEventSimple(Config.ComponentName, level, msgId, msgData, fullMessage);
                    return;
                }
                
                System.Text.StringBuilder eventText = new System.Text.StringBuilder();
                string srcFile = null;
                ushort srcLine = 0;
                uint numSkips = 0;


                if (false == EventThrottler.FireEvent(msgId, out numSkips))
                {
                    // skip it!
                    return;
                }

                if (numSkips > 0)
                {
                    eventText.Append("EventThrottle: skipped ");
                    eventText.Append(numSkips);
                    eventText.Append(" previous events\r\n\r\n");
                }


                // always need flowtoken. We won't bother showing it if it isn't valid, 
                // though.
                if (msgCtx.FlowToken.IsValid)
                {
                    eventText.AppendLine("Floken: " + msgCtx.FlowToken.ToString());
                }

                if (e == null)
                    GetStackSrc(new StackTrace(true), out srcFile, out srcLine);
                else
                {
                    // when an exception is provided, use the line
                    // from that insetad of the provided file/line numbers
                    //
                    GetExceptionSrc(e, out srcFile, out srcLine);
                }

                if (srcFile == null)
                    eventText.Append("Source from reflection: [not available]\r\n");
                else {
                    // add the src and line
                    eventText.AppendLine("Source from reflection: " + srcFile + ":" + srcLine);
                }

                if (message != null)
                {
                    if (e != null)
                    {
                        HResult hr = XblException.GetHResult(e);
                        message = message + "; hr = " + hr.ToString();
                        if (hr.HasName)
                        {
                            message = message + " (" + hr.Name + ")";
                        }
                    }

                    eventText.AppendLine(message);
                }

                //
                // add info about the exception(s)
                //
                if (e != null)
                {
                    eventText.AppendLine();
                    eventText.Append(EventBuilder.ExceptionToString(e));
                }

                // IIS7 no longer allows testing for null request
                // in Application_Start/End.  It  throws  instead

                HttpContext context = null;
                HttpRequest request = null;
                
                try
                {
                    context = HttpContext.Current;
                    if (context != null) request = context.Request;
                }
                catch (HttpException)
                {
                }

                if (request != null)
                {
                    //
                    // add info about the current sg/aa ticket, if applicable
                    //

                    eventText.AppendLine();

                    try
                    {
                        if (SGInfo.IsActiveAuth())
                        {
                            eventText.AppendLine("----- AA Info -----");

                            AAInfo aainfo = AAInfo.Current;

                            // See if an AAInfo was actually found.  
                            if (aainfo == null)
                                eventText.AppendLine("No AA Info found.");
                            else
                            {
                                eventText.AppendLine(aainfo.ToString());
                            }
                        }
                        else if (ShowSGInfo)
                        {
                            if (SGInfo.IsAvailableInContext(context))
                            {
                                eventText.AppendLine("----- SG Info -----");

                                if (SGInfo.Current == null)
                                    eventText.AppendLine("No SG Info found.");
                                else
                                {
                                    eventText.AppendLine(SGInfo.Current.ToString());
                                }
                            }
                        }
                    }
                    catch(Exception eSgInfo)
                    {
                        // an error getting SGInfo shouldn't be fatal to event logging
                        eventText.Append("\r\nError getting SG/AA Info.\r\n");
                        eventText.Append(eSgInfo.ToString());
                    }

                    //
                    // add info about the http request
                    //

                    eventText.AppendLine();
                    eventText.AppendLine("----- Http Request -----");

                    try
                    {
                        eventText.AppendLine("URL:    " + request.RawUrl);
                        eventText.AppendLine("Headers:");

                        for (int i = 0; i < request.Headers.Count; i++)
                        {
                            string key = request.Headers.Keys[i];

                            string header = request.Headers[i];
                            eventText.Append("  ");
                            eventText.Append(request.Headers.Keys[i]);
                            eventText.Append(": ");

                            if (key == XHttpHdr.AUTHZ || key == XHttpHdr.BUNDLEDAUTHDATA || key == XHttpHdr.HTTPAUTHDATA)
                            {
                                const int truncateTo = 64;

                                if (header.Length > truncateTo)
                                {
                                    header = string.Format("{0} ({1} more bytes)", header.Substring(0, truncateTo), header.Length - truncateTo);
                                }
                            }

                            eventText.Append(header);
                            eventText.Append("\r\n");
                        }

                        eventText.AppendLine();

                        if (context.Items["XErr"] != null)
                        {
                            eventText.AppendLine("X-Err: " + ((HResult)context.Items["XErr"]));
                            eventText.AppendLine();
                        }


                        // if they have a wiredata request,  then attempt  to
                        // format it.  it's as simple as calling the ToString

                        eventText.AppendLine("----- Request Data -----");
                        string postString = string.Empty;

                        try {
                            
                            if (context.Items["XRLRequest"] != null)
                                postString = ((XRLObject2) context.Items["XRLRequest"]).ToString();

                            // joy, they have no request.  that means we failed to
                            // deserialize it, see if there is a POST input stream

                            else if (request.HttpMethod != "POST")
                                postString = "No data available";

                            else if (context.Items["NoPostBufferLog"] != null)
                                postString = "Data is marked as not loggable";

                            // they have an input stream, and we  are  allowed  to
                            // log it.  read it and format based on  content  type
                            // if all else fails then we log  a  hexadecimal  dump

                            else if (request.ContentType.StartsWith("text/xml")) {
                                postString = ToXml(request, Config.GetIntSetting(Setting.wiredata_postLimit));
                            }
                        }
                        catch {
                        }

                        try {
                            if (postString == string.Empty) {
                                postString = ToHex(request, Config.GetIntSetting(Setting.wiredata_postLimit));
                            }
                        }
                        catch {
                            // ignore exception. we don't want a double error when
                            // logging an event or we can loose the initial  error
                        }

                        // if we have anything at this point, then add it to the event

                        if (postString != string.Empty) {
                            eventText.AppendLine(postString);
                        }

                        eventText.AppendLine();

                        if (context.Items["XRLResponse"] != null)
                        {
                            eventText.Append("\r\n\r\n----- Response Data -----\r\n");
                            eventText.Append(((XRLObject2)context.Items["XRLResponse"]).ToString());
                            eventText.Append("\r\n");
                        }

                    }
                    catch (Exception eHttpContext)
                    {
                        eventText.Append("\r\nError reading HTTPContext info:\r\n");
                        eventText.Append(eHttpContext.ToString());
                    }
                }
                //
                // make sure this is an event we want to fire..
                //
                if (false == EventThrottler.FireEvent(msgId, eventText.ToString(), out numSkips))
                {
                    // skip it!
                    return;
                }

                if (numSkips > 0)
                {
                    eventText.Append("EventThrottle: skipped ");
                    eventText.Append(numSkips);
                    eventText.Append(" previous events\r\n\r\n");
                }

                // "area" is the xmgmt area, like DefaultNtLog if using Xom NtEvent. We 
                // don't use that.
                LogEventSimple(Config.ComponentName, level, msgId, msgData, eventText.ToString());

            }
            catch (Exception ex)
            {
                // no messing around, go directly to the event log
                string eStr = ex.ToString();
                int start;
                int len;
                int maxIndex = eStr.Length - 1;

                for( start = 0; start < maxIndex; start += len ) { // event string must be < 32766 characters
                    len = Math.Min( eStr.Length - start, XomLoggingControl.MaxEventLength );
                    System.Diagnostics.EventLog.WriteEntry( "EventBuilder",
                        "ERROR generating event for eventlog!!\r\n" + eStr.Substring( start, len ) + "\r\n\r\n" +
                        "This is the original message trying to be written\r\n" +
                        message,
                        System.Diagnostics.EventLogEntryType.Error,
                        (int) (((uint) XEvent.Id.COMMON_CODE_57) & 30) );
                }
            }
            finally 
            {
                _logEventCallDepth--;
            }
        }


        private static string ToXml(HttpRequest request, int maximumLength)
        {

            long position = request.InputStream.Position;
            XmlDocument document = new XmlDocument();

            request.InputStream.Seek(0, SeekOrigin.Begin);
            document.Load(request.InputStream);
            request.InputStream.Seek(position, SeekOrigin.Begin);

            StringBuilder stringBuilder   = new StringBuilder();
            StringWriter  stringWriter    = new StringWriter(stringBuilder);
            XmlWriterSettings xmlSettings = new XmlWriterSettings();

            xmlSettings.Indent = true;
            xmlSettings.IndentChars = "    ";

            XmlWriter xmlWriter = XmlWriter.Create(stringWriter, xmlSettings);
            document.WriteTo(xmlWriter);
            xmlWriter.Flush();

            if (stringBuilder.Length > maximumLength)
            {
                int length = stringBuilder.Length;
                stringBuilder.Length = maximumLength;
                stringBuilder.AppendLine("\r\n\r\nData truncated (" + (length - maximumLength) + " more bytes)");
            }

            return stringBuilder.ToString();
        }


        private static string ToHex(HttpRequest request, int maximumLength)
        {
            long length = request.InputStream.Length;
            string s    = string.Empty;

            if (length > maximumLength)
            {
                s = "\r\nData truncated (" + (length - maximumLength) + " more bytes)";
                length = maximumLength;
            }

            // allocate the buyffer and read from the beginning of the
            // stream.  reset the stream position when   done  reading

            byte[] bytes = new byte[length];
            long position = request.InputStream.Position;

            request.InputStream.Seek(0, SeekOrigin.Begin);
            request.InputStream.Read(bytes, 0, (int) length);
            request.InputStream.Seek(position, SeekOrigin.Begin);

            // convert the byte array into  a  pretty  hex  dump

            string[] lines = ByteConvert.ToFormattedStrings(bytes);
            for (int i = lines.Length - 1;  i >= 0; i--) s = lines[i] + "\r\n" + s;
            return s;
        }


        public static void LogEventSimple(string eventSource, sbyte level, ushort msgId, byte[] msgData, string eventText)
        {
            // now write to event log.  The final string may be more
            // than one entry can take, so we chunk them up.
            //
            int start;
            int len;
            int maxIndex = eventText.Length - 1;

            for (start = 0; start < maxIndex; start += len)
            {
                len = Math.Min( eventText.Length - start, xonline.common.mgmt.XomLoggingControl.MaxEventLength );

                // Don't pass the msgData in. This is a sometimes huge block of binary 
                // data that we haven't actually seen a use for. If someone feels 
                // strongly about this, add it back but provide a way to log it or 
                // not--probably not should be the default.
                System.Diagnostics.EventLog.WriteEntry(
                    eventSource,
                    eventText.Substring(start, len),
                    _typeMapping[ level ],
                    msgId,
                    0);
                //msgData);
            }
        }

        //
        // Convert an exception to an ops-friendly string.
        //
        public static string ExceptionToString( Exception e )
        {
            return XblException.Format(e);
        }

        public static void GetExceptionSrc( Exception e, out string srcFile, out ushort srcLine )
        {
            Exception eCur = e;
            srcFile = null;
            srcLine = 0;

            // find the first frame with file and line info
            while (srcFile == null && eCur != null)
            {
                StackTrace stack = new StackTrace(eCur, true);

                GetStackSrc(stack, out srcFile, out srcLine);

                eCur = eCur.InnerException;
            }
        }

        public static void GetStackSrc( StackTrace stack, out string srcFile, out ushort srcLine )
        {
            srcFile = null;
            srcLine = 0;

            for (int i = 0; i < stack.FrameCount; i++)
            {
                StackFrame frame = stack.GetFrame(i);

                // skip over the uninteresting Logging/xmgmt calls..
                if (frame.GetMethod().DeclaringType != null)
                {
                    if ((frame.GetMethod().Name == "LogEvent" &&
                         frame.GetMethod().DeclaringType.FullName == "xonline.common.service.EventBuilder") ||
                        (frame.GetMethod().DeclaringType.FullName.StartsWith("xonline.common.mgmt")))
                    continue;
                }

                srcFile = frame.GetFileName();
                srcLine = (ushort)frame.GetFileLineNumber();

                if (srcFile != null)
                    break;
            }
        }
    }
}

