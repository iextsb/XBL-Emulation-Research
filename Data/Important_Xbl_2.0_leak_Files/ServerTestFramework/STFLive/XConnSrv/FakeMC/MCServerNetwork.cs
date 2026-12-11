using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;

namespace ServerTestFramework.LiveService.XConnSrv.FakeMC
{

    public class MCServerNetwork
    {
        private static MCServerNetwork _Network = null;
        private static ushort TCPPort = 3075;
        public static PresenceCacheBase _memCache ;
       
        public static void Initialize()
        {
            if (_Network != null)
                throw new Exception("MCServerNetwork already initialized");
            _memCache = new AccelerationCache();
            Global.RO.Info("AccelerationCache Initialized.");
        }
        public static void Shutdown()
        {
            _Network.Stop();
        }

        private Socket _Socket;
        private Hashtable EstablishedConnections = new Hashtable();
        private ArrayList PendingConnections = new ArrayList();

        public void Stop()
        {
            _Socket.Close();
            _Socket = null;
        }

        public void StartListening()
        {
            _Socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            _Socket.Blocking = false;

            _Socket.Bind(new IPEndPoint(IPAddress.Any, TCPPort));
            _Socket.Listen(5);

            _Socket.BeginAccept(new AsyncCallback(this.OnAcceptComplete), this);
        }

        private void OnAcceptComplete(IAsyncResult ar)
        {
            // Wrap the incoming socket in a connection object
            if (null != _Socket)
            {
                Socket s = _Socket.EndAccept(ar);

                OnClientAccepted(s);

                // Prepare the next accept
                _Socket.BeginAccept(new AsyncCallback(this.OnAcceptComplete), this);
            }
        }

        // Called from the accept socket to add new client connections
        private void OnClientAccepted(Socket socket)
        {
            lock (this)
            {
                Connection conn = new Connection(socket);
                PendingConnections.Add(conn);
                // this will register itself when the connection becomes established(after hello)
                new MessageHandler(this, conn);
            }
        }

        public void OnClientEstablished(MessageHandler msgHandler)
        {
            lock (this)
            {
                PendingConnections.Remove(msgHandler.Connection);
                string ClientKey = msgHandler.ClientKey;
                if (EstablishedConnections.ContainsKey(ClientKey))
                {
                    MessageHandler oldMsgHandler = EstablishedConnections[ClientKey] as MessageHandler;
                    oldMsgHandler.AttachConnection(msgHandler.Connection);
                    msgHandler.DetatchConnection();
                }
                else
                {
                    EstablishedConnections.Add(ClientKey, msgHandler);
                }
            }
        }

        public byte[] GetData(string key)
        {
            return _memCache.Get(key);
        }

        public void SetData(string key, byte[] data)
        {
            _memCache.Set(key, data);
        }

        public static void Notify(MCNotificationResponse resp)
        {
            foreach (MessageHandler handler in _Network.EstablishedConnections.Values)
            {
                handler.SendMessage(resp);
            }
        }
    }

    public class MessageHandler
    {
        private MCServerNetwork _Network = null;
        private Connection _Connection = null;
        private string _ClientKey = null;
        private const uint MaxDeferredQueueSize = 2048;
        private Queue _DeferredMessageQueue = Queue.Synchronized(new Queue());
        private int Sending = 0;

        public MessageHandler(MCServerNetwork Network, Connection Conn)
        {
            AttachConnection(Conn);
            _Network = Network;
        }

        public void AttachConnection(Connection Conn)
        {
            if (_Connection != null)
            {
                _Connection.Disconnect();
                DetatchConnection();
            }

            _Connection = Conn;
            _Connection.Received += new Connection.ReceivedEventHandler(OnReceivedEventHandler);
            _Connection.SentNotification += new Connection.Sent(OnSent);



            // start to send 
            OnSent(_Connection);
        }

        public void DetatchConnection()
        {
            if (_Connection != null)
            {
                _Connection.Received -= new Connection.ReceivedEventHandler(OnReceivedEventHandler);
                _Connection.SentNotification -= new Connection.Sent(OnSent);
                _Connection = null;
            }
        }



