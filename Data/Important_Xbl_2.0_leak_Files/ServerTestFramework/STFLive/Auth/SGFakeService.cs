using System;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using System.IO;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Auth
{

    /// <summary>
    /// Acts like a fake service running behind the SG.  The SG tests will send data to this service,
    /// which much be configured in the SG. More details later on that. 
    /// 
    /// <sample>
    /// Payload structure:
    ///
    ///   Byte 1: action
    ///   Byte 2: sequence number
    ///   Remaining bytes are payload
    ///
    /// Put the following in an sgconfig.ini file that goes in ...\sgroot\sgcfg\.  This is a bare 
    /// minimum to make this work, the "real" XNetPerf tool needs more.
    /// 
    /// sgconfig.ini:
    ///    ; For XnetPerf
    ///    ; aka SG throughput stress tool
    ///
    ///    Service { Id 1129 Name XONLINE_SG_SITE_1_TEST_SERVICE }
    ///
    ///    ; Service 5 (C# test only)
    ///    Server { Id 334 Service XONLINE_SG_SITE_1_TEST_SERVICE Address { InterfaceId 1 Ip 10.20.201.254 Port 65421 } }
    ///    
    ///    ; Service 6
    ///    Server { Id 337 Service XONLINE_SG_SITE_1_TEST_SERVICE Address { InterfaceId 1 Ip 10.20.201.254 Port 65417 } }
    ///    
    ///    ; Server for testing SG notifications (client state update, title change, and deadxbox)
    ///    Server 
    ///    { 
    ///        Id 1 
    ///        Service XONLINE_SG_SITE_1_TEST_SERVICE 
    ///        NotifyUpdateUrl "/update.ashx"
    ///        NotifyTitleChangeUrl "/titlechange.ashx"
    ///        NotifyDeleteUrl "/delete.ashx"
    ///        Address { InterfaceId 1 Ip 10.20.201.254 Port 65000 }
    ///    }
    /// 
    /// Replace the IP address with the address of the computer in the DMZ running SGFakeService. The example
    /// above is for the re-wired client 17. You'll need the FakeSGService running on that machine listening
    /// on port 65417.  The client should send to port 337.
    /// 
    /// Also, the UODB must be configured so the KDC will authorize a user for service id 1129. Add
    /// rows to:
    ///     t_services
    ///     t_service_instances
    /// 
    /// </sample>
    /// 
    /// </summary>
    public class SGFakeService : IDisposable
    {
        // Our test service
        public const uint TEST_SERVICE_ID = 1129;

        // action is one of the following:
        //   0x80 = server drops packet
        //   0x81 = server reflects packet back to client
        //   0x82 = server drops packet and does fast (no recv) AuthData lookup
        //   0x83 = server reflects back to client and does fast (no recv)AuthData lookup
        //   0x84 = server sends back X packets to client
        //   0x85 = server does full AuthData lookup and sends result back to client
        //   0x86 = server reflects packet back to client. Packet includes timestamp & seq
        //   
        public enum ActionType
        {
            Drop = 0x80,
            Reflect = 0x81,
            DropAuthdata = 0x82,
            ReflectAuthdata = 0x83,
            SendBackX = 0x84,
            AuthdataLookup = 0x85,
            ReflectTimestamp = 0x86,
            ReflectOffset = 0x87,
            ReflectNATData = 0x88,
            TCPConnectTest = 0x89,
            SGInfoLookup = 0x8A,
            SgMsg = 0x8B,
        };

        
        // The client sends to the IServicePort on the SG, where it gets
        // mapped to the ZServicePort and sent to the service.
        public enum IServicePort
        {
            ServiceHttp = 1,        // Don't send to this, just used for notifications
            Service5 = 334,         // C# only
            Service6 = 337,
            Service7 = 340,
            Service8 = 343,
            Service9 = 346,
            Service10 = 349,
            Arbitration = 1000,
            ConnectionService = 26,
            TestRefl = 128,
            TestRefl2 = 129,
        };

        public enum ZServicePort
        {
            ServiceHttp = 65000,    // Http listener here for notifications
            Service5 = 65421,       // 333 for client (C# only)
            Service6 = 65417,       // 337 for client
            Service7 = 65413,       // 340 for client
            Service8 = 65409,       // 343 for client
            Service9 = 65405,       // 346 for client
            Service10 = 65401       // 349 for client
        };

       
        public Socket                   udpSocket       = null;
        public EndPoint                 remoteEP        = null;
        public IPEndPoint               localEP         = null;
        public EndPoint                 sgEP            = null;             // for communicating with the SG (SGMSG*)
        public byte[]                   recvBuffer      = new byte[1500];
        public int                      packetSize      = 0;
        public SimpleUdpSG              sgmsgUdp        = new SimpleUdpSG();
        
        protected SgMsgSpiReq           spireq          = new SgMsgSpiReq();

        // Fields from the packet
        private int                     action;
        private int                     seq;
        private int                     param;
        private uint                    bigseq;
        private ulong                   timestamp;

        // Cache the payload to make it faster when sending back arbitrary-sized payloads.  
        // We can send only a subset of this array for all possible sizes.
        private byte[]                  cachedPayload   = new byte[1500];

        public int TimeoutInMs
        {
            get
            {
                return (int)udpSocket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout);
            }
            set 
            {
                udpSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, value);
            }
        }

        public int PacketAction         { get { return action; } }
        public int PacketSequence       { get { return seq; } }
        public int PacketParam          { get { return param; } }
        public uint PacketBigSequence   { get { return bigseq; } }
        public ulong PacketTimestamp    { get { return timestamp; } }

        public ulong ConnectionId 
        {
            get
            {
                byte[] ip = ((IPEndPoint)remoteEP).Address.GetAddressBytes();
                int port = ((IPEndPoint)remoteEP).Port;
                ulong cid = 
                    (ulong)((ip[0] & 0xFF)        ) +
                    (ulong)((ip[1] & 0xFF)   <<  8) +
                    (ulong)((ip[2] & 0xFF)   << 16) +
                    (ulong)((ip[3] & 0xFF)   << 24) +
                    (ulong)((port  & 0xFFFF) << 32);
                return (ulong)cid;
            }
        }

        /// <summary>
        /// Constructor for use as SGINFO lookup only, don't care about listening on a port
        /// </summary>
        /// <param name="sgEPDatacenter">IP address of datacenter-facing NIC on the SG</param>
        public SGFakeService(IPEndPoint sgEPDatacenter) : this(0)
        {
            sgEP = sgEPDatacenter;
        }

        /// <summary>
        /// Constructor for use as a throughput reflector
        /// </summary>
        /// <param name="localPort">Local port to listen on</param>
        public SGFakeService(int localPort)
        {
            udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            localEP = new IPEndPoint(IPAddress.Any, localPort);
            remoteEP = new IPEndPoint(IPAddress.Any, 0);  // will be filled in by Recv
            udpSocket.Bind(localEP);
            
            // Set options
            // 256K buffers
            // 
            udpSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, 262144);
            udpSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, 262144);
        }

        /// <summary>
        /// Default constructor, will listen on Service6 port (65417)
        /// </summary>
        public SGFakeService() : this((int)ZServicePort.Service6)
        {
        }

        public int RecvFast()
        {
            try 
            {
                packetSize = 0;  // set to 0 before the long timeout next
                packetSize = udpSocket.ReceiveFrom(recvBuffer, ref remoteEP);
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
//                if (e.ErrorCode == 10054)
//                {
//                    packetSize = udpSocket.ReceiveFrom(recvBuffer, ref remoteEP);
//                }
                // Timed out
                if (e.ErrorCode == 10060)
                {
                    packetSize = 0;
                }
                else
                {
                    throw;
                }
            }
            return packetSize;
        }

        /// <summary>
        /// Called after Recv to handle the packet and take actions, if necessary
        /// </summary>
        public bool Process()
        {
            bool bRet = true;

            if (packetSize < 4)
                return false;

            action = (int)recvBuffer[0];
            seq = (int)recvBuffer[1];
            param = (int)recvBuffer[2];

            if (action == (int)ActionType.Drop)
            {
                bRet = true;
            }
            else if (action == (int)ActionType.DropAuthdata)
            {
                bRet = SGInfoSendRequest();
            }
            else if (action == (int)ActionType.Reflect)
            {
                // Optional param can specify size of reply instead of a simple reflection
                if (param > 0)
                {
                    // param is size we want divided by 8
                    int bytesToSend = param << 3;
                    int bytesSent = udpSocket.SendTo(cachedPayload, bytesToSend, SocketFlags.None, this.remoteEP);
                    bRet = (bytesSent == bytesToSend);
                }
                else
                {
                    bRet = Reflect();
                }
            }
            else if (action == (int)ActionType.ReflectAuthdata)
            {
                bRet = SGInfoSendRequest();
                Reflect();
            }
            else if (action == (int)ActionType.SendBackX)
            {
                // 3rd byte is count of packets * 10, so we can do up to 2550 per request
                // Return size will be the same as request size
                int numPackets = param * 10;

                // Make copy, cause it could change if another request comes in from a diff client
                EndPoint ep = new IPEndPoint(((IPEndPoint)remoteEP).Address, ((IPEndPoint)remoteEP).Port);

                PacketSender psThread = new PacketSender(this.udpSocket, ep, numPackets, this.packetSize);
                psThread.Go();
            }
            else if (action == (int)ActionType.AuthdataLookup)
            {
                if (param == 1)
                {
                    // Flush the receive buffer, really only useful for functional tests. 
                    // If you don't, the sgmsgUdp receive buffer is full of unread SpiData
                    // replies from the SG.
                    byte[] buffer = null;
                    int s = 0;
                    do
                    {
                        buffer = sgmsgUdp.RecvFast(0, out s);
                    } while (buffer != null);
                 }

                // Send request AND wait for reply, then send the reply back to the original
                // client.
                SgMsgSpiDataRepPacket spidataReply = GetSGInfo();
                if (spidataReply != null)
                {
                    // Bytes should be stored in sgmsgUdp
                    byte[] spirepbytes = (byte[])spidataReply;
                    bRet = Reflect(spirepbytes, spirepbytes.Length);
                }
            }
            else if (action == (int)ActionType.ReflectTimestamp)
            {
                // Optional param can specify size of reply instead of a simple reflection
                if (param > 0)
                {
                    // param is size we want divided by 8
                    int bytesToSend = param << 3;
                    int bytesSent = udpSocket.SendTo(cachedPayload, bytesToSend, SocketFlags.None, this.remoteEP);
                    bRet = (bytesSent == bytesToSend);
                }
                else
                {
                    bRet = Reflect();
                }
                AuthClientBase.GetTimestamp(recvBuffer, 4, out bigseq, out timestamp);
            }
            else if (action == (int)ActionType.ReflectOffset)
            {
                int shift = param << 2;

                if (packetSize <= shift)
                {
                    return false;
                }

                bRet = Reflect(recvBuffer, shift, packetSize - shift);
            }
            else if (action == (int)ActionType.ReflectNATData)
            {
                // write remote endpoint into buffer
                IPEndPoint temp = (IPEndPoint)remoteEP;
                Buffer.BlockCopy(temp.Address.GetAddressBytes(), 0, recvBuffer, 5, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(temp.Port), 0, recvBuffer, 9, 4);
                bRet = Reflect(recvBuffer, 1, 12);
            }
            else if (action == (int)ActionType.TCPConnectTest)
            {
                // pull the ip and port to connect to out
                byte[] ip_bytes = new byte[4];
                Buffer.BlockCopy(recvBuffer, 4, ip_bytes, 0, 4);
                IPAddress ip = new IPAddress(ip_bytes);

                Buffer.BlockCopy(recvBuffer, 8, ip_bytes, 0, 2);
                int port = (int)BitConverter.ToUInt16(ip_bytes, 0);

                recvBuffer[2] = CheckForTCPRST(ip, port);

                Reflect(recvBuffer, 3);
            }
            else
            {
                bRet = false;
            }
            return bRet;
        }

        public SgMsgSpiDataRepPacket GetSGInfo()
        {
            SGInfoSendRequest();
            return SGInfoGetReply();
        }

        public bool SGInfoSendRequest()
        {
            // Verify that we have received something
            if (remoteEP == null)
            {
                throw new Exception("SG endpoint or remote endpoint is null, have you received something from the SG?");
            }

            ushort port = (ushort)((IPEndPoint)remoteEP).Port;
            if (port == 0)
                return false;
            byte[] addrbytes = ((IPEndPoint)remoteEP).Address.GetAddressBytes();
            uint ipaddr = (uint)((addrbytes[3] << 24) | (addrbytes[2] << 16) | (addrbytes[1] << 8) | (addrbytes[0]));
            return SGInfoSendRequest(ipaddr, port);
        }

        public bool SGInfoSendRequest(uint clientIp, ushort clientPort)
        {
            // Request packet
            spireq.ReqNum            = 0;
            spireq.ClientPort        = NetConstants.HTONS((ushort)clientPort);
            spireq.ClientAddr.S_addr = clientIp;

            // Verify that we have received something
            if (remoteEP == null)
            {
                throw new Exception("SG endpoint or remote endpoint is null, have you received something from the SG?");
            }
            // Set endpoint for SG (DMZ NIC), uses port 0xFFFF
            //else if (this.sgEP == null)
            //{   this.sgEP = new IPEndPoint(((IPEndPoint)this.remoteEP).Address, 0xFFFF);
            //}
            this.sgEP = new IPEndPoint(((IPEndPoint)this.remoteEP).Address, 0xFFFF);
            
            // Send it
            //Global.RO.Debug("Making SpiData request to {0}", ((IPEndPoint)sgEP).ToString());
            spireq.Send((IPEndPoint)sgEP, sgmsgUdp);
            return true;
        }

        public SgMsgSpiDataRepPacket SGInfoGetReply()
        {
            // Receive reply packet
            SgMsgSpiDataRepPacket spidataReply = new SgMsgSpiDataRepPacket();
            if (spidataReply.Recv(2000, sgmsgUdp) == null)
            {
                //throw new SGNoReplyException("Timed out waiting for SPIDATA/SGINFO reply");
                return null;
            }
            return spidataReply;
        }

        /// <summary>
        /// Attempts to connect to a given ip and port using TCP.
        /// </summary>
        /// <param name="ip">The ip to connect to.</param>
        /// <param name="port">The port to connect to.</param>
        /// <returns>A byte indicating what happened.</returns>
        public byte CheckForTCPRST (IPAddress ip, int port)
        {
            using (Socket sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                try
                {
                    sock.Connect(ip, port);
                }
                catch (SocketException se)
                {
                    if (se.SocketErrorCode == SocketError.ConnectionRefused)
                    {
                        return (byte)0;
                    }
                    else
                    {
                        return (byte)2;
                    }
                }
                catch (Exception)
                {
                    return (byte)2;
                }

                return (byte)1;
            }
        }

        public bool Reflect()
        {
            return Reflect(this.recvBuffer, this.packetSize);
        }

        public bool Reflect(byte[] data, int datasize)
        {
            return udpSocket.SendTo(data, datasize, SocketFlags.None, this.remoteEP) == datasize;
        }

        public bool Reflect (byte[] data, int offset, int datasize)
        {
            return udpSocket.SendTo(data, offset, datasize, SocketFlags.None, this.remoteEP) == datasize;
        }

        public bool DoThroughput()
        {
            // Recv the chunk
            TimeoutInMs = 10000;
            RecvFast();

            if (packetSize == 0)
            {
                return false;
            }


            return Process();
        }

        #region IDisposable Members

        public void Dispose()
        {
            udpSocket.Close();
        }

        #endregion
    }

    class PacketSender : ThreadBase
    {
        public Socket       UdpSocket;
        public EndPoint     RemoteEP;
        public int          NumPackets;
        public int          PacketSize;

        public PacketSender(Socket sock, EndPoint remoteEP, int numPackets, int packetSize)
        {
            UdpSocket = sock;
            RemoteEP = remoteEP;
            NumPackets = numPackets;
            PacketSize = packetSize;
        }

        protected override void ThreadBody()
        {
            byte[] buffer = new byte[PacketSize];
            buffer[0] = (byte)SGFakeService.ActionType.SendBackX;
            buffer[1] = 0;
            for (int i = 0; i < NumPackets; i++)
            {
                UdpSocket.SendTo(buffer, PacketSize, SocketFlags.None, RemoteEP);
                // Increment seq number
                buffer[1] = (byte)((buffer[1] + 1) % 256);
            }            
        }
    }

    public class NotificationListener : XHttpListener
    {
        // "Fake" urls configured in SG
        public const string NotiUrl_Update = "update.ashx";
        public const string NotiUrl_TitleChange = "titlechange.ashx";
        public const string NotiUrl_Delete = "delete.ashx";

        private object CounterLock = new object();

        // How many batched messages (1 connection) from the SG
        public long BatchesUpdate = 0;
        public long BatchesTitleChange = 0;
        public long BatchesDelete = 0;

        public long BatchesTotal = 0;
        public long BytesTotal = 0;
        
        // How many messages total sent by SG (including batches)
        public long CountUpdate = 0;
        public long CountTitleChange = 0;
        public long CountDelete = 0;

        public NotificationListener() : base((int)SGFakeService.ZServicePort.ServiceHttp, -1, -1, false)
        {
        }

        public NotificationListener(int port) : base(port, -1, -1, false)
        {
        }

        public void ResetCounts()
        {
            lock (CounterLock)
            {
                CountUpdate = 0;
                CountTitleChange = 0;
                CountDelete = 0;
                BytesTotal = 0;
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="ReqData">Incoming data</param>
        /// <param name="ConIndex">index in the buffer where the content starts</param>
        /// <param name="conLen">length of data</param>
        /// <returns>if true, returns "200 OK" message; if false, returns "500 bad request"</returns>></returns>
        public override bool ProcessData(byte[] ReqData, int ConIndex, int conLen)
        {
            //Console.WriteLine("NotificationListener: ConIndex={0}, ConLen={1}", ConIndex, conLen);

            System.Threading.Interlocked.Increment(ref BatchesTotal);

            // The header appears to be from ReqData[0] to ReqData[ConIndex-1]
            string header = System.Text.Encoding.ASCII.GetString(ReqData, 0, ConIndex);
            
            // Increment counter for whole batch of messages, plus count of 
            // individual messages.  Remember,
            // ReqData[ConIndex+0] = (WORD)wType
            // ReqData[ConIndex+2] = (WORD)cbEnt
            // Thus ConLen / cbEnt is the count of messages in this batch

            int count = 0;
            if (conLen > 4)
            {
                int size = (ReqData[ConIndex+2]) + (ReqData[ConIndex+3] << 8);
                count = (int)(conLen / size);
            }

            lock (CounterLock)
            {
                BytesTotal += conLen;
                
                if (header.IndexOf(NotiUrl_Update) > 0)
                {
                    BatchesUpdate++;
                    CountUpdate += count;
                }
                if (header.IndexOf(NotiUrl_TitleChange) > 0)
                {
                    BatchesTitleChange++;
                    CountTitleChange += count;
                }
                if (header.IndexOf(NotiUrl_Delete) > 0)
                {
                    BatchesDelete++;
                    CountDelete += count;
                }
            }

            return true;
        }

    }


}
        
