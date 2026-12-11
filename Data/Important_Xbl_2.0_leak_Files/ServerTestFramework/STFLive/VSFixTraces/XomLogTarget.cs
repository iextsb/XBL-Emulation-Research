using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web;

using STF.common.config;
using STF.common.service;
using STF.common.utilities2;

namespace STF.common.mgmt
{
[ComVisible(false)]
public abstract class XomLogTarget
{
    protected string _name;
    protected string _params;
    protected uint _session;

    //
    // Property accessors
    //
    public string Name
    {
        get { return _name; }
        set { _name = value; }
    }
    public string Params
    {
        get { return _params; }
        set { _params = value; }
    }

    public uint Session
    {
        get { return _session; }
        set { _session = value; }
    }

    public override bool Equals(object o)
    {
        return ( o is XomLogTarget ) && ( ((XomLogTarget) o).Name.Equals(_name, StringComparison.InvariantCultureIgnoreCase) ) ;
    }

    public override int GetHashCode()
    {
        return( _name.GetHashCode() );
    }

    public virtual void Init( string[,] parameters ) {}
    public abstract void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte[] msgData, string message, Exception e);
    public virtual void Close() {}
    public virtual void Reset() {}
    public virtual void Startup() {}

    protected virtual DateTime CurrentTime
    {
        get { return XDateTime.Now; }
    }

    protected static bool ParseBool(string paramName, string paramValue)
    {
        if (paramValue.Equals("true", StringComparison.OrdinalIgnoreCase) ||
            paramValue.Equals("on", StringComparison.OrdinalIgnoreCase) ||
            paramValue.Equals("1"))
        {
            return true;
        }
        else if (paramValue.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                 paramValue.Equals("off", StringComparison.OrdinalIgnoreCase) ||
                 paramValue.Equals("0"))
        {
            return false;
        }
        else
        {
            throw new ArgumentOutOfRangeException(
                paramName, paramValue, 
                "Error converting parameter to boolean. Must be 'true/false', 'on/off', or '1/0'.");
        }
    }

}

[ComVisible(false)]
public struct XomLogTargetContext
{
    public readonly static XomLogTargetContext Empty = new XomLogTargetContext()
    {
        LogStringId = null,
        FlowToken = Floken.None,
        EventData = null,
        LineData = null
    };

    public XomLogTargetContext(Floken flowToken) : this()
    {
        FlowToken = flowToken;
    }

    public string LogStringId
    {
        get;
        set;
    }

    public Floken FlowToken
    {
        get;
        set;
    }

    public EtxEvent? EventData
    {
        get;
        set;
    }

    public SchematizedLine? LineData
    {
        get;
        set;
    }

    [ComVisible(false)]
    public struct EtxEvent
    {
        public Blob Fingerprint
        {
            get;
            set;
        }

        public byte HeaderVersion
        {
            get;
            set;
        }

        public uint WebRepGroupId
        {
            get;
            set;
        }
    }

    [ComVisible(false)]
    public struct SchematizedLine
    {
        public Blob Fingerprint
        {
            get;
            set;
        }

        public string Key
        {
            get;
            set;
        }

        public byte HeaderVersion
        {
            get;
            set;
        }
    }
}

[ComVisible(false)]
public class XomDebugOutputTarget : XomLogTarget
{
    public XomDebugOutputTarget( string[,] parameters )
    {
        Init( parameters );
    }

    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e)
    {
        string lvlStr;

        switch( level )
        {
        case XomLogLevel.Low:
            lvlStr = "VBS";
            break;

        case XomLogLevel.Info:
            lvlStr = "INF";
            break;

        case XomLogLevel.Warning:
            lvlStr = "WRN";
            break;

        case XomLogLevel.Error:
            lvlStr = "ERR";
            break;

        default:
            lvlStr = "";
            break;
        }

        if (e != null)
        {
            message += "\r\n" + EventBuilder.ExceptionToString(e);
        }

        System.Diagnostics.Trace.WriteLine( lvlStr + "[" + area+ "] " + msgCtx.FlowToken.ToString() + ": " + message );
    }
}

[ComVisible(false)]
public class XomConsoleTarget : XomLogTarget
{
    public XomConsoleTarget( string[,] parameters )
    {
        Init( parameters );
    }

    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e )
    {
        string lvlStr;

        switch( level )
        {
        case XomLogLevel.Low:
            lvlStr = "VBS";
            break;

        case XomLogLevel.Info:
            lvlStr = "INF";
            break;

        case XomLogLevel.Warning:
            lvlStr = "WRN";
            break;

        case XomLogLevel.Error:
            lvlStr = "ERR";
            break;

        default:
            lvlStr = "";
            break;
        }

        if (e != null)
        {
            message += "\r\n" + EventBuilder.ExceptionToString(e);
        }

        if (msgCtx.FlowToken.IsValid)
        {
            System.Console.WriteLine(lvlStr + "[" + area + "] " + msgCtx.FlowToken.ToString() + ": " + message);
        }
        else
        {
            System.Console.WriteLine( lvlStr + "[" + area+ "]: " + message );
        }
    }
}