        private void OnReceivedEventHandler(object oSender, Connection.ReceivedEventArgs oArgs)
        {
            if (_Connection != oSender)
            {
                return;
            }

            switch (oArgs.MessageType)
            {
                // Just a test message for now
                case MC_MSG_TYPES.MCMSG_HELLO_REQ:
                    {
                        MCHelloMsgData msgData = oArgs.MessageData as MCHelloMsgData;
                        this._ClientKey = msgData.szDescription;
                        _Network.OnClientEstablished(this);

                        // TODO: Debug output
                        Console.WriteLine("HELLO: " + msgData.szDescription);
                    }
                    break;
                // Requests data for the contained key
                case MC_MSG_TYPES.MCMSG_GET_SINGLE_REQ:
                    {
                        MCGetSingleMsgData msgData = oArgs.MessageData as MCGetSingleMsgData;
                        byte[] data = _Network.GetData(msgData._key);

                        _Connection.OnGetRequest(this);

                        // TODO: Debug output
                        string debugOutput = "GET SINGLE: key=" + msgData._key + " (size " + msgData._keyLength + ") data=";
                        if (data != null)
                        {
                            foreach (byte b in data)
                                debugOutput += b + ", ";
                            debugOutput += "(size " + data.Length + ")";
                        }
                        else
                            debugOutput += "NULL";
                        Console.WriteLine(debugOutput);

                        // Send response
                        MCMessage message = new MCGetSingleResponse(msgData._key, data);
                        message._Header.dwSeqNum = oArgs.SequenceNumber;
                        SendMessage(message);
                        //SendMessage(new MCNotificationResponse(new string[] { "a", "ab", "abc" }));
                    }
                    break;
                case MC_MSG_TYPES.MCMSG_SET_SINGLE_REQ:
                    {
                        MCSetSingleMsgData msgData = oArgs.MessageData as MCSetSingleMsgData;
                        _Network.SetData(msgData._key, msgData._data);

                        _Connection.OnSetRequest(this);

                        // TODO: Debug output
                        string debugOutput = "SET SINGLE: key=" + msgData._key + " (size " + msgData._keyLength + ") data=";
                        if (msgData._data != null)
                            foreach(byte b in msgData._data)
                                debugOutput += b + ", ";
                        debugOutput += "(size " + msgData._dataSize + ")";
                        Console.WriteLine(debugOutput);
                    }
                    break;
            }

        }

        public void SendMessage(MCMessage Message)
        {
            int sending = Interlocked.Exchange(ref Sending, 1);
            // we are connected and we aren't waiting on a send
            if (_Connection.Connected && sending == 0)
            {
                _Connection.SendMessage(Message);
            }
            else
            {
                lock (_DeferredMessageQueue.SyncRoot)
                {
                    if (Sending == 0)
                    {
                        _Connection.SendMessage(Message);
                    }
                    else
                    {
                        _DeferredMessageQueue.Enqueue(Message);
                    }
                }
            }
        }

        private void OnSent(object oSender)
        {
            if (_Connection != oSender)
            {
                return;
            }
            lock(_DeferredMessageQueue.SyncRoot)
            {
                if (_Connection.Connected && _DeferredMessageQueue.Count > 0)
                {
                    MCMessage Message = _DeferredMessageQueue.Dequeue() as MCMessage;
                    if (Message != null)
                    {
                        _Connection.SendMessage(Message);
                    }
                }
                else
                {
                    Interlocked.Exchange(ref Sending, 0);
                }
            }
        }

        public string ClientKey
        {
            get
            {
                return _ClientKey;
            }
        }

        public Connection Connection
        {
            get
            {
                return _Connection;
            }
        }
    }

    public class Connection
    {
        private const int DefaultContextBufferSize = 512;
        private MCMessageHeader _Header = null;
        private MCMessageData _Data = null;
        
        // Context used to track async message completions
        // for send
        private class SendContext
        {
            public byte[] Payload;
            public int Pending;
        }

        public enum State
        {
            Disconnected,
            Disconnecting,
            Connecting,
            Connected
        }

        // Connection settings
        private Socket _Socket;

