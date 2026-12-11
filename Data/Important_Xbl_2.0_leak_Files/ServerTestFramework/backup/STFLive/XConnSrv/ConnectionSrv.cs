using System;
using System.Net;
using System.Net.Sockets;
using System.Xml.Serialization;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

using xonline.common.protocol.SubNoti;
using xonline.common.config;

namespace ServerTestFramework.LiveService.XConnSrv
{
    public class ConnSrvMessageAsyncResult : IAsyncResult
    {
        public ConnSrvMessageAsyncResult(AsyncCallback fn, uint sequenceNum, ConnSrvConnection connection)
        {
            _fn = fn;
            _seqNum = sequenceNum;
            _connection = connection;
        }

        public object AsyncState
        {
            get
            {
                return _response;
            }
        }

        public WaitHandle AsyncWaitHandle
        {
            get
            {
                return _sy;
            }
        }

        public void Wait(int msTimeOut)
        {
            if (!AsyncWaitHandle.WaitOne(msTimeOut, true))
            {
                TimeOut();
            }
        }

        public void TimeOut()
        {
            _fTimedOut = true;
            _connection.TimeOut(this);
        }

        public void Complete(object state)
        {
            try
            {
                _response = state;
                if (_fn != null)
                {
                    _fn(this);
                }
                _fComplete = true;
            }
            catch (Exception ex)
            {
                _ex = ex;
            }
            finally
            {
                _sy.Set();
            }

        }

        public bool CompletedSynchronously
        {
            get
            {
                return false;
            }
        }

        public bool IsCompleted
        {
            get
            {
                return _fComplete;
            }
        }

        public bool TimedOut
        {
            get
            {
                return _fTimedOut;
            }
        }

        public uint SeqNum
        {
            get
            {
                return _seqNum;
            }
        }

        public Exception Error
        {
            get
            {
                return _ex;
            }
        }

        private object _response;
        private readonly AsyncCallback _fn;
        private readonly uint _seqNum;
        private readonly ConnSrvConnection _connection;
        private bool _fTimedOut = false;
        private ManualResetEvent _sy = new ManualResetEvent(false);
        private bool _fComplete;
        private Exception _ex;
    }

    public class ConnSrvRandomMessageSendContext : ProtocolConnectionBase.SendContextBase
    {
        public override byte[] Buffer
        {
            get
            {
                Random random = new Random();
                int messageLength = random.Next(50, 100);
                byte[] message = new byte[messageLength];
                byte[] entireMessage = new byte[28 + messageLength];
                _length = 28 + messageLength;
                _header.dwTotalSize = (uint)_length;
                unsafe
                {
                    fixed (BASE_MESSAGE_HEADER* pHeader = &_header)
                    {
                        byte* pbHeader = (byte*)pHeader;
                        for (int curByte = 0; curByte < messageLength; curByte++)
                        {
                            entireMessage[curByte] = *pbHeader;
                            pbHeader++;
                        }

                    }
                }
                random.NextBytes(message);
                message.CopyTo(entireMessage, 28);
                return entireMessage;
            }
        }

        public override int Length
        {
            get
            {
                return _length;
            }
        }

        private BASE_MESSAGE_HEADER _header;
        private int _length;
    }

    public class ConnSrvMessageSendContext : ProtocolConnectionBase.SendContextBase
    {
        private readonly byte[] _arb;

        public ConnSrvMessageSendContext(byte[] message)
        {
            _arb = message;
        }

        public override byte[] Buffer
        {
            get
            {
                return _arb;
            }
        }

        public override int Length
        {
            get
            {
                return _arb.Length;
            }
        }

        public override uint SeqNum
        {
            set
            {
                unsafe
                {
                    fixed (byte* pMessage = &_arb[0])
                    {
                        CONNECT_MESSAGE* pConnect = (CONNECT_MESSAGE*)pMessage;
                        pConnect->header.dwSeqNum = value;
                    }
                }
            }
        }
    }

    public class ConnSrvMessageParser : ProtocolSequence
    {
        public ConnSrvMessageParser(IProtocol pParent)
            :
            base(pParent)
        {
            SetProtocols(new IProtocol[] {
                                                     new FixedLengthByteArrayParser(this, c_HEADER_LENGTH),
                                                     new ContentParser(this)
                                                     }
                                                     );

            Anchor = true;
        }

