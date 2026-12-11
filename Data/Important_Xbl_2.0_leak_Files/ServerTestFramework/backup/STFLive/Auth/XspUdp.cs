//#define UDPSOCKETPOLLING_DEBUG

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// This class is a replacement for <c>SimpleUdpSG</c> which uses <c>XspBuffer</c> to store packets not meant
    /// for the caller of the Receive methods.  The buffers are then stored until the owner calls Receive.
    /// </summary>
    public class XspUdp
    {
        #region Nested Types

        /// <summary>
        /// A callback for receiving a packet.
        /// It is expected that this execute quickly, such as simply queueing the packet for later processing.
        /// </summary>
        /// <param name="packet">The packet that was received.</param>
        /// <param name="connResets">
        /// The number of connection resets seen since the last key exchange packet.
        /// Only valid when packet is a key exchange packet.
        /// </param>
        public delegate void ReceiveCallback (XspBuffer packet, int connResets);

        #endregion

        #region Protected Fields

        /// <summary>The Socket to be used.</summary>
        protected Socket _socket = null;

        /// <summary>A dictionary keyed by Spi (uint) containing a Queue of results.</summary>
        protected Dictionary<uint, ReceiveCallback> _callbacks = new Dictionary<uint, ReceiveCallback>();

        /// <summary>The number of connection resets since the last key exchange packet was received.</summary>
        private int _conn_resets = 0;

        #endregion

        #region Protected Properties

        /// <summary>Wrapper for _socket that will create it if needed.</summary>
        protected Socket MySocket
        {
            get
            {
                Socket ans = _socket;

                if (ans == null)
                {
                    Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

                    // try to use 3074 first
                    EndPoint epLocal = new IPEndPoint(IPAddress.Any, 3074);

                    try
                    {
                        s.Bind(epLocal);
                    }
                    catch (SocketException e)
                    {
                        if (e.SocketErrorCode == SocketError.AddressAlreadyInUse)
                        {
                            // if that didn't work, we'll take any port
                            ((IPEndPoint)epLocal).Port = 0;
                            s.Bind(epLocal);
                        }
                        else
                        {
                            throw;
                        }
                    }

                    // set some options
                    s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, 
                        (int)DefaultSocketSendBuffer);
                    s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, 
                        (int)DefaultSocketReceiveBuffer);

                    ans = Interlocked.CompareExchange<Socket>(ref _socket, s, null);

                    if (ans == null)
                    {
                        // ans is null, meaning _socket was null, meaning s got swapped in
                        // register for polling now
                        UdpSocketPolling.Register(s, PollingCallback);

                        return s;
                    }
                    else
                    {
                        // oops, we failed to be the chosen one, get rid of s
                        // ans isn't null, so let it be returned outside
                        s.Close();
                    }
                }

                return ans;
            }
        }

        #endregion

        #region Public Properties

        /// <summary>
        /// The endpoint of the local socket.  May not be correct until the first send or receive completes
        /// successfully.
        /// </summary>
        public IPEndPoint LocalEndpoint
        {
            get { return (IPEndPoint)MySocket.LocalEndPoint; }
        }

        #endregion

        #region Static Fields

        /// <summary>The default send buffer size for new sockets.</summary>
        public static uint DefaultSocketSendBuffer = 16384;
        /// <summary>The default receive buffer size for new sockets.</summary>
        public static uint DefaultSocketReceiveBuffer = 16384;

        #endregion

        #region Constructor / Deconstructor

        /// <summary>
        /// Creates a new XspUdp.
        /// </summary>
        public XspUdp () { }

        /// <summary>
        /// Unregister the socket if need be.
        /// </summary>
        ~XspUdp ()
        {
            try
            {
                Close();
            }
            catch { }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Called when our socket is polled and packets are received.  We then use our dictionary
        /// to multiplex them out the the proper owners.
        /// </summary>
        /// <param name="packetList">The list of packets that were received.</param>
        /// <param name="exc">The exception that occured.</param>
        private void PollingCallback (XspBuffer packetList, Exception exc)
        {
            try
            {
                // handle the packet list
                while (packetList != null)
                {
                    uint spi = packetList.DecodeSpi();
                    int connResets = 0;

                    // tis a key exchange packet, we have to dig deeper to get the spi
                    if (spi == 0)
                    {
                        spi = packetList.DecodeSpiFromKeyExPacket();
                        connResets = Interlocked.Exchange(ref _conn_resets, 0);
                    }

                    // get the callback
                    ReceiveCallback callback = null;

                    lock (_callbacks)
                    {
                        if (!_callbacks.TryGetValue(spi, out callback))
                        {
                            // we don't know about that spi, drop that packet
                            // @@@TODO: RECORD THIS AND DISPLAY IT!!!
                            XspBuffer temp = packetList;
                            packetList = packetList.Next;
                            XspBufferManager.Free(temp);
                            continue;
                        }
                    }

                    // save the head out and advance down the list
                    XspBuffer output = packetList;
                    packetList = packetList.Next;
                    output.Next = null;

                    try
                    {
                        callback(output, connResets);
                    }
                    catch (Exception e)
                    {
                        Global.RO.Warn("An exception occured in a XspUdp.PollingCallback callback:\n" + e.ToString());
                    }
                }

                // handle exceptions
                if (exc == null)
                {
                    // no exception
                    return;
                }
                else if (exc is SocketException)
                {
                    SocketException se = (SocketException)exc;

                    // WSAECONNRESET
                    // This happens when we receive an ICMP Port Unreachable packet.
                    // The SG happens to send one out for every KeyExXbToSgInit message.
                    // It does this because of some Netgear router bug. WinSock is kinda
                    // stupid here -- this is a *connectionless* protocol after all so it should
                    // just swallow a connection reset message -- so let's try it again. 
                    // This should succeed and read the reply that actually was sent.
                    if (se.ErrorCode == 10054)
                    {
                        Interlocked.Increment(ref _conn_resets);
                        return;
                    }

                    // socket got closed, just bail
                    if (se.ErrorCode == 995)
                    {
                        return;
                    }

                    Global.RO.Debug("A SocketException(" + se.ErrorCode.ToString() +
                        ") was passed to XspUdp.PollingCallback:\n" + se.ToString());
                }
                else if (exc is ObjectDisposedException)
                {
                    // most likely means that the socket got closed, just bail
                    return;
                }
                else if (exc is ArgumentException)
                {
                    // most likely means that the socket got closed, just bail
                    return;
                }
                else
                {
                    Global.RO.Debug("An unrecognized exception was passed to XspUdp.PollingCallback:\n" + exc.ToString());
                }
            }
            catch (Exception e)
            {
                Global.RO.Debug("An exception occured in XspUdp.PollingCallback, this XspUdp may be broken:\n" +
                    e.ToString());
            }
        }

        #endregion

        #region Public Methods

        #region Utility

        /// <summary>
        /// Shuts down everything, essentially reseting to a fresh state as if this XspUdp were just constructed.
        /// It should be completely usable afterwards.
        /// </summary>
        public void Close ()
        {
            // this might kill some other threads that are using the socket, oh well
            Socket old_socket = Interlocked.Exchange<Socket>(ref _socket, null);

            if (old_socket != null)
            {
                // unregister the socket
                UdpSocketPolling.Unregister(old_socket);

                old_socket.Close();
            }

            lock (_callbacks)
            {
                _callbacks.Clear();

                // random little bits
                _conn_resets = 0;
            }
        }

        /// <summary>
        /// Removes the callback for the given Spi, releasing all associated resources.
        /// </summary>
        /// <param name="spi">The Spi to close.</param>
        public void Close (uint spi)
        {
            lock (_callbacks)
            {
                _callbacks.Remove(spi);

                // if no more users, shut down the socket
                if (_callbacks.Count == 0)
                {
                    Close();
                }
            }
        }

        /// <summary>
        /// Checks to see if the requested Spi is available.  If there are packets waiting on the Spi, they will be dropped if old.
        /// </summary>
        /// <param name="spi">The Spi to check.</param>
        /// <returns>True if the Spi is available; false if it is actively in use.</returns>
        /// <remarks>
        /// If two connections attempt to use the same Spi at the same time, this will not prevent them from interfering with each other.
        /// </remarks>
        public bool CheckSpiAvailability (uint spi)
        {
            lock (_callbacks)
            {
                return (!_callbacks.ContainsKey(spi));
            }
        }

        #endregion

        #region Send

        /// <summary>
        /// Sends the bytes to the remote host.
        /// </summary>
        /// <param name="pb">The buffer to send.</param>
        /// <param name="host">The location to send to.</param>
        /// <exception cref="XspUdpException">
        /// Thrown if the total bytes sent is not pb.Length.
        /// </exception>
        public void Send (byte[] pb, IPEndPoint host)
        {
            int sentBytes = SendToWithRetry(pb, 0, pb.Length, SocketFlags.None, host);
            if (sentBytes != pb.Length)
            {
                throw new XspUdpException("UDP send failed: sent {0} byte(s) out of {1}", sentBytes, pb.Length);
            }
        }

        /// <summary>
        /// Sends the subset of bytes to the remote host.
        /// </summary>
        /// <param name="pb">The buffer to send.</param>
        /// <param name="cb">The number of bytes to send from the start of the buffer.</param>
        /// <param name="host">The location to send to.</param>
        /// <exception cref="XspUdpException">
        /// Thrown if the total bytes sent is not cb.
        /// </exception>
        /// <remarks>The was called SendFast in SimpleUdpSG, for what reason I do not know.</remarks>
        public void Send (byte[] pb, int cb, IPEndPoint host)
        {
            int sentBytes = SendToWithRetry(pb, 0, cb, SocketFlags.None, host);
            if (sentBytes != cb)
            {
                throw new XspUdpException("UDP send failed: sent {0} byte(s) out of {1}", sentBytes, cb);
            }
        }

        /// <summary>
        /// Sends the XspBuffer to the remote host.
        /// </summary>
        /// <param name="buffer">The buffer to send.</param>
        /// <param name="host">The location to send to.</param>
        /// <exception cref="XspUdpException">
        /// Thrown if the total bytes sent is not buffer.RawBufferLength.
        /// </exception>
        public void Send (XspBuffer buffer, IPEndPoint host)
        {
            Send(buffer.RawBuffer, (int)buffer.RawBufferLength, host);
        }

        /// <summary>
        /// Contains code to record and retry a failed SendTo due to WSAECONNRESET.
        /// </summary>
        private int SendToWithRetry (byte[] buffer, int offset, int size, SocketFlags socketFlags, EndPoint remoteEP)
        {
            #region Begin Single WSAECONNRESET Retry
            bool __reset = false;
            do
            {
                try
                {
            #endregion
                    return MySocket.SendTo(buffer, offset, size, socketFlags, remoteEP);
            #region End Single WSAECONNRESET Retry
                }
                catch (SocketException se)
                {
                    // WSAECONNRESET
                    if (!__reset && se.ErrorCode == 10054)
                    {
                        Interlocked.Increment(ref _conn_resets);
                        __reset = true;
                    }
                    else
                    {
                        throw;
                    }
                }
            } while (__reset);
            #endregion

            throw new XspUdpException("SendToWithRetry failed utterly.  But this can't happen...");
        }

        #endregion

        #region Callbacks

        /// <summary>
        /// Registers the callback for the given spi.
        /// </summary>
        /// <param name="spi">The spi to register the callback under.</param>
        /// <param name="callback">The callback for the spi.</param>
        public void AttachForSpi (uint spi, ReceiveCallback callback)
        {
            lock (_callbacks)
            {
                _callbacks[spi] = callback;
            }
        }

        #endregion

        #endregion
    }

    /// <summary>
    /// An exception generated by the XspUdp class that is used when a system defined exception did not fit.
    /// </summary>
    public class XspUdpException : Exception
    {
        internal XspUdpException (string message) : base(message) { }
        internal XspUdpException (string format, params object[] args) : base(string.Format(format, args)) { }
    }

    /// <summary>
    /// Manages a set of XspBuffers.  Allows the user to allocate and free them for improved performance.
    /// The goal is to limit the number of news and eventual garbage collections, not to be a perfect list.
    /// Speed is the most important factor.
    /// </summary>
    public static class XspBufferManager
    {
        /// <summary>The head of the free list.</summary>
        private static XspBuffer FreeListHead = null;

#if true
        /// <summary>Locking object for FreeListHead access.</summary>
        private static object FreeListLock = new object();

        /// <summary>
        /// Allocates an XspBuffer, which means either giving a free one back or making a new one.
        /// </summary>
        /// <returns>An XspBuffer.</returns>
        public static XspBuffer Allocate ()
        {
            XspBuffer head = null;

            // minimize lock time
            lock (FreeListLock)
            {
                
#if XSPBUFFER_DEBUG
                // Useful for debugging
                PrintFreeList("Alloc: ");
#endif

                head = FreeListHead;
                FreeListHead = (head == null ? null : head.Next);
            }

            if (head == null)
            {
                // we need more then, make one
                return new XspBuffer();
            }
            else
            {
                head.IsFree = 0;
                head.Next = null;
                return head;
            }
        }

        /// <summary>
        /// Frees an XspBuffer, making it available for a later allocate.  The XspBuffer need not have been Allocated
        /// with the XspBufferManager.
        /// </summary>
        /// <param name="buffer">The buffer to free.</param>
        public static void Free (XspBuffer buffer)
        {
            // mark this buffer as free, if buffer.IsFree was:
            // 0 : then it was not free and we just marked it as such
            // 1 : it was already free and we didn't change the value
            int was_free = Interlocked.Exchange(ref buffer.IsFree, 1);

            // double frees make a bad, bad circular list
            if (was_free == 1)
            {
                throw new ArgumentException("Cannot free the buffer, as it is already free.", "buffer");
            }

            // minimize lock time
            lock (FreeListLock)
            {
                buffer.Next = FreeListHead;
                FreeListHead = buffer;
                
#if XSPBUFFER_DEBUG
                // Useful for debugging
                PrintFreeList("Free: ");
#endif
            }
        }
        
#if XSPBUFFER_DEBUG
        /// <summary>
        /// Prints the free list.  Must hold the lock while calling this to get good results.
        /// </summary>
        private static void PrintFreeList (string prepend)
        {
            System.Text.StringBuilder buff = new System.Text.StringBuilder(prepend);

            XspBuffer val = FreeListHead;

            while (val != null)
            {
                buff.Append(val.MyCounter);
                buff.Append(val.IsFree == 1 ? "(F) -> " : "(A) -> ");

                val = val.Next;
            }

            buff.Append("null");

            Global.RO.Debug(buff.ToString());
        }
#endif
#else
        // This code does not work as there is a bug in Allocate because head.Next is dereferenced before the
        // CompareExchange, making the swap not quite atomic

        /// <summary>
        /// Allocates an XspBuffer, which means either giving a free one back or making a new one.
        /// </summary>
        /// <returns>An XspBuffer.</returns>
        public static XspBuffer Allocate ()
        {
            // pull the head off and give it back
            // spin lock here to make sure that we don't dereference null
            while (true)
            {
                // grab the head in a local because we need to reference it a few times
                XspBuffer head = FreeListHead;

                // we need more then, make one
                if (head == null) { return new XspBuffer(); }

                // the point of this is to basically do this all atomically:
                // if (FreeListHead == head) {  // it could have changed since we last read FreeListHead
                //   FreeListHead = head.Next;
                // }
                // it also returns what FreeListHead was before the call...
                XspBuffer old_head = Interlocked.CompareExchange<XspBuffer>(ref FreeListHead, head.Next, head);

                // ... which we will check here to make sure that the swap happened
                // if we did swap, well then return that guy, otherwise some other thread beat us and
                // we go back through the process
                if (object.ReferenceEquals(old_head, head))
                {
                    return head;
                }
            }
        }

        /// <summary>
        /// Frees an XspBuffer, making it available for a later allocate.  The XspBuffer need not have been Allocated
        /// with the XspBufferManager.
        /// </summary>
        /// <param name="buffer">The buffer to free.</param>
        public static void Free (XspBuffer buffer)
        {
            // push the given buffer onto the front of the free list
            // again, we have to spin lock here
            while (true)
            {
                // point the newly free buffer at the head
                // save it to a local to make that last check work properly
                XspBuffer head = FreeListHead;
                buffer.Next = head;

                // similar to allocate, but opposite...
                // the point of this is to basically do this all atomically:
                // if (FreeListHead == buffer.Next) {  // it could have changed since we last read FreeListHead
                //   FreeListHead = buffer;
                // }
                // it also returns what FreeListHead was before the call...
                XspBuffer old_head = Interlocked.CompareExchange<XspBuffer>(ref FreeListHead, buffer, head);

                // ... which we will check here to make sure that the swap happened
                // if we did swap, well then we are done, otherwise some other thread beat us and
                // we go back through the process
                if (object.ReferenceEquals(old_head, head))
                {
                    return;
                }
            }
        }
#endif
    }

    /// <summary>
    /// Polls registered sockets for received packets, passing them back to the respective callback.
    /// </summary>
    internal static class UdpSocketPolling
    {
        #region Nested Types

        /// <summary>
        /// A registered socket to poll.
        /// </summary>
        private struct Unit
        {
            public Socket Socket;
            public ReceiveCallback Callback;
        }

        /// <summary>
        /// A callback used whenever packets are received.
        /// </summary>
        /// <param name="packetList">A list of packets.</param>
        /// <param name="exc">An exception that occured when receiving.</param>
        /// <remarks>
        /// Either packetList or exc may be null.  If both are non-null, the exception occured after the packets in the list.
        /// The first packet received will be the head of the list.
        /// </remarks>
        public delegate void ReceiveCallback (XspBuffer packetList, Exception exc);

        #endregion

        #region Fields

        /// <summary>Array of sockets to poll.</summary>
        private static Unit[] _registered = null;
        /// <summary>Total occupied slots in _registered.</summary>
        private static int _count = 0;

        /// <summary>The minimum size of _registered.</summary>
        private const int MinSize = 64;
        /// <summary>Growth factor for array expansion.  Also determines collapse value (inverse squared).</summary>
        private const int GrowthFactor = 2;

        /// <summary>Thread that does the polling.</summary>
        private static Thread _pollster = null;

        /// <summary>Minimum sleep time for the poll thread after no receives.</summary>
        private const int MinSleep = 0;
        /// <summary>Maximum sleep time for the poll thread after no receives.</summary>
        private const int MaxSleep = 10;
        /// <summary>Sleep time increment for the poll thread after no receives.</summary>
        private const int SleepIncr = 10;

        #endregion

        #region Public Methods

        /// <summary>
        /// Put a socket into the polling rotation.
        /// </summary>
        /// <param name="socket">The socket to poll.</param>
        /// <param name="callback">The callback to use when data is received.</param>
        public static void Register (Socket socket, ReceiveCallback callback)
        {
            // this should be safe as its a private type
            lock (typeof(Unit))
            {
                if (_registered == null)
                {
                    _registered = new Unit[MinSize];
                }
                else if (_count == _registered.Length)
                {
                    // need to expand
                    Unit[] destination = new Unit[_count * GrowthFactor];
                    Array.Copy(_registered, destination, _count);
                    _registered = destination;
                }

                // do the actual add
                _registered[_count].Socket = socket;
                _registered[_count].Callback = callback;
                ++_count;

                // start the thread?
                if (_pollster == null)
                {
                    _pollster = new Thread(Poll);
                    _pollster.IsBackground = true;
                    _pollster.Name = "UdpSocketPolling Thread";

                    _pollster.Start();
                }
            }
        }

        /// <summary>
        /// Removes a registered socket.  This call guarantees an array copy, linear search, then another copy to remove.
        /// Keep calls to a minimum.
        /// </summary>
        /// <param name="socket">The socket to remove.</param>
        public static void Unregister (Socket socket)
        {
            // this should be safe as its a private type
            lock (typeof(Unit))
            {
                if (_registered == null)
                {
                    throw new InvalidOperationException("Registered array is null.");
                }

                // determine if we will shrink
                int copy_size = _registered.Length;

                if (_count < (copy_size / (GrowthFactor * GrowthFactor)))
                {
                    copy_size /= GrowthFactor;
                }

                // copy
                Unit[] destination = new Unit[copy_size];
                Array.Copy(_registered, destination, _count);

                // search
                int location = -1;

                for (int i = 0; i < _count; ++i)
                {
                    if (object.ReferenceEquals(destination[i].Socket, socket))
                    {
                        location = i;
                        break;
                    }
                }

                if (location == -1)
                {
                    // not found, exit silently
                    return;
                }

                // shift
                if (location + 1 < _count)
                {
                    Array.Copy(destination, location + 1, destination, location, _count - location - 1);
                }

                // update, its ok if we decrement _count before swapping in the
                // new array, at worst it makes us skip a socket for that poll rotation
                --_count;
                _registered = destination;

                // stop polling thread
                if (_count == 0 && _pollster != null)
                {
                    // poll thread is likely in a sleep at this point
                    _pollster.Interrupt();
                    // sleep for a short time to let the thread quit
                    Thread.Sleep(10);

                    try
                    {
                        // try to limit the number of exception cases
                        if (_pollster != null)
                        {
                            if (_pollster.IsAlive)
                            {
                                Global.RO.Warn("UdpSocketPolling thread is still alive, aborting.");
                                _pollster.Abort();
                            }

                            // this is done by Poll, but doesn't hurt to do it here as well
                            _pollster = null;
                        }
                    }
                    catch (NullReferenceException)
                    {
                        // we may get an exception because Poll set _pollster to null on us
                    }
                }
            }
        }

        #endregion

        #region Polling Thread

        /// <summary>
        /// Polls the registered sockets.
        /// Remember that _count and _registered can change at any time.
        /// </summary>
        private static void Poll ()
        {
            try
            {
                IPEndPoint ipep = new IPEndPoint(IPAddress.Any, 0);
                EndPoint ipepasep = (EndPoint)ipep;

                int sleep_time = MinSleep;

#if UDPSOCKETPOLLING_DEBUG
                DateTime timer = DateTime.UtcNow;
                uint timer_counter = 0;
                uint timer_batch_counter = 0;
                uint timer_sleep_counter = 0;
                uint[] timer_sleep_breakdown = new uint[11];
#endif

                while (true)
                {
                    int current = 0;
                    bool received = false;

                    // this entire loop is 1 time through the registered sockets
                    while (true)
                    {
                        Unit sock;

                        // _count could decrement on us suddenly
                        if (current < _count)
                        {
                            try
                            {
                                sock = _registered[current];
                            }
                            catch (IndexOutOfRangeException)
                            {
                                // this case is so unlikely that its almost not worth including
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }

                        // do some receivin'
                        XspBuffer head = null;
                        XspBuffer buffer = null;
                        bool last_buffer_bad = false;
                        Exception socket_exception = null;

                        try
                        {
                            // make sure socket is still valid
                            if (sock.Socket.IsBound)
                            {
                                while (sock.Socket.Available > 0)
                                {
                                    // mark us as having seen something
                                    received = true;
#if UDPSOCKETPOLLING_DEBUG
                                    ++timer_counter;
#endif

                                    if (head == null)
                                    {
                                        head = buffer = XspBufferManager.Allocate();
                                    }
                                    else
                                    {
                                        buffer.Next = XspBufferManager.Allocate();
                                        buffer = buffer.Next;
                                    }

                                    try
                                    {
                                        // reset for this receive
                                        ipep.Address = IPAddress.Any;
                                        ipep.Port = 0;

                                        int recv_amount = sock.Socket.ReceiveFrom(buffer.RawBuffer, ref ipepasep);

                                        // a tiny packet somehow
                                        if (recv_amount < 4)
                                        {
                                            last_buffer_bad = true;
                                            break;
                                        }

                                        buffer.RawBufferLength = (uint)recv_amount;
                                    }
                                    catch (Exception e)
                                    {
                                        last_buffer_bad = true;
                                        socket_exception = e;
                                        break;
                                    }
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            // we can get here if the allocation fails, but then there is no reason
                            // to worry about the last buffer being bad
                            socket_exception = e;
                        }

                        // free the last buffer if it is bad
                        if (last_buffer_bad && head != null)
                        {
                            // this means that we only had one buffer
                            if (object.ReferenceEquals(head, buffer))
                            {
                                XspBufferManager.Free(head);
                                head = null;
                            }
                                // we had a lot, cut off the last one
                            else
                            {
                                // prev    buffer       buffer.Next
                                // head -> head.Next -> etc
                                XspBuffer prev = head;
                                buffer = head.Next;

                                while (buffer.Next != null)
                                {
                                    prev = buffer;
                                    buffer = buffer.Next;
                                }

                                prev.Next = null;
                                XspBufferManager.Free(buffer);
                            }
                        }

                        // now we have some number of packets and an exception (maybe)
                        if (head != null || socket_exception != null)
                        {
                            try
                            {
                                sock.Callback(head, socket_exception);
                            }
                            catch (Exception exc)
                            {
                                // best we can do is this
                                Global.RO.Warn("Exception occured in UdpSocketPolling.Poll callback:\n" + exc.ToString());
                            }
                        }

                        // advance to next socket
                        ++current;
                    }
                    
#if UDPSOCKETPOLLING_DEBUG
                    ++timer_batch_counter;

                    // check timer
                    DateTime timer_temp = DateTime.UtcNow;
                    double time_diff = timer_temp.Subtract(timer).TotalSeconds;
                    if (time_diff >= 1.0)
                    {
                        Global.RO.Debug("{0} packets | {2} batches | {3}[{4}|{5}|{6}|{7}] sleeps | {1} seconds.",
                            timer_counter, time_diff, timer_batch_counter, timer_sleep_counter,
                            timer_sleep_breakdown[0], timer_sleep_breakdown[1], timer_sleep_breakdown[2], timer_sleep_breakdown[3]);
                        timer = timer_temp;
                        timer_counter = 0;
                        timer_batch_counter = 0;
                        timer_sleep_counter = 0;
                        for (int i = 0; i < timer_sleep_breakdown.Length; ++i) { timer_sleep_breakdown[i] = 0; }
                    }
#endif

                    // check for any receives
                    if (received)
                    {
                        sleep_time = MinSleep;
                    }
                    else
                    {
                        Thread.Sleep(sleep_time);
#if UDPSOCKETPOLLING_DEBUG
                        ++timer_sleep_counter;
                        ++(timer_sleep_breakdown[sleep_time / SleepIncr]);
#endif

                        if (sleep_time < MaxSleep)
                        {
                            sleep_time += SleepIncr;
                        }
                    }
                }
            }
            catch (ThreadInterruptedException)
            {
                // we were trying to sleep, now we should exit
            }
            catch (ThreadAbortException)
            {
                // we didn't get out fast enough, just exit, but not in a nasty abort throwing way
                Thread.ResetAbort();
            }
            catch (Exception exc)
            {
                Global.RO.Warn("Exception occured in UdpSocketPolling.Poll:\n" + exc.ToString());
                throw;
            }
            finally
            {
                // by doing this here, we 'guarantee' that the thread won't mysteriously vanish
                _pollster = null;
            }
        }

        #endregion
    }
}