        // Local packet queue
        private State _State;
        private Exception _Exception;
        private byte[] _Scratch;
        private MemoryStream _ReadBuffer;

        #region Events

        public class ReceivedEventArgs : EventArgs
        {
            public ReceivedEventArgs(MC_MSG_TYPES messageType, MCMessageData Data, uint sequenceNumber)
            {
                this.messageType = messageType;
                this.Data = Data;
                this.sequenceNumber = sequenceNumber;
            }
            public MC_MSG_TYPES MessageType
            {
                get
                {
                    return messageType;
                }
            }

            public object MessageData
            {
                get
                {
                    return Data;
                }
            }

            public uint SequenceNumber
            {
                get
                {
                    return sequenceNumber;
                }
            }

            private readonly MC_MSG_TYPES messageType;
            private readonly MCMessageData Data;
            private readonly uint sequenceNumber;
        }
        
        public event ReceivedEventHandler Received;
        public delegate void ReceivedEventHandler(object oSender, ReceivedEventArgs oArgs);

        public Sent SentNotification;
        public delegate void Sent(object oSender);

        public static event GetRequestEventHandler GetRequest;
        public delegate void GetRequestEventHandler(object oSender);

        public static event SetRequestEventHandler SetRequest;
        public delegate void SetRequestEventHandler(object oSender);
        
        #endregion

        //
        // Property accessors
        //
        public bool Connected
        {
            get
            {
                return State.Disconnected != _State && State.Disconnecting != _State;
            }
        }

        public bool IsDisconnected
        {
            get
            {
                return State.Disconnected == _State;
            }
        }

        public State SocketState
        {
            get
            {
                return _State;
            }
        }

        public bool IsDiconnected
        {
            get
            {
                return State.Disconnected == _State;
            }
        }

        public Connection(Socket socket)        
        {
            _Scratch = new byte[DefaultContextBufferSize * 4];
            _ReadBuffer = new MemoryStream(DefaultContextBufferSize);
            AttachSocket(socket);
            StartReading((int)MCDefs.MC_MESSAGE_HEADER_SIZE);
        }

