using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using xonline.common.config;

// This is a modified copy of Larry's code, found in
// $corext\private\server\xds\test\functional\CReflectionRequest.cs
//
namespace ServerTestFramework.LiveService.Diagnostics
{
    public enum XDS_REQUEST_TYPES : ushort
    {
        SAMEIPPORT = 0,
        DIFFERENTIP_SAMEPORT = 1,
        SAMEIP_DIFFERENTPORT = 2,
        ICMP = 3,
        LOG = 4                     // not implemented
    }

    public abstract class SendablePacket
    {
        public abstract byte[] GetPacket();

        //public virtual byte[] SendRecv() { return SendRecv(Global.XEnv.GetVirtualInterface(VirtualInterface.xds), 2000); }
        //public virtual byte[] SendRecv(int timeOutMs) { return SendRecv(Global.XEnv.GetVirtualInterface(VirtualInterface.xds), timeOutMs); }
        public virtual byte[] SendRecv() { return SendRecv(Global.XEnv.GetVirtualInterface(VirtualInterface.xds), 2000); }
        public virtual byte[] SendRecv(int timeOutMs) { return SendRecv(Global.XEnv.GetVirtualInterface(VirtualInterface.xds), timeOutMs); }
        public virtual byte[] SendRecv(IPEndPoint host, int timeOutMS)
        {
            byte[] packet = GetPacket();
            byte[] response = SimpleUdp.SendRecv(packet, host, timeOutMS);
            return response;
        }

        /// <summary>
        /// Generate a random string of characters
        /// </summary>
        /// <param name="size">Lenght of string</param>
        /// <returns></returns>
        public static string GenerateRandomString( int size )
        {
            string result = "";
            byte[] randData = new byte[size];
            System.Text.ASCIIEncoding asci = new System.Text.ASCIIEncoding();

            System.Random rand = new System.Random();

            rand.NextBytes( randData );
            result = asci.GetString( randData );
            return result;
        }

    }


	/// <summary>
	/// Summary description for CReflectionRequest.
	///
	///
	/// </summary>
	public class CReflectionRequest : SendablePacket
	{
        /// <summary>
        /// Reflection Request, use this constructor for making bad packets
        /// </summary>
        /// <param name="pv">Protocol version</param>
        /// <param name="rt">Request type</param>
        /// <param name="rps">Return packet size</param>
        /// <param name="pl">Payload</param>
		public CReflectionRequest( ushort pv, ushort rt, ushort rps, string pl )
		{
            ASCIIEncoding asci = new ASCIIEncoding();

            _protocolVersion    = pv;
            _requestType        = rt;
            _returnPacketSize   = rps;
            _payload            = asci.GetBytes(pl);
		}

        /// <summary>
        /// Reflection Request, simple constructor
        /// </summary>
        /// <param name="rt">Request type</param>
        /// <param name="pl">Payload</param>
        public CReflectionRequest(ushort rt, string pl) : this(1, rt, (ushort)(CReflectionReply.PacketSize + pl.Length), pl)
        {
        }

        /// <summary>
        /// Reflection Request, simple constructor
        /// </summary>
        /// <param name="rt">Request type</param>
        /// <param name="payloadsize">Payload size, automatically generates a random string</param>
        public CReflectionRequest(ushort rt, int payloadSize) : this(1, rt, (ushort)(CReflectionReply.PacketSize + payloadSize), GenerateRandomString(payloadSize))
        {
        }

        /// <summary>
        /// Reflection Request, even simpler constructor
        /// </summary>
        /// <param name="payloadsize">Payload size, automatically generates a random string</param>
        public CReflectionRequest(int payloadSize) : this(1, (ushort)XDS_REQUEST_TYPES.SAMEIPPORT, (ushort)(CReflectionReply.PacketSize + payloadSize), GenerateRandomString(payloadSize))
        {
        }

        public CReflectionRequest( byte[] msg )
        {
            MemoryStream ms         = new MemoryStream( msg, false );
            BinaryReader br         = new BinaryReader( ms );
            ushort lengthOfPayload  = 0;

            _protocolVersion        = br.ReadUInt16();
            _requestType            = br.ReadUInt16();
            _returnPacketSize       = br.ReadUInt16();
            lengthOfPayload         = br.ReadUInt16();
            _payload                = br.ReadBytes( lengthOfPayload );
        }

