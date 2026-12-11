using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{

    /// <summary>
    /// Handy utilities for kerb &amp; sg related things.
    /// </summary>
    public class AuthUtils
    {
        protected static Random rand = new Random();

        /// <summary>
        /// Get a new 8-byte nonce. Supposed to be super-duper unique and random. In reality, it comes
        /// kinda close.  We use 4 random bytes and 4 byte from the timer.
        /// </summary>
        /// <returns></returns>
        static public byte[] GetNewNonce()
        {            
            byte[] nonce = new byte[8];
//            System.Threading.Thread.Sleep(5);
//            Random rnd = new Random();
//            rnd.NextBytes(nonce);
            lock (rand)
            {
                rand.NextBytes(nonce);
            }
            int ticks = Environment.TickCount;
            byte[] ticksArray = BitConverter.GetBytes(ticks);
            ticksArray.CopyTo(nonce, 0);
            return nonce;
        }

        static public uint GetNewSpi()
        {
//            Random rnd = new Random();
//            uint val = (uint)rnd.Next();
//            val &= XspHeader.XSP_SPI_MASK;
            uint val;
            lock (rand)
            {
                // Last byte is reserved for spiflags
                val = (uint)(rand.Next() & XspHeader.XSP_SPI_MASK);
            }
            return val;
        }

        static public IpMacPair GetMacAddress()
        {
            IpMacPair[] pairs = GetMacAddresses();
            return pairs[0];
        }

        /// <summary>
        /// Gets the IpMacPair whose IP matches the remote IP most closely.
        /// </summary>
        /// <param name="remote">The remote address to use as a reference point.</param>
        /// <returns>The IpMacPair closest to the remote address.</returns>
        static public IpMacPair GetMacAddress (IpAddr remote)
        {
            IpMacPair[] pairs = GetMacAddresses();

            IpMacPair ans = null;
            uint ans_val = 0;

            foreach (IpMacPair imp in pairs)
            {
                uint curr_val = ~(imp.ip.S_addr ^ remote.S_addr);
                curr_val = NetConstants.HTONUI(curr_val);

                if (curr_val > ans_val)
                {
                    ans_val = curr_val;
                    ans = imp;
                }
            }

            return ans;
        }

        static public IpMacPair[] GetMacAddresses()
        {
            ManagementObjectSearcher query = null; 
            ManagementObjectCollection queryCollection = null; 
            ArrayList pairs = new ArrayList(8);
            try 
            { 
                query = new ManagementObjectSearcher("SELECT MacAddress,IPAddress FROM Win32_NetworkAdapterConfiguration where IPEnabled=TRUE") ; 
                queryCollection = query.Get(); 
                foreach( ManagementObject mo in queryCollection ) 
                { 
                    if(mo["IPAddress"] != null) 
                    {
                        object[] o = (object[])mo["IPAddress"];
                        IpMacPair p = new IpMacPair(o[0].ToString(), mo["MacAddress"].ToString());
                        pairs.Add(p);
                    } 
                } 
            } 
            catch(Exception ex) 
            { 
                Console.WriteLine(ex.Source); 
                Console.WriteLine(ex.Message); 
            } 
            return (IpMacPair[])pairs.ToArray(typeof(IpMacPair));
        }


    }
   

    /// <summary>
    /// When we key exchange with the SG, it sends back an ICMP Port Unreachable packet just before the real
    /// response. This causes an exception. This class will swallow that exception and attempt to recvfrom()
    /// again, to get the real reply.
    /// </summary>
    public class SimpleUdpSG : IDisposable
    {
        public Socket udpSocket
        {
            get
            {
                if (sock==null)
                {
                    ReCreate();
                }

                return sock;
            }
        }
        
        private Socket sock;

        private byte[] recvBuffer;
        private int oSendBuffer;
        private int oRecvBuffer;

        // Incremented for every ConnectionReset event we get, which the SG is supposed to 
        // send for every key exchange. Allow this to be publicly read so we can verify the 
        // SG did this.
        public int connResetCounter = 0;

        // The remote connection after Recv()
        public EndPoint epRemote = new IPEndPoint(IPAddress.Any, 0);

        public IPEndPoint LocalIP
        {
            get 
            {
                return (IPEndPoint)udpSocket.LocalEndPoint;
            }
        }

        public SimpleUdpSG()
        {
        }

        public void Reset()
        {
            sock=null;
        }

        private void ReCreate()
        {
            sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

            // try to use 3074 first
            EndPoint epLocal = new IPEndPoint(IPAddress.Any, 3074);

            // check to see if we are actually on the machine running the SG
            // (should only happen when running STF tests on an xblob itself)
            IPEndPoint sgEp = Global.XEnv.GetVirtualInterface(Interface.sgsvc);
            if (IpHelper.GetBestInterface(sgEp.Address).Equals(sgEp.Address))
            {
                // don't try to take 3074 as that leads to problems
                // (we are bound to the same IP:Port that the SG is using)
                ((IPEndPoint)epLocal).Port = 0;
            }

            try
            {
                sock.Bind(epLocal);
            }
            catch (SocketException e)
            {
                if (e.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    // if that didn't work, we'll take any port
                    ((IPEndPoint)epLocal).Port = 0;
                    sock.Bind(epLocal);
                }
                else
                {
                    throw;
                }
            }

            //avoid known-bad ports.  If we hit one, hold the socket reference and try again so it will pick a different port.
            Socket localSock = sock;
            foreach (int blackPort in KdcClient.BlacklistedPorts)
            {
                if (((IPEndPoint)localSock.LocalEndPoint).Port == blackPort)
                {
                    ReCreate();
                    return;
                }
            }

            if (recvBuffer == null || recvBuffer.Length != 3000)
                recvBuffer = new byte[3000];

            // Socket options
            oSendBuffer = (int)sock.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer);
            oRecvBuffer = (int)sock.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer);
            oSendBuffer *= 2;
            oRecvBuffer *= 2;
            sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, oSendBuffer);
            sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, oRecvBuffer);
        }

        public void Send(byte[] pb, IPEndPoint host)
        {
            int sentBytes = udpSocket.SendTo(pb, host);
            if (sentBytes != pb.Length)
                throw new Exception("UDP send failed.");
        }

        public void SendFast(byte[] pb, int cb, IPEndPoint host)
        {
            int sentBytes = udpSocket.SendTo(pb, 0, cb, System.Net.Sockets.SocketFlags.None, host);
            if (sentBytes != cb)
                throw new Exception("UDP send failed.");
        }

        public void SendFast (byte[] pb, int offset, int cb, IPEndPoint host)
        {
            int sentBytes = udpSocket.SendTo(pb, offset, cb, System.Net.Sockets.SocketFlags.None, host);
            if (sentBytes != cb)
                throw new Exception("UDP send failed.");
        }


        public byte[] Recv(int timeoutInMs)
        {
            int packetSize = 0;
            RecvFast(timeoutInMs, out packetSize);
            if (packetSize > 0)
            {
                byte[] smallBuf = new byte[packetSize];
                Array.Copy(recvBuffer, 0, smallBuf, 0, packetSize);
                return smallBuf;
            }
            return null;
        }

        public byte[] RecvFast(int timeoutInMs, out int packetSize)
        {
            RecvFast(timeoutInMs, recvBuffer, out packetSize);
            if (packetSize > 0)
                return recvBuffer;
            else
                return null;
        }

        public void RecvFast(int timeoutInMs, byte[] buffer, out int packetSize)
        {
            DateTime begin = DateTime.Now;

            packetSize = 0;
            connResetCounter = 0;
TryAgain:
            if (udpSocket.Poll(timeoutInMs * 1000, SelectMode.SelectRead))
            {
                try 
                {
                    packetSize = udpSocket.ReceiveFrom(buffer, ref epRemote);
                }
                catch (System.Net.Sockets.SocketException e)
                {
                    // WSAECONNRESET
                    // This happens when we receive an ICMP Port Unreachable packet.
                    // The SG happens to send one out for every KeyExXbToSgInit message.
                    // It does this because of some Netgear router bug. WinSock is kinda
                    // stupid here -- this is a *connectionless* protocol after all so it should
                    // just swallow a connection reset message -- so let's try it again. 
                    // This should succeed and read the reply that actually was sent.
                    if (e.ErrorCode == 10054 && connResetCounter < 1)
                    {
                        connResetCounter++;
                        timeoutInMs -= (int) (DateTime.Now.Subtract(begin).TotalMilliseconds);
                        if (timeoutInMs > 0)
                        {
                            goto TryAgain;
                        }
                    }
                    else
                    {
                        throw e; 
                    }
                }
            }
        }

        public byte[] SendRecv(byte[] pb, string IP, ushort port, int timeOut) 
        {
            return SendRecv(pb, new IPEndPoint(IPAddress.Parse(IP), port), timeOut);
        }

        public byte[] SendRecv(byte[] pb, IPEndPoint host, int timeOut)
        {
            Send(pb, host);
            return Recv(timeOut);
        }

        /// <summary>
        /// The callback function for use with RecvAsync.
        /// </summary>
        /// <param name="state">The state object passed in to RecvAsync.</param>
        /// <param name="buffer">The buffer passed in to RecvAsync.</param>
        /// <param name="length">The amount of data that was read into the buffer.</param>
        /// <param name="endpoint">The location that the packet came from.</param>
        /// <param name="connection_reset">True if the connection was reset, false if not.</param>
        /// <param name="exc">The exception, if any, that was thrown by EndReceiveFrom.</param>
        public delegate void RecvAsyncCallback (object state, byte[] buffer, int length, IPEndPoint endpoint, 
            bool connection_reset, Exception exc);

        protected class RecvAsyncState
        {
            public Socket Socket = null;
            public byte[] Buffer = null;
            public RecvAsyncCallback Callback = null;
            public object State = null;
            public EndPoint Location = new IPEndPoint(IPAddress.Any, 0);
            public bool ConnReset = false;
        }

        /// <summary>
        /// Asynchronously receives data from the socket.
        /// </summary>
        /// <param name="buffer">The buffer to fill with data. It is suggested to be 1500 bytes.</param>
        /// <param name="callback">The callback function.</param>
        /// <param name="state">The state object for use by the callback function.</param>
        public void RecvAsync (byte[] buffer, RecvAsyncCallback callback, object state)
        {
            RecvAsyncState state_obj = new RecvAsyncState();
            state_obj.Socket = udpSocket;
            state_obj.Buffer = buffer;
            state_obj.Callback = callback;
            state_obj.State = state;

            state_obj.Socket.BeginReceiveFrom(buffer, 0, buffer.Length, SocketFlags.None, ref state_obj.Location,
                RecvAsyncEnd, state_obj);
        }

        protected void RecvAsyncEnd (IAsyncResult result)
        {
            RecvAsyncState state = (RecvAsyncState) result.AsyncState;

            int read = 0;
            Exception exc = null;

            try
            {
                read = state.Socket.EndReceiveFrom(result, ref state.Location);
            }
            catch (SocketException e)
            {
                // WSAECONNRESET
                if (e.ErrorCode == 10054 && !state.ConnReset)
                {
                    state.ConnReset = true;
                    state.Socket.BeginReceiveFrom(state.Buffer, 0, state.Buffer.Length, SocketFlags.None,
                        ref state.Location, RecvAsyncEnd, state);
                    return;
                }
                else
                {
                    exc = e;
                }
            }
            catch (Exception e)
            {
                exc = e;
            }

            state.Callback(state.State, state.Buffer, read, (IPEndPoint) state.Location, state.ConnReset, exc);
        }

        #region IDisposable Members

        public void Dispose()
        {
            if (sock != null)
            {
                sock.Close();
                sock = null;
            }
        }

        #endregion
    }

    public class DeterministicRandom 
    {
        private Random      rand        = null;
        private int         seed        = 0;
        private long        iter        = 0;
        private long        iterStart   = 0;

        public DeterministicRandom()
        {
            SeedRandom();
        }

        public DeterministicRandom(int initialSeed)
        {
            Seed(initialSeed);
        }

        public void Reset()
        {
            rand = new Random(seed);
            iter = 0;
            iterStart = 0;
        }

        public void Seed(int s)
        {
            if (s == seed)
                return;
            seed = s;
            Reset();
        }

        public int SeedRandom()
        {
            seed = (int)DateTime.Now.Ticks;
            Reset();
            return seed;
        }

        public void JumpToIteration(long iteration)
        {
            if (iteration == iter || iteration < 0)
                return;
            else if (iteration < iter)
                Reset();
            for (iter = 0; iter < iteration; iter++)
            {
                rand.Next();
            }
            iterStart = iteration;
        }

        public int Next(int minValue, int maxValue)
        {
            iter++;
            return rand.Next(minValue, maxValue);
        }

        public int Next(int maxValue)
        {
            iter++;
            return rand.Next(maxValue);
        }

        public int Next()
        {
            iter++;
            return rand.Next();
        }

        public byte NextByte()
        {
            iter++;
            return (byte)(rand.Next() % 256);
        }

        public override string ToString()
        {
            return String.Format("DeterministicRandom seed={0}, start={1}, iter={2} (delta={3})", seed, iterStart, iter, iter - iterStart);   
        }

        // Packet fuzzing helper functions

        /// <summary>
        /// Changes random bytes in an array to random values
        /// </summary>
        /// <param name="packet"></param>
        /// <param name="packetLength"></param>
        /// <param name="iterations">The number of random bytes to change</param>
        public void MutateBytes(byte[] packet, int packetLength, int iterations)
        {
            for (int i = 0; i < iterations; i++)
            {
                int idx = Next(packetLength);
                byte val = NextByte();
                packet[idx] = val;
            }
        }




    }

}