[ComVisible(false)]
public class XomNtLogTarget : XomLogTarget
{
    public XomNtLogTarget( string[,] parameters )
    {
        Init( parameters );
    }

    public override void Init( string[,] parameters )
    {
        string log = "Application";

        for( int n=0; n < parameters.GetLength(0); n++ )
        {
            switch( parameters[ n, 0 ].ToLower() )
            {
            case "type":
                // already know this
                break;

            case "source":
                _source = parameters[ n, 1 ];
                break;

            case "log":
                log = parameters[ n, 1 ];
                break;

            default:
                parameters[n,0] = null;
                break;
            }
        }

        if( _source == null )
        {
            // no source specified, use the name of the assembly
            _source = Path.GetFileNameWithoutExtension( Config.AssemblyPath );
        }

        if( !System.Diagnostics.EventLog.SourceExists( _source ) )
        {
            System.Diagnostics.EventLog.CreateEventSource( _source, log );
        }
    }

    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e )
    {
        EventBuilder.LogEvent(msgCtx, area, level, msgId, msgData, message, e);

        // if we are handling an http request, then cache  the
        // last event id to put into the response header later

        HttpContext context = HttpContext.Current;
        if (context != null) context.Items["XEvent"] = msgId.ToString();
    }

    private string _source = null;
    private EventLogEntryType[] _typeMapping = {
            EventLogEntryType.Information,
            EventLogEntryType.Information,
            EventLogEntryType.Warning,
            EventLogEntryType.Error
        };
}


[ComVisible(false)]
public class XomRemoteTarget : XomLogTarget
{
    const int DEFAULT_REMOTE_PORT = 4101;

    public XomRemoteTarget( string[,] parameters )
    {
        Init( parameters );
    }

    public override void Init( string[,] parameters )
    {
        string address = null;
        int port = DEFAULT_REMOTE_PORT;

        for( int n = 0; n < parameters.GetLength( 0 ); n++ )
        {
            switch( parameters[ n, 0 ].ToLower() )
            {
            case "type":
                // already know this
                break;

            case "address":
                address = parameters[ n, 1 ];
                break;

            case "port":
                port = Convert.ToInt32( parameters[ n, 1 ] );
                break;

            default:
                parameters[n,0] = null;
                break;
            }

        }

        if( address == null )
        {
            throw new ArgumentNullException( "address", "Address not specified!" );
        }

        IPAddress remoteAddr;

        //  First try to parse the address as an IP address.  If
        //  that fails, then we'll try a DNS lookup.
        try
        {
            remoteAddr = IPAddress.Parse(address);
        }
        catch
        {
            remoteAddr = Dns.GetHostEntry( address ).AddressList[ 0 ];
        }

        _socket = new UdpClient();
        _socket.Connect( remoteAddr, port );

        // Cache frequently used items. These are non-trivial to retrieve, say, 10,000 
        // times per second.
        s_szProcessName = Process.GetCurrentProcess().ProcessName;
        s_szProcessId = Process.GetCurrentProcess().Id.ToString();
        s_szComponentName = Config.ComponentName;

        // Old:
        //s_szProcessName = Process.GetCurrentProcess().MainModule.ModuleName;
        //s_szCurrentDomain = AppDomain.CurrentDomain.ToString();
        //s_szAssemblyPath = Path.GetFileNameWithoutExtension(Config.AssemblyPath);
    }


    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte[] msgData, string message, Exception e)
    {
        byte[] dg;

        if (String.IsNullOrEmpty(s_szThreadId))
        {
            s_szThreadId = Thread.CurrentThread.ManagedThreadId.ToString();
        }

        string szLevel = level.ToString();

        if (e != null)
        {
            message += "\r\n" + EventBuilder.ExceptionToString(e);
        }

        // These header values should probably match the ones in native code 
        // (xomremotetarget.cpp). And now they do.

        string header = s_szProcessName + ";" +
                        s_szProcessId + ";" +
                        s_szComponentName + ";" +
                        s_szThreadId + ";" +
                        area + ";" + 
                        szLevel + ";" + 
                        msgId + ";" +
                        msgCtx.FlowToken.ToString() + "::";

        dg = _enc.GetBytes(header + message);

        _socket.Send( dg, dg.Length );
    }

    public override void Close()
    {
        _socket.Close();
    }

    private static string s_szProcessName;
    private static string s_szProcessId;
    private static string s_szComponentName;

    [ThreadStatic]
    private static string s_szThreadId;

    private UdpClient _socket;
    private UTF8Encoding _enc = new UTF8Encoding();
}