        public override byte[] GetPacket()
        {
            MemoryStream ms = new MemoryStream();
            BinaryWriter bw = new BinaryWriter( ms );
            byte[] packet = null;

            ms.SetLength( _returnPacketSize );

            // write the data to the stream.
            bw.Write( _protocolVersion );
            bw.Write( _requestType );
            bw.Write( _returnPacketSize );
            bw.Write( (ushort)(_payload.Length) );
            bw.Write( _payload );

            // Shrink those shorter packets
            ms.SetLength( _returnPacketSize );

            bw.Close();

            packet = ms.ToArray();

            return packet;
        }

        public bool VerifyReply( )
        {
            if (reply == null)
            {
                Global.RO.Debug("No reply");
                return false;
            }

            // ensure the size
            if ( reply.LengthOfPayload != _payload.Length )
            {
                Global.RO.Debug("Length of payload mismatch, got {0}, expected {1}",
                    reply.LengthOfPayload, _payload.Length);
                return false;
            }

            // ensure the length of the payload.
            for ( int nX = 0; nX < reply.LengthOfPayload; nX++ )
            {
                if ( reply.Payload[nX] != _payload[nX] )
                {
                    Global.RO.Debug("Payload mismatch at index {0}", nX);
                    return false;
                }
            }
            return true;
        }

        public static bool operator ==(CReflectionRequest obj1, CReflectionRequest obj2 )
        {
            // true if all values are equal.
            return (
                    obj1._requestType       == obj2._requestType &&
                    obj1._protocolVersion   == obj2._protocolVersion &&
                    obj1._returnPacketSize  == obj2._returnPacketSize &&
                    obj1._payload           == obj2._payload
                    );
        }

        public static bool operator !=(CReflectionRequest obj1, CReflectionRequest obj2 )
        {
            // true if all values are equal.
            return !( obj1 == obj2 );
        }

        public override bool Equals(object obj)
        {
            // true if all values are equal.
            return ( this == (CReflectionRequest)obj );
        }

        public override int GetHashCode()
        {
            // true if all values are equal.
            return ( (int)_protocolVersion * (int)_requestType * (int)_returnPacketSize );
        }

        public bool SendRecvVerify(int timeOutMs)
        {
            reply = null;
            byte[] response = SendRecv(timeOutMs);
            if (response != null && response.Length > 0)
            {
                reply = new CReflectionReply(response);
            }
            return VerifyReply();
        }

        public void SetPayload(int size)
        {
            SetPayload(GenerateRandomString(size));
        }

        public void SetPayload(string pl)
        {
            ASCIIEncoding asci  = new ASCIIEncoding();
            _payload            = asci.GetBytes(pl);
            _returnPacketSize   = (ushort)(_payload.Length + CReflectionReply.PacketSize);
        }

        public ushort  _protocolVersion;
        public ushort  _requestType;
        public ushort  _returnPacketSize;
        // public ushort _lengthOfPayload;  // no need to store, but is part of packet
        public byte[]  _payload;

        // Not part of packet
        public static int PacketSize = 8;
        public CReflectionReply reply = null;
	}

    /// <summary>
    /// Summary description for CICMPRequest.
    ///
    ///
    /// </summary>
    public class CICMPRequest : SendablePacket
    {
        /// <summary>
        /// ICMP Request constructor, use this for making bad packets
        /// </summary>
        /// <param name="pv">Protocol version</param>
        /// <param name="rt">Request type</param>
        /// <param name="signature">Signature</param>
        /// <param name="ts">Timestamp</param>
        /// <param name="packetsize">Packet size</param>
        public CICMPRequest( ushort pv, ushort rt, byte[] signature, ulong ts , uint packetsize )
        {
            _protocolVersion    = pv;
            _requestType        = rt;
            _signature          = signature;
            _timestamp          = ts;
            _packetsize         = packetsize;
        }

        /// <summary>
        /// ICMP Request, simple constructor
        /// </summary>
        /// <param name="reply">Reply packet from a Reflection Request call</param>
        public CICMPRequest(CReflectionReply reply) : this(1, (ushort)XDS_REQUEST_TYPES.ICMP, reply.Signature, reply.TimeStamp, (uint)CICMPRequest.PacketSize)
        {
        }