        private bool VerifyHeader()
        {
            byte[] Buffer = Data[0] as byte[];
            if (Buffer == null || Buffer.Length != c_HEADER_LENGTH)
                return false;

            unsafe
            {
                fixed (byte* pBytes = &Header[0])
                {
                    BASE_MESSAGE_HEADER* pHeader = (BASE_MESSAGE_HEADER*)pBytes;
                    _header = *pHeader;
                }
            }
            if (_header.dwTotalSize == 0 || _header.dwSeqNum == 0 || _header.dwProtocolVersion != SubNotiDefs.CURRENT_PROTOCOL_VERSION)
            {
                return false;
            }
            return true;
        }

        public byte[] Header
        {
            get
            {
                return (byte[])Data[0];
            }
        }

        public byte[] Content
        {
            get
            {
                return (byte[])Data[1];
            }
        }

        public uint Length
        {
            get
            {
                return _header.dwTotalSize;
            }
        }

        public uint SeqNum
        {
            get
            {
                return _header.dwSeqNum;
            }
        }

        public BASE_MESSAGE_HEADER ParsedHeader
        {
            get
            {
                return _header;
            }
        }

        public bool IsNotification()
        {
            return _header.dwMessageType >= SubNotiDefs.MIN_NOTIFICATION_TYPE && _header.dwMessageType <= SubNotiDefs.MAX_NOTIFICATION_TYPE;
        }

        public bool IsReply()
        {
            return _header.dwMessageType >= SubNotiDefs.MIN_REPLY_TYPE && _header.dwMessageType <= SubNotiDefs.MAX_REPLY_TYPE;
        }

        private class ContentParser :
             PartialBufferProtocol
        {
            public ContentParser(ConnSrvMessageParser pParent)
                : base(pParent)
            {
                _pParent = pParent;
                fFirstByte = true;
            }

            public unsafe override BufferProtocol Consume(ref byte* parbIn, ref uint cbIn)
            {
                if (fFirstByte)
                {
                    if (!_pParent.VerifyHeader())
                        return null;
                    cbExpected = _pParent.Length - c_HEADER_LENGTH;
                    acbs = new byte[cbExpected];
                    fFirstByte = false;
                }

                if (acbs == null)
                    return null;

                bool fDone = false;
                fixed (byte* pacbsx = &acbs[acccb])
                {
                    byte* pacbs = pacbsx;
                    while (cbIn > 0)
                    {
                        cbIn--;
                        *(pacbs++) = *(parbIn++);
                        acccb++;
                        if (acccb >= cbExpected)
                        {
                            fDone = true;
                            break;
                        }
                    }
                }

                if (fDone)
                {
                    byte[] buffer = acbs;
                    acbs = null;
                    return (BufferProtocol)Chain(buffer);
                }

                return this;
            }

            protected override void OnReset()
            {
                acccb = 0;
                fFirstByte = true;
            }

            private bool fFirstByte;
            private byte[] acbs;
            private int acccb;
            private uint cbExpected;
            private ConnSrvMessageParser _pParent;
        }

        private BASE_MESSAGE_HEADER _header;
        private const int c_HEADER_LENGTH = 24;
    }

    public class ConnSrv
    {
        private static Hashtable hashZTSockets;

        static ConnSrv() 
        {
            hashZTSockets = new Hashtable();
        }

        private ConnSrv() { }

        public static void CreateInstance(string sName, string sHost, int nPort)
        {
            ConnSrv requestedZTSocket = (ConnSrv)hashZTSockets[sName.ToLower()];
            if (requestedZTSocket == null)
            {
                lock (typeof(ConnSrv))
                {
                    requestedZTSocket = (ConnSrv)hashZTSockets[sName.ToLower()];
                    if (requestedZTSocket == null)
                    {
                        requestedZTSocket = new ConnSrv();
                        requestedZTSocket.Init(sHost, nPort);
                        hashZTSockets.Add(sName.ToLower(), requestedZTSocket);
                    }
                }
            }
        }

        public static ConnSrv Lookup(string sHost)
        {
            if (!hashZTSockets.ContainsKey(sHost.ToLower())){
                //IVirtualInterfaceInfo ivii = Config.GetVirtualInterface(VirtualInterface.XConnSrv);
                System.Net.IPEndPoint endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.XConnSrv);
                CreateInstance(sHost, sHost, endPoint.Port);
            }
            return (ConnSrv)hashZTSockets[sHost.ToLower()];

        }

