using System;
using System.Collections.Generic;
using System.Diagnostics;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Auth
{

/// <summary>
/// Generates TCP header data for use when communicating through the SG.
/// A single instance should be used for a single connection, then discarded.
/// </summary>
public class TcpForSG
{
    #region Local State

    /// <summary>The local sequence number.</summary>
    protected uint _localSeq = 0;

    /// <summary>The local ack number.</summary>
    protected uint _localAck = 0;

    /// <summary>Backing for State.</summary>
    protected ConnectionState _state = ConnectionState.Closed;

    /// <summary>The connection state.</summary>
    public ConnectionState State
    {
        get { return _state; }
    }

    /// <summary>The local window size.</summary>
    protected ushort _localWindow = DefaultWindowSize;

    /// <summary>True if we have received a FIN, false if not.</summary>
    protected bool _receivedFin = false;

    /// <summary>The sequence number of the last byte on the receive stream.</summary>
    protected uint _localFinSeq = 0;

    #endregion

    #region Remote State

    /// <summary>Backing for RemoteMSS.</summary>
    protected int _remoteMSS = 1264;

    /// <summary>The MSS of the other side of the connection.</summary>
    public int RemoteMSS
    {
        get { return _remoteMSS; }
    }

    /// <summary>Backing for RemoteWindow.</summary>
    protected int _remoteWindow = 0;

    /// <summary>The current window size of the other side of the connection.</summary>
    public int RemoteWindow
    {
        get { return _remoteWindow; }
    }

    #endregion

    #region Types

    /// <summary>
    /// The connection state.
    /// </summary>
    public enum ConnectionState
    {
        SynSent,
        Established,
        //FinWait1,
        //FinWait2,
        //CloseWait,
        //Closing,
        //LastAck,
        //TimeWait,
        Closed
    }

    /// <summary>
    /// TCP flags for the header.
    /// </summary>
    [Flags]
    public enum TcpFlags : byte
    {
        Fin = 0x01,
        Syn = 0x02,
        Rst = 0x04,
        Psh = 0x08,
        Ack = 0x10,
        Urg = 0x20,
        Ece = 0x40,
        Cwr = 0x80
    }

    /// <summary>
    /// The result of an update.
    /// </summary>
    public enum UpdateResult
    {
        ConnectionClosed,
        SendHeader,
        Good,
        NonTcpPacket,
        BadHeaderSize,
        Duplicate,
    }

    #endregion

    #region Consts

    /// <summary>The default window size used by our side of the TCP connection.</summary>
    public const int DefaultWindowSize = 16432;

    /// <summary>The standard header options set the MSS to.</summary>
    public static readonly byte[] StandardSynHeaderOptions = new byte[] { 0x2, 0x4, 0x4, 0xF0 };

    #endregion

    #region Public Interface

    /// <summary>
    /// Creates a new TcpForSG object, which should be used for only one connection.
    /// </summary>
    public TcpForSG ()
    {
    }

    /// <summary>
    /// Creates the SYN header and sets the state of the connection.
    /// </summary>
    public XspTcpInfo CreateSyn (int headerOptionsSize)
    {
        _state = ConnectionState.SynSent;

        XspTcpInfo ans = new XspTcpInfo();

        ans._SeqNum = _localSeq = (uint)RandomEx.GlobalRandGen.Next();
        ans._AckNum = 0;
        ans._HdrLen = (byte)((((20 + headerOptionsSize) >> 2) << 4) & 0xFF);
        ans._Flags = (byte)TcpFlags.Syn;
        ans._Window = _localWindow;

        return ans;
    }

    /// <summary>
    /// Creates an ACK header for sending back to the remote server.
    /// </summary>
    public XspTcpInfo CreateAck (int headerOptionsSize)
    {
        bool ackFin = (_localAck == _localFinSeq) && _receivedFin;
        if (ackFin)
        {
            _state = ConnectionState.Closed;
        }

        XspTcpInfo ans = new XspTcpInfo();

        ans._SeqNum = _localSeq;
        ans._AckNum = (ackFin ? SafeAdd(_localFinSeq, 1) : _localAck);
        ans._HdrLen = (byte)((((20 + headerOptionsSize) >> 2) << 4) & 0xFF);
        ans._Flags = (byte)(ackFin ? TcpFlags.Fin | TcpFlags.Ack : TcpFlags.Ack);
        ans._Window = _localWindow;

        return ans;
    }

    #region Data In

    /// <summary>Send an ACK for every other packet.</summary>
    protected int _packetsSinceAck = 0;

    /// <summary>Container for inbound packet data.</summary>
    public class InboundPacket
    {
        public byte[] Data;
        public int Offset;
        public int Count;
        public uint Sequence;
    }

    /// <summary>List of inbound data segments.</summary>
    protected SortedList<uint, InboundPacket> _inQueue = new SortedList<uint, InboundPacket>();

    /// <summary>The index of the next data packet.</summary>
    protected int _currentReadIndex = 0;

    /// <summary>The sequence number of the next byte to be read.</summary>
    protected uint _currentReadSequence = 0;

    /// <summary>
    /// Receives external packets, storing them in our data buffer if needed.
    /// The caller no longer owns the XspBuffer, and should not free it.
    /// </summary>
    public UpdateResult ReceiveData (XspBuffer xspBuff)
    {
        return ReceiveData(xspBuff.TcpInfo, xspBuff.RawBuffer, XspBuffer.DATA_START_OFFSET, (int)xspBuff.DataBufferLength);
    }

    /// <summary>
    /// Receives external packets, storing them in our data buffer if needed.
    /// The caller no longer owns the XspBuffer, and should not free it.
    /// </summary>
    public UpdateResult ReceiveData (XspTcpInfo remote, byte[] buffer, int offset, int count)
    {
        // check for non-tcp packet, we should never get them, but we do
        if (remote == null)
        {
            return UpdateResult.NonTcpPacket;
        }

        TcpFlags rf = (TcpFlags)remote._Flags;

        switch (_state)
        {
            case ConnectionState.SynSent:
                {
                    // Check flags for SYN | ACK
                    // Ack for our Seq + 1
                    // and size needs to equal the header options
                    if (rf != (TcpFlags.Syn | TcpFlags.Ack) ||
                        remote._AckNum != SafeAdd(_localSeq, 1) ||
                        count != CalcHeaderOptionSize(remote))
                    {
                        _state = ConnectionState.Closed;
                        return UpdateResult.ConnectionClosed;
                    }

                    // we could read the options from the other side if we cared...

                    _localSeq = remote._AckNum;
                    _localAck = SafeAdd(remote._SeqNum, 1);
                    _currentReadSequence = _localAck;

                    _state = ConnectionState.Established;
                    return UpdateResult.SendHeader;
                }

            case ConnectionState.Established:
                {
                    // check for RST
                    if (FlagsContains(rf, TcpFlags.Rst))
                    {
                        _state = ConnectionState.Closed;
                        return UpdateResult.ConnectionClosed;
                    }

                    // check for bad header size
                    int headerSize = CalcHeaderOptionSize(remote);
                    if (count < (uint)headerSize)
                    {
                        return UpdateResult.BadHeaderSize;
                    }

                    uint endSeq = SafeAdd(remote._SeqNum, (uint)(count - headerSize));

                    // do we have data to save?
                    if (remote._SeqNum != endSeq)
                    {
                        // check for duplicate data
                        if (SafeGreaterThanOrEqual(_localAck, endSeq))
                        {
                            // old dup, discard
                            return UpdateResult.Duplicate;
                        }

                        // add data to queue and update ACK if necessary
                        InboundPacket nbound = new InboundPacket()
                        {
                            Data = buffer,
                            Offset = offset + headerSize,
                            Count = count - headerSize,
                            Sequence = remote._SeqNum
                        };
                        InboundPacket prevPack;
                        bool adjustAck = true;

                        if (_inQueue.TryGetValue(nbound.Sequence, out prevPack))
                        {
                            // check if the current packet has more data than the previous one
                            if (nbound.Count > prevPack.Count)
                            {
                                _inQueue[nbound.Sequence] = nbound;
                            }
                            else
                            {
                                // it had the same or less data, discard
                                adjustAck = false;
                            }
                        }
                        else
                        {
                            _inQueue.Add(nbound.Sequence, nbound);
                        }

                        // adjust local ack
                        if (adjustAck)
                        {
                            if (SafeGreaterThanOrEqual(_localAck, nbound.Sequence))
                            {
                                // If every packet before us has done this, then there is no way we have packets
                                // sitting in the queue before us that have not pushed ACK ahead
                                _localAck = endSeq;
                            }

                            // this packet brought the ack up to it, check for more after
                            if (_localAck == endSeq)
                            {
                                // increment packet ack counter
                                _packetsSinceAck += (FlagsContains(rf, TcpFlags.Psh) ? 2 : 1);

                                for (int i = _inQueue.IndexOfKey(nbound.Sequence) + 1; i < _inQueue.Count; ++i)
                                {
                                    InboundPacket temp = _inQueue.Values[i];
                                    if (!SafeGreaterThanOrEqual(_localAck, temp.Sequence))
                                    {
                                        break;
                                    }

                                    _localAck = SafeAdd(temp.Sequence, (uint)temp.Count);
                                    ++_packetsSinceAck;
                                }
                            }
                        }
                    }

                    // remove packets from outbound queue based on remote ack num
                    while (_outQueue.Count > 0)
                    {
                        OutboundPacket next = _outQueue.Peek();

                        if (SafeGreaterThanOrEqual(remote._AckNum, SafeAdd(next.Header._SeqNum, (uint)next.Data.Length)))
                        {
                            _outQueue.Dequeue();
                        }
                        else
                        {
                            break;
                        }
                    }

                    // fin flags shuts us down too
                    if (FlagsContains(rf, TcpFlags.Fin))
                    {
                        _localFinSeq = endSeq;
                        _receivedFin = true;
                        return UpdateResult.SendHeader;
                    }

                    // check for the need to send an ACK
                    if (_packetsSinceAck >= 2)
                    {
                        _packetsSinceAck = 0;
                        return UpdateResult.SendHeader;
                    }
                    else
                    {
                        return UpdateResult.Good;
                    }
                }

            case ConnectionState.Closed:
                return UpdateResult.ConnectionClosed;

            default:
                throw new TcpForSGConnectionException("Illegal connection state: " + _state);
        }
    }

    /// <summary>
    /// Reads data from the inbound queue.
    /// </summary>
    public int ReadData (byte[] buffer, int offset, int count)
    {
        try
        {
            int ans = 0;

            while (_currentReadIndex < _inQueue.Count)
            {
                InboundPacket current = _inQueue.Values[_currentReadIndex];

                if (current == null)
                {
                    ++_currentReadIndex;
                    continue;
                }

                // check for data being beyond our limit
                if (!SafeGreaterThanOrEqual(_currentReadSequence, current.Sequence))
                {
                    break;
                }

                uint endSeq = SafeAdd(current.Sequence, (uint)current.Count);
                if (SafeGreaterThanOrEqual(_currentReadSequence, endSeq))
                {
                    goto nextIndex;
                }

                // the read sequence should always be >= the current sequence
                uint seqOff = _currentReadSequence - current.Sequence;
                int len = Math.Min(current.Count - (int)seqOff, count);

                // copy the data
                Buffer.BlockCopy(current.Data, current.Offset + (int)seqOff, buffer, offset + ans, len);

                // update counters
                _currentReadSequence += (uint)len;
                count -= len;
                ans += len;

                if (count == 0)
                {
                    return ans;
                }

            nextIndex:
                _inQueue[current.Sequence] = null;
                ++_currentReadIndex;
            }

            return ans;
        }
        finally
        {
            if (_currentReadIndex >= _inQueue.Count && _currentReadIndex > 0)
            {
                _inQueue.Clear();
                _currentReadIndex = 0;
            }
        }
    }

    /// <summary>
    /// True if there is data that is currently available for reading; false otherwise.
    /// </summary>
    public bool DataAvailable
    {
        get
        {
            try
            {
                while (_currentReadIndex < _inQueue.Count)
                {
                    InboundPacket current = _inQueue.Values[_currentReadIndex];

                    if (current == null)
                    {
                        ++_currentReadIndex;
                        continue;
                    }

                    // check for data being beyond our limit
                    if (!SafeGreaterThanOrEqual(_currentReadSequence, current.Sequence))
                    {
                        break;
                    }

                    uint endSeq = SafeAdd(current.Sequence, (uint)current.Count);
                    if (SafeGreaterThanOrEqual(_currentReadSequence, endSeq))
                    {
                        goto nextIndex;
                    }

                    return true;

                nextIndex:
                    _inQueue[current.Sequence] = null;
                    ++_currentReadIndex;
                }

                return false;
            }
            finally
            {
                if (_currentReadIndex >= _inQueue.Count && _currentReadIndex > 0)
                {
                    _inQueue.Clear();
                    _currentReadIndex = 0;
                }
            }
        }
    }

    #endregion

    #region Data Out

    /// <summary>Container for outbound packet data.</summary>
    public class OutboundPacket
    {
        public byte[] Data;
        public XspTcpInfo Header;
        public DateTime LastSend = DateTime.MinValue;
    }

    /// <summary>The queue of outbound packets that have not been acked yet.</summary>
    protected Queue<OutboundPacket> _outQueue = new Queue<OutboundPacket>();

    /// <summary>The queue of packets that need to be sent.</summary>
    public IEnumerable<OutboundPacket> PacketQueue
    {
        get { return _outQueue; }
    }

    /// <summary>Constructs the packets necessary to send the given data.</summary>
    public IEnumerable<OutboundPacket> SendData (byte[] buffer, int offset, int count)
    {
        int i = 0;

        while (i < count)
        {
            OutboundPacket next = new OutboundPacket();

            int len = Math.Min(count - i, _remoteMSS);
            next.Data = new byte[len];
            Buffer.BlockCopy(buffer, offset + i, next.Data, 0, len);

            next.Header = new XspTcpInfo();
            next.Header._AckNum = _localAck;
            next.Header._Flags = (byte)((i + len == count) ? TcpFlags.Psh | TcpFlags.Ack : TcpFlags.Ack);
            next.Header._HdrLen = 0x50;
            next.Header._SeqNum = _localSeq;
            next.Header._Window = _localWindow;

            _outQueue.Enqueue(next);

            _localSeq = SafeAdd(_localSeq, (uint)len);
            i += len;
        }

        return _outQueue;
    }

    #endregion

    #endregion

    #region Helpers

    /// <summary>
    /// Calculates the size of the header options for a given TCP header.
    /// </summary>
    public static int CalcHeaderOptionSize (XspTcpInfo xti)
    {
        return ((xti._HdrLen >> 4) << 2) - 20;
    }

    /// <summary>
    /// Safely adds two uints with wrapping.
    /// </summary>
    public static uint SafeAdd (uint a, uint b)
    {
        return a + b;
    }

    /// <summary>
    /// Safely compares two uints with wrapping.
    /// </summary>
    public static bool SafeGreaterThanOrEqual (uint a, uint b)
    {
        return (a - b <= b - a);
    }

    /// <summary>
    /// Checks if a set of TCP flags fully contains another set.
    /// </summary>
    public static bool FlagsContains (TcpFlags flags, TcpFlags test)
    {
        return ((flags & test) == test);
    }

    #endregion
}

/// <summary>
/// A TCP client for use with an SGConnection.
/// </summary>
public class TcpForSGConnection : System.IO.Stream
{
    #region Connection Data

    /// <summary>Our SGConnection.</summary>
    protected SGConnection _conn = null;

    /// <summary>Our TCP header fields.</summary>
    protected TcpForSG _tcpHeader = null;

    /// <summary>The source port that we last connected on.</summary>
    protected uint _sourcePort = 0;

    /// <summary>The destination port that we last connected on.</summary>
    protected uint _destPort = 0;

    #endregion

    #region Packet Capture

    /// <summary>Container for packet that we are keeping.</summary>
    protected class PacketCap
    {
        public XspBuffer Packet;
        public bool Outbound;
        public TcpForSG.UpdateResult Result;
        public DateTime Time;
    }

    /// <summary>Packets that have flowed through this connection.</summary>
    protected List<PacketCap> _capturedPackets = new List<PacketCap>();

    /// <summary>Saves a packet onto the capture list.</summary>
    protected void CapturePacket (XspBuffer packet, bool outbound, TcpForSG.UpdateResult result)
    {
        lock (_capturedPackets)
        {
            _capturedPackets.Add(new PacketCap() { Packet = packet, Outbound = outbound, Result = result, Time = DateTime.UtcNow });
        }
    }

    #endregion

    #region Consts

    /// <summary>The time we sleep for when spin waiting.</summary>
    public const int SpinWaitSleepTime = 10;

    /// <summary>The base amount of time we will spend waiting for a TCP connection request to timeout.</summary>
    public const int ConnectWaitBaseTime = 500;

    /// <summary>The base amount of time we will spend waiting for data to be acknowledged.</summary>
    public const int SendDataWaitBaseTime = 500;

    #endregion

    #region Public Interface

    /// <summary>Creates a new TcpForSGConnection object.</summary>
    public TcpForSGConnection (SGConnection connection)
    {
        _conn = connection;
    }

    /// <summary>
    /// Connects to a destination server through the SGConnection.
    /// </summary>
    /// <param name="sourcePort">The source port to use.</param>
    /// <param name="destPort">The destination port to use.</param>
    public void Connect (ushort sourcePort, ushort destPort)
    {
        if (_conn.State != SGConnection.ConnectionState.Connected)
        {
            throw new TcpForSGConnectionException("Not connected to the SG.");
        }

        // create a new state manager
        _tcpHeader = new TcpForSG();

        // save these
        _sourcePort = sourcePort;
        _destPort = destPort;

        XspBuffer packet = null;

        // create SYN packet
        XspTcpInfo tcpInfo = _tcpHeader.CreateSyn(TcpForSG.StandardSynHeaderOptions.Length);
        int waitMult = 1;

    retry:
        packet = _conn.Session.EncodeTcp(_sourcePort, _destPort, tcpInfo,
            TcpForSG.StandardSynHeaderOptions, (uint)TcpForSG.StandardSynHeaderOptions.Length);

        // save time
        DateTime now = DateTime.UtcNow;

        _conn.Send(packet);
        CapturePacket(packet, true, (waitMult == 1 ? TcpForSG.UpdateResult.Good : TcpForSG.UpdateResult.Duplicate));

        // wait for response
        do
        {
            System.Threading.Thread.Sleep(SpinWaitSleepTime);

            // pump the tubes
            _conn.ProcessReceiveQueue();

            XspBuffer inbound = _conn.GetPacketsOnPort(XspHeader.XSP_TYPE_TCP_0, _sourcePort);

            if (inbound != null)
            {
                TcpForSG.UpdateResult result = _tcpHeader.ReceiveData(inbound);
                CapturePacket(inbound, false, result);

                if (result == TcpForSG.UpdateResult.ConnectionClosed)
                {
                    throw new TcpForSGConnectionException("Remote server failed to respond correctly to our connection request.");
                }

                if (result != TcpForSG.UpdateResult.SendHeader)
                {
                    throw new TcpForSGConnectionException("Unexpected response from the TcpForSG.");
                }

                // result is SendHeader, meaning we need to send the ACK
                packet = _conn.Session.EncodeTcp(_sourcePort, _destPort, _tcpHeader.CreateAck(0), null, 0);
                _conn.Send(packet);
                CapturePacket(packet, true, TcpForSG.UpdateResult.Good);

                if (inbound.Next != null)
                {
                    AddQueuedPackets(inbound.Next);
                }

                return;
            }
        } while ((DateTime.UtcNow - now).TotalMilliseconds < (ConnectWaitBaseTime * waitMult));

        waitMult = waitMult << 1;

        if (waitMult < 0x10)
        {
            goto retry;
        }

        throw new TcpForSGConnectionException("Timed out waiting for a response from remote server.");
    }

    /// <summary>The time to wait for a send to complete.</summary>
    public int SendTimeout { get; set; }

    /// <summary>The time to wait for a receive to complete.</summary>
    public int ReceiveTimeout { get; set; }

    /// <summary>
    /// True if there is data that is currently available for non-blocking receive; false otherwise.
    /// </summary>
    public bool DataAvailable
    {
        get
        {
            if (!CanRead)
            {
                return false;
            }

            return _tcpHeader.DataAvailable;
        }
    }

    /// <summary>
    /// Reads and writes from/to the streams as necessary.
    /// </summary>
    public void PumpStreams ()
    {
        if (CanRead)
        {
            // pump the tubes
            _conn.ProcessReceiveQueue();
            AddQueuedPackets(_conn.GetPacketsOnPort(XspHeader.XSP_TYPE_TCP_0, _sourcePort));

            // this means that the queue is not empty, presumably because we have not received an ack for every
            // packet in it
            if (CanWrite && _tcpHeader.PacketQueue.GetEnumerator().MoveNext())
            {
                SendTcpPacketQueue(_tcpHeader.PacketQueue, true);
            }
        }
    }

    #endregion

    #region Protected Interface

    /// <summary>
    /// Adds a packet list to the queue.
    /// </summary>
    /// <param name="packet">The packets to add to the queue.</param>
    protected void AddQueuedPackets (XspBuffer packet)
    {
        while (packet != null)
        {
            TcpForSG.UpdateResult result = _tcpHeader.ReceiveData(packet);
            CapturePacket(packet, false, result);

            if (result == TcpForSG.UpdateResult.SendHeader)
            {
                XspBuffer temp = _conn.Session.EncodeTcp(_sourcePort, _destPort, _tcpHeader.CreateAck(0), null, 0);
                _conn.Send(temp);
                CapturePacket(temp, true, TcpForSG.UpdateResult.Good);
            }

            packet = packet.Next;
        }
    }

    /// <summary>
    /// Sends the given queue of packets.
    /// </summary>
    protected void SendTcpPacketQueue (IEnumerable<TcpForSG.OutboundPacket> q, bool checkLastSend)
    {
        DateTime now = DateTime.UtcNow;

        foreach (TcpForSG.OutboundPacket packet in q)
        {
            if (!checkLastSend || (now - packet.LastSend).TotalMilliseconds >= SendDataWaitBaseTime)
            {
                XspBuffer current = _conn.Session.EncodeTcp(_sourcePort, _destPort, packet.Header, packet.Data, (uint)packet.Data.Length);
                _conn.Send(current);
                CapturePacket(current, true, TcpForSG.UpdateResult.Good);
                packet.LastSend = now;
            }
        }
    }

    #endregion

    #region Stream Members

    /// <summary>True if we are connected to the SG and the TCP connection has been established.</summary>
    public override bool CanRead
    {
        get
        {
            return _conn.State == SGConnection.ConnectionState.Connected;
        }
    }

    /// <summary>Can not seek.</summary>
    public override bool CanSeek
    {
        get { return false; }
    }

    /// <summary>True if we are connected to the SG and the TCP connection has been established.</summary>
    public override bool CanWrite
    {
        get
        {
            return (_tcpHeader == null ? false :
                _conn.State == SGConnection.ConnectionState.Connected && _tcpHeader.State == TcpForSG.ConnectionState.Established);
        }
    }

    /// <summary>This method is reserved for future use.</summary>
    public override void Flush ()
    {
    }

    /// <summary>Can not seek.</summary>
    public override long Length
    {
        get
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>Can not seek.</summary>
    public override long Position
    {
        get
        {
            throw new NotSupportedException();
        }
        set
        {
            throw new NotSupportedException();
        }
    }

    public override int Read (byte[] buffer, int offset, int count)
    {
        if (!CanRead)
        {
            throw new TcpForSGConnectionException("Cannot read from the stream at this time.");
        }

        // save time
        DateTime now = DateTime.UtcNow;
        
        // wait for response
        do
        {
            // pump the tubes
            _conn.ProcessReceiveQueue();

            AddQueuedPackets(_conn.GetPacketsOnPort(XspHeader.XSP_TYPE_TCP_0, _sourcePort));
            int read = _tcpHeader.ReadData(buffer, offset, count);

            if (read > 0)
            {
                return read;
            }

            // if we didn't get any data and the connection is closed, we won't be getting any more
            if (_tcpHeader.State == TcpForSG.ConnectionState.Closed)
            {
                return 0;
            }

            System.Threading.Thread.Sleep(SpinWaitSleepTime);

        } while (ReceiveTimeout == 0 || (DateTime.UtcNow - now).TotalMilliseconds < ReceiveTimeout);

        throw new TcpForSGConnectionException("Timed out waiting for the server to send data to us.");
    }

    /// <summary>Can not seek.</summary>
    public override long Seek (long offset, System.IO.SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    /// <summary>Can not seek.</summary>
    public override void SetLength (long value)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Very simplistic version of a TCP stream write.  Currently its _very_ synchronous.
    /// </summary>
    public override void Write (byte[] buffer, int offset, int count)
    {
        if (!CanWrite)
        {
            throw new TcpForSGConnectionException("Cannot write to the stream at this time.");
        }

        SendTcpPacketQueue(_tcpHeader.SendData(buffer, offset, count), false);

        // if we aren't told to wait, don't
        if (SendTimeout <= 0)
        {
            return;
        }

        // save time
        DateTime now = DateTime.UtcNow;
        TimeSpan passed;
        int waitMult = 1;

        // wait for response
        do
        {
            System.Threading.Thread.Sleep(SpinWaitSleepTime);

            // pump the tubes
            _conn.ProcessReceiveQueue();

            AddQueuedPackets(_conn.GetPacketsOnPort(XspHeader.XSP_TYPE_TCP_0, _sourcePort));

            // this means that the queue is empty, presumably because we have received an ack for every
            // packet in it
            if (!_tcpHeader.PacketQueue.GetEnumerator().MoveNext())
            {
                return;
            }

            passed = DateTime.UtcNow - now;
            if (passed.TotalMilliseconds >= (SendDataWaitBaseTime * waitMult))
            {
                SendTcpPacketQueue(_tcpHeader.PacketQueue, false);
                waitMult = waitMult << 1;
            }

        } while (passed.TotalMilliseconds < SendTimeout);

        throw new TcpForSGConnectionException("Timed out waiting for the server to acknowledge our request.");
    }

    protected override void Dispose (bool disposing)
    {
        lock (_capturedPackets)
        {
            foreach (PacketCap pc in _capturedPackets)
            {
                XspBufferManager.Free(pc.Packet);
            }

            _capturedPackets.Clear();
        }

        base.Dispose(disposing);
    }

    #endregion
}

public class TcpForSGConnectionException : Exception
{
    public TcpForSGConnectionException (string message) : base(message) { }
}

}