[ComVisible(false)]
public class XomReportTarget : XomLogTarget
{
    private class Context
    {
        public Context(int queueSize)
        {
            DisconnectNotified = false;
            LastMessage = 0;
            LastReset = 0;

            ReportConnection = new ReportConnection(queueSize);
            ReportConnection.Startup();
        }

        public ReportConnection ReportConnection;
        public bool DisconnectNotified;
        public long LastMessage;
        public long LastReset;
    }
    
    public XomReportTarget( string[,] parameters )
    {
        _iConnectResetInterval = 0; // Default connection reset interval 0 ms - disabled        
        _iHeartBeatInterval = 15 * 1000; // Default heartbeat interval is 15 seconds
        _iKeepAliveInterval = 5 * 60 * 1000; // Default keep alive interval of 5 minutes
        _iQueueSize = 100000;  // Default max number of items in queue is 100,000
        _iConnectionCount = 1; // Default number of report connections        
        Init( parameters );

        _pConnections = null;       
        _threadHeartBeat = null;
        _iInitialized = 0;
        _iShutdown = 0;
        _hShutdown = new AutoResetEvent( false );
        _iConnectionIndex = 0;        
    }

    public override void Init( string[,] parameters )
    {
        bool checkConnections = false;
        bool checkQueueSize = false;
        int connectionCount = 0;
        
        for( int n = 0; n < parameters.GetLength( 0 ); n++ )
        {
            switch( parameters[ n, 0 ].ToLower() )
            {
            case "type":
                // already know this
                break;

            case "connectionresetintervalsec":
                _iConnectResetInterval = Convert.ToInt32( parameters[n, 1] ) * 1000;
                break;
            
            case "heartbeatintervalsec":
                _iHeartBeatInterval = Convert.ToInt32( parameters[ n, 1 ] ) * 1000;
                break;

            case "keepaliveintervalsec":
                _iKeepAliveInterval = Convert.ToInt32( parameters[ n, 1 ] ) * 1000;
                break;

            case "queuesize":
                _iQueueSize = Convert.ToInt32( parameters[ n, 1 ] );
                checkQueueSize = true;
                break;

            case "connections":
                connectionCount = Math.Max(Convert.ToInt32(parameters[n, 1]), 1);
                checkConnections = true;
                break;

            default:
                parameters[n,0] = null;
                break;
            }

            if (_pConnections != null)
            {
                // Resize queues if neccessary
                for (int c = 0; c < _pConnections.Count && checkQueueSize; c++)
                {
                    _pConnections[c].ReportConnection.MaxQueueSize = _iQueueSize;
                }

                // Adjust connection counts if neccessary
                while (checkConnections && _pConnections.Count > connectionCount)
                {
                    int index = _pConnections.Count - 1;

                    Interlocked.Decrement(ref _iConnectionCount);

                    _pConnections[index].ReportConnection.Disconnect();

                    _pConnections.RemoveAt(index);
                }

                while (checkConnections && _pConnections.Count < connectionCount)
                {
                    _pConnections.Add(CreateContext());

                    Interlocked.Increment(ref _iConnectionCount);
                }

                if (checkConnections)
                {
                    _InternalConnect(false);
                }
            }
            else if (checkConnections)
            {
                _iConnectionCount = connectionCount;
            }
        }
    }

    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e )
    {
        WireData rptMsgDataWire;

        //
        // If we are shutdown or not initialized, just return
        //
        if( 1 == _iShutdown || 0 == _iInitialized )
        {
            return;
        }

        if (e != null)
        {
            message += "\r\n" + EventBuilder.ExceptionToString(e);
        }

        //
        // Remove "naughties"
        //
        if (!String.IsNullOrEmpty(message))
        {
            message = message.ReplaceControlCharacters('#');
        }

        //
        // Fill the message header
        //

        if (msgCtx.EventData.HasValue)
        {
            ReportMessageData2 report;

            report = new ReportMessageData2();

            report.WebRepGroupId = msgCtx.EventData.Value.WebRepGroupId;
            report.LogStringId = msgCtx.LogStringId;
            report.EtxEventFingerprint = (byte[])msgCtx.EventData.Value.Fingerprint;
            report.EtxEventHeaderVersion = msgCtx.EventData.Value.HeaderVersion;
            report.szMessage = message;

            rptMsgDataWire = report;
        }
        else if (msgCtx.LineData.HasValue)
        {
            ReportMessageData3 report;

            report = new ReportMessageData3();

            report.LogStringId = msgCtx.LogStringId;
            report.EtxEventFingerprint = msgCtx.LineData.Value.Fingerprint;
            report.EtxEventHeaderVersion = msgCtx.LineData.Value.HeaderVersion;
            report.FileNameKey = msgCtx.LineData.Value.Key;
            report.szMessage = message;

            rptMsgDataWire = report;
        }
        else
        {
            ReportMessageData rptMsgData = new ReportMessageData();
            rptMsgData.szMessage = message;

            rptMsgDataWire = rptMsgData;
        }

        //
        // Send the message
        //
        try
        {
            Context context;

            int idx = (int)(Interlocked.Increment(ref _iConnectionIndex) % _iConnectionCount);
            context = _pConnections[idx];
            context.ReportConnection.Send(rptMsgDataWire);

            Interlocked.Exchange( ref context.LastMessage, DateTime.Now.Ticks );           
        }
        catch( Exception exc )
        {
            Xom.NtEvent( XEvent.Id.COMMON_CODE_33, exc, "XomReportTarget::Log - ReportConnection::Send failed");
        }
    }

    public override void Close()
    {
        ReportMessageBase msgDisconnect;

        //
        // Return if we're not initialized
        //
        if( 0 == _iInitialized )
        {
            return;
        }

        //
        // Just return if we've already been called
        //
        if( 1 == Interlocked.Exchange( ref _iShutdown, 1 ) )
        {
            return;
        }

        foreach (Context context in _pConnections)
        {
            //
            // Send a disconnect message
            //
            msgDisconnect = new ReportMessageBase( );
            msgDisconnect.bMsgType = ( byte ) RPT_MSG_TYPE.RPT_MSG_DISCONNECT;        

            //
            // Send the disconnect message
            //
            try
            {
                context.ReportConnection.Send( msgDisconnect );
            }
            catch (Exception e)
            {
                Xom.NtEvent( XEvent.Id.COMMON_CODE_34, e, "XomReportTarget::Close - ReportConnection::Send failed");
            }
        }

        //
        // Abort the heartbeat thread
        //
        if( !_hShutdown.Set( ) )
        {
            Xom.NtEvent( XEvent.Id.COMMON_CODE_35, "XomReportTarget::Close - Unable to signal thread to shutdown. Going to abort the thread." );
            _threadHeartBeat.Abort( );
        }

        //
        // Sleep a couple of seconds for the disconnect to get sent, then disconnect
        //
        Thread.Sleep( 2000 );

        ShutdownConnections();

        _pConnections = null;
        _iInitialized = 0;
        _threadHeartBeat = null;
    }

    private Context CreateContext()
    {
        Context context;

        //
        // Create and initialize individual report Context object.
        //
        context = new Context(_iQueueSize);

        //
        // Set server and component ID on the connection object
        //
        context.ReportConnection.ComponentID = _componentID;
        context.ReportConnection.Component = _component;

        return context;
    }

    public override void Startup()
    {
        IVirtualInterfaceInfo pVirtualInterface;

        //
        // Bail out if Component ID is not set
        //
        if (0 == Config.ReportMessageComponentId)
        {
            // 
            // Since this is a XomLogTarget Startup method the area may not be completely
            // established - so the ntlog target maynot be in place, in order to ensure
            // the message reaches the event logs this bootstrapping logging method will
            // be used instead
            // 
            XomLoggingControl.WriteEarlyEvent(
                XEvent.Id.MGMT_MISSING_REPORTING_COMPONENT_ID,
                "XomReportTarget::Startup component missing reporting component id, no reporting connection will be established.");

            return;
        }

        //
        // Just return if we've already been called
        //
        if( 1 == Interlocked.Exchange( ref _iInitialized, 1 ) )
        {
           return;
        }

        //
        // Retrieve the cleanser server information, and create the endpoint
        //
        try
        {
            _component = Config.ComponentName;
            _componentID = Config.ReportMessageComponentId;

            pVirtualInterface = Config.GetVirtualInterface( Config.ReportMessageCleanserVirtualInterface );
            _epCleanserHost = pVirtualInterface.IPAddressString;
            _epCleanserPort = pVirtualInterface.Port;

            //
            // Create instances of the ReportConnection object
            //
            _pConnections = new List<Context>();

            for (int c = 0; c < _iConnectionCount; c++)
            {
                _pConnections.Add(CreateContext());
            }            

            //
            // Connect to our desired server
            //
            try
            {
                _InternalConnect(false);
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.COMMON_COMM_9, e, "XomReportTarget::Startup - Reporting target was unable to connect to the cleanser {0}:{1}. We will keep trying.", _epCleanserHost, _epCleanserPort);
            }

            //
            // Create the heartbeat thread
            //
            _threadHeartBeat = new XboxLiveThread( new ThreadStart( this._HeartBeatThread ) );
            _threadHeartBeat.Start( );

            Config.VirtualInterfaceChange += new VirtualInterfaceChangeEventHandler( VirtualInterfaceChanged );
        }
        catch( Exception )
        {
            ShutdownConnections();

            _pConnections = null;
           
            Interlocked.Exchange( ref _iInitialized, 0 );
            
            throw;
        }
    }

    public void VirtualInterfaceChanged(object sender, VirtualInterfaceChangeEventArgs eventArgs)
    {
        IVirtualInterfaceInfo pInterface;

        if( ( eventArgs.Environment == Config.Environment ) &&
            ( eventArgs.VirtualInterface == Config.ReportMessageCleanserVirtualInterface ) )
        {
            pInterface = eventArgs.ValueNew;
            _epCleanserHost = pInterface.IPAddressString;
            _epCleanserPort = pInterface.Port;

            DisconnectConnections();
        }
    }

    private void ShutdownConnections()
    {
        if (null == _pConnections)
        {
            return;
        }

        foreach (Context context in _pConnections)
        {
            if (null == context || null == context.ReportConnection)
            {
                break;
            }

            context.ReportConnection.Disconnect();
            context.ReportConnection.Shutdown();
        }
    }

    private void DisconnectConnections()
    {
        if (null == _pConnections)
        {
            return;
        }

        foreach (Context context in _pConnections)
        {
            if (null == context || null == context.ReportConnection)
            {
                break;
            }

            context.ReportConnection.Disconnect();
        }
    }

    private void _InternalConnect(bool forced)
    {
        foreach (Context context in _pConnections)
        {
            _InternalConnect(context, forced);
        }
    }

    private void _InternalConnect(Context context, bool forced)
    {
        if (context.ReportConnection.IsConnected && !forced)
        {
            return;
        }

        //
        // Connect to our cleansing server
        //
        context.ReportConnection.AttachAndConnect(_epCleanserHost, _epCleanserPort);
        context.LastReset = DateTime.Now.Ticks;
    }
    

    private void _HeartBeatThread()
    {
        Restart:
        try
        {
            while( true )
            {
                int wait;

                wait = _iConnectResetInterval == 0 ? _iHeartBeatInterval : Math.Min(_iHeartBeatInterval, _iConnectResetInterval);

                if( ( _hShutdown.WaitOne( wait, false ) ) && ( _iShutdown == 1 ) )
                {
                
                    //
                    // Received a signal and the target is shutting down
                    //
                    break;
                }

                for (int index=0; index<_pConnections.Count; index++)
                {
                    ReportMessageBase msgKeepAlive;
                    Context context;
                    long tickNow;
                    long tickStored;

                    context = _pConnections[index];
               
                    //
                    // If we're not connected, reconnect
                    //
                    if (!context.ReportConnection.IsConnected)
                    {
                        if (!context.DisconnectNotified)
                        {
                            Xom.NtEvent(XEvent.Id.COMMON_COMM_10, "XomReportTarget::_HeartBeatThread - Reporting target has lost connection to the cleansing server {0}:{1}. Attempting to reconnect", _epCleanserHost, _epCleanserPort);
                        }

                        try
                        {
                            _InternalConnect(context, false);
                        }
                        catch (Exception e)
                        {
                            if (!context.DisconnectNotified)
                            {
                                Xom.NtEvent(XEvent.Id.COMMON_COMM_11, e, "XomReportTarget::_HeartBeatThread - XomReportTarget::_InternalConnect failed to {0}:{1}", _epCleanserHost, _epCleanserPort);
                                context.DisconnectNotified = true;
                            }
                            continue;
                        }

                        //
                        // Force sending of a keepalive message to kick start the queue
                        //
                        if (context.DisconnectNotified)
                        {
                            Xom.NtEvent(XEvent.Id.REPORTINGTARGET_RECONNECTED, "XomReportTarget::_HeartBeatThread - Reporting target has reconnected to the cleansing server {0}:{1}.", _epCleanserHost, _epCleanserPort);
                            context.DisconnectNotified = false;
                        }
                        Interlocked.Exchange(ref context.LastMessage, (long)0);
                    }

                    //
                    // If sufficient time has elapsed without sending a prior message, trigger a connection reset
                    //
                    tickNow = DateTime.Now.Ticks;

                    tickStored = context.LastReset;

                    if (_iConnectResetInterval > 0)
                    {
                        if ((tickNow - tickStored) > ((long)_iConnectResetInterval * 10 * 1000))
                        {
                            _InternalConnect(context, true);
                        }
                    }

                    //
                    // If sufficient time has elapsed without sending a prior message, send a keep alive message
                    //
                    tickNow = DateTime.Now.Ticks;

                    tickStored = context.LastMessage;
                    
                    if ((tickNow - tickStored) <= ((long)_iKeepAliveInterval * 10 * 1000))
                    {
                        continue;
                    }

                    msgKeepAlive = new ReportMessageBase();
                    msgKeepAlive.bMsgType = (byte)RPT_MSG_TYPE.RPT_MSG_KEEPALIVE;

                    //
                    // Send the keepalive message
                    //
                    try
                    {
                        context.ReportConnection.Send(msgKeepAlive);
                    }
                    catch (Exception e)
                    {
                        Xom.NtEvent(XEvent.Id.COMMON_CODE_36, e, "XomReportTarget::_HeartBeatThread - ReportConnection::Send failed ({0})", index);
                        continue;
                    }
                    Interlocked.Exchange(ref context.LastMessage, tickNow);
                }
            }
        }
        catch( ThreadAbortException threadExc )
        {
            //
            // We are being forced to shutdown
            //
            Xom.NtEvent( XEvent.Id.COMMON_CODE_37, threadExc, "XomReportTarget::_HeartBeatThread - Thread being aborted");
            goto lDone;
        }
        catch (Exception e)
        {
            Xom.NtEvent( XEvent.Id.COMMON_CODE_38, e, "XomReportTarget::_HeartBeatThread - Restarting heartbeat logic from unexpected exception");
            goto Restart;
        }

    lDone:
        return;
    }

    string _epCleanserHost;
    int _epCleanserPort;

    Int32 _iConnectResetInterval;    
    Int32 _iHeartBeatInterval;
    Int32 _iKeepAliveInterval;
    Int32 _iQueueSize;
    Int64 _iConnectionIndex;  // need a 64-bit number so we don't roll into negative
    Int32 _iConnectionCount;

    List<Context> _pConnections;
    
    XboxLiveThread _threadHeartBeat;
    string _component;
    int _componentID;

    int _iInitialized;
    int _iShutdown;
    AutoResetEvent _hShutdown;
}