        private void Init(string sHost, int nPort)
        {
            if(sHost == null)
                throw new ArgumentNullException("sHost");
            if(sHost.Length == 0)
                throw new ArgumentException("The Host cannot be empty.", "sHost");
            if(nPort == 0)
                throw new ArgumentException("The Port cannot be zero.", "nPort");

            try
            {
                // is it an IPAddress?
                IPAddress addr = IPAddress.Parse(sHost);
                s_ep = new IPEndPoint(addr, nPort);
            }
            catch
            {
                // is it a server name?
                IPHostEntry oHost;
                try
                {
                    oHost = Dns.GetHostEntry(sHost);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Error resolving ZTSockets hostname <" + sHost + ">.", ex);
                }
                if (oHost.AddressList.Length == 0)
                {
                    throw new InvalidOperationException("Nonexistant resolution for ZTSockets hostname <" + sHost + ">.");
                }

                foreach (IPAddress addr in oHost.AddressList)
                {
                    if (addr.AddressFamily == AddressFamily.InterNetwork)
                    {
                        s_ep = new IPEndPoint(addr, nPort);
                        break;
                    }
                }
            }
            if (s_ep == null)
            {
                throw new InvalidOperationException("Nonexistant resolution for ZTSockets hostname <" + sHost + ">.");
            }
        }

        public ConnSrvConnection CreateInstance()
        {
            //Creates the Socket for sending data over TCP.
            Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp );
    