        public void AttachSocket(Socket socket)
        {
            _Exception = null;
            _Socket = socket;

            if (null != _Socket && _Socket.Connected)
            {
                _State = State.Connected;
                _Socket.Blocking = false;
                _Socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, 0);
                _Socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, 0);
            }
            else
            {
                _State = State.Disconnected;
            }
        }

        public void Disconnect()
        {
            if (null != _Socket && _Socket.Connected)
            {
                _State = State.Disconnecting;
                _Socket.Shutdown(SocketShutdown.Send);
                try
                {
                    _Socket.BeginReceive(_Scratch, 0, _Scratch.Length, 0, new AsyncCallback(this.OnReceiveComplete), this);
                }
                catch
                {
                    // Socket was either intentionally closed locally by a previous call to disconnect
                    // or closed by the remote party 
                    _State = State.Disconnected;
                    _Socket = null;
                }
            }
            else
            {
                try
                {
                    Socket s = _Socket;

                    // Clear members first in case the close throws
                    _Socket = null;
                    _State = State.Disconnected;

                    if (null != s)
                    {
                        s.Close();
                    }
                }
                catch (Exception)
                {
                    // Ignore errors here on final shutdown
                }
            }
        }

        public void SendMessage(MCMessage msg)
        {
            SendContext ctx = new SendContext();

            // Turn the stream into a payload and push it to the async socket
            ctx.Payload = (byte[])msg;
            ctx.Pending = ctx.Payload.Length;

            _Socket.BeginSend(
                    ctx.Payload,
                    0,
                    ctx.Pending,
                    0,
                    new AsyncCallback(this.OnSendComplete),
                    ctx);
        }
        
        private void OnSendComplete(IAsyncResult ar)
        {
            try
            {
                int written = _Socket.EndSend(ar);
                SendContext ctx = ar.AsyncState as SendContext;

                if (null == ctx)
                {
                    throw new ApplicationException("Invalid context async result state was null");
                }

                ctx.Pending -= written;

                if (ctx.Pending < 0)
                {
                    throw new ApplicationException("Invalid send, sent more bytes than were pending on context.");
                }
                else if (ctx.Pending > 0)
                {
                    // Continue sending payload
                    _Socket.BeginSend(
                        ctx.Payload,
                        ctx.Payload.Length - ctx.Pending,
                        ctx.Pending,
                        0,
                        new AsyncCallback(this.OnSendComplete),
                        ctx);
                }
                else
                {
                    // message complete
                    if (SentNotification != null)
                    {
                        SentNotification(this);
                    }
                }
         
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        public void StartReading(int Size)
        {
            if (State.Connected == _State || State.Disconnecting == _State)
            {
                _Socket.BeginReceive(_Scratch, 0, Size > _Scratch.Length ? _Scratch.Length : Size, 0, new AsyncCallback(this.OnReceiveComplete), this);
            }
            else
            {
                throw new ApplicationException(
                        String.Format("Invalid connection state: {0} for StartReading() (requires Connected or Disconnecting)",
                            _State.ToString()));
            }
        }

        private void OnReceiveComplete(IAsyncResult ar)
        {
            try
            {
                int received = 0;

                if (null != _Socket)
                {
                    received = _Socket.EndReceive(ar);
                }

                if (0 == received)
                {
                    // Socket was either intentionally closed locally by a previous call to disconnect
                    // or closed by the remote party 
                    _State = State.Disconnected;
                    Disconnect();
                    return;
                }

                if (_State != State.Connected)
                {
                    return;
                }

                if (received > _Scratch.Length)
                {
                    throw new Exception("Invalid receive, received bytes exceeds scratch buffer size");
                }

                // Buffer reads at the end of the read buffer
                _ReadBuffer.Seek(0, SeekOrigin.End);
                _ReadBuffer.Write(_Scratch, 0, received);
                // Parse header if we don't have it yet
                if (_Header == null)
                {
                    if (_ReadBuffer.Length == MCDefs.MC_MESSAGE_HEADER_SIZE)
                    {
                        _Header = new MCMessageHeader();
                        _ReadBuffer.Seek(0, SeekOrigin.Begin);
                        _Header.ReadStream(_ReadBuffer);
                        _ReadBuffer.SetLength(0);
                        StartReading((int)(_Header.dwMsgLen));
                    }
                    else if(_ReadBuffer.Length > MCDefs.MC_MESSAGE_HEADER_SIZE)
                    {
                        // this shouldn't happen.  
                        throw new Exception("This Shouldn't Happen");
                    }
                    else
                    {
                        // read the rest
                        StartReading((int)(MCDefs.MC_MESSAGE_HEADER_SIZE - _ReadBuffer.Length));
                    }
                }
                else
                {
                    if (_ReadBuffer.Length == _Header.dwMsgLen)
                    {
                        _Data = MCMessageData.GetInstance(_Header);
                        _ReadBuffer.Seek(0, SeekOrigin.Begin);
                        _Data.ReadStream(_ReadBuffer);
                        _ReadBuffer.SetLength(0);

                        // Do something with the Data
                        ReceivedEventArgs rea = new ReceivedEventArgs((MC_MSG_TYPES)_Header.dwMsgType, _Data, _Header.dwSeqNum);
                        if (Received != null)
                        {
                            Received(this, rea);
                        }

                        // Start all over again
                        _Header = null;
                        _Data = null;
                        StartReading((int)(MCDefs.MC_MESSAGE_HEADER_SIZE));
                    }
                    else if (_ReadBuffer.Length > _Header.dwMsgLen)
                    {
                        // this shouldn't happen.  
                        throw new Exception("This Shouldn't Happen");
                    }
                    else
                    {
                        // read the rest
                        StartReading((int)(_Header.dwMsgLen - _ReadBuffer.Length));
                    }
                }
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        public void OnGetRequest(object sender)
        {
            if (GetRequest != null)
            {
                GetRequest(sender);
            }
        }

        public void OnSetRequest(object sender)
        {
            if (SetRequest != null)
            {
                SetRequest(sender);
            }
        }

        // 
        // Internal interface
        //
        private void HandleException(Exception ex)
        {
            _Exception = ex;
            Disconnect();
        }
    }
}