[ComVisible(false)]
public class XomFileTarget : XomLogTarget
{
    public XomFileTarget( string[,] parameters )
    {
        _dtNextRotation = CurrentTime;
        Init( parameters );
    }

    public override void Init( string[,] parameters )
    {
        for( int n = 0; n < parameters.GetLength( 0 ); n++ )
        {
            switch( parameters[ n, 0 ].ToLower() )
            {
            case "type":
                // already know this
                break;

            case "prefix":
                _prefix = parameters[ n, 1 ];
                break;

            case "rotationtime":
                try
                {
                    _iRotationMinutes = Convert.ToInt32( parameters[ n, 1 ] );
                }
                catch( Exception )
                {
                    throw new ArgumentOutOfRangeException(
                        parameters[ n, 0 ], parameters[ n, 1 ], "Error converting paramater to signed int." );
                }
                break;

            case "rotationsize":
                try
                {
                    _iRotationSize = Convert.ToInt32( parameters[ n, 1 ] );
                }
                catch( Exception )
                {
                    throw new ArgumentOutOfRangeException(
                        parameters[ n, 0 ], parameters[ n, 1 ], "Error converting paramater to signed int." );
                }
                break;

            case "flushtime":
                try
                {
                    // get flush time in milliseconds
                    _flushDelay = Convert.ToInt32( parameters[ n, 1 ]);
                }
                catch( Exception )
                {
                    throw new ArgumentOutOfRangeException(
                        parameters[ n, 0 ], parameters[ n, 1 ], "Error converting paramater to unsigned int." );
                }
                break;

            case "emitthreadid":
                _emitThreadId = ParseBool(parameters[n, 0], parameters[n, 1]);
                break;

            case "deleteempty":
                _deleteEmptyLogs = ParseBool(parameters[n, 0], parameters[n, 1]);
                break;

            case "emitflowtoken":
                _emitFlowToken = ParseBool(parameters[n, 0], parameters[n, 1]);
                break;

            default:
                parameters[n,0] = null;
                break;
            }

        }

    }