        /// <summary>
        /// Both parameters must come from a CReflectionReply message
        /// </summary>
        /// <param name="signature"></param>
        /// <param name="timestamp"></param>
        public void SetTimestamp(byte[] signature, ulong timestamp)
        {
            _signature = signature;
            _timestamp = timestamp;

            // So we can determine the age of this packet
            _localtimestamp = System.DateTime.Now.Ticks;
        }

        public override byte[] GetPacket()
        {
            MemoryStream ms = new MemoryStream();
            BinaryWriter bw = new BinaryWriter( ms );
            byte[] packet = null;

            ms.SetLength( _packetsize );

            // write the data to the stream.
            bw.Write( _protocolVersion );
            bw.Write( _requestType );
            bw.Write( _signature );
            bw.Write( _timestamp );

            // Shrink those shorter packets
            ms.SetLength( _packetsize );

            bw.Close();

            packet = ms.ToArray();

            return packet;
        }

        public bool SendRecvVerify(int timeOutMs)
        {
            byte[] response;

            // We can't receive ICMP packets, to verify it's being sent we have to use NetMon.
            // It's possible we can detect the "Port Unreachable" message here, though.....
            // Update: it seems we can, due to a somewhat boneheaded Winsock implementation
            // that throws an exception (Connection Reset) when we get one of these packets.
            // UDP is connectionless, which is why I say this is somewhat boneheaded.
            try
            {
                response = SendRecv(timeOutMs);
            }
            catch (System.Net.Sockets.SocketException e)
            {
                // WSAECONNRESET
                // This happens when we receive an ICMP Port Unreachable packet.
                // WinSock is kinda stupid here -- this is a *connectionless* protocol
                // after all so it should just swallow a connection reset message. However,
                // for our ICMP tests, this is quite useful. I'm pretty sure this behavior
                // is consistent, so if we are receiving ICMP Port Unreachable messages,
                // this exception WILL be thrown.
                if (e.ErrorCode == 10054)
                {
                    // Got a reply.
                    return true;
                }
                else
                {
                    throw e;
                }
            }

            if (response == null)
            {
                // Got no reply. Let caller determine if this is expected or not.
                return false;
            }
            else
            {
                // Got a UDP reply. This is definitely not expected.
                throw new UnexpectedTestResultException("Got ICMP reply, length is " + response.Length);
            }
        }

        public ushort  _protocolVersion;
        public ushort  _requestType;
        public byte[]  _signature;         // 20 bytes
        public ulong   _timestamp;
        
        public uint    _packetsize;        // not part of packet
        public long    _localtimestamp;    // not part of packet

        public static int PacketSize = 32;
    }

    /// <summary>
    /// Reply packet for Reflection request
    ///
    ///
    /// </summary>
    public class CReflectionReply
    {
        public CReflectionReply( byte[] reply )
        {
            MemoryStream ms     = new MemoryStream( reply, false );
            BinaryReader br     = new BinaryReader( ms );

            _signature          = br.ReadBytes( 20 );
            _timestamp          = br.ReadUInt64();
            _clientSourceIP     = br.ReadUInt32();
            _clientSourcePort   = br.ReadUInt16();
            _lengthOfPayload    = br.ReadUInt16();
            _payload            = br.ReadBytes( _lengthOfPayload );
        }

        public byte[] Signature
        {
            get { return _signature; }
        }

        public ulong TimeStamp
        {
            get { return _timestamp; }
        }

        public uint ClientSrcIP
        {
            get { return _clientSourceIP; }
        }

        public ushort ClientSrcPort
        {
            get { return _clientSourcePort; }
        }

        public ushort LengthOfPayload
        {
            get { return _lengthOfPayload; }
        }

        public byte[] Payload
        {
            get { return _payload; }
        }

        private byte[]  _signature;             // 20 bytes
        private ulong   _timestamp;
        private uint    _clientSourceIP;
        private ushort  _clientSourcePort;
        private ushort  _lengthOfPayload;
        private byte[]  _payload;

        public static int PacketSize = 36;
    }

}
