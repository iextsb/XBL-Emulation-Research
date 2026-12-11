using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;

using xonline.common.config;
using ServerTestFramework.Utilities;

using TimeoutException = ServerTestFramework.Utilities.TimeoutException;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Represents a connection to an SG.
    /// 
    /// Now:
    /// Does what is needed for stress.
    /// Uses XspBuffer, XspSession, XspUdp.
    /// Uses AuthContext.
    /// Uses newly static functions from SGClient, LspClient used to override some of them.
    /// 
    /// Hopefully:
    /// Be able to replace SGClient.
    /// Make AuthContext prettier?
    /// Have an equivalent to LspClient.
    /// </summary>
    public class SGConnection
    {
        #region Private Static SecMsgs

        private static byte[] SecMsgPulse = null;

        private static SecMsgDataPulse SecMsgDataPulse = new SecMsgDataPulse();
        private static SecMsgDelete SecMsgDelete = new SecMsgDelete();

        #endregion

        #region Static Constructor

        static SGConnection ()
        {
            SecMsgPulse = new byte[ServerTestFramework.LiveService.Auth.SecMsgPulse.SIZE];
            System.IO.MemoryStream ms = new System.IO.MemoryStream(SecMsgPulse);
            System.IO.BinaryWriter bw = new System.IO.BinaryWriter(ms);
            (new ServerTestFramework.LiveService.Auth.SecMsgPulse()).WriteStream(bw);
        }

        #endregion

        #region Connection State and Timings

        /// <summary>
        /// The current state of the connection.
        /// </summary>
        public enum ConnectionState
        {
            Disconnected,
            ConnectWait,
            Connected,
        }
        
        /// <summary>Backing for State.</summary>
        protected ConnectionState _state = ConnectionState.Disconnected;

        /// <summary>The current state of the connection.</summary>
        public ConnectionState State
        {
            get { return _state; }
        }

        /// <summary>Backing for LastSendTime.</summary>
        protected DateTime _last_send_time = DateTime.MinValue;

        /// <summary>The last time we sent a packet to the SG.</summary>
        public DateTime LastSendTime
        {
            get { return _last_send_time; }
        }

        /// <summary>The last time we attempted to connect.</summary>
        protected DateTime _last_keyex_init = DateTime.MinValue;
        /// <summary>The last machine puid we used to connect with.</summary>
        protected ulong _last_keyex_mpuid = 0;
        /// <summary>The key exchange packet that was last sent.</summary>
        protected KeyExchangeRequestPacket _last_keyex_request_packet = null;
        /// <summary>The last exception to occur during keyex.</summary>
        protected Exception _last_keyex_exception = null;

        /// <summary>The last key exchange init time.</summary>
        public DateTime LastKeyexInitTime
        {
            get { return _last_keyex_init; }
        }

        public TimeSpan SinceLastKeyexInit
        {
            get { return (DateTime.UtcNow - _last_keyex_init); }
        }

        /// <summary>The last key exchange exception that occured.</summary>
        public Exception LastKeyexException
        {
            get { return _last_keyex_exception; }
        }

        /// <summary>Backing for LastReceiveTime.</summary>
        protected DateTime _last_receive_time = DateTime.MinValue;

        /// <summary>The last time we sent a packet to the SG.</summary>
        public DateTime LastReceiveTime
        {
            get { return _last_receive_time; }
        }

        /// <summary>Client side receive timeout.</summary>
        protected readonly TimeSpan ConnectionReceiveTimeout = new TimeSpan(0, 2, 0);

        /// <summary>Client side heartbeat timer.</summary>
        protected readonly TimeSpan XbToSgPulseTimeout = new TimeSpan(0, 0, 20);

        /// <summary>Backing for LastChangeUsersReq.</summary>
        protected DateTime _last_change_users_req = DateTime.MinValue;
        /// <summary>The last time a change users request packet was actually sent.</summary>
        protected DateTime _last_change_users_req_sent = DateTime.MinValue;
        /// <summary>Backing for LastChangeUsersRep.</summary>
        protected DateTime _last_change_users_rep = DateTime.MinValue;
        /// <summary>The change users packet that was last sent.</summary>
        protected SecMsgChangeUsersReq _last_change_users_req_packet = null;
        /// <summary>Change Users Request timeout.</summary>
        protected readonly TimeSpan ChangeUsersRequestTimeout = new TimeSpan(0, 0, 2);

        /// <summary>The last time that we sent a change users secmsg.</summary>
        public DateTime LastChangeUsersReq
        {
            get { return _last_change_users_req; }
        }

        /// <summary>The last time that we received a change users secmsg reply.</summary>
        public DateTime LastChangeUsersRep
        {
            get { return _last_change_users_rep; }
        }

        /// <summary>
        /// True if a change users message is outstanding; false if not.
        /// </summary>
        public bool ChangeUsersPending
        {
            get { return (_last_change_users_req > _last_change_users_rep); }
        }

        /// <summary>The qos packet that was last sent.</summary>
        protected SecMsgQosInit _last_qos_init_packet = null;

        protected long _last_qos_init_time = 0;
        protected long _last_qos_resp_time1 = 0;
        protected long _last_qos_resp_time2 = 0;

        /// <summary>
        /// True if a QoS is outstanding; false if not.
        /// </summary>
        public bool QoSPending
        {
            get { return (_last_qos_init_time != 0 && (_last_qos_resp_time1 == 0 || _last_qos_resp_time2 == 0)); }
        }

        #endregion

        #region Challenge Data

        /// <summary>True if there is a challenge; false otherwise.</summary>
        public bool HasCurrentChallenge { get { return CurrentChallengePacket != null; } }

        /// <summary>The current async challenge that we should be executing.</summary>
        public SecMsgSgToXbChal CurrentChallengePacket { get; protected set; }

        /// <summary>The last time we received the current challenge.</summary>
        public DateTime CurrentChallengeLastReceived { get; protected set; }

        /// <summary>The number of times we have received the current challenge.</summary>
        public int CurrentChallengeReceiveCount { get; protected set; }

        #endregion

        #region Connection Data

        /// <summary>
        /// Storage for most of the connection information, holdover from SGClient and AuthClientBase.
        /// Would like to replace this.  Backing for Context.
        /// </summary>
        protected AuthContext _authcontext;

        /// <summary>
        /// The authorization information that allows us to navigate the gauntlet of signing in.
        /// </summary>
        public AuthContext Context
        {
            get { return _authcontext; }
            set
            {
                if (_state != ConnectionState.Disconnected)
                {
                    throw new InvalidOperationException("Can only change the context while disconnected.");
                }
                _authcontext = value;
            }
        }

        /// <summary>
        /// The machine puid being used in the authdata.
        /// </summary>
        public ulong MachinePuid
        {
            get
            {
                if (_authcontext != null && _authcontext.Authdata != null)
                {
                    return _authcontext.Authdata.XboxID;
                }

                return 0;
            }
        }

        /// <summary>Backing for Transport.</summary>
        protected XspUdp _transport;

        /// <summary>
        /// Transport to the SG.
        /// </summary>
        public XspUdp Transport
        {
            get { return _transport; }
            set
            {
                if (_state != ConnectionState.Disconnected)
                {
                    throw new InvalidOperationException("Can only change the transport while disconnected.");
                }
                _transport = value;
                SetupPacketReceive();
            }
        }

        /// <summary>Contains what we need to communicate with the SG.</summary>
        protected XspSession _session;

        /// <summary>The session used for communicating with the SG.</summary>
        public XspSession Session { get { return _session; } }

        /// <summary>
        /// The SPI that we generated to receive on before key-exchange is complete.  Used by Connect to XspUdp.Close on a failed attempt
        /// before _session is created.
        /// </summary>
        private uint _pre_keyex_recv_spi = 0;

        #endregion

        #region Fields/Properties - Control

        /// <summary>When connecting to the SG, should we use a real ticket from the XKDC?</summary>
        public bool UseRealXKDC = false;

        /// <summary>If using real XKDC, should we use the provided IP to connect to the SG?</summary>
        public bool UseSGIPFromKDC = false;

        /// <summary>Use connection services when logging in, should be used when at least 1 user is present.</summary>
        public bool UseConnectionServices = true;

        /// <summary>Backing for HandleSecMsgs.</summary>
        private bool _HandleSecMsgs = true;

        /// <summary>If true, the SGConnection will handle SecMsgs instead of passing them to the user.</summary>
        public bool HandleSecMsgs
        {
            get { return _HandleSecMsgs; }
            set { _HandleSecMsgs = value; }
        }

        /// <summary>Delegate for the user handling sec msgs.</summary>
        public delegate bool UserSecMsgHandlerDelegate (int type, XspBuffer packet);

        /// <summary>When a function is supplied, secmsgs will be passed to it for the user to handle.</summary>
        public UserSecMsgHandlerDelegate UserSecMsgHandler;

        /// <summary>The endpoint of the SG to connect to.</summary>
        public IPEndPoint RemoteEndpoint;

        /// <summary>The amount of time to wait for a key exchange response, in milliseconds.</summary>
        public int KeyExchangeTimeoutInMs = 5000;

        /// <summary>The amount of time to wait for any data packet when receiving.</summary>
        public int ReceiveTimeoutInMs = 5000;

        /// <summary>The minimum amount of time between key exchange retries.</summary>
        public TimeSpan KeyExchangeMinRetryTime = new TimeSpan(0, 0, 1);

        #endregion

        #region Connect

        #region Shared Connect Workers

        /// <summary>
        /// Does all of the setup required to be ready to send a key-exchange packet to the SG.
        /// It may block for a time if using the real XKDC, as there is no asynchronous connect to it.
        /// </summary>
        protected void PreConnect (out KeyExchangeRequestPacket KeyexRequest, out XspBuffer buffer)
        {
            Debug.Assert(_authcontext != null);
            Debug.Assert(_transport != null);

            if (_state != ConnectionState.Disconnected)
            {
                throw new InvalidOperationException("Must be in ConnectionState.Disconnected in order to connect.");
            }

            // make sure we can sign in, setting defaults if we have to
            EnsureDefaults();

            // if we try to key ex less than 1 second later, we will fail
            if (DateTime.UtcNow.Subtract(_last_keyex_init) < KeyExchangeMinRetryTime && _last_keyex_mpuid == MachinePuid)
            {
                throw new SGConnectionException("Cannot connect with the same machine puid more than once per second.");
            }

            // Sign in to the XKDC automagically
            if (!_authcontext.IsSignedInXkdc)
            {
                if (UseRealXKDC)
                {
                    XkdcClient xkdc = new XkdcClient(_authcontext);
                    xkdc.SignInXkdc();
                }
                else
                {
                    SgClient.FakeSignInXkdc(_authcontext);
                }
            }

            // Construct the request packet
            _pre_keyex_recv_spi = 0;
            KeyexRequest = new KeyExchangeRequestPacket();

            // see if we can use the Spi that was generated, don't want to step on another connection
            for (int i = 0; i < 10; ++i)
            {
                if (_transport.CheckSpiAvailability(KeyexRequest.keyexInit.SpiInit))
                {
                    // save the spi for later
                    _pre_keyex_recv_spi = KeyexRequest.keyexInit.SpiInit;
                    break;
                }
                else
                {
                    KeyexRequest.keyexInit.SpiInit = AuthUtils.GetNewSpi();
                }
            }

            // we tried 10 times to generate a spi, time to bail
            if (_pre_keyex_recv_spi == 0)
            {
                throw new SGConnectionException("Unable to find an unused Spi after 10 attempts.");
            }

            // Set Connection Services if necessary
            if (UseConnectionServices)
            {
                // If we're logging in with at least 1 user (versus a machine-only login), then we should
                // request connection services (CS).  This is required for the data pulses (such as
                // presence uses).
                KeyexRequest.keyexInit.wFlags = KeyExchangeInit.XSIF_CONNECTION_SERVICE;
            }

            // Use SG IP from XKDC?    
            if (UseRealXKDC && UseSGIPFromKDC)
            {
                RemoteEndpoint = _authcontext.GetSGSiteIP();
            }
            // Overridden ip address from the site info?
            else if (_authcontext.Site.siteIp != null)
            {
                RemoteEndpoint = _authcontext.Site.siteIp;
            }
            Debug.Assert(RemoteEndpoint != null);

            // Build AP            
            // This must be done for every key exchange packet that is sent, or else the SG logs 
            // event #50052, EVENT_SG_REPLAYED_KERBEROS_AUTHENTICATOR.
            KeyexRequest.keyexAPReq.Data = KeyexRequest.BuildAP(_authcontext);

            // Send
            buffer = (XspBuffer)KeyexRequest;
        }

        /// <summary>
        /// After the send/receive, this handles the processing to be able to communicate with the SG.
        /// </summary>
        protected void PostConnect (KeyExchangeRequestPacket KeyexRequest, XspBuffer response)
        {
            Debug.Assert(response.DecodeSpi() == 0);
            Debug.Assert(response.DecodeSpiFromKeyExPacket() == KeyexRequest.keyexInit.SpiInit);

            // it would be bad if we got non-keyex packets here
            // it could happen if we used the same SPI as another connection
            ushort type = response.GetUInt16(4);
            if (((int)type) != KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP)
            {
                throw new SGException("Received a non-keyex packet while attempting to connect.");
            }

            // Process it
            KeyExchangeResponsePacket KeyexResult = new KeyExchangeResponsePacket(KeyexRequest.SPI);
            KeyexResult.ReadBytes(response.RawBuffer, (int)response.RawBufferLength);

            // now that we have read the buffer into KeyexResult, we are done with it
            XspBufferManager.Free(response);

            // Check the nonces against each other, could we possibly have sent two key-exchanges with the same SPI?
            byte[] reqnonce = KeyexRequest.keyexInit.NonceInit;
            byte[] respnonce = KeyexResult.keyexResp.NonceInit;

            Debug.Assert(reqnonce.Length == respnonce.Length);
            for (int i = 0; i < reqnonce.Length; ++i)
            {
                if (reqnonce[i] != respnonce[i])
                {
                    throw new SGException("Nonce mismatch in keyex response, Request nonce={0}, Response nonce={1}",
                        Hexer.tohex(reqnonce), Hexer.tohex(respnonce));
                }
            }

            // TODO: In order to write 100% good NAT detection tests, we will have to be able to get at the
            //       encrypted portion of the key exchange response
            // KeyexResult.keyexResp.Decrypt(authContext.SecKeys);

            // TODO: At this point we might want to decrypt the challenge and kick off a callback
            //       maybe the callback function could be a member of this class, also a parameter override
            // if (KeyexResult.keyexChal != null)
            //     KeyexResult.keyexChal.Decrypt(authContext.SecKeys);

            // the money line(s)
            _authcontext.SecKeys = new SecReg(true, KeyexResult, _authcontext.GetSessionKey());
            _session = new XspSession(_authcontext.SecKeys);

            // we are now connected
            _state = ConnectionState.Connected;

            // Send heartbeat back to acknowledge
            Send(SecMsgDataPulse);
        }

        #endregion

        /// <summary>
        /// Connects to the SG, doing whatever is needed to complete the connection.
        /// </summary>
        public void Connect ()
        {
            // first we kick off the key exchange
            ConnectAsync();

            // then we wait for it
            EndConnect();
        }

        /// <summary>
        /// Connects to the SG asynchronously, doing whatever is needed to complete the connection.
        /// ProcessReceiveQueue must be called at some point in order to transition to a connected state.
        /// </summary>
        public void ConnectAsync ()
        {
            KeyExchangeRequestPacket KeyexRequest;
            XspBuffer buffer;

            // Construct key-ex packet, send it, free the buffer
            PreConnect(out KeyexRequest, out buffer);

            Send(buffer);

            // save keyex info for later
            _last_keyex_init = _last_send_time;
            _last_keyex_mpuid = MachinePuid;
            _last_keyex_request_packet = KeyexRequest;
            _last_keyex_exception = null;
            _state = ConnectionState.ConnectWait;

            // start listening
            _transport.AttachForSpi(KeyexRequest.keyexInit.SpiInit, ReceiveCallback);

            // free the send buffer
            XspBufferManager.Free(buffer);
        }

        /// <summary>
        /// Waits for the successful completion of a connection that was begun with ConnectAsync.
        /// </summary>
        public void EndConnect ()
        {
            try
            {
                while (true)
                {
                    // sleep for a small amount of time
                    Thread.Sleep(10);

                    // process queue if we see anything on it
                    if (_receive_queue_head != null)
                    {
                        ProcessReceiveQueue();
                    }

                    // yay!
                    if (_state == ConnectionState.Connected) { return; }

                    // something happened, not sure what
                    if (_state != ConnectionState.ConnectWait)
                    {
                        throw new SGConnectionException("A problem occured while trying to connect.",
                            _last_keyex_exception);
                    }

                    // check for a timeout
                    if (DateTime.UtcNow.Subtract(_last_keyex_init).TotalMilliseconds >= KeyExchangeTimeoutInMs)
                    {
                        _state = ConnectionState.Disconnected;
                        _last_keyex_request_packet = null;

                        Global.RO.Debug("Keyex timeout: qwXboxID: " + MachinePuid.ToString("X8"));
                        throw new TimeoutException(String.Format("{0} -> {1}/{2} timed out in {3}ms",
                            _transport.LocalEndpoint, _authcontext.Site.serverName, RemoteEndpoint, KeyExchangeTimeoutInMs));
                    }
                }
            }
            catch
            {
                // after a successful PreConnect, we can assume that this value is correct
                // plus it doesn't hurt to call this on 0 (or any value that isn't there)
                _transport.Close(_pre_keyex_recv_spi);
                throw;
            }
        }

        #endregion

        #region Disconnect

        /// <summary>
        /// Disconnects from the SG.
        /// Closes the transport layer down, which drops any waiting packets and returns nulls to any waiting receives.
        /// </summary>
        public void Disconnect ()
        {
            if (_state == ConnectionState.Connected)
            {
                Send(SecMsgDelete);
            }

            SetDisconnected();
        }

        /// <summary>
        /// Sets us to the disconnected state, without sending a delete message.
        /// </summary>
        public void SetDisconnected ()
        {
            _state = ConnectionState.Disconnected;
            _transport.Close(_pre_keyex_recv_spi);
        }

        /// <summary>
        /// Removes any cached ticket data that may be held by the connection.
        /// </summary>
        public void ClearTicketCache ()
        {
            _authcontext.ClearXkdc();
            _authcontext.ClearAskdc();
            _authcontext.ClearXmacs();
        }

        #endregion

        #region Helpers

        /// <summary>
        /// This function should make sure that Connect has what it needs to be able to succeed.
        /// </summary>
        protected void EnsureDefaults ()
        {
            if (_authcontext.Site == null)
            {
                _authcontext.Site = SiteInfoManager.GetDefaultSgSite();
            }

            if (RemoteEndpoint == null)
            {
                RemoteEndpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.sgsvc);
            }
        }

        /// <summary>Sets up the default receive for handling secmsgs.</summary>
        private void SetupPacketReceive ()
        {
            if (_transport != null && _session != null)
            {
                if (_state != ConnectionState.Disconnected)
                {
                    _transport.AttachForSpi(_session.ReceiveSPI, ReceiveCallback);
                }
                else
                {
                    _transport.Close(_session.ReceiveSPI);
                }
            }
        }

        /// <summary>Removes all data packets from the queues.</summary>
        public void FlushDataPackets ()
        {
            lock (_port_mapping)
            {
                foreach (KeyValuePair<uint, PortMapping> kvp in _port_mapping)
                {
                    XspBuffer buffer = kvp.Value.Head;

                    while (buffer != null)
                    {
                        XspBuffer temp = buffer;
                        buffer = buffer.Next;
                        XspBufferManager.Free(temp);
                    }
                }

                _port_mapping.Clear();
            }
        }

        #endregion

        #region Send

        #region Send SecMsgs

        /// <summary>
        /// Sends the SecMsg to the SG.
        /// </summary>
        /// <param name="secMsg">The SecMsg to send.</param>
        public void Send (SecMsgHeader secMsg)
        {
            if (_session == null)
            {
                throw new SGConnectionException("Cannot send without a session.");
            }

            XspBuffer buffer = _session.EncodeSecMsg(secMsg);
            Send(buffer);
            XspBufferManager.Free(buffer);
        }

        /// <summary>
        /// Sends a simple heartbeat to the SG.
        /// </summary>
        /// <param name="onlyIfNeeded">Only sends if needed based on the last send time.</param>
        public void SendHeartbeat (bool onlyIfNeeded)
        {
            if (_session == null)
            {
                throw new SGConnectionException("Cannot send without a session.");
            }

            if (!onlyIfNeeded || ((DateTime.UtcNow - _last_send_time) > XbToSgPulseTimeout))
            {
                XspBuffer buffer = _session.EncodeSecMsg(SecMsgPulse, (uint)(SecMsgPulse.Length));
                Send(buffer);
                XspBufferManager.Free(buffer);
            }
        }

        #region Change Users SecMsg

        /// <summary>
        /// Sends a change users sec msg based on the current authdata.
        /// </summary>
        public void SendChangeUsers ()
        {
            if (_authcontext == null)
            {
                throw new SGConnectionException("Cannot send without any authdata.");
            }

            if (_last_keyex_request_packet == null)
            {
                throw new SGConnectionException("Cannot send without a key exchange history.");
            }

            // create new ticket
            SgClient.BuildFakeTicket(_authcontext, _authcontext.Authdata, _authcontext.Site.serverName,
                _authcontext.Site.siteName, _authcontext.Site.siteKey);

            // create secmsg
            if (_last_change_users_req_packet == null)
            {
                _last_change_users_req_packet = new SecMsgChangeUsersReq();
            }

            // fill out sec msg
            DateTime dt = DateTime.UtcNow;
            _last_change_users_req_packet.Time = dt.Ticks;
            _last_change_users_req_packet.UserPerm = (uint)(KeyExchangeInit.DefaultUserPermutation);
            _last_change_users_req_packet.APReqData = _last_keyex_request_packet.BuildAP(_authcontext);

            Send(_last_change_users_req_packet);

            // hold on this until after we send successfully
            _last_change_users_req = dt;
            _last_change_users_req_sent = dt;
        }

        /// <summary>
        /// If it has been too long since we sent a change users request, we will send it again.
        /// </summary>
        public void ProdChangeUsers ()
        {
            if (ChangeUsersPending && ((DateTime.UtcNow - _last_change_users_req_sent) > ChangeUsersRequestTimeout))
            {
                if (_last_change_users_req_packet == null)
                {
                    throw new SGConnectionException("Cannot prod without first sending a ChangeUsersReq.");
                }

                Send(_last_change_users_req_packet);
                _last_change_users_req_sent = DateTime.UtcNow;
            }
        }

        #endregion

        #region QoS SecMsg

        /// <summary>
        /// Sends the standard QoS packet pair.
        /// </summary>
        public void SendQoS ()
        {
            // create secmsg
            if (_last_qos_init_packet == null)
            {
                _last_qos_init_packet = new SecMsgQosInit();
            }

            // fill out sec msg
            _last_qos_init_packet.Nonce = AuthUtils.GetNewNonce();
            _last_qos_init_packet.QosIdx = (ushort)RandomEx.GlobalRandGen.Next();
            _last_qos_init_packet.PktIdx = 0;
            _last_qos_init_packet.Flags = SecMsgHeader.QPF_EMPTY_FLAGS;

            // send the first packet
            _last_qos_init_time = Timing.QueryPerformanceCounter();
            _last_qos_resp_time1 = 0;
            _last_qos_resp_time2 = 0;
            Send(_last_qos_init_packet);

            // update for the second packet and send it also
            _last_qos_init_packet.Flags = SecMsgHeader.QPF_PAIR_TWO;
            Send(_last_qos_init_packet);
        }

        #endregion

        #endregion

        /// <summary>
        /// Sends the XspBuffer to the SG.
        /// </summary>
        /// <param name="secMsg">The XspBuffer to send.</param>
        public void Send (XspBuffer buffer)
        {
            _transport.Send(buffer, RemoteEndpoint);
            _last_send_time = DateTime.UtcNow;
        }

        #endregion

        #region Receive

        /// <summary>The head of the queue of received packets.</summary>
        private XspBuffer _receive_queue_head = null;
        /// <summary>The tail of the queue of received packets.</summary>
        private XspBuffer _receive_queue_tail = null;
        /// <summary>The time that the queue head was received.</summary>
        private DateTime _receive_queue_first;
        /// <summary>The time that the queue tail was received.</summary>
        private DateTime _receive_queue_last;
        /// <summary>The lock used to protect access to the receive queue.</summary>
        private readonly object _receive_queue_lock = new object();
        /// <summary>The number of connection resets since the last keyex packet was received.</summary>
        private int _receive_connection_resets = 0;

        /// <summary>The port mapping information.</summary>
        private class PortMapping
        {
            public XspBuffer Head;
            public XspBuffer Tail;
        }

        /// <summary>Incoming packet store with separate lists for each port.</summary>
        private Dictionary<uint, PortMapping> _port_mapping = new Dictionary<uint, PortMapping>();

        /// <summary>
        /// Receives packets as they are pulled from the socket.  This is run on the polling thread,
        /// so it needs to be fast.
        /// </summary>
        /// <param name="packet">The packet that was received.</param>
        /// <param name="connResets">
        /// The number of connection resets since the last keyex packet was received.
        /// Only valid for keyex packets.
        /// </param>
        private void ReceiveCallback (XspBuffer packet, int connResets)
        {
            try
            {
                // just to make sure
                packet.Next = null;

                // check if its a keyex packet and save connResets
                if (packet.DecodeSpi() == 0)
                {
                    _receive_connection_resets = connResets;
                }

                // get current time outside of lock
                DateTime temp_time = DateTime.UtcNow;

                // we don't even care if these packets are for us, we just want to put them in our queue
                lock (_receive_queue_lock)
                {
                    // means the queue is empty
                    if (_receive_queue_head == null)
                    {
                        _receive_queue_head = _receive_queue_tail = packet;
                        _receive_queue_first = _receive_queue_last = temp_time;
                    }
                    else
                    {
                        _receive_queue_tail.Next = packet;
                        _receive_queue_tail = packet;
                        _receive_queue_last = temp_time;
                    }
                }
            }
            catch (Exception e)
            {
                Global.RO.Error("An exception occured in SGConnection.ReceiveCallback:\n" + e.ToString());
            }
        }

        /// <summary>
        /// Processes the queue of packets that we have received.
        /// Must be called regularly in order for the connection to work.
        /// </summary>
        public void ProcessReceiveQueue ()
        {
            XspBuffer queue = null;
            DateTime head_time, tail_time;

            // grab the whole packet queue
            lock (_receive_queue_lock)
            {
                queue = _receive_queue_head;
                _receive_queue_head = _receive_queue_tail = null;
                head_time = _receive_queue_first;
                tail_time = _receive_queue_last;
            }

            // process queue
            try
            {
                // empty queue
                if (queue == null) return;

                while (queue != null)
                {
                    bool packet_good = false;

                    // pull off head and advance
                    XspBuffer cursor = queue;
                    queue = queue.Next;
                    cursor.Next = null;

                    // is the packet for us?
                    if (_session != null && _session.Decode(cursor, true))
                    {
                        // gives sec msgs to our internal handler
                        if (_HandleSecMsgs && cursor.XspType == XspHeader.XSP_TYPE_SEC)
                        {
                            if (HandleSecMsg(cursor))
                            {
                                XspBufferManager.Free(cursor);
                                goto our_packet_handled;
                            }
                        }

                        uint port = MapPortForIncoming(cursor.XspType, cursor.DestPort);
                        PortMapping pm = null;

                        lock (_port_mapping)
                        {
                            if (_port_mapping.TryGetValue(port, out pm))
                            {
                                Debug.Assert(pm != null, "PortMapping should not be null if it is in the Dictionary");
                                if (pm.Head == null)
                                {
                                    pm.Head = cursor;
                                    pm.Tail = cursor;
                                }
                                else
                                {
                                    pm.Tail.Next = cursor;
                                    pm.Tail = cursor;
                                }
                            }
                            else
                            {
                                pm = new PortMapping();
                                pm.Head = cursor;
                                pm.Tail = cursor;
                                _port_mapping.Add(port, pm);
                            }
                        }

                    our_packet_handled:
                        packet_good = true;
                    }
                    else
                    {
                        // to make sure IsKeyExchangeResponse works
                        if (_session == null)
                        {
                            cursor.DecodeSpiAndFlags();
                        }

                        // is keyex packet or not for us
                        if (cursor.IsKeyExchangeResponse)
                        {
                            // we are expecting a packet and this one is it
                            if (_state == ConnectionState.ConnectWait && cursor.DecodeSpiFromKeyExPacket() == _pre_keyex_recv_spi)
                            {
                                try
                                {
                                    PostConnect(_last_keyex_request_packet, cursor);

                                    // clean up
                                    // don't clean up, as we need some of this data later
                                    // it might be better to save a smaller subset of the data though
                                    //_last_keyex_request_packet = null;

                                    packet_good = true;
                                }
                                catch (Exception e)
                                {
                                    _state = ConnectionState.Disconnected;
                                    _transport.Close(_pre_keyex_recv_spi);
                                    _last_keyex_exception = e;
                                }
                            }
                            else
                            {
                                // @@@TODO: RECORD THIS AND DISPLAY IT SOMEWHERE
                                // Or send it to the junk pile, or both
                            }
                        }
                        else
                        {
                            // @@@TODO: RECORD THIS AND DISPLAY IT SOMEWHERE
                            // Or send it to the junk pile, or both
                        }
                    }

                    // record time
                    if (packet_good)
                    {
                        if (queue == null)
                        {
                            // last packet is good, use tail time
                            _last_receive_time = tail_time;
                        }
                        else
                        {
                            // all packets were received at head time or after
                            _last_receive_time = head_time;
                        }
                    }
                }
            }
            catch
            {
                // requeue the remaining packets, hopefully this never happens
                if (queue != null)
                {
                    // find our tail
                    XspBuffer queue_tail = queue;
                    while (queue_tail.Next != null)
                    {
                        queue_tail = queue_tail.Next;
                    }

                    lock (_receive_queue_lock)
                    {
                        if (_receive_queue_head == null)
                        {
                            _receive_queue_head = queue;
                            _receive_queue_tail = queue_tail;
                            _receive_queue_first = head_time;
                            _receive_queue_last = tail_time;
                        }
                        else
                        {
                            queue_tail.Next = _receive_queue_head;
                            _receive_queue_head = queue;
                            _receive_queue_first = head_time;
                        }
                    }
                }

                throw;
            }
            finally
            {
                // check for a connection timeout based on receive time
                // make sure we have at least received something before this
                if (DateTime.MinValue != _last_receive_time && 
                    DateTime.UtcNow.Subtract(_last_receive_time) >= ConnectionReceiveTimeout)
                {
                    SetDisconnected();
                }
            }
        }

        /// <summary>
        /// Gets the port mapping for an incoming connection.
        /// </summary>
        /// <param name="xspType">The XSP type of the packet.</param>
        /// <param name="clientPort">The client side port.</param>
        /// <returns>The mapping for a XSP type/port.</returns>
        public static uint MapPortForIncoming (uint xspType, uint clientPort)
        {
            uint type = (xspType < XspHeader.XSP_TYPE_UDP_0 ? XspHeader.XSP_TYPE_TCP_0 : XspHeader.XSP_TYPE_UDP_0);
            return (xspType == XspHeader.XSP_TYPE_SEC ? 0 : ((type << 16) | (clientPort & 0xFFFF)));
        }

        /// <summary>
        /// Gets the incoming packets that are queued up for a given port.
        /// </summary>
        /// <param name="xspType">The XSP type of the packet.</param>
        /// <param name="clientPort">The client side port.</param>
        /// <returns>The head of a buffer list of packets for that port.</returns>
        public XspBuffer GetPacketsOnPort (uint xspType, uint clientPort)
        {
            return GetPacketsOnPort(MapPortForIncoming(xspType, clientPort));
        }

        /// <summary>
        /// Gets the incoming packets that are queued up for a given port.
        /// </summary>
        /// <param name="mappedPort">The mapped port.</param>
        /// <returns>The head of a buffer list of packets for that port.</returns>
        public XspBuffer GetPacketsOnPort (uint mappedPort)
        {
            PortMapping pm = null;
            XspBuffer ans = null;

            lock (_port_mapping)
            {
                if (_port_mapping.TryGetValue(mappedPort, out pm))
                {
                    Debug.Assert(pm != null, "PortMapping should not be null if it is in the Dictionary");
                    ans = pm.Head;
                    pm.Head = null;
                    pm.Tail = null;
                }
            }

            return ans;
        }

        /// <summary>
        /// Gets the first incoming packet that is queued up for a given port.
        /// </summary>
        /// <param name="mappedPort">The mapped port.</param>
        /// <returns>The first packet that is queued for that port.</returns>
        public XspBuffer GetPacketOnPort (uint mappedPort)
        {
            PortMapping pm = null;
            XspBuffer ans = null;

            lock (_port_mapping)
            {
                if (_port_mapping.TryGetValue(mappedPort, out pm))
                {
                    Debug.Assert(pm != null, "PortMapping should not be null if it is in the Dictionary");

                    if (pm.Head != null)
                    {
                        ans = pm.Head;

                        if (pm.Head == pm.Tail)
                        {
                            pm.Head = null;
                            pm.Tail = null;
                        }
                        else
                        {
                            pm.Head = pm.Head.Next;
                        }

                        // break any chain that was present
                        ans.Next = null;
                    }
                }
            }

            return ans;
        }

        /// <summary>
        /// Takes the appropriate actions for SecMsgs.  Should do the same thing regardless of the value of HandleSecMsgs.
        /// </summary>
        /// <returns>True if the SecMsg was handled; false if not.</returns>
        private bool HandleSecMsg (XspBuffer buffer)
        {
            int secMsgType = (int)(buffer.GetUInt16(4));

            if (UserSecMsgHandler != null && UserSecMsgHandler(secMsgType, buffer))
            {
                // the user handled the secmsg
                return true;
            }

            switch (secMsgType)
            {
                case SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP:
                    if (ChangeUsersPending)
                    {
                        SecMsgChangeUsersRep cup = (SecMsgChangeUsersRep)SecMsgHeader.CreatePacket(buffer.RawBuffer, 
                            4, (int)(buffer.RawBufferLength - 4), SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP);
                        DateTime time = new DateTime(cup.Time);

                        // time in packet matches time of last request
                        if (time == _last_change_users_req)
                        {
                            _last_change_users_rep = time;
                        }
                    }
                    break;

                case SecMsgHeader.SECMSG_TYPE_PULSE:
                    // this is simply a keep alive, timer will be updated in ProcessReceiveQueue
                    break;

                case SecMsgHeader.SECMSG_TYPE_DELETE:
                    // we got kicked!
                    SetDisconnected();
                    break;

                case SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP:
                    if (_last_qos_init_packet != null)
                    {
                        SecMsgQosResp qr = (SecMsgQosResp)SecMsgHeader.CreatePacket(buffer.RawBuffer,
                            4, (int)(buffer.RawBufferLength - 4), SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP);

                        if (_last_qos_init_packet.QosIdx == qr.QosIdx &&
                            _last_qos_init_packet.PktIdx == qr.PktIdx &&
                            System.Linq.Enumerable.SequenceEqual(_last_qos_init_packet.Nonce, qr.Nonce))
                        {
                            // good qos response
                            if ((qr.Flags & SecMsgHeader.QPF_PAIR_TWO) == SecMsgHeader.QPF_PAIR_TWO)
                            {
                                _last_qos_resp_time2 = Timing.QueryPerformanceCounter();
                            }
                            else
                            {
                                _last_qos_resp_time1 = Timing.QueryPerformanceCounter();
                            }
                        }
                    }
                    break;

                case SecMsgHeader.SECMSG_TYPE_SGTOXB_PULSE_2:
                    // will contain qval data, would need to save it out to a list
                    // for now we need to just discard them
                    break;

                case SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD:
                case SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD2:
                    // will contain some binary data, would need to save the messages out to a list
                    return false;

                case SecMsgHeader.SECMSG_TYPE_SGTOXB_NATDET_REP:
                    // no body, would need to save last time and source of the packet
                    return false;

                case SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL:
                    {
                        SecMsgSgToXbChal chal = (SecMsgSgToXbChal)SecMsgHeader.CreatePacket(buffer.RawBuffer,
                            4, (int)(buffer.RawBufferLength - 4), SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL);

                        if (CurrentChallengePacket == null || CurrentChallengePacket.ChallengeNonce != chal.ChallengeNonce)
                        {
                            // new challenge
                            CurrentChallengeReceiveCount = 1;
                        }
                        else
                        {
                            ++CurrentChallengeReceiveCount;
                        }

                        // can always update these
                        CurrentChallengePacket = chal;
                        CurrentChallengeLastReceived = DateTime.UtcNow;

                        // send an ack
                        SecMsgXbToSgChalAck ack = new SecMsgXbToSgChalAck() { ChallengeNonce = chal.ChallengeNonce };
                        Send(ack);
                    }
                    break;

                case SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK:
                    // clear out the current challenge, as the server has confirmed receiving it
                    {
                        SecMsgSgToXbChalRespAck ack = (SecMsgSgToXbChalRespAck)SecMsgHeader.CreatePacket(buffer.RawBuffer,
                            4, (int)(buffer.RawBufferLength - 4), SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK);

                        if (CurrentChallengePacket != null && CurrentChallengePacket.ChallengeNonce == ack.ChallengeNonce)
                        {
                            CurrentChallengePacket = null;
                            CurrentChallengeLastReceived = DateTime.MinValue;
                            CurrentChallengeReceiveCount = 0;
                        }
                    }
                    break;

                default:
                    return false;
            }

            return true;
        }

        #endregion

        #region UserData

        /// <summary>Backing for *UserData.</summary>
        private Dictionary<string, object> _userdata = new Dictionary<string,object>();

        /// <summary>
        /// Sets a user data value for the connection.
        /// </summary>
        /// <param name="index">The name of the user data object.</param>
        /// <param name="value">The user data object.</param>
        public void SetUserData (string index, object value)
        {
            lock (_userdata)
            {
                if (_userdata.ContainsKey(index))
                {
                    _userdata[index] = value;
                }
                else
                {
                    _userdata.Add(index, value);
                }
            }
        }

        /// <summary>
        /// Gets a user data value for the connection.
        /// </summary>
        /// <param name="index">The name of the user data object.</param>
        /// <returns>The user data object.</returns>
        public object GetUserData (string index)
        {
            lock (_userdata)
            {
                object ans;
                _userdata.TryGetValue(index, out ans);
                return ans;
            }
        }

        #endregion
    }

    /// <summary>
    /// An exception generated by SGConnection.
    /// </summary>
    public class SGConnectionException : Exception
    {
        public SGConnectionException (string message) : base(message) { }
        public SGConnectionException (string message, Exception exc) : base(message, exc) { }
    }
}