    public void LazyCreateFile( bool force )
    {
        //
        // Only proceed if a new file is needed
        //
        if( !( force ||
               ( _stream == null ) ||
               ( ( _iRotationMinutes != 0 ) && ( CurrentTime > _dtNextRotation ) ) ||
               ( ( _iRotationSize != 0 ) && ( _iBytesThisFile >= _iRotationSize ) ) ) )
        {
            return;
        }

        StreamWriter curStream = _stream;

        string newName;
        StreamWriter newStream = CreateNewLogFile( out newName );

        lock( _streamLock )
        {
            //
            // Either replace the current stream with the new one (if nothing's changed),
            // or get rid of the new one if we lost the race.
            //
            if( _stream == curStream )
            {
                Close();

                _stream = newStream;
                _streamFilename = newName;

                if(_iRotationMinutes != 0)
                {
                    ScheduleRotation(30);
                }
            }
            else
            {
                newStream.Close();
                newStream = null;

                try
                {
                    File.Delete( newName );
                }
                catch
                {
                }
            }
        }
    }

    protected void ScheduleRotation(int delaySeconds)
    {
        // Calculate next time to rotate the file
        long lRotationInTicks = ((long)_iRotationMinutes) * 60 * 10000000;
        _dtNextRotation = (new DateTime((CurrentTime.Ticks / lRotationInTicks) * lRotationInTicks)).AddMinutes(_iRotationMinutes);

        // This timer rotates files for "sparse" logs, where there isn't a constant stream 
        // of new loglines coming in, thus causing long spans where there isn't a 
        // rotation.
        // Schedule delaySeconds beyond the due time just so we don't run early.
        TimeSpan dueTime = (_dtNextRotation - CurrentTime) + TimeSpan.FromSeconds(delaySeconds);
        TimeSpan period = TimeSpan.FromMinutes(_iRotationMinutes);

        if (_rotationTimer == null)
        {
            _rotationTimer = new Timer(
                new TimerCallback(RotationThread),
                null,
                dueTime,
                period);
        }
        else
        {
            _rotationTimer.Change(dueTime, period);
        }
    }

