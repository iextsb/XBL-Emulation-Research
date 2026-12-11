using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using STF.common.mgmt;
using STF.common.service;

// trace area for ReportConnection code
[assembly: XomAreaDefinition(XomAreaName.ReportConnection)]

namespace STF.common.mgmt
{
    using WireData = STF.common.service.WireData;

    [ComVisible(false)]
    public class ReportConnection
    {
        private class ConnectionContext
        {
            public byte[] ReceiveBuffer;
            public int ReceiveBufferOffset;
            public int Receiving;
            public int State;
            public NetworkStream NetworkStream;
            public TcpClient TcpClient;
            public object ConnectionLock = new object();

            public bool IsConnected
            {
                get { return (State != S_NOT_CONNECTED && NetworkStream != null); }
            }
        }
        
        public int MaxQueueSize { get; set; }

        private const int s_iReceiveBufferSize = 16384;

        public ReportConnection( )
            : this(10240)
        {
        }

        public ReportConnection( int maxQueueSize )
        {
            MaxQueueSize = maxQueueSize;

            _listBuffers = new LinkedList<WireData>();
            _iDroppedEvent = 0;

            // Try to obtain the host name
            string hostName = "Unknown";
            try{
                hostName = Dns.GetHostName();
            }
            catch(Exception) // Silently fail - use "Unknown"
            {

            }
            _vcServer = hostName;
            _iComponentID = 0;

            _iInitialized = 0;
            _threadSend = null;
            _iShutdown = 0;
            _hSendThread = new AutoResetEvent( false );

        }

        public void Startup( )
        {
            //
            // Just return if we've already been called
            //
            if( 1 == Interlocked.Exchange( ref _iInitialized, 1 ) )
            {
                goto lDone;
            }

            ReportTargetCounters.Current(Component).MessagesTotal.RawValue = 0;
            ReportTargetCounters.Current(Component).QueueLength.RawValue = 0;

            try
            {
                _threadSend = new XboxLiveThread( new ThreadStart( this._SendThread ) );
                _threadSend.Start( );
            }
            catch( Exception )
            {
                Interlocked.Exchange( ref _iInitialized, 0 );
                throw;
            }

        lDone:

            return;
        }

        public void Shutdown( )
        {
            //
            // Return if we're not initialized
            //
            if( 0 == _iInitialized )
            {
                goto lDone;
            }

            //
            // Just return if we've already been called
            //
            if( 1 == Interlocked.Exchange( ref _iShutdown, 1 ) )
            {
                goto lDone;
            }

            //
            // Abort the send thread
            //
            if( !_hSendThread.Set( ) )
            {
                Xom.NtEvent( XEvent.Id.COMMON_CODE_27, "[ReportConnection.Shutdown]: Unable to signal thread to shutdown. Going to abort the thread." );
                _threadSend.Abort( );
            }

        lDone:
            return;
        }

        private void OnConnect( ConnectionContext context )
        {
            ReportMessageConnect msgConnect;

            msgConnect = new ReportMessageConnect( );
            msgConnect.vcServer = _vcServer;
            msgConnect.iComponentID = _iComponentID;

            try
            {
                WireData wireData;
                wireData = msgConnect;
                byte[] rgbData = ( byte[] ) wireData;
                lock (context.ConnectionLock)
                {
                    context.NetworkStream.Write( rgbData, 0, rgbData.Length );
                    context.State = S_CONNECTED;
                }
                _hSendThread.Set( );
                StartReceiving( context );
            }
            catch(Exception e)
            {
                Xom.NtEvent( XEvent.Id.COMMON_CODE_28, e, "[ReportConnection.OnConnect]: NetStream::Write failed");

                // uhhh
                throw;
            }
        }

        public void AttachAndConnect(string host, int port)
        {
            //
            // We require a valid end point
            //
            if (String.IsNullOrEmpty(host))
            {
                throw new ArgumentNullException("host");
            }

            AttachAndConnect(() =>
                {
                    TcpClient client = new TcpClient();
                    client.Connect(host, port);
                    return client;
                });

            Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_NORMAL, "[ReportConnnection.AttachAndConnect]: Attached TcpClient to {0}:{1}", host, port);
        }