            // Connects to the host using IPEndPoint.
            s.Connect(s_ep);
            if (!s.Connected)
            {
                throw new InvalidOperationException("Unable to connect to host");
            }
            else
            {
                // set up the socket options
                s.Blocking = false;
                s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, 0);
                s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, 0);
            }

            return new ConnSrvConnection(s);
        }

        private IPEndPoint s_ep;
    }

    public class ConnSrvConnection : ProtocolConnectionBase
    {
        public ConnSrvConnection(Socket sk)
            :
            base(sk)
        {
            pCurrentParser = new ConnSrvMessageParser(this);
            _Sending = 0;
        }

        public override IProtocol Current
        {
            get
            {
                return pCurrentParser;
            }
        }

        protected override void OnClose(object oSender, EventArgs oArgs)
        {
            base.OnClose(oSender, oArgs);
            lock (_waitTable.SyncRoot)
            {
                // find it on the wait queue and invoke the callback
                foreach (ConnSrvMessageAsyncResult connSrvAsy in _waitTable)
                {
                    connSrvAsy.Complete(null);
                }
            }
        }

        protected override void OnInit(ref int cReceiveBuffers, ref int cbBytesPerReceive)
        {
            cReceiveBuffers = 5;
            //cbBytesPerReceive = 800;
        }

        protected override void OnSendComplete(ISendContext pctxt, bool fComplete)
        {
            // should queue up items to send and send them in order
            lock (_sendQueue.SyncRoot)
            {
                if (_sendQueue.Count != 0)
                {
                    ISendContext ctxt = _sendQueue.Dequeue() as ISendContext;
                    PostSend(ctxt);
                }
                else
                {
                    Interlocked.Exchange(ref _Sending, 0);
                }
            }

        }

        public IAsyncResult Send(ISendContext pctxt, AsyncCallback fn)
        {
            int sending = Interlocked.Exchange(ref _Sending, 1);
            uint seqNum = (uint)Interlocked.Increment(ref nSeq);
            ConnSrvMessageAsyncResult asy = new ConnSrvMessageAsyncResult(fn, seqNum, this);
            pctxt.SeqNum = seqNum;
            
            // add to a response queue
            lock (_waitTable.SyncRoot)
            {
                _waitTable.Add(asy);
            }

            if (sending == 0)
            {
                // Send the request
                PostSend(pctxt);
            }
            else
            {
                _sendQueue.Enqueue(pctxt);
            }
            return asy;
        }

        // Main protocol handling path.
        public override IProtocol Consume(object oIn)
        {
            ConnSrvMessageParser connSrvMessage = oIn as ConnSrvMessageParser;
            if (connSrvMessage != null)
            {
                if (connSrvMessage.IsNotification())
                {
                    DATA_NOTIFICATION notification = ParseMessage(connSrvMessage) as DATA_NOTIFICATION;
                    if (notification != null)
                    {
                        OnNotification(notification);
                    }
                }
                else if (connSrvMessage.IsReply())
                {
                    ConnSrvMessageAsyncResult request = null;
                    lock (_waitTable.SyncRoot)
                    {
                        // find it on the wait queue and invoke the callback
                        foreach (ConnSrvMessageAsyncResult connSrvAsy in _waitTable)
                        {
                            if (connSrvAsy.SeqNum == connSrvMessage.SeqNum)
                            {
                                request = connSrvAsy;
                                break;
                            }
                        }
                        if (request != null)
                        {
                            _waitTable.Remove(request);
                        }
                    }
                    if (request != null)
                    {
                        request.Complete(ParseMessage(connSrvMessage));
                    }
                }
                else
                {
                    // what is it?
                }
            }

            //ConnSrvRandomMessageSendContext message = new ConnSrvRandomMessageSendContext();
            //PostSend(message);
            Current.Reset();
            return this;
        }

        public void TimeOut(ConnSrvMessageAsyncResult request)
        {
            bool fFound = false;
            lock (_waitTable.SyncRoot)
            {
                // find it on the wait queue and invoke the callback
                foreach (ConnSrvMessageAsyncResult connSrvAsy in _waitTable)
                {
                    if (connSrvAsy.SeqNum == request.SeqNum)
                    {
                        fFound = true;
                        break;
                    }
                }
                if (fFound)
                {
                    _waitTable.Remove(request);
                }
            }
            if (request != null)
            {
                request.Complete(null);
            }
        }

        private object ParseMessage(ConnSrvMessageParser message)
        {
            object response = null;
            switch (message.ParsedHeader.dwMessageType)
            {
                case (uint)MESSAGE_TYPES.eConnectReply:
                    {
                        CONNECT_REPLY connectReply = new CONNECT_REPLY();
                        response = connectReply.ReadBytes(message.Content);
                        break;
                    }
                case (uint)MESSAGE_TYPES.eDisconnectReply:
                    {
                        DISCONNECT_REPLY disconnectReply = new DISCONNECT_REPLY();
                        response = disconnectReply.ReadBytes(message.Content);
                        break;
                    }
                case (uint)MESSAGE_TYPES.eSubscribeReply:
                    {
                        SUBSCRIBE_REPLY subscribeReply = new SUBSCRIBE_REPLY();
                        response = subscribeReply.ReadBytes(message.Content);
                        subscribeReply.header = message.ParsedHeader;
                        break;
                    }
                case (uint)MESSAGE_TYPES.eUnsubscribeReply:
                    {
                        UNSUBSCRIBE_REPLY unsubscribeReply = new UNSUBSCRIBE_REPLY();
                        response = unsubscribeReply.ReadBytes(message.Content);
                        unsubscribeReply.header = message.ParsedHeader;
                        break;
                    }
                case (uint)MESSAGE_TYPES.eQueryReply:
                    {
                        QUERY_REPLY queryReply = new QUERY_REPLY();
                        response = queryReply.ReadBytes(message.Content);
                        break;
                    }
                case (uint)MESSAGE_TYPES.ePublishReply:
                    {
                        PUBLISH_REPLY publishReply = new PUBLISH_REPLY();
                        response = publishReply.ReadBytes(message.Content);
                        break;
                    }
                case (uint)MESSAGE_TYPES.eDataNotification:
                    {
                        DATA_NOTIFICATION dataNotification = new DATA_NOTIFICATION();
                        response = dataNotification.ReadBytes(message.Content);
                        dataNotification.header = message.ParsedHeader;
                        break;

                    }
            }
            return response;
        }

        // Events and supporting classes

        public event NotifiedEventHandler Notified;

        public delegate void NotifiedEventHandler(object oSender, NotifiedEventArgs oArgs);

        public class NotifiedEventArgs :
            EventArgs
        {
            public NotifiedEventArgs(object oIn)
            {
                this.oIn = oIn;
            }

            public object In
            {
                get
                {
                    return oIn;
                }
            }

            private readonly object oIn;
        }

        private void OnNotification(DATA_NOTIFICATION notification)
        {
            if (Notified != null)
            {
                Notified(this, new NotifiedEventArgs(notification));
            }
        }

        private int nSeq;
        private int _Sending;
        private IProtocol pCurrentParser;
        private ArrayList _waitTable = new ArrayList();
        private Queue _sendQueue = Queue.Synchronized(new Queue());
    }
}