    private void RotationThread(object param)
    {
        try
        {
            LazyCreateFile(false);
        }
        catch (Exception exc)
        {
            try
            {
                Xom.NtEvent(XEvent.Id.LOGTARGET_CREATE_ERROR, exc, "Log file create failed in rotation timer");
            }
            catch (Exception)
            {
            }
        }
    }

    private StreamWriter CreateNewLogFile( out string filename )
    {
        StreamWriter sw = null;
        Exception    eCreate = null;
        DateTime     now = CurrentTime;

        //
        // Reset the file number every hour
        //
        int iCurHour = now.Hour;
        int iLastHour = _iLastHour;

        if( ( iCurHour != iLastHour ) &&
            ( Interlocked.CompareExchange( ref _iLastHour, iCurHour, iLastHour ) == iLastHour ) )
        {
            Interlocked.Exchange( ref _iFileNum, 0 );
        }

        //
        // Build filename using the prefix, the date and a hour-specific file number.
        //
        filename = "";

        int nNameTry = 0;

        for( int nFileTry = 0; ( sw == null ) && ( nFileTry < 1000 ); nFileTry++ )
        {
            for( ; nNameTry < 10000; nNameTry++ )
            {
                int iFileNum = Interlocked.Increment( ref _iFileNum );

                // _prefix may have time-related tokens. Replace them.
                string newPrefix = _prefix;

                // No padding for these, just plain ToString to maintain compatibility 
                // with what the Cleansers used to do. If we want padded versions, we'll 
                // have to make new tokens.
                newPrefix = newPrefix.Replace("#HOUR#", now.Day.ToString());
                newPrefix = newPrefix.Replace("#DAY#", now.Day.ToString());
                newPrefix = newPrefix.Replace("#MONTH#", now.Month.ToString());
                newPrefix = newPrefix.Replace("#YEAR#", now.Year.ToString());

                filename = newPrefix + now.ToString( "yyyyMMddHH" ) +  iFileNum.ToString( "d4" ) + ".log";

                string dir = Path.GetDirectoryName( filename );
                if( !Directory.Exists( dir ) )
                {
                    Directory.CreateDirectory( dir );
                }

                if( !File.Exists( filename ) )
                {
                    break;
                }
            }

            try
            {
                sw = File.CreateText( filename );
            }
            catch (Exception e)
            {
                sw = null;
                eCreate = e;
            }
        }

        //
        // Never return null from this function. If we failed, throw the first
        // exception we obtained
        //
        if (sw == null && eCreate != null)
        {
            throw eCreate;
        }
        return( sw );
    }