        public void AttachAndConnect(IPEndPoint ipAddr)
        {
            //
            // We require a valid end point
            //
            if (null == ipAddr)
            {
                throw new ArgumentNullException("ipAddr");
            }

            AttachAndConnect(() =>
            {
                TcpClient client = new TcpClient();
                client.Connect(ipAddr);
                return client;
            });

            Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_NORMAL, "[ReportConnnection.AttachAndConnect]: Attached TcpClient to " + ipAddr.ToString());
        }

        private void AttachAndConnect(Func<TcpClient> clientFactory)
        {
            ConnectionContext context;
            ConnectionContext old;

            context = new ConnectionContext();

            context.ReceiveBuffer = new byte[s_iReceiveBufferSize];
            context.ReceiveBufferOffset = 0;
            context.Receiving = 0;
            context.State = S_NOT_CONNECTED;

            // Heads up, This may throw if the write fails.
            for (int retry = 0; retry < 3; retry++)
            {
                try
                {
                    //
                    // Connect to the server
                    //
                    context.TcpClient = clientFactory();
                    context.NetworkStream = context.TcpClient.GetStream();

                    OnConnect(context);
                    break;
                }
                catch (Exception e)
                {
                    Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_ERROR,
                              "[AttachAndConnect]: Connection attempt #{0} of 3 failed: {1}", 
                              retry+1, e.ToString());

                    try
                    {
                        if (context.NetworkStream != null)
                        {
                            context.NetworkStream.Close();
                            context.NetworkStream = null;
                        }
                        if (context.TcpClient != null)
                        {
                            context.TcpClient.Close( );
                        }
                    }
                    catch (Exception)
                    {
                    }

                    if (retry == 2)
                    {
                        // aw crap
                        throw;
                    }
                }
            }

            old = Interlocked.Exchange(ref _connectionContext, context);

            //
            // Close any existing tcp client object and net stream object
            //
            if (null != old)
            {
                Disconnect(old);
            }
        }

        public void Send( WireData wireData )
        {
            lock( _listBuffers )
            {
                //
                // If the queue is full, drop the buffer.
                // We'll slightly cheat for a "must send first" package and just send that one.
                //
                if( _listBuffers.Count >= MaxQueueSize )
                {
                    Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_LOW, "[ReportConnection.Send]: Outbound queue is full. Dropping buffer.");
                    if( 1 != Interlocked.Exchange( ref _iDroppedEvent, 1 ) )
                    {
                        Xom.NtEvent( XEvent.Id.COMMON_COMM_8, "[ReportConnection.Send]: Outbound queue is full. Dropping buffer. Queue size is: " + MaxQueueSize.ToString() );
                    }
                    goto lDone;
                }

                if( 0 != Interlocked.Exchange( ref _iDroppedEvent, 0 ) )
                {
                    Xom.NtEvent( XEvent.Id.COMMON_INFO_45, "[ReportConnection.Send]: Outbound queue is no longer full. Accepting new buffers." );
                }
                _listBuffers.AddLast( wireData );
            }

            ReportTargetCounters.Current(Component).MessagesPerSecond.Increment();
            ReportTargetCounters.Current(Component).MessagesTotal.Increment();
            ReportTargetCounters.Current(Component).QueueLength.Increment();

        lDone:
            _hSendThread.Set( );

            return;
        }

        public void Disconnect( )
        {
            Disconnect(_connectionContext);
        }

        private void Disconnect( ConnectionContext context )
        {
            lock (context.ConnectionLock)
            {
                if( S_NOT_CONNECTED != Interlocked.Exchange( ref context.State, S_NOT_CONNECTED ) )
                {
                    Interlocked.Exchange( ref context.Receiving, 0 );

                    context.NetworkStream.Close();
                    context.NetworkStream = null;

                    context.TcpClient.Close( );
                }
            }
        }        

        public bool IsConnected
        {
            get 
            {
                ConnectionContext context = _connectionContext;

                return null != context && context.IsConnected;
            }
        }

        protected void ParseReceiveBuffer( byte[] rgbBuffer, ref int iBufferBytes )
        {
            iBufferBytes = 0;
        }

        private void StartReceiving( ConnectionContext context )
        {
            if( !context.IsConnected )
            {
                //
                // Socket isn't connected, can't receive
                //
                return;
            }

            if( 0 != Interlocked.Exchange( ref context.Receiving, 1 ) )
            {
                //
                // We are already receiving something
                //
                return;
            }

            try
            {
                lock (context.ConnectionLock)
                {
                    if (context.IsConnected)
                    {
                        context.NetworkStream.BeginRead(
                            context.ReceiveBuffer, 
                            context.ReceiveBufferOffset, 
                            context.ReceiveBuffer.Length,
                            new AsyncCallback(this.ReadCallback), 
                            context);
                    }
                }
            }
            catch
            {
                Disconnect( context );
                throw;
            }
        }

        private void ReadCallback( IAsyncResult ar )
        {
            int iBytesRead = 0;

            // use this instead of the member function because it is possible that the service disconnected before the callback
            // leaving the member variable null.
            ConnectionContext context = (ConnectionContext)ar.AsyncState;

            Interlocked.Exchange(ref context.Receiving, 0);
            
            try
            {
                lock (context.ConnectionLock)
                {
                    if (context.IsConnected)
                    {
                        iBytesRead = context.NetworkStream.EndRead( ar );
                    }
                }
            }
            catch( Exception exc )
            {
                Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_LOW, "[ReportConnection.ReadCallback]: EndRead failed: " + exc.ToString());
                goto lDone;
            }

            if( 0 != iBytesRead )
            {
                //
                // _iReceiveBufferOffset is how much data we have to process - so include received data
                //
                context.ReceiveBufferOffset += iBytesRead;

                ParseReceiveBuffer(context.ReceiveBuffer, ref context.ReceiveBufferOffset);
                
                if (context.ReceiveBufferOffset >= context.ReceiveBuffer.Length)
                {
                    Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_LOW, "[ReportConnection.ReadCallback]: Receive buffer is completely full after ParseReceiveBuffer.");
                    Disconnect( context );
                }

                //
                // If we're connected, keep things going
                //
                if( context.IsConnected )
                {
                    try
                    {
                        StartReceiving( context );
                    }
                    catch( Exception exc )
                    {
                        Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_LOW, "[ReportConnection.ReadCallback]: StartReceiving failed: " + exc.ToString());
                        Disconnect( context );
                    }
                }
            }

        lDone:

            if( 0 == iBytesRead )
            {
                Disconnect( context );
            }

            return;
        }

        private void _SendThread()
        {
            WireData wireData;
            byte[] rgbData;

        Restart:
            try
            {
                while( true )
                {
                    ConnectionContext context;
                    
                    if( ( true == _hSendThread.WaitOne( ) ) && ( _iShutdown == 1 ) )
                    {
                        //
                        // Received a signal and the target is shutting down
                        //
                        break;
                    }

                    context = _connectionContext;

                    wireData = null;

                    if (context == null || !context.IsConnected)
                    {
                        //
                        // Socket isn't connected, can't send
                        //
                        continue;
                    }

                    while( true )
                    {
                        lock( _listBuffers ) 
                        {
                            if( 0 == _listBuffers.Count )
                            {
                                //
                                // Empty queue, nothing to send
                                //
                                break;
                            }
                            wireData = _listBuffers.First.Value;
                            _listBuffers.RemoveFirst();

                            ReportTargetCounters.Current(Component).QueueLength.Decrement();
                        }

                        if( null != wireData )
                        {
                            try
                            {
                                XomRequestTimeElapsed timeElapsed = new XomRequestTimeElapsed();

                                rgbData = ( byte[] ) wireData;

                                if (wireData is ReportMessageData2)
                                {
                                    // We need to set the usSize member to the size of 
                                    // this message minus the 12 bytes of headers. It's a 
                                    // bit of a hack, sorry.
                                    ushort sizeMsg = (ushort)(rgbData.Length - ReportMessageBase.cMinMessageSizeBytes);
                                    byte[] sizeBytes = BitConverter.GetBytes(sizeMsg);
                                    Array.Copy(sizeBytes, 0, rgbData, 2, 2);
                                }
                                
                                // Grab the freshest one
                                context = _connectionContext;

                                lock (context.ConnectionLock)
                                {
                                    if (context.IsConnected)
                                    {
                                        context.NetworkStream.Write( rgbData, 0, rgbData.Length );
                                        wireData = null; // indicates we consumed this
                                    }
                                }

                                ReportTargetCounters.Current(Component).AverageSendTime.IncrementBy(timeElapsed.TimeElapsed);
                                ReportTargetCounters.Current(Component).AverageSendTimeBase.Increment();
                            }
                            catch( Exception exc )
                            {
                                Disconnect( context );

                                Xom.Trace(XomAreaName.ReportConnection, LogLevel.L_LOW, "[ReportConnection._SendThread] - Send error: " + exc.ToString());
                                throw;
                            }
                            finally
                            {
                                if (null != wireData)
                                {
                                    //
                                    // Throw the item back at the beginning of the queue
                                    //
                                    lock( _listBuffers )
                                    {
                                        _listBuffers.AddFirst( wireData );
                                    }
                                    ReportTargetCounters.Current(Component).QueueLength.Increment();
                                }
                            }
                            if (null != wireData)
                            {
                                goto Restart;
                            }
                        }
                    }
                }
            }
            catch( ThreadAbortException threadExc )
            {
                //
                // We are being forced to shutdown
                //
                Xom.NtEvent( XEvent.Id.COMMON_CODE_29, threadExc, "[ReportConnection._SendThread] - Thread being aborted");
                goto lDone;
            }
            catch( Exception exc )
            {
              Xom.NtEvent( XEvent.Id.COMMON_CODE_30, exc, "[ReportConnection._SendThread] - Restarting send logic from unexpected exception");
                goto Restart;
            }

        lDone:
            return;
        }

        public string Server
        {
            get { return _vcServer; }
            set { _vcServer = value; }
        }

        public Int32 ComponentID
        {
            get { return _iComponentID; }
            set { _iComponentID = value; }
        }

        public string Component
        {
            get { return _strComponent; }
            set { _strComponent = value; }
        }

        //
        // Some state information
        //
        private const Int32 S_NOT_CONNECTED = 0; // Not connected.
        private const Int32 S_CONNECTED = 1; // Connected

        ConnectionContext _connectionContext;

        private LinkedList<WireData> _listBuffers;

        private Int32 _iDroppedEvent;

        private string _vcServer;
        private Int32 _iComponentID;
        private string _strComponent;

        private int _iInitialized;
        private XboxLiveThread _threadSend;
        private int _iShutdown;
        private AutoResetEvent _hSendThread;
    };

    [ComVisible(false)]
    [XomPerformanceCounterCategoryAttr( "Reporting Target", "XBox Live Reporting Target", true )]
    public class ReportTargetCounters : XomPerformanceCounterCategory
    {
        static private ReportTargetCounters _instance = new ReportTargetCounters();

        static public ReportTargetCounters Current()
        {
            return Current(null);
        }

        static public ReportTargetCounters Current(string component)
        {
            if (component == null)
            {
                component = XomPerformanceCounterCategory.DEFAULT_INSTANCE;
            }
            return (ReportTargetCounters)_instance.GetInstance(component);
        }

        [XomPerformanceCounterAttr(
            "Messages/sec",
            "Messages per second collected from core XBL components",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter MessagesPerSecond;

        [XomPerformanceCounterAttr(
            "Messages total",
            "Total messages collected from core XBL components from the service startup.",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter MessagesTotal;

        [XomPerformanceCounterAttr(
            "Queued messages",
            "Total messages in the target queue.",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter QueueLength;

        [XomPerformanceCounterAttr(
            "Reporting target avg. send time",
            "Reporting target average request send time in the current service.",
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter AverageSendTime;

        [XomPerformanceCounterAttr(
            "Reporting target avg. send time base",
            "Reporting target base for the average request send time in the current service.",
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter AverageSendTimeBase;
    }
}