    public override void Log( XomLogTargetContext msgCtx, string area, sbyte level, ushort msgId, byte [] msgData, string message, Exception e )
    {
        if (e != null)
        {
            message += "\r\n" + e.ToString();
        }

        //
        // Optionally roll over to new log file
        //
        try
        {
            LazyCreateFile( false );
        } catch (Exception exc)
        {
            Xom.NtEvent(XEvent.Id.LOGTARGET_CREATE_ERROR, exc, "Log file create failed");
            return;
        }

        //
        // Build the date/time line prefix string, count the bytes being written, and write them
        //
        string szDateTime = XDateTime.ToString(CurrentTime) + "|";

        // Add the ubiquitous flow token as param #2
        if (_emitFlowToken)
        {
            szDateTime = szDateTime + msgCtx.FlowToken.ToString() + "|";
        }

        // TODO: optionally log level if appropriate target param is set
        //      level.ToString()
        // @@@ kgoodier Warning: this changes the field # of the datetime & flowtoken.  
        // That's not good.
        //
        if (_emitThreadId)
        {
            szDateTime = Thread.CurrentThread.GetHashCode().ToString("X4") + "|" +  szDateTime;
        }

        //
        // Do the equivalent of the Win32 API InterlockedExchangeAdd to bump up the accumulated
        // file size
        //
        if( _iRotationSize > 0 )
        {
            int iLineBytes = szDateTime.Length + message.Length + 2;

            int iBytesThisFile = _iBytesThisFile;

            while( Interlocked.CompareExchange( ref _iBytesThisFile, iBytesThisFile + iLineBytes, iBytesThisFile ) != iBytesThisFile )
            {
                iBytesThisFile = _iBytesThisFile;
            }
        }

        lock( _streamLock )
        {
            try
            {
                // Make sure each line is prefaced with the same text so that any formatting the caller
                // has done with multiline output will look correct.
                // NOTE: We are ignoring text with \n embedded (i.e. not \r\n) as the file stream will ignore
                // them also.  Callers should always use \r\n as that works for all log targets.
                _stream.WriteLine( szDateTime + message.Replace( "\r\n", "\r\n" + szDateTime ) );
            }
            catch (Exception exc)
            {
                Close();
                Xom.NtEvent( XEvent.Id.COMMON_CONFIG_262, exc, "Log file write failed");
                return;
            }
        }

        //
        // See if we should flush the file contents to disk now, based on the configured interval
        //
        int lastFlushToLog = _lastFlush;
        int nowTicks = GetNowTicks();
        int msSinceLastFlush = nowTicks - lastFlushToLog;

        if ( msSinceLastFlush >= _flushDelay )
        {
            //
            // If we are the ones who bump up the last flush time, we are allowed to flush the file to disk
            //
            if( Interlocked.CompareExchange( ref _lastFlush, nowTicks, lastFlushToLog ) == lastFlushToLog )
            {
                lock( _streamLock )
                {
                    try
                    {
                        _stream.Flush();
                    }
                    catch(Exception exc)
                    {
                      Xom.NtEvent( XEvent.Id.COMMON_CONFIG_263, exc, "Log file flush failed");
                    }
                }
            }
        }

    }

    public override void Close()
    {
        if (_rotationTimer != null)
        {
            _rotationTimer.Dispose();
            _rotationTimer = null;
        }

        if( _stream != null )
        {
            string fileName;
            int fileSize;

            _stream.Close();

            fileSize = _iBytesThisFile;
            fileName = _streamFilename;

            _stream = null;
            _streamFilename = null;
            _iBytesThisFile = 0;

            if (_deleteEmptyLogs && fileSize == 0)
            {
                try
                {
                    // destroy empty files when that option is set
                    File.Delete(fileName);
                }
                catch { }
            }
        }
    }

    public override void Reset()
    {
        //
        // Force roll over to new log file
        //
        LazyCreateFile( true );
    }

    private int GetNowTicks()
    {
        // DateTime.Now is really slow
        // DateTime.UtcNow is slow
        // Environment.TickCount is fast if you can live with a 24.9 day rollover.
        return Environment.TickCount;
    }

    private int         _lastFlush          = 0;
    private int         _flushDelay         = 1000;                     //milliseconds.
    private int         _iRotationSize      = 0;     // Max log file size in bytes before rotating
    private int         _iBytesThisFile     = 0;
    private int         _iRotationMinutes   = 60;     // One hour default rotation time
    private DateTime    _dtNextRotation;
    private Timer       _rotationTimer      = null;
    private string      _prefix             = "C:\\log\\";
    private UTF8Encoding _enc               = new UTF8Encoding();
    private StreamWriter _stream            = null;
    private string       _streamFilename    = null;
    private object      _streamLock         = new object();

    private int         _iFileNum           = 0;
    private int         _iLastHour          = 24;
    private bool        _emitThreadId       = false;
    private bool        _deleteEmptyLogs    = true;
    private bool        _emitFlowToken      = false;
}


}
