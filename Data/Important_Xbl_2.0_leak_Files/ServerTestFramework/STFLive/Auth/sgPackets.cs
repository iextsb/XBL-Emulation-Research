using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.common.service;

namespace ServerTestFramework.LiveService.Auth
{

    /// <summary>
    /// Kerb Constants
    /// </summary>
    public class KC
    {
        //public const uint   TEST_SPI_INIT       = 0x8D111100;
        public const int    k_MaxUDPPayload     = 1472;
        public const int    k_MaxXSPPayload     = 1472 - (4 + 12);  // spihdr + tail (+ padding room?)
        public const int    k_dwDHKeySize       = 96;
        public const int    k_APRequestSize     = 735;      // was 732; was 718;   // no bigger than 1300
        public const int    k_APResponseSize    = 115;      // was 800;   // no bigger than 800
        public const int    k_QuickTimeout      = 2000;     // in milliseconds
        public const int    k_LongTimeout       = 5000;     // in milliseconds
    }

    /// <summary>
    /// SG Constants
    /// </summary>
    public class SGC
    {
        public const uint sg_MinXbToSGInitPacketSize   = 1332; //the initial keyex packet size to the sg has to be at least this length
    }

#if false
    public abstract class SgPacket 
    {
        public SgPacket()
        {
        }

        public abstract void WriteStream(BinaryWriter);
        public abstract void ReadStream(BinaryReader);

        public void GetBytes(byte[] buffer, int index, int count)
        {
            MemoryStream ms = new MemoryStream(buffer, index, count);
            BinaryWriter bw = new BinaryWriter(ms);
            WriteStream(bw);
        }

        public void SetBytes(byte[] buffer, int index, int count)
        {
            MemoryStream ms = new MemoryStream(buffer, index, count);
            BinaryReader br = new BinaryReader(ms);
            ReadStream(br);
        }
    }
#endif



    #region SendablePacket and SGPacket





    /// <summary>
    /// Extend this class if your packet can be sent and received via a UDP socket.
    /// </summary>
    public class SendablePacket : WireDataIncludeBase
    {
        [WireInfo(Serialize=false)]
        protected int       recvSize        = 0;
        
        [WireInfo(Serialize=false)]
        protected byte[]    recvBuf         = null;
        
        [WireInfo(Serialize=false)]
        public SimpleUdpSG  simpleUdp       = null;

        /// <summary>
        /// Called just after receiving the bytes but before sending them to Wiredata. Override
        /// this as necessary to verify the received bytes are the expected ones. Generally, this
        /// can be done by looking at the first few bytes of the stream, if the packet specifies its
        /// type, or by looking at the stream length.
        /// </summary>
        /// <returns>true is this is the correct packet, false if we should try the Recv() again.</returns>
        public virtual bool Check()
        {
            return true;
        }

        /// <summary>
        /// Send this packet on its way.
        /// </summary>
        /// <param name="remoteHost"></param>
        public virtual void Send(IPEndPoint remoteHost, SimpleUdpSG udp)
        {
            simpleUdp = udp;
            if (remoteHost == null)
            {
                throw new Exception("remoteHost is null, unable to send packet");
            }
            byte[] packet = (byte[])this;
            simpleUdp.Send(packet, remoteHost);
        }

        public virtual void Send(IPEndPoint remoteHost)
        {
            if (simpleUdp == null)
                throw new Exception("Unable to use shortcut Send() since the UDP socket is null");
            Send(remoteHost, simpleUdp);
        }

        /// <summary>
        /// Used internally for recursive receives, in order to throw away unexpected packets and 
        /// try again.
        /// </summary>
        /// <param name="timeoutInMs"></param>
        /// <param name="recvAttempts"></param>
        /// <returns></returns>
        protected virtual byte[] RecvHelp(int timeoutInMs, SimpleUdpSG udp, int recvAttempts)
        {
            if (recvAttempts <= 0)
            {
                return null;
            }
            recvBuf = udp.RecvFast(timeoutInMs, out recvSize);
            if (recvBuf != null && recvSize > 0)
            {
                // Make sure this is the type of reply we're expecting before we go blindly filling
                // the WireData structure
                if (!Check())
                {
                    return RecvHelp(timeoutInMs, udp, recvAttempts-1);
                }
                ReadBytes(recvBuf, recvSize);
            }
            return recvBuf;
        }

        /// <summary>
        /// Wait for data to come in on this socket, then serialize the received bytes to this Wiredata
        /// object. It is assumed we are expecting exactly 1 type of packet to come back, so we'll retry
        /// up to a finite number of times if we get an unexpected packet type, as verified by Check().
        /// </summary>
        /// <param name="timeoutInMs"></param>
        /// <returns></returns>
        public virtual byte[] Recv(int timeoutInMs, SimpleUdpSG udp)
        {
            return RecvHelp(timeoutInMs, udp, 8);
        }

        public virtual byte[] Recv(int timeoutInMs)
        {
            if (simpleUdp == null)
                throw new Exception("Unable to use shortcut Recv() since the UDP socket is null");
            return RecvHelp(timeoutInMs, simpleUdp, 8);
        }

        /// <summary>
        /// Converts a SendablePacket to an XspBuffer.  Uses the buffer array to write to, saving an
        /// alloc/copy over using operator byte[].
        /// </summary>
        public static explicit operator XspBuffer (SendablePacket packet)
        {
            XspBuffer ans = null;

            try
            {
                ans = XspBufferManager.Allocate();

                MemoryStream ms = new MemoryStream(ans.RawBuffer);
                packet.WriteStream(new BinaryWriter(ms));

                ans.RawBufferLength = (uint)ms.Position;
            }
            catch
            {
                if (ans != null) { XspBufferManager.Free(ans); }
                throw;
            }

            return ans;
        }
    }

    /// <summary>
    /// All SG based packets will likely extend this, such as SECMSG*, SGMSG*, and KEYEX* messages.
    /// Of course, any packet that has Type and cbEnt fields at the beginning may extend it. Be sure
    /// to set these two fields before serializing into this class, since Check() will use these
    /// fields to verify the incoming byte stream.
    /// </summary>
    public class SGPacket : SendablePacket
    {
        public short                    Type            = 0;                //    See    KEYEX_TYPE_* and SECMSG_TYPE_*
        public short                    cbEnt           = 0;                //    Size of    this entry (including header)

        public const int SIZE = 4;

        public SGPacket()
        {
            cbEnt = SIZE;
        }

        public SGPacket(short type, short cbent)
        {
            Type = type;
            cbEnt = cbent;
        }

        public SGPacket(int type, int cbent)
        {
            Type = (short)type;
            cbEnt = (short)cbent;
        }

        public override bool Check()
        {
            if (this.recvSize < 4)
                return false;

            short type = (short)(recvBuf[0] + (recvBuf[1] << 8));
            short size = (short)(recvBuf[2] + (recvBuf[3] << 8));
            
            if (type != this.Type || size != this.cbEnt)
                return false;

            return true;
        }
      
    }

    #endregion

    #region XspPacket and header

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class XspHeader : WireData
    {
        public  const uint XSP_TYPE_SEC        = 0; // Packet is in SecMsg format
        public  const uint XSP_TYPE_TCP_0      = 1; // packet is in TCP format (0 byte ports)
        public  const uint XSP_TYPE_TCP_1      = 2; // Packet is in TCP format (1 byte ports)
        public  const uint XSP_TYPE_TCP_2      = 3; // Packet is in TCP format (2 byte ports)
        public  const uint XSP_TYPE_UDP_0      = 4; // packet is in UDP format (0 byte ports)
        public  const uint XSP_TYPE_UDP_1      = 5; // Packet is in UDP format (1 byte ports)
        public  const uint XSP_TYPE_UDP_2      = 6; // Packet is in UDP format (2 byte ports)
        public  const uint XSP_TYPE_VDP_0      = 7; // Packet is in VDP format (0 byte ports)
        public  const uint XSP_TYPE_VDP_1      = 8; // Packet is in VDP format (1 byte ports)
        public  const uint XSP_TYPE_VDP_2      = 9; // Packet is in VDP format (2 byte ports)
        public  const uint XSP_TYPE_VDP_VO_0   = 10; // Packet is in VDP voice-only format (0 byte ports)
        public  const uint XSP_TYPE_VDP_VO_1   = 11; // Packet is in VDP voice-only format (1 byte ports)
        public  const uint XSP_TYPE_VDP_VO_2   = 12; // Packet is in VDP voice-only format (2 byte ports)
        public  const uint XSP_TYPE_VDP_DO_0   = 13; // Packet is in VDP data-only format (0 byte ports)
        public  const uint XSP_TYPE_VDP_DO_1   = 14; // Packet is in VDP data-only format (1 byte ports)
        public  const uint XSP_TYPE_VDP_DO_2   = 15; // Packet is in VDP data-only format (2 byte ports)
        public  const uint XSP_TYPE_MAX        = 15; // Highest packet type defined
        public  const uint XSP_TYPE_MASK       = 0x0F; // Packet type mask
        public  const uint XSP_DATPAD_MASK     = 0xE0; // Payload padding in bytes
        public  const byte XSP_DATPAD_SHIFT    = 5;    // How far left to shift payload padding
        public  const uint XSP_DATPADEX_MASK   = 0x10; // Payload padding (high bit of 16 byte blocks)
        public  const byte XSP_DATPADEX_SHIFT  = 1;    // How far left to shift payload padding

        public  const uint XSP_SPI_MASK        = 0xFFFFFF00; // SPI occupies the top 24 bits
        public  const uint XSP_FLAGS_MASK      = 0x000000FF; // Flags occupies the low 8 bits

        [FuzzData(Probability=1.0, RandomBytes=true)]
        public uint        SpiAndFlags         = 0;

        public XspHeader(int spi)
        {
            SpiAndFlags = (uint)spi;
        }

        public XspHeader(uint spi)
        {
            SpiAndFlags = (uint)spi;
        }

        public XspHeader(byte[] data)
        {
            // data.Length should be >= 4
            SpiAndFlags = (uint)(data[0] + (data[1] << 8) + (data[2] << 16) + (data[3] << 24));
        }

        public uint GetSpi()
        {
            return (SpiAndFlags & XSP_SPI_MASK);
        }

        public uint GetFlags()
        {
            return (SpiAndFlags & XSP_FLAGS_MASK);
        }

        public uint GetPadding()
        {
            return 
                ((SpiAndFlags & XSP_DATPAD_MASK) >> XSP_DATPAD_SHIFT) |
                ((SpiAndFlags & XSP_DATPADEX_MASK) >> XSP_DATPADEX_SHIFT);
        }

        public uint GetXspType()
        {
            return (SpiAndFlags & XSP_TYPE_MASK);
        }

        public void SetPadding(uint bytesOfPadding)
        {
            // Clear out existing pad
            SpiAndFlags &= ~(XSP_DATPAD_MASK | XSP_DATPADEX_MASK);

            // Set padding
            SpiAndFlags |= 
                (bytesOfPadding << XSP_DATPAD_SHIFT) & XSP_DATPAD_MASK |
                (bytesOfPadding << XSP_DATPADEX_SHIFT) & XSP_DATPADEX_MASK;

        }

        public void SetType(uint type)
        {
            // Clear out existing type
            SpiAndFlags &= ~XSP_TYPE_MASK;

            // Set it
            SpiAndFlags |= (type & XSP_TYPE_MASK);
        }
    }

    public class XspPacket : SendablePacket
    {
        // Packet layout:
        //   -- nethdrs, skip for simple packet (this one) --
        //   EnetHdr            (14 bytes)
        //   IpHdr              (20 bytes)
        //   UdpHdr             (8 bytes)
        //   -- begin data --
        //   SpiRecv            (4 bytes)
        //   -- encrypted message --
        //   message            (<= 1464 bytes)
        //   -- tail, encrypted and hashed --
        //   loword(SeqXmit)    (2 bytes)
        //   hiword(SeqXmit)    (2 bytes)
        //   SpiRecv            (4 bytes)
        //   dwZero             (4 bytes, set to 0)

        protected XspHeader     SpiRecv = new XspHeader(0);

        // Either this is set...
        protected SecMsgHeader  secmsg = null;

        // Or this is set (for other, non-SecMsg, XSP packets)
        protected byte[]        datamessage = null;
        protected int           datamessageLength = 0;

        // This is optionally set for non-SecMsg messages.  It will be a UDP or TCP header.
        [WireInfo(ForceSerialize=true)]
        [FuzzArray(Fuzz=true, Probability=0.25, RandomBytes=true, ElementProbability=0.2, LengthProbability=0.1)]
        protected byte[]        extraBytes = null;
        protected ushort        sourcePort = 0;
        protected ushort        destPort = 0;

        // Holds either the encrypted or decrypted XSP packet payload
        [WireInfo(ForceSerialize=true)]
        [FuzzArray(Fuzz=true, Probability=0.25, RandomBytes=true, ElementProbability=0.2, LengthProbability=0.1)]
        protected byte[]        payload;
        protected bool          bIsEncrypted = false;
        
        protected uint          Sequence;
        [WireInfo(ForceSerialize=true)]
        [FuzzData(Fuzz=true, Probability=0.25, RandomBytes=true)]
        protected ushort        SeqLo;
        protected ushort        SeqHi;
        protected BinaryWriter  preTail = null;
        [WireInfo(ForceSerialize=true)]
        [FuzzArray(Fuzz=true, Probability=0.25, RandomBytes=true, ElementProbability=0.2, LengthProbability=0.1)]
        protected byte[]        hashedTail = null;

        protected SecReg        keys;

        public XspHeader SpiHeader
        {
            get { return SpiRecv; }
        }

        public SecMsgHeader SecMsg
        {
            get { return secmsg; }
            set { secmsg = value; }
        }

        public byte[] Message
        {
            get { return datamessage; }
        }

        public int MessageLength 
        {
            get { return datamessageLength; }
        }

        public uint XspType
        {
            get { return SpiRecv.GetXspType(); }
        }

        public uint Padding
        {
            get { return SpiRecv.GetPadding(); }
        }

        public uint SequenceNumber
        {
            get { return Sequence; }
            set 
            { 
                Sequence = value; 
                this.SeqLo = (ushort)(Sequence & 0x0000FFFF);
                this.SeqHi = (ushort)((Sequence >> 16) & 0x0000FFFF);
            }
        }

        public ushort SourcePort
        {
            get { return sourcePort; }
        }

        public ushort DestPort
        {
            get { return destPort; }
        }

        public byte[] Payload
        {
            get { return payload; }
        }

        public byte[] HashedTail
        {
            get { return hashedTail; }
        }

        public void SetSecKeys(SecReg keys)
        {
            this.keys = keys;
            this.SpiHeader.SpiAndFlags = (keys.SpiRecv & XspHeader.XSP_SPI_MASK) | this.XspType;
        }

        /// <summary>
        /// Use this constructor for receiving Xsp packets
        /// </summary>
        /// <param name="keys"></param>
        public XspPacket(SecReg keys)
        {
            this.keys = keys;
        }

        /// <summary>
        /// Use this constructor for any SecMsg type message
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="keys"></param>
        /// <param name="SeqXmit"></param>
        public XspPacket(SecMsgHeader msg, SecReg keys, uint SeqXmit) 
        {
            this.SpiRecv.SpiAndFlags = keys.SpiRecv;
            this.SpiRecv.SetType(XspHeader.XSP_TYPE_SEC);
            this.SequenceNumber = SeqXmit;
            this.keys = keys;

            this.secmsg = msg;
            this.extraBytes = null;
            byte[] msgbytes = (byte[])msg;
            //this.dataPayloadSize = msgbytes.Length;
            Encrypt(msgbytes);
        }

        /// <summary>
        /// Use this constructor for any SecMsg type message. Use for funky messages.
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="keys"></param>
        /// <param name="SeqXmit"></param>
        public XspPacket(byte[] msgBytes, SecReg keys, uint SeqXmit) 
        {
            this.SpiRecv.SpiAndFlags = keys.SpiRecv;
            this.SpiRecv.SetType(XspHeader.XSP_TYPE_SEC);
            this.SequenceNumber = SeqXmit;
            this.keys = keys;

            this.secmsg = null;
            this.extraBytes = null;
            //this.dataPayloadSize = msgBytes == null ? 0 : msgBytes.Length;
            Encrypt((byte[])msgBytes);
        }


        /// <summary>
        /// Use this constructor for sending any non-SecMsg type message. This will automatically build
        /// the extra bytes needed for the UDP_1, UDP_2, etc, header.
        /// </summary>
        /// <param name="msgBytes"></param>
        /// <param name="xspType"></param>
        /// <param name="keys"></param>
        /// <param name="SeqXmit"></param>
        public XspPacket(byte[] msgBytes, uint xspType, int srcPort, int dstPort, SecReg keys, uint SeqXmit)
        {
            this.SpiRecv.SpiAndFlags = keys.SpiRecv;
            this.SpiRecv.SetType(xspType);
            this.SequenceNumber = SeqXmit;
            this.keys = keys;

            this.secmsg = null;
            //this.dataPayloadSize = msgBytes == null ? 0 : msgBytes.Length;
            BuildInsideHeaderBytes((ushort)srcPort, (ushort)dstPort);
            Encrypt(msgBytes);
        }

        public void Clear()
        {
            secmsg = null;
            datamessage = null;
            datamessageLength = 0;
            extraBytes = null;
            sourcePort = 0;
            destPort = 0;
        }

        /// <summary>
        /// Set payload and hashedTail members
        /// </summary>
        /// <param name="message"></param>
        public void Encrypt(byte[] message)
        {
            // Optimistic no-padding situation
            payload = message;

            // Pad up to blocksize byte boundary, required for encryption
            int  pad                = 0;
            int  totalMessageLength = message.Length;
            uint blockSize          = keys.BlockSize;
            if (blockSize > 0)
            {
                pad = (int)(blockSize - (totalMessageLength % blockSize));
                if (pad == blockSize)
                    pad = 0;

                if (pad > 0)
                {
                    // @@@ omg, we should really make this more efficient
                    totalMessageLength += pad;
                    payload = new byte[totalMessageLength];
                    message.CopyTo(payload, 0);
                }

                // If we have extra bytes to add to this message, and there's padding room available,
                // we need to copy the bytes over.
                if (pad > 0 && extraBytes != null && extraBytes.Length > 0)
                {
                    int bytesToCopy = (extraBytes.Length > pad) ? pad : extraBytes.Length;
                    Array.Copy(extraBytes, 0, payload, payload.Length - bytesToCopy, bytesToCopy);
                }
            
                // Calculate the IV
                byte[] abIv = keys.CalcIvAtSeq(keys.IvXmit, Sequence);

                // Encrypt payload
                keys.Crypt(true, abIv, payload, payload.Length);
                bIsEncrypted = true;
            }

            // Set padding in SPI header even if 0
            SpiRecv.SetPadding((uint)pad);

            // Encrypt and hash the tail
            //
            // First build the weird half-tail array
            if (hashedTail == null || preTail == null)
            {
                hashedTail = new byte[10];  // hiword(SeqXmit) [2 bytes] + SPI [4 bytes] + zero [4 bytes]
                preTail = new BinaryWriter(new MemoryStream(8));
            }
            else
            {
                preTail.Seek(0, SeekOrigin.Begin);
            }

            // preTail always includes the SeqLo, SeqHi, and Spi fields
            // It optionally includes the "extra" bytes (tcp, udp headers that don't fit 
            // in the padding)
            // Additionally, we need it to be a multiple of 4 bytes in length
            // or the hash will not match the SG.
            int extraHashZeros = 0;

            if (extraBytes != null && extraBytes.Length > 0)
            {
                int bytesToHash = extraBytes.Length - pad;
                if (bytesToHash > 0)
                {
                    // Only hash the stuff that didn't fit into the padding
                    preTail.Write(extraBytes, pad, bytesToHash);

                    // the number of bytes required to round up to a multiple of 4
                    extraHashZeros = (4 - (bytesToHash & 0x3)) & 0x3;
                }
            }
            preTail.Write(SeqLo);
            preTail.Write(SeqHi);
            preTail.Write(SpiRecv.SpiAndFlags);
            if (extraHashZeros > 0)
            {
                preTail.Write(new byte[4], 0, extraHashZeros);
            }
            byte[] pb1 = (preTail.BaseStream as MemoryStream).ToArray();
            AuthClientBase.XcHmac4(
                keys.KeyShaXmit,
                keys.KeyShaXmit.Length,
                pb1,
                pb1.Length,
                payload,
                payload.Length,
                null, 
                0,
                null,
                0,
                hashedTail,
                hashedTail.Length);
            
        }


        /// <summary>
        /// Sets secmsg and Sequence members
        /// </summary>
        public void Decrypt()
        {
            // Verify SPI is what we expect
            if (SpiRecv.GetSpi() != (this.keys.SpiXmit & XspHeader.XSP_SPI_MASK))
            {
                throw new SGException("Got SECMSG with wrong SPI, expected 0x{0:X}, got 0x{1:X}", keys.SpiXmit, SpiRecv.SpiAndFlags);
            }

            if (keys.Cipher != SecReg.CipherType.NULL)
            {
                // Calculate IV
                byte[] abIv = keys.CalcIvAtSeq(keys.IvRecv, SequenceNumber);

                // Decrypt the data goodness
                this.keys.Crypt(false, abIv, this.payload, this.payload.Length);
            }

            // payload now holds the decrypted message
            bIsEncrypted = false;

            // Trim off padding
//            if (SpiRecv.GetPadding() > 0)
//            {
//                decryptedMessage = new byte[payload.Length - SpiRecv.GetPadding()];
//                Array.Copy(payload, 0, decryptedMessage, 0, decryptedMessage.Length);
//            }

            // Is this a SECMSG*?
            if ((SpiRecv.GetFlags() & XspHeader.XSP_TYPE_MASK) == XspHeader.XSP_TYPE_SEC)
            {
                secmsg = SecMsgHeader.CreatePacket(payload);
            }
                // If not, then it's a UDP*, TCP*, VDP* message
            else
            {   
                this.datamessageLength = (int)(payload.Length - SpiRecv.GetPadding());
                this.datamessage = payload;
            }

            // I don't really care about the tail 
        }

        public static int GetInsideHeaderLength(uint xsptype)
        {
            switch (xsptype)
            {
                case XspHeader.XSP_TYPE_SEC:
                    return 0;
                case XspHeader.XSP_TYPE_UDP_0:
                    return 0;
                case XspHeader.XSP_TYPE_UDP_1: 
                    return 2;
                case XspHeader.XSP_TYPE_UDP_2: 
                    return 4;
                case XspHeader.XSP_TYPE_TCP_0:
                case XspHeader.XSP_TYPE_TCP_1:
                case XspHeader.XSP_TYPE_TCP_2:
                case XspHeader.XSP_TYPE_VDP_0:
                case XspHeader.XSP_TYPE_VDP_1:
                case XspHeader.XSP_TYPE_VDP_2:
                case XspHeader.XSP_TYPE_VDP_DO_0:
                case XspHeader.XSP_TYPE_VDP_DO_1:
                case XspHeader.XSP_TYPE_VDP_DO_2:
                case XspHeader.XSP_TYPE_VDP_VO_0:
                case XspHeader.XSP_TYPE_VDP_VO_1:
                case XspHeader.XSP_TYPE_VDP_VO_2:
                default:
                    throw new SGException("XspType {0} not yet implemented in BuildInsideHeader", xsptype);
            }
        }


        public void BuildInsideHeaderBytes(ushort srcPort, ushort dstPort)
        {
            this.extraBytes = BuildInsideHeader(srcPort, dstPort);
        }

        public byte[] BuildInsideHeader(ushort srcPort, ushort dstPort)
        {
            BinaryWriter bwExtra;
            
            // Save ports
            this.sourcePort = srcPort;
            this.destPort = dstPort;

            int insideHeaderLength = GetInsideHeaderLength(this.XspType);
            switch (this.XspType)
            {
                case XspHeader.XSP_TYPE_SEC:
                    return null;
                case XspHeader.XSP_TYPE_UDP_0:
                    return null;
                case XspHeader.XSP_TYPE_UDP_1: 
                    bwExtra = new BinaryWriter(new MemoryStream(insideHeaderLength));
                    bwExtra.Write((byte)sourcePort);
                    bwExtra.Write((byte)destPort);
                    break;
                case XspHeader.XSP_TYPE_UDP_2: 
                    bwExtra = new BinaryWriter(new MemoryStream(insideHeaderLength));
                    bwExtra.Write((ushort)NetConstants.HTONS((ushort)sourcePort));  // src
                    bwExtra.Write((ushort)NetConstants.HTONS((ushort)destPort));  // dst
                    break;
                case XspHeader.XSP_TYPE_TCP_0:
                case XspHeader.XSP_TYPE_TCP_1:
                case XspHeader.XSP_TYPE_TCP_2:
                case XspHeader.XSP_TYPE_VDP_0:
                case XspHeader.XSP_TYPE_VDP_1:
                case XspHeader.XSP_TYPE_VDP_2:
                case XspHeader.XSP_TYPE_VDP_DO_0:
                case XspHeader.XSP_TYPE_VDP_DO_1:
                case XspHeader.XSP_TYPE_VDP_DO_2:
                case XspHeader.XSP_TYPE_VDP_VO_0:
                case XspHeader.XSP_TYPE_VDP_VO_1:
                case XspHeader.XSP_TYPE_VDP_VO_2:
                default:
                    throw new SGException("XspType {0} not yet implemented in BuildInsideHeader", this.XspType);
            }

            return ((MemoryStream)bwExtra.BaseStream).ToArray();
        }

        public void DeconstructInsideHeader(byte[] header)
        {
            int insideHeaderLength = GetInsideHeaderLength(this.XspType);
            System.Diagnostics.Debug.Assert(header.Length >= insideHeaderLength, "Header length");

            BinaryReader br = new BinaryReader(new MemoryStream(header));
            switch (this.XspType)
            {
                case XspHeader.XSP_TYPE_SEC:
                    break;
                case XspHeader.XSP_TYPE_UDP_0:
                    sourcePort = 1000;
                    destPort = 1000;
                    break;
                case XspHeader.XSP_TYPE_UDP_1:
                    sourcePort = (ushort)(1000 + br.ReadByte());
                    destPort = (ushort)(1000 + br.ReadByte());
                    break;
                case XspHeader.XSP_TYPE_UDP_2: 
                    sourcePort = (ushort)br.ReadInt16();
                    destPort = (ushort)br.ReadInt16();
                    break;
                case XspHeader.XSP_TYPE_TCP_0:
                case XspHeader.XSP_TYPE_TCP_1:
                case XspHeader.XSP_TYPE_TCP_2:
                case XspHeader.XSP_TYPE_VDP_0:
                case XspHeader.XSP_TYPE_VDP_1:
                case XspHeader.XSP_TYPE_VDP_2:
                case XspHeader.XSP_TYPE_VDP_DO_0:
                case XspHeader.XSP_TYPE_VDP_DO_1:
                case XspHeader.XSP_TYPE_VDP_DO_2:
                case XspHeader.XSP_TYPE_VDP_VO_0:
                case XspHeader.XSP_TYPE_VDP_VO_1:
                case XspHeader.XSP_TYPE_VDP_VO_2:
                default:
                    throw new SGException("XspType {0} not yet implemented in DeconstructInsideHeader", this.XspType);
            }

            sourcePort = NetConstants.HTONS(sourcePort);
            destPort = NetConstants.HTONS(destPort);

        }

        public override void WriteStream(BinaryWriter bw)
        {
            WireDataFuzzHelper xspp = new WireDataFuzzHelper(typeof(XspPacket));
            WireDataFuzzHelper xsph = new WireDataFuzzHelper(typeof(XspHeader));

            if (xspp.Fuzz)
            {
                if (!(xsph.Fuzz && xsph.CheckWrite("SpiAndFlags", bw, SpiRecv.SpiAndFlags)))
                {
                    bw.Write(SpiRecv.SpiAndFlags); 
                }

                if (!xspp.CheckWrite("payload", bw, payload))
                {
                    bw.Write(payload);
                }

                // Have extra byte to include between encrypted message and tail?
                if (extraBytes != null)
                {
                    // It's possible the extra bytes fit into the padding.  If not, write it out here.
                    // If so, it's already included in the encrypted message portion.
                    if (Padding < extraBytes.Length)
                    {
                        byte[] temp = new byte[extraBytes.Length - Padding];
                        Buffer.BlockCopy(extraBytes, (int) Padding, temp, 0, temp.Length);

                        if (!xspp.CheckWrite("extraBytes", bw, temp))
                        {
                            bw.Write(temp);
                        }
                    }
                }

                if (!xspp.CheckWrite("SeqLo", bw, SeqLo))
                {
                    bw.Write(SeqLo);
                }

                if (!xspp.CheckWrite("hashedTail", bw, hashedTail))
                {
                    bw.Write(hashedTail);
                }
            }
            else
            {
                bw.Write(this.SpiRecv.SpiAndFlags);
                bw.Write(this.payload);
                // Have extra byte to include between encrypted message and tail?
                if (extraBytes != null)
                {
                    // It's possible the extra bytes fit into the padding.  If not, write it out here.
                    // If so, it's already included in the encrypted message portion.
                    if (Padding < extraBytes.Length)
                    {
                        bw.Write(this.extraBytes, (int) Padding, (int) (extraBytes.Length - Padding));
                    }
                }
                bw.Write(this.SeqLo);
                bw.Write(this.hashedTail);
            }
        }


        public override WireData ReadStream(BinaryReader br)
        {
            uint seq;
            int totalLength = 0;
            int encryptedMessageLength = 0;
            int insideHeaderLength = 0;
            int unencryptedLength = 0;
            byte[] unencryptedBytes = null;
            
            // Read spi so we can determine padding, type, etc
            this.SpiRecv.SpiAndFlags = (uint)br.ReadInt32();

            // Determine lengths
            totalLength = (int)br.BaseStream.Length;
            insideHeaderLength = GetInsideHeaderLength(XspType);
            encryptedMessageLength = totalLength - 4 /* SPI */ - 12 /* tail */;
            if (insideHeaderLength > Padding)
            {
                unencryptedLength = (int)(insideHeaderLength - Padding);
                encryptedMessageLength -= unencryptedLength;
            }
            System.Diagnostics.Debug.Assert((encryptedMessageLength % 8) == 0, "Encrypted message must be a multiple of 8");

            // Read encrypted part            
            this.payload = br.ReadBytes(encryptedMessageLength);

            // Read extra bytes, if present
            if (unencryptedLength > 0)
            {
                unencryptedBytes = br.ReadBytes(unencryptedLength);
            }
            
            // Read tail
            seq = (ushort)br.ReadUInt16();  // loword(SequenceRecv)
            this.hashedTail = br.ReadBytes(10 /* tail */);

            // Build Sequence number and check for wrappage
            // We very likely may reqeive things out of sequence, so be careful
            // when detecting wrappage.
            // Within 0x100 of the border
            if (seq < this.SeqLo && seq < 0x0100 && this.SeqLo > 0xFF00)
            {
                // We've wrapped
                seq += 0x10000;
            }
            // Curse the compiler! It uses ushort by default when adding 2 ushorts,
            // thus we were losing our hi word. And we have to shift. Curses!
            SequenceNumber = (uint)(((uint)this.SeqHi << 16) + (uint)seq);

            Decrypt();

            // Set the inside header, if necessary
            if (insideHeaderLength > 0)
            {
                if (unencryptedLength == 0)
                {
                    // Everything was inside the encrypted packet
                    this.extraBytes = new byte[insideHeaderLength];
                    Array.Copy(
                        this.payload, this.payload.Length - insideHeaderLength, 
                        extraBytes, 0,
                        insideHeaderLength);
                }
                else if (unencryptedLength == insideHeaderLength)
                {
                    // Everything was outside the encrypted packet
                    this.extraBytes = unencryptedBytes;
                }
                else
                {
                    // There's a mix :(
                    int cb1 = insideHeaderLength - unencryptedLength;
                    this.extraBytes = new byte[insideHeaderLength];
                    Array.Copy(
                        this.payload, this.payload.Length - cb1,
                        extraBytes, 0,
                        cb1);
                    Array.Copy(
                        unencryptedBytes, 0,
                        extraBytes, cb1,
                        unencryptedLength);
                }

                // Extract useful information from the inside header / extra bytes
                DeconstructInsideHeader(extraBytes);
            }
            
            return this;
        }


    }

    #endregion

    #region AuthData packets
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class XUserID : WireData     // aka XUID
    {
        public ulong                    qwUserID;
        public uint                     dwUserFlags;

        public XUserID () { }

        public XUserID (XUserID toCopy)
        {
            qwUserID = toCopy.qwUserID;
            dwUserFlags = toCopy.dwUserFlags;
        }

        public bool Exists
        {
            get { return (qwUserID != 0); }
        }

        public bool IsGuest
        {
            get { return (UserFlagsUtil.UserGuestNumber(dwUserFlags) != 0); }
            set { dwUserFlags = UserFlagsUtil.SetUserGuestNumber(dwUserFlags, (uint)(value ? 1 : 0)); }
        }

        public uint CountryId
        {
            get { return UserFlagsUtil.UserCountryId(dwUserFlags); }
            set { dwUserFlags = UserFlagsUtil.SetUserCountryId(dwUserFlags, value); }
        }

        public void SetDefaults ()
        {
            qwUserID = NextUserID;
            dwUserFlags = 0x0260676c;
        }

        public static ulong NextUserID
        {
            get
            {
                return SgClient.NextSgPuid | SgClient.k_UserPuidMask;
            }
        }
    }

    public abstract class Authdata_Base : WireDataIncludeBase
    {
        public ushort                   wAuthDataVersion;
        public ushort                   wAuthDataSize;

        public const ushort XONLINE_XBOX2_AUTHDATA_VERSION = 2;
        public const ushort XONLINE_XENON_AUTHDATA_VERSION = 3;
        public const ushort XONLINE_XENON2_AUTHDATA_VERSION = 4;

        public bool IsXbox2 { get { return (this is Authdata_Xbox2); } }
        public bool IsXenon { get { return (this is Authdata_Xenon); } }
        public bool IsXenon2 { get { return (this is Authdata_Xenon2); } }

        public static Authdata_Base NewDefaultOfSameType (Authdata_Base authdata)
        {
            if (authdata.IsXbox2) return new Authdata_Xbox2();
            if (authdata.IsXenon) return new Authdata_Xenon();
            if (authdata.IsXenon2) return new Authdata_Xenon2();

            throw new ArgumentOutOfRangeException("authdata", authdata, "Unknown Authdata version.");
        }

        public static Authdata_Base NewDefaultFromSite (SiteInfo site)
        {
            switch (site.authdataVersion)
            {
                case XONLINE_XBOX2_AUTHDATA_VERSION: return new Authdata_Xbox2();
                case XONLINE_XENON_AUTHDATA_VERSION: return new Authdata_Xenon();
                case XONLINE_XENON2_AUTHDATA_VERSION: return new Authdata_Xenon2();
            }

            throw new ArgumentOutOfRangeException("site", site, "Unknown Authdata version.");
        }

        public abstract ushort MajorVersion { get; set; }
        public abstract ushort MinorVersion { get; set; }
        public abstract ushort BuildNumber { get; set; }
        public abstract ushort QFENumber { get; set; }

        public abstract ulong XboxID { get; set; }
        public abstract uint TitleId { get; set; }
        public abstract uint TitleVersion { get; set; }
        public abstract uint TitleRegion { get; set; }

        public abstract uint AuthDataFlags { get; set; }
        public abstract uint ConsoleRegion { get; set; }
        public abstract uint MediaID { get; set; }
        public abstract ushort LanguageID { get; set; }
        public abstract float[] TrustFactor { get; set; }

        public abstract byte[] Key { get; set; }

        public abstract XUserID GetUser (uint userIndex);
        public abstract void SetUser (uint userIndex, XUserID user);

        public abstract uint[] AltTitleIDs { get; set; }
        public abstract ulong Flowtoken { get; set; }

        public abstract uint[] GetCombinedPrivileges ();
        public abstract void SetCombinedPrivileges (uint[] privileges);

        public abstract void EnableAllBaseServices ();
        public abstract void RemoveAllServices ();
        public virtual ushort AddExtendedService(uint extendedServiceId) { return 0; }
        public virtual ushort RemoveExtendedService(uint extendedServiceId) { return 0; }
        public virtual ushort RemoveExtendedServiceAt(uint index) { return 0; }
    }

    public class UnsupportedAuthdataOperationException : Exception
    {
    }

    public class Authdata_Xbox2 : Authdata_Base
    {
        // XBOX_LIBRARY_VERSION         clientVersion;
        public ushort                   wMajorVersion;
        public ushort                   wMinorVersion;
        public ushort                   wBuildNumber;
        public ushort                   wQFENumber;
        public uint                     dwTitleID;
        public uint                     dwTitleVersion;
        public uint                     dwTitleRegion;

        public ulong                    qwXboxID;
        [WireInfo(ArraySize=4)]
        public XUserID[]                users;// = new XUserID[4];
        public uint                     dwNumServices;
        [WireInfo(ArraySize=12)]
        public uint[]                   dwServiceID = new uint[12];
        [WireInfo(ArraySize=4)]
        public float[]                  afltTrustFactor = new float[4];
        [WireInfo(ArraySize=4)]
        public uint[]                   dwAltTitleID = new uint[4];
        [WireInfo(ArraySize=16)]
        public byte[]                   abKey = new byte[16];

        public const int SIZE = 180;

        public override ushort MajorVersion { get { return wMajorVersion; } set { wMajorVersion = value; } }
        public override ushort MinorVersion { get { return wMinorVersion; } set { wMinorVersion = value; } }
        public override ushort BuildNumber { get { return wBuildNumber; } set { wBuildNumber = value; } }
        public override ushort QFENumber { get { return wQFENumber; } set { wQFENumber = value; } }

        public override ulong XboxID { get { return qwXboxID; } set { qwXboxID = value; } }
        public override uint TitleId { get { return dwTitleID; } set { dwTitleID = value; } }
        public override uint TitleVersion { get { return dwTitleVersion; } set { dwTitleVersion = value; } }
        public override uint TitleRegion { get { return dwTitleRegion; } set { dwTitleRegion = value; } }

        public override uint AuthDataFlags { get { throw new UnsupportedAuthdataOperationException(); } set { throw new UnsupportedAuthdataOperationException(); } } //doesn't exist here
        public override uint ConsoleRegion { get { throw new UnsupportedAuthdataOperationException(); } set { throw new UnsupportedAuthdataOperationException(); } } //doesn't exist here
        public override uint MediaID { get { throw new UnsupportedAuthdataOperationException(); } set { throw new UnsupportedAuthdataOperationException(); } } //doesn't exist here
        public override ushort LanguageID { get { throw new UnsupportedAuthdataOperationException(); } set { throw new UnsupportedAuthdataOperationException(); } } //doesn't exist here
        public override float[] TrustFactor { get { return afltTrustFactor; } set { afltTrustFactor = value; } }

        public override byte[] Key { get { return abKey; } set { abKey = value; } }

        public override XUserID GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            return users[userIndex];
        }

        public override void SetUser (uint userIndex, XUserID user)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            users[userIndex] = new XUserID(user);
        }

        public override uint[] AltTitleIDs
        {
            get { return dwAltTitleID; }
            set { dwAltTitleID = value; }
        }

        public override ulong Flowtoken
        {
            get { return 0; }
            set { throw new UnsupportedAuthdataOperationException(); }
        }

        public override uint[] GetCombinedPrivileges()
        {
            throw new UnsupportedAuthdataOperationException(); //ad2 doesn't contain privileges
        }

        public override void SetCombinedPrivileges (uint[] privileges)
        {
            throw new UnsupportedAuthdataOperationException(); //ad2 doesn't contain privileges
        }

        public override void EnableAllBaseServices ()
        {
            throw new UnsupportedAuthdataOperationException(); //not sure what the list of all base services is for ad2
        }

        public override void RemoveAllServices ()
        {
            dwNumServices = 0;
            for (int i = 0; i < dwServiceID.Length; ++i)
            {
                dwServiceID[i] = 0;
            }
        }

        public override string ToString ()
        {
            int i;
            System.Text.StringBuilder sb = new StringBuilder(500);
            sb.Append("Authdata_Xbox2:\n");
            sb.Append("       Version: " + base.wAuthDataVersion + ", " + base.wAuthDataSize + " bytes\n");
            sb.Append("     ClientVer: " + wMajorVersion + "." + wMinorVersion + "." + wBuildNumber + "." + wQFENumber + "\n");
            sb.Append("         Title: id 0x" + dwTitleID.ToString("X8") + ", ver 0x" + dwTitleVersion.ToString("X8") + ", region " + dwTitleRegion + "\n");
            sb.Append("  Machine PUID: 0x" + qwXboxID.ToString("X16") + "\n");
            for (i = 0; i < 4; i++)
            {
                sb.Append("       User[" + i + "]: 0x" + users[i].qwUserID.ToString("X16") + ", flags 0x" + users[i].dwUserFlags.ToString("X8") + "\n");
            }
            sb.Append("      Services: [" + dwNumServices + "]");
            for (i = 0; i < dwNumServices; i++)
            {
                sb.Append(" " + dwServiceID[i]);
            }
            sb.Append("\n");
            sb.Append("         Trust: 0:" + afltTrustFactor[0] + " 1:" + afltTrustFactor[1] + " 2:" + afltTrustFactor[2] + " 3:" + afltTrustFactor[3] + "\n");
            sb.Append("    AltTitleId: 0:0x" + dwAltTitleID[0].ToString("X8") + " 1:0x" + dwAltTitleID[1].ToString("X8") + " 2:0x" + dwAltTitleID[2].ToString("X8") + " 3:0x" + dwAltTitleID[3].ToString("X8") + "\n");
            sb.Append("           Key: " + ServerTestFramework.Utilities.Hexer.tohex(abKey) + "\n");
            return sb.ToString();
        }

    }

    public class Authdata_Xenon : Authdata_Base
    {
        public const uint FLAGS_ISXENON             = 0x01;
        public const uint FLAGS_ISXENONBACKCOMPAT   = 0x02;
        public const uint FLAGS_ISDEVKIT            = 0x04;
        public const uint FLAGS_ISTESTKIT           = 0x08;
        public const uint FLAGS_ISBETAMACHINE       = 0x10;
        public const uint FLAGS_ISLIMITEDMACHINE    = 0x20;


        // XBOX_LIBRARY_VERSION         clientVersion;
        public ushort                   wMajorVersion;
        public ushort                   wMinorVersion;
        public ushort                   wBuildNumber;
        public ushort                   wQFENumber;
        public uint                     dwTitleID;
        public uint                     dwTitleVersion;
        public uint                     dwTitleRegion;

        public uint                     dwConsoleRegion;
        public uint                     dwMediaID;
        public ushort                   wLanguageID;
        public uint                     dwAuthDataFlags;
        public ushort                   wNumPrivileges;
        [WireInfo(ArraySize=8)]
        public uint[]                   dwPrivileges = new uint[8];
        public ulong                    qwXboxID;
        [WireInfo(ArraySize=4)]
        public XUserID[]                users;// = new XUserID[4];
        [WireInfo(ArraySize=4)]
        public float[]                  afltTrustFactor = new float[4];
        public ushort                   wNumDwordServices;
        [WireInfo(ArraySize=4)]
        public uint[]                   dwServiceID = new uint[4];
        [WireInfo(ArraySize=4)]
        public uint[]                   dwAltTitleID = new uint[4];
        [WireInfo(ArraySize=16)]
        public byte[]                   abKey = new byte[16];

        public const int SIZE = 194;

        public override ushort MajorVersion { get { return wMajorVersion; } set { wMajorVersion = value; } }
        public override ushort MinorVersion { get { return wMinorVersion; } set { wMinorVersion = value; } }
        public override ushort BuildNumber { get { return wBuildNumber; } set { wBuildNumber = value; } }
        public override ushort QFENumber { get { return wQFENumber; } set { wQFENumber = value; } }

        public override ulong XboxID { get { return qwXboxID; } set { qwXboxID = value; } }
        public override uint TitleId { get { return dwTitleID; } set { dwTitleID = value; } }
        public override uint TitleVersion { get { return dwTitleVersion; } set { dwTitleVersion = value; } }
        public override uint TitleRegion { get { return dwTitleRegion; } set { dwTitleRegion = value; } }

        public override uint AuthDataFlags { get { return dwAuthDataFlags; } set { dwAuthDataFlags = value; } }
        public override uint ConsoleRegion { get { return dwConsoleRegion; } set { dwConsoleRegion = value; } }
        public override uint MediaID { get { return dwMediaID; } set { dwMediaID = value; } }
        public override ushort LanguageID { get { return wLanguageID; } set { wLanguageID = value; } }
        public override float[] TrustFactor { get { return afltTrustFactor; } set { afltTrustFactor = value; } }

        public override byte[] Key { get { return abKey; } set { abKey = value; } }

        public override XUserID GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            return users[userIndex];
        }

        public override void SetUser (uint userIndex, XUserID user)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            users[userIndex] = new XUserID(user);
        }

        public override uint[] AltTitleIDs
        {
            get { return dwAltTitleID; }
            set { dwAltTitleID = value; }
        }

        public override ulong Flowtoken
        {
            get { return 0; }
            set { throw new UnsupportedAuthdataOperationException(); }
        }

        public override uint[] GetCombinedPrivileges()
        {
            return dwPrivileges;
        }

        public override void SetCombinedPrivileges (uint[] privileges)
        {
            Array.Copy(privileges, dwPrivileges, dwPrivileges.Length);
            SetPrivilegeCount();
        }

        public override void EnableAllBaseServices ()
        {
            // at the time AD3 was used, this was the complete list of base services
            // we may decide to enable more here as appropriate
            dwPrivileges[0] = 0x7ffffffe;
            // HEY, WHEN YOU ARE INTEGRATING THIS WITH MAIN, UNCOMMENT!
            //SetPrivilegeCount();
        }

        public override void RemoveAllServices ()
        {
            // privilege services (base)
            for (int i = 0; i < 4; ++i)
            {
                dwPrivileges[i] = 0;
            }
            SetPrivilegeCount();

            // extended services
            wNumDwordServices = 0;
            for (int i = 0; i < dwServiceID.Length; ++i)
            {
                dwServiceID[i] = 0;
            }
        }

        private void SetPrivilegeCount ()
        {
            wNumPrivileges = 0;
            for (int i = 0; i < dwPrivileges.Length; ++i)
            {
                uint privs = dwPrivileges[i];

                while (privs != 0)
                {
                    privs &= privs - 1;
                    ++wNumPrivileges;
                }
            }
        }

        public override string ToString ()
        {
            int i;
            System.Text.StringBuilder sb = new StringBuilder(500);
            sb.Append("Authdata_Xenon:\n");
            sb.Append("       Version: " + base.wAuthDataVersion + ", " + base.wAuthDataSize + " bytes\n");
            sb.Append("     ClientVer: " + wMajorVersion + "." + wMinorVersion + "." + wBuildNumber + "." + wQFENumber + "\n");
            sb.Append("         Title: id 0x" + dwTitleID.ToString("X8") + ", ver 0x" + dwTitleVersion.ToString("X8") + ", region " + dwTitleRegion + "\n");
            sb.Append("       Console: ConsoleRegion " + dwConsoleRegion + ", MediaID " + dwMediaID + ", LanguageID " + wLanguageID + "\n");
            sb.Append(" AuthDataFlags: " + dwAuthDataFlags + "\n");
            sb.Append(" NumPrivileges: " + wNumPrivileges + "\n");
            for (i = 0; i < dwPrivileges.Length; i++)
            {
                sb.Append(" Privileges[" + i + "]: 0x" + dwPrivileges[i].ToString("X8") + "\n");
            }
            sb.Append("  Machine PUID: 0x" + qwXboxID.ToString("X16") + "\n");
            for (i = 0; i < 4; i++)
            {
                sb.Append("       User[" + i + "]: 0x" + users[i].qwUserID.ToString("X16") + ", flags 0x" + users[i].dwUserFlags.ToString("X8") + "\n");
            }
            sb.Append("         Trust: 0:" + afltTrustFactor[0] + " 1:" + afltTrustFactor[1] + " 2:" + afltTrustFactor[2] + " 3:" + afltTrustFactor[3] + "\n");
            sb.Append(" DwordServices: [" + wNumDwordServices + "] 0x" + dwServiceID[0].ToString("X8") + ", 0x" + dwServiceID[1].ToString("X8") + ", 0x" + dwServiceID[2].ToString("X8") + ", 0x" + dwServiceID[3].ToString("X8") + "\n");
            sb.Append("    AltTitleId: 0:0x" + dwAltTitleID[0].ToString("X8") + " 1:0x" + dwAltTitleID[1].ToString("X8") + " 2:0x" + dwAltTitleID[2].ToString("X8") + " 3:0x" + dwAltTitleID[3].ToString("X8") + "\n");
            sb.Append("           Key: " + ServerTestFramework.Utilities.Hexer.tohex(abKey) + "\n");
            return sb.ToString();
        }
    }

    public class Authdata_Xenon2 : Authdata_Base
    {
        public const uint FLAGS_ISXENON = 0x01;
        public const uint FLAGS_ISXENONBACKCOMPAT = 0x02;
        public const uint FLAGS_ISDEVKIT = 0x04;
        public const uint FLAGS_ISTESTKIT = 0x08;
        public const uint FLAGS_ISBETAMACHINE = 0x10;
        public const uint FLAGS_ISLIMITEDMACHINE = 0x20;


        // XBOX_LIBRARY_VERSION         clientVersion;
        public ushort wMajorVersion;
        public ushort wMinorVersion;
        public ushort wBuildNumber;
        public ushort wQFENumber;

        public uint dwAuthDataFlags;
        public ulong qwXboxID;
        public float fltConsoleTrustFactor;

        public uint dwTitleID;
        public uint dwTitleVersion;
        public uint dwTitleRegion;
        public uint dwConsoleRegion;
        public uint dwMediaID;
        public ushort wLanguageID;

        public ushort wNumExtendedServices;
        [WireInfo(ArraySize = 4)]
        public uint[] dwExtendedServices = new uint[4];

        [WireInfo(ArraySize = 4)]
        public XUserID[] users;// = new XUserID[4];
        [WireInfo(ArraySize = 4)]
        public float[] afltTrustFactor = new float[4];

        [WireInfo(ArraySize = 4)]
        public uint[] dwBaseServices = new uint[4];
        [WireInfo(ArraySize = 1)]
        public uint[] dwMachinePrivileges = new uint[1];
        [WireInfo(ArraySize = 12)] // 3 uints for each of 4 users
        public uint[] dwUserPrivileges = new uint[12];

        [WireInfo(ArraySize = 4)]
        public uint[] dwAltTitleID = new uint[4];
        public ulong flowToken;
        [WireInfo(ArraySize = 16)]
        public byte[] abReserved = new byte[16];
        [WireInfo(ArraySize = 16)]
        public byte[] abKey = new byte[16];

        public const int SIZE = 256;

        public override ushort MajorVersion { get { return wMajorVersion; } set { wMajorVersion = value; } }
        public override ushort MinorVersion { get { return wMinorVersion; } set { wMinorVersion = value; } }
        public override ushort BuildNumber { get { return wBuildNumber; } set { wBuildNumber = value; } }
        public override ushort QFENumber { get { return wQFENumber; } set { wQFENumber = value; } }

        public override ulong XboxID { get { return qwXboxID; } set { qwXboxID = value; } }
        public override uint TitleId { get { return dwTitleID; } set { dwTitleID = value; } }
        public override uint TitleVersion { get { return dwTitleVersion; } set { dwTitleVersion = value; } }
        public override uint TitleRegion { get { return dwTitleRegion; } set { dwTitleRegion = value; } }

        public override uint AuthDataFlags { get { return dwAuthDataFlags; } set { dwAuthDataFlags = value; } }
        public override uint ConsoleRegion { get { return dwConsoleRegion; } set { dwConsoleRegion = value; } }
        public override uint MediaID { get { return dwMediaID; } set { dwMediaID = value; } }
        public override ushort LanguageID { get { return wLanguageID; } set { wLanguageID = value; } }
        public override float[] TrustFactor { get { return afltTrustFactor; } set { afltTrustFactor = value; } }

        public override byte[] Key { get { return abKey; } set { abKey = value; } }

        public override XUserID GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            return users[userIndex];
        }

        public override void SetUser (uint userIndex, XUserID user)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex", userIndex, "userIndex must be between 0 and 3");
            }

            users[userIndex] = new XUserID(user);
        }

        public override uint[] AltTitleIDs
        {
            get { return dwAltTitleID; }
            set { dwAltTitleID = value; }
        }

        public override ulong Flowtoken
        {
            get { return flowToken; }
            set { flowToken = value; }
        }

        public override void EnableAllBaseServices ()
        {
            // Still don't use 0, but otherwise turn them all on
            dwBaseServices[0] = 0xFFFFFFFE;
            dwBaseServices[1] = dwBaseServices[2] = dwBaseServices[3] = 0xFFFFFFFF;
        }

        public override void RemoveAllServices ()
        {
            // extended services
            wNumExtendedServices = 0;
            for (int i = 0; i < dwExtendedServices.Length; ++i)
            {
                dwExtendedServices[i] = 0;
            }

            // base services
            for (int i = 0; i < dwBaseServices.Length; ++i)
            {
                dwBaseServices[i] = 0;
            }
        }

        public override ushort AddExtendedService (uint extendedServiceId)
        {
            if (wNumExtendedServices >= dwExtendedServices.Length)
            {
                throw new InvalidOperationException("Extended services list is already full.  Unable to add server 0x" + extendedServiceId.ToString("X8"));
            }

            dwExtendedServices[wNumExtendedServices] = extendedServiceId;
            return wNumExtendedServices++;
        }

        public override ushort RemoveExtendedService(uint extendedServiceId)
        {
            bool found = false;
            for (int i = 0; i < wNumExtendedServices; i++)
            {
                if(found)
                {
                    dwExtendedServices[i - 1] = dwExtendedServices[i];
                }
                else if (dwExtendedServices[i] == extendedServiceId)
                {
                    found = true;
                    dwExtendedServices[i] = 0;
                }
            }

            return wNumExtendedServices--;
        }

        public override ushort RemoveExtendedServiceAt(uint index)
        {
            return RemoveExtendedService(dwExtendedServices[index]);
        }

        public uint[] GetPrivileges(uint userIndex)
        {
            // This is the combined privilege set for a given user
            uint[] privileges = new uint[8];
            Array.Copy(dwBaseServices, privileges, 4); // Bytes 0,1,2,3
            Array.Copy(dwMachinePrivileges, 0, privileges, 4, 1); // Byte 4
            Array.Copy(dwUserPrivileges, userIndex * 3, privileges, 5, 3); // Bytes 5,6,7

            return privileges;
        }

        public override void SetCombinedPrivileges (uint[] privileges)
        {
            Array.Copy(privileges, dwBaseServices, dwBaseServices.Length);
            Array.Copy(privileges, dwBaseServices.Length, dwMachinePrivileges, 0, dwMachinePrivileges.Length);
            for (int i = 0; i < 4; ++i)
            {
                Array.Copy(privileges, dwBaseServices.Length + dwMachinePrivileges.Length, dwUserPrivileges, 3 * i, 3);
            }
        }

        public void SetPrivileges(uint userIndex, uint[] privileges)
        {
            Array.Copy(privileges, 0, dwBaseServices, 0, 4);
            Array.Copy(privileges, 4, dwMachinePrivileges, 0, 1);
            Array.Copy(privileges, 5, dwUserPrivileges, userIndex * 3, 3);
        }

        public void SetPrivileges(uint[] privileges)
        {
            for (uint i = 0; i < 4; i++)
            {
                if (users[i].qwUserID != 0)
                {
                    SetPrivileges(i, privileges);
                }
            }
        }

        public void SetPrivileges(uint userIndex, uint privilegeDword, uint privilegeIndex)
        {
            if (privilegeIndex <= 3)
            {
                dwBaseServices[privilegeIndex] = privilegeDword;
            }
            else if (privilegeIndex <= 4)
            {
                dwMachinePrivileges[privilegeIndex - 4] = privilegeDword;
            }
            else if (privilegeIndex <= 5)
            {
                dwUserPrivileges[userIndex * 3 + (privilegeIndex - 5)] = privilegeDword;
            }
        }

        public void SetPrivileges(uint privilegeDword, uint priviledgeIndex)
        {
            for (uint i = 0; i < 4; i++)
            {
                if (users[i].qwUserID != 0)
                {
                    SetPrivileges(i, privilegeDword, priviledgeIndex);
                }
            }
        }

        public uint[] GetMachinePrivileges()
        {
            uint[] privileges = new uint[8];
            Array.Copy(dwMachinePrivileges, 0, privileges, 4, 1); // Byte 4
            return privileges;
        }

        public uint[] GetServices()
        {
            uint[] privileges = new uint[8];
            Array.Copy(dwBaseServices, privileges, 4); // Bytes 0,1,2,3
            return privileges;
        }

        public override uint[] GetCombinedPrivileges()
        {
            //simulate ad3 combined privileges
            uint[] privileges = new uint[8];
            Array.Copy(dwBaseServices, privileges, 4); // Bytes 0,1,2,3
            Array.Copy(dwMachinePrivileges, 0, privileges, 4, 1); // Byte 4

            bool haveBaseUserPrivsSet=false;
            for (int user=0; user<4; ++user)
            {
                if (users[user].qwUserID!=0)
                {
                    if (!haveBaseUserPrivsSet)
                    {
                        haveBaseUserPrivsSet=true;
                        Array.Copy(dwUserPrivileges, user*3, privileges, 5, 3); // Bytes 5,6,7
                    }
                    else
                    {
                        for (int byteNumber=5; byteNumber<8; ++byteNumber)
                        {
                            privileges[byteNumber]&=dwUserPrivileges[user*3+byteNumber];
                        }
                    }
                }
            }

            return privileges;
        }

        public override string ToString()
        {
            int i;
            System.Text.StringBuilder sb = new StringBuilder(500);
            sb.Append("Authdata_Xenon2:\n");
            sb.Append("       Version: " + base.wAuthDataVersion + ", " + base.wAuthDataSize + " bytes\n");
            sb.Append("     ClientVer: " + wMajorVersion + "." + wMinorVersion + "." + wBuildNumber + "." + wQFENumber + "\n");
            sb.Append(" AuthDataFlags: " + dwAuthDataFlags + "\n");
            sb.Append("  Machine PUID: 0x" + qwXboxID.ToString("X16") + "\n");
            sb.Append(" Console Trust: " + fltConsoleTrustFactor + "\n");
            sb.Append("         Title: id 0x" + dwTitleID.ToString("X8") + ", ver 0x" + dwTitleVersion.ToString("X8") + ", region " + dwTitleRegion + "\n");
            sb.Append("       Console: ConsoleRegion " + dwConsoleRegion + ", MediaID " + dwMediaID + ", LanguageID " + wLanguageID + "\n");
            sb.Append("        Floken: " + new Floken(flowToken).ToString() + "\n");

            sb.Append("   ExtServices: [" + wNumExtendedServices + "] 0x" + dwExtendedServices[0].ToString("X8") + ", 0x" + dwExtendedServices[1].ToString("X8") + ", 0x" + dwExtendedServices[2].ToString("X8") + ", 0x" + dwExtendedServices[3].ToString("X8") + "\n");
            for (i = 0; i < 4; i++)
            {
                sb.Append("       User[" + i + "]: 0x" + users[i].qwUserID.ToString("X16") + ", flags 0x" + users[i].dwUserFlags.ToString("X8") + "\n");
            }
            sb.Append("         Trust: 0:" + afltTrustFactor[0] + " 1:" + afltTrustFactor[1] + " 2:" + afltTrustFactor[2] + " 3:" + afltTrustFactor[3] + "\n");

            sb.AppendFormat(" BaseServices:  [4] 0x{0:X8}, 0x{1:X8}, 0x{2:X8}, 0x{3:X8}\n", dwBaseServices[0], dwBaseServices[1], dwBaseServices[2], dwBaseServices[3]);
            sb.AppendFormat("  MachinePriv:  [1] 0x{0:X8}\n", dwMachinePrivileges[0]);
            for (i = 0; i < 4; i++)
            {
                sb.AppendFormat("  UserPriv[{0}]: 0x{1:X8}, 0x{2:X8}, 0x{3:X8}\n", i, dwUserPrivileges[i * 3], dwUserPrivileges[i * 3 + 1], dwUserPrivileges[i * 3 + 2]);
            }

            sb.Append("    AltTitleId: 0:0x" + dwAltTitleID[0].ToString("X8") + " 1:0x" + dwAltTitleID[1].ToString("X8") + " 2:0x" + dwAltTitleID[2].ToString("X8") + " 3:0x" + dwAltTitleID[3].ToString("X8") + "\n");
            sb.Append("           Key: " + ServerTestFramework.Utilities.Hexer.tohex(abKey) + "\n");
            return sb.ToString();
        }
    }

    #endregion

    #region KeyExchange packets

    public class SGAddress : WireData
    {
        public const int XPLT_XBOX1     = 0;
        public const int XPLT_XBOX360   = 1;
        public const int XPLT_PC        = 2;

        public IpAddr                   SgIP            = new IpAddr();         // IP address of the SG for the client
        public int                      SpiSg           = 0;                    // Pseudo-random identifier assigned by the SG
        public ulong                    XboxID          = 0;                    // Unique identifier of client machine account
        public byte                     Platform        = 0;                    // See XPLT_* above
        [WireInfo(ArraySize=3)]
        public byte[]                   Reserved        = new byte[3];          // Reserved (must be zero)

        public const int SIZE = 20;

        public override string ToString()
        {
            return String.Format("IP:{0}, SPI:0x{1:X}, XboxID:0x{2:X}, Platform:0x{3:X}", SgIP.ToString(), SpiSg, XboxID, Platform);
        }

        public static bool operator ==(SGAddress a, SGAddress b)
        {
            if (System.Object.ReferenceEquals(a, b))
                return true;
            if ((Object)a == null || (Object)b == null)
                return false;
            return 
                (a.SgIP.S_addr == b.SgIP.S_addr) &&
                (a.SpiSg == b.SpiSg) &&
                (a.XboxID == b.XboxID) &&
                (a.Platform == b.Platform);
        }

        public static bool operator !=(SGAddress a, SGAddress b)
        {
            return !(a == b);
        }
    }

    public class KeyExchangeHeader : SGPacket
    {
        // Definitions (0x58 is    'X') ---------------------------------------------------------
        public const int    KEYEX_VERSION               = 0x0000;   //  Current KeyExchange version
        public const int    KEYEX_TYPE_XBTOXB_INIT      = 0x5800;   //  CKeyExchangeXbToXb | DH_GX | HMAC_SHA
        public const int    KEYEX_TYPE_XBTOXB_RESP      = 0x5801;   //  CKeyExchangeXbToXb | DH_GX | HMAC_SHA
        public const int    KEYEX_TYPE_XBTOSG_INIT      = 0x5802;   //  CKeyExchangeXbToSgInit | DH_GX | APREQ
        public const int    KEYEX_TYPE_SGTOXB_RESP      = 0x5803;   //  CKeyExchangeSgToXbResp | DH_GX | APREP
        public const int    KEYEX_TYPE_NATOPEN_INIT     = 0x5804;   //  CKeyExchangeNatOpen
        public const int    KEYEX_TYPE_NATOPEN_RESP     = 0x5805;   //  CKeyExchangeNatOpen
        public const int    KEYEX_TYPE_QOS_INIT         = 0x5806;   //  CKeyExchangeQosInit
        public const int    KEYEX_TYPE_QOS_RESP         = 0x5807;   //  CKeyExchangeQosResp
        public const int    KEYEX_TYPE_XBTOTS_INIT      = 0x5808;   //  CKeyExchangeXbToTs | APREQ
        public const int    KEYEX_TYPE_TSTOXB_RESP      = 0x5809;   //  CKeyExchangeTsToXb | APREP
        public const int    KEYEX_TYPE_DH_GX            = 0x5880;   //  diffie-hellman g^X (or g^Y)
        public const int    KEYEX_TYPE_HMAC_SHA         = 0x5881;   //  HMAC-SHA-1 digest (XbToXb)
        public const int    KEYEX_TYPE_KERB_APREQ       = 0x5882;   //  CKeyExchangeKerbApReq (XbToSg)
        public const int    KEYEX_TYPE_KERB_APREP       = 0x5883;   //  CKeyExchangeKerbApRep (SgToXb)
        public const int    KEYEX_TYPE_NULL_APREP       = 0x5885;   //  CKeyExchangeNullApRep (SgToXb; insecure; test only)
        public const int    KEYEX_TYPE_PADDING          = 0x5886;   //  random padding to make packet larger
        public const int    KEYEX_TYPE_SGTOXB_CHAL      = 0x5887;   //  CKeyExchangeSgToXbChal
        public const int    KEYEX_TYPE_NULL_APREQ2      = 0x5888;   //  CKeyExchangeNullApReq2 (XbToSg; insecure; test only)

        public KeyExchangeHeader(int type, int cbent) : base(type, cbent)
        {
        }
        
        public static KeyExchangeHeader CreatePacket(byte[] data)
        {
            int type = 0;
            KeyExchangeHeader packet = null;

            if (data == null || data.Length < 4)
            {
                throw new SGException("CreatePacket failed, data is too short or null");
            }
            type = (int)(data[0] + (data[1] << 8));

            switch (type)
            {
                case KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP:
                    packet = new KeyExchangeInitResponse();
                    break;
                case KeyExchangeHeader.KEYEX_TYPE_SGTOXB_CHAL:
                    packet = new KeyExchangeSgToXbChallenge();
                    break;
                default:
                    throw new SGException("Don't know how to create packet of type 0x{0:X}, data.Length={1}", type, data.Length);
            }

            packet.ReadBytes(data);
            return packet;
        }

    }

    public class KeyExchangeSgToXbChallenge : KeyExchangeHeader
    {
        // Data    ------------------------------------------------------------------------------
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_SGTOXB_CHAL;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     DvdBlock        = 0;        // DVD block to read
        public short                    DvdHashOffset   = 0;        // Offset in block to start hashing
        public short                    DvdCopyOffset   = 0;        // Offset in block to start copying
        [WireInfo(ArraySize=16)]
        public byte[]                    Params          = new byte[16];     // Challenge parameters
        [WireInfo(ArraySize=PkSigSize)]
        public byte[]                    PkSig           = new byte[PkSigSize];    // Digest of the rest of this entry
        
        // The rest of this entry is filled with challenge code that needs to be run
        // on the challenged xbox.  The result of running the code will be to modify
        // the 256 bytes immediately preceeding it (where the _abPkSig is above).
        // The size of the entry must be a multiple of 8 bytes because it is encrypted
        // during transport.

        [WireInfo(ArraySize=0)]
        public byte[]                   ChalCode        = null;

        public const int PkSigSize = 256;
        public const int SIZE_WITHOUT_PKSIG = KeyExchangeHeader.SIZE + 24;
        public new const int SIZE = SIZE_WITHOUT_PKSIG + PkSigSize;

        public KeyExchangeSgToXbChallenge() : base(KeyExchangeHeader.KEYEX_TYPE_SGTOXB_CHAL, SIZE)
        {
        }

        public override WireData ReadStream(BinaryReader br)
        {
            // we get to assume these
            this.Type           = (short)br.ReadInt16();
            this.cbEnt          = (short)br.ReadInt16();
            this.DvdBlock       = (uint)br.ReadInt32();
            this.DvdHashOffset  = (short)br.ReadInt16();
            this.DvdCopyOffset  = (short)br.ReadInt16();
            this.Params         = (byte[])br.ReadBytes(16);

            int remaining = cbEnt - SIZE_WITHOUT_PKSIG;
            this.PkSig          = (byte[])br.ReadBytes(Math.Min(remaining, PkSigSize));

            if (remaining > PkSigSize)
            {
                this.ChalCode   = (byte[])br.ReadBytes(remaining - PkSigSize);
            }

            return this;
        }

        public void Decrypt(SecReg keys)
        {
            // Everything but the Type and cbEnt fields are encrypted
            int blobsize = cbEnt - 4;
            byte[] blob = new byte[blobsize];
            BinaryWriter bw = new BinaryWriter(new MemoryStream(blob));
            bw.Write(DvdBlock);
            bw.Write(DvdHashOffset);
            bw.Write(DvdCopyOffset);
            bw.Write(Params);
            bw.Write(PkSig);
            if (ChalCode != null)
                bw.Write(ChalCode);

            // Decrypt the data goodness
            // If connection is using DES or DES3, this will be encrypted with DES3.  
            // Otherwise, it will be AES.
            if (keys.Cipher == SecReg.CipherType.DES ||
                keys.Cipher == SecReg.CipherType.DES3)
            {
                keys.CryptWithCipher(false, SecReg.CipherType.DES3, keys.NonceResp, blob, (uint)blobsize, null, 0);
            }
            else
            {
                // IV is NonceInit + NonceResp (16 bytes)
                byte[] iv = new byte[16];
                Array.Copy(keys.NonceInit, 0, iv, 0, 8);
                Array.Copy(keys.NonceResp, 0, iv, 8, 8);
                keys.CryptWithCipher(false, SecReg.CipherType.AES, iv, blob, (uint)blobsize, null, 0);
            }

            // blob is now unencrypted, put decrypted data back in place
            BinaryReader br = new BinaryReader(new MemoryStream(blob));
            this.DvdBlock       = (uint)br.ReadInt32();
            this.DvdHashOffset  = (short)br.ReadInt16();
            this.DvdCopyOffset  = (short)br.ReadInt16();
            this.Params         = (byte[])br.ReadBytes(16);

            int remaining = cbEnt - SIZE_WITHOUT_PKSIG;
            this.PkSig          = (byte[])br.ReadBytes(Math.Min(remaining, PkSigSize));

            if (this.ChalCode != null)
                this.ChalCode   = (byte[])br.ReadBytes(ChalCode.Length);
        }

        public override string ToString()
        {
            return String.Format("Type=0x{0:X4}, Size={1}, Params={2}, PkSig={3}, ChalCode={4}",
                                 Type,
                                 cbEnt,
                                 Hexer.tohex(Params),
                                 Hexer.tohex(PkSig),
                                 Hexer.tohex(ChalCode));
        }


    }

    public class KeyExchangeInit : KeyExchangeHeader
    {
        // Definitions -----------------------------------------------------------------------
        public const int                XSIF_CONNECTION_SERVICE            = 0x0001;   // Initiator requests    connection service
        public const int                KEYEX_USER_GUEST_MASK           = 0x1F; 
        public const int                KEYEX_USER_PERMUTE_MASK            = 0x20;    
        public const int                KEYEX_USER_PERMUTATION_SHIFT    = 6;

        /// <summary>
        /// The default user permutation does not change the order of the users nor set any flags.
        /// It causes SgKeyExPermute() in sgrecv.cpp to essentially be a no-op.
        /// </summary>
        public const uint DefaultUserPermutation = 0xe0a06020;

        // Data    ------------------------------------------------------------------------------
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_XBTOSG_INIT;
        //public short                    cbEnt           = (short)SIZE;
        public short                    Version         = KeyExchangeHeader.KEYEX_VERSION;                     //    KEYEX_VERSION
        public short                    wFlags          = 0;                            // See XSIF_* above
        public uint                     SpiInit         = 0;                            // SPI of the initiator
        [WireInfo(ArraySize=8)]
        public byte[]                   NonceInit       = null;                         // Nonce of the initiator (8 bytes)
        public uint                      UserPerm        = 0;                            // Permutation and guest bits    for    all    4 users
        
        public new const int SIZE = KeyExchangeHeader.SIZE + 20;
        public KeyExchangeInit() : base(KeyExchangeHeader.KEYEX_TYPE_XBTOSG_INIT, SIZE)
        {
            Reset();

            // If we don't set the UserPerm bits, the SG will always zero out our users (as specified
            // in the ticket).  See SgKeyExPermute() in sgrecv.cpp for all the details.  We'll set
            // the default value here so that our users never get permuted (i.e., 1:1, 2:2, 3:3, and 4:4)
            // The dword is 4 bytes, 1 per user; see KEYEX_USER_PERMUTE_MASK and KEYEX_USER_PERMUTATION_SHIFT
            // above for how to set each byte.
            // Actually - bits 6 and 7 (2 highest) specify the user, bit 5 must be 1.
            //UserPerm = 0;
            //for (int user = 0; user < 4; user++)
            //{
            //    // U1       U2       U3       U4
            //    // uup00000 uup00000 uup00000 uup00000
            //    int destUser = user;
            //    UserPerm |= ((user << KEYEX_USER_PERMUTATION_SHIFT) + KEYEX_USER_PERMUTE_MASK) << (destUser * 8);
            //}
            UserPerm = DefaultUserPermutation;
        }

        public void Reset()
        {
            wFlags = 0;
            SpiInit = AuthUtils.GetNewSpi();
            NonceInit = AuthUtils.GetNewNonce();
        }

    }

    public class KeyExchangeInitResponse : KeyExchangeHeader
    {
        // Definitions -----------------------------------------------------------------------
        public const int                SXRF_ENCRYPT_DES    = 0x00000001;     // SG wants DES encryption
        public const int                SXRF_ENCRYPT_3DES   = 0x00000002;     // SG wants 3DES encryption
        public const int                SXRF_ENCRYPT_AES    = 0x00000004;     // SG wants AES encryption
        public const int                SXRF_ENCRYPT_NULL   = 0x00000008;     // SG wants NULL encryption

        // This is a response, let's not initialize the fields to correct values. Instead, let's 
        // see what gets returned and verify that it is correct.
        // Data ------------------------------------------------------------------------------
        //public short                    Type            = 0;  //KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP;
        //public short                    cbEnt           = 0;  //(short)SIZE;
        public short                    Version         = 0;  //KeyExchangeHeader.KEYEX_VERSION;  // KEYEX_VERSION
        public short                    Flags           = 0;  // See SXRF_* above
        public uint                     SpiInit         = 0;  //KC.TEST_SPI_INIT;        // SPI of the initiator
        public uint                     SpiResp         = 0;  // SPI of the responder
        [WireInfo(ArraySize=8)]
        public byte[]                   NonceInit       = new byte[8];   // Nonce of the initiator (8 bytes)
        [WireInfo(ArraySize=8)]
        public byte[]                   NonceResp       = new byte[8];   // Nonce of the responder (8 bytes)

        // Note that everything from here down must be a multiple of 8 bytes and is encrypted
        // using the negotiated 3DES key and NonceResp as the IV.

        public SGAddress                SGAddressInit               = new SGAddress();      // SGADDR assigned to the initiator
        public IpAddr                   IPInit                      = new IpAddr();         // IP address of initiator (as seen by SG)
        public short                    PortInit                    = 0;                    // IP port of initiator (as seen by SG)
        public short                    XbToSgTimeoutInSecs         = 0;                    // Secs of no inbound data/pulse before disconnecting
        public short                    XbToSgPulseTimeoutInSecs    = 0;                    // Secs of no outbound data/pulse before sending SECMSG_TYPE_XBTOSG_PULSE
        public short                    PadZero                     = 0;                    // To make the encrypted area a multiple of 8 bytes

        public new const int SIZE = KeyExchangeHeader.SIZE + 60;
        public KeyExchangeInitResponse() : base(KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP, SIZE)
        {
        }

        public void Decrypt(SecReg keys)
        {
            // Sigh.. we're doing this in place, since WireData is fussy. Marshall encrypted
            // blob into an array.... thanks C#!
            int blobsize = SGAddress.SIZE + 4 + 2 + 2 + 2 + 2;  // 32 bytes
            byte[] blob = new byte[blobsize];
            BinaryWriter bw = new BinaryWriter(new MemoryStream(blob));
            bw.Write((byte[])SGAddressInit);
            bw.Write((byte[])IPInit);
            bw.Write(PortInit);
            bw.Write(XbToSgTimeoutInSecs);
            bw.Write(XbToSgPulseTimeoutInSecs);
            bw.Write(PadZero);

            // Decrypt the data goodness
            // If connection is using DES or DES3, this will be encrypted with DES3.  
            // Otherwise, it will be AES.
            if (keys.Cipher == SecReg.CipherType.DES ||
                keys.Cipher == SecReg.CipherType.DES3)
            {
                keys.CryptWithCipher(false, SecReg.CipherType.DES3, NonceResp, blob, (uint)blobsize, null, 0);
            }
            else
            {
                // IV is NonceInit + NonceResp (16 bytes)
                byte[] iv = new byte[16];
                Array.Copy(NonceInit, 0, iv, 0, 8);
                Array.Copy(NonceResp, 0, iv, 8, 8);
                keys.CryptWithCipher(false, SecReg.CipherType.AES, iv, blob, (uint)blobsize, null, 0);
            }

            // blob is now unencrypted
            BinaryReader br = new BinaryReader(new MemoryStream(blob));
            SGAddressInit.ReadStream(br);
            IPInit.ReadStream(br);
            PortInit = br.ReadInt16();
            XbToSgTimeoutInSecs = br.ReadInt16();
            XbToSgPulseTimeoutInSecs = br.ReadInt16();
            PadZero = br.ReadInt16();
        }

    }


    public class KeyExchangeTsInit : KeyExchangeHeader
    {
        // Definitions -----------------------------------------------------------------------
        public const int                KEYEX_USER_GUEST_MASK           = 0x1F; 
        public const int                KEYEX_USER_PERMUTE_MASK            = 0x20;    
        public const int                KEYEX_USER_PERMUTATION_SHIFT    = 6; 

        // Data    ------------------------------------------------------------------------------
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_XBTOTS_INIT;
        //public short                    cbEnt           = (short)SIZE;
        public short                    Version         = KeyExchangeHeader.KEYEX_VERSION;                     //    KEYEX_VERSION
        public short                    wFlags          = 0;                            // See XSIF_* above
        [WireInfo(ArraySize=8)]
        public byte[]                   Xnkid           = null;
        public uint                     SpiInit         = 0;                            // SPI of the initiator
        [WireInfo(ArraySize=8)]
        public byte[]                   NonceInit       = null;                         // Nonce of the initiator (8 bytes)
        public int                      UserPerm        = 0;                            // Permutation and guest bits    for    all    4 users
        
        public new const int SIZE = KeyExchangeHeader.SIZE + 28;
        public KeyExchangeTsInit() : base(KeyExchangeHeader.KEYEX_TYPE_XBTOTS_INIT, SIZE)
        {
            Reset();
        }

        public void Reset()
        {
            wFlags = 0;
            SpiInit = AuthUtils.GetNewSpi();
            NonceInit = AuthUtils.GetNewNonce();

            // If we don't set the UserPerm bits, the SG will always zero out our users (as specified
            // in the ticket).  See SgKeyExPermute() in sgrecv.cpp for all the details.  We'll set
            // the default value here so that our users never get permuted (i.e., 1:1, 2:2, 3:3, and 4:4)
            // The dword is 4 bytes, 1 per user; see KEYEX_USER_PERMUTE_MASK and KEYEX_USER_PERMUTATION_SHIFT
            // above for how to set each byte.
            // Actually - bits 6 and 7 (2 highest) specify the user, bit 5 must be 1.
            for (int user = 0; user < 4; user++)
            {
                // U1       U2       U3       U4
                // uup00000 uup00000 uup00000 uup00000
                UserPerm |= ((user << KEYEX_USER_PERMUTATION_SHIFT) + KEYEX_USER_PERMUTE_MASK) << (user * 8);
            }
        }

    }

    public class KeyExchangeTsInitResponse : KeyExchangeHeader
    {
        // This is a response, let's not initialize the fields to correct values. Instead, 
        // let's see what gets returned and verify that it is correct.
        // Data ------------------------------------------------------------------------------
        //public short                    Type            = 0;  //KeyExchangeHeader.KEYEX_TYPE_TSTOXB_RESP;
        //public short                    cbEnt           = 0;  //(short)SIZE;
        public short                    Version         = 0;  //KeyExchangeHeader.KEYEX_VERSION;  // KEYEX_VERSION
        public short                    Flags           = 0;  // See SXRF_* above
        public uint                     SpiInit         = 0;  // SPI of the initiator
        public uint                     SpiResp         = 0;  // SPI of the responder
        [WireInfo(ArraySize=8)]
        public byte[]                    NonceInit       = new byte[8];   // Nonce of the initiator (8 bytes)
        [WireInfo(ArraySize=8)]
        public byte[]                    NonceResp       = new byte[8];   // Nonce of the responder (8 bytes)
        public short                    XbToSgTimeoutInSecs         = 0;                    // Secs of no inbound data/pulse before disconnecting
        public short                    XbToSgPulseTimeoutInSecs    = 0;                    // Secs of no outbound data/pulse before sending SECMSG_TYPE_XBTOSG_PULSE

        // No encrypted section in the TS key exchange response

        public new const int SIZE = KeyExchangeHeader.SIZE + 32;
        public KeyExchangeTsInitResponse() : base(KeyExchangeHeader.KEYEX_TYPE_TSTOXB_RESP, SIZE)
        {
        }
    }

    public class KeyExchangeDHGx : KeyExchangeHeader
    {
        // Data    ------------------------------------------------------------------------------
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_DH_GX;
        //public short                    cbEnt           = (short)SIZE; 
        [WireInfo(ArraySize=(int)KC.k_dwDHKeySize)]
        public byte[]                   DHGx            = new byte[KC.k_dwDHKeySize];
    
        public new const int SIZE = KeyExchangeHeader.SIZE + KC.k_dwDHKeySize;

        // Constructor -----------------------------------------------------------------------
        public KeyExchangeDHGx() : base(KeyExchangeHeader.KEYEX_TYPE_DH_GX, SIZE)
        {
            //our X would be 0x01010101....
            byte[] DHx = new byte[KC.k_dwDHKeySize];
            for (int i = 0; i < DHx.Length; i++)
            {
                DHx[i] = 1;
            }
            AuthClientBase.ComputeDHGX(DHGx, DHx);
        }
    }

    public class KeyExchangeDHGy : KeyExchangeHeader
    {
        // Data    ------------------------------------------------------------------------------
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_DH_GX;  // multi-tasking
        //public short                    cbEnt           = (short)SIZE; 
        [WireInfo(ArraySize=(int)KC.k_dwDHKeySize)]
        public byte[]                   DHGy            = new byte[KC.k_dwDHKeySize];

        public new const int SIZE = KeyExchangeHeader.SIZE + KC.k_dwDHKeySize;
        public KeyExchangeDHGy() : base(KeyExchangeHeader.KEYEX_TYPE_DH_GX, SIZE)
        {
        }
    }

    public class KeyExchangeAPReq : KeyExchangeHeader
    {
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_KERB_APREQ;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(WriteOnlyVarLenString=true)]
        public byte[]                    Data            = new byte[0];    // Kerberos    AP request

        public int CURRENT_SIZE
        {
            get
            {
                return KeyExchangeHeader.SIZE + Data.Length;
            }
        }

        public KeyExchangeAPReq() : base(KeyExchangeHeader.KEYEX_TYPE_KERB_APREQ, KeyExchangeHeader.SIZE)
        {
        }

        //we override these so we can fix the packet length to the correct field just before it gets serialized
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            cbEnt = (short)(CURRENT_SIZE);
            base.WriteStream(binaryWriter);
        }
    }

    public class KeyExchangeAPRep : KeyExchangeHeader
    {
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_KERB_APREP;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(ArraySize=(int)KC.k_APResponseSize)]   
        public byte[]                    Data            = null;  //new byte[KC.k_APResponseSize];    // Kerberos    AP response

        public new const int SIZE = KeyExchangeHeader.SIZE + KC.k_APResponseSize;
        public KeyExchangeAPRep() : base(KeyExchangeHeader.KEYEX_TYPE_KERB_APREP, SIZE)
        {
        }

        public override WireData ReadStream(BinaryReader br)
        {
            base.Type = br.ReadInt16();
            base.cbEnt = br.ReadInt16();

            int bytesRemaining = (int)(br.BaseStream.Length - br.BaseStream.Position);
            Data = br.ReadBytes(bytesRemaining);
            return this;
        }   

    }

    public class KeyExchangePadding : KeyExchangeHeader
    {
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_PADDING;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(WriteOnlyVarLenString=true)]
        public byte[]                   Padding         = new byte[0];

        public KeyExchangePadding(int paddingBytes) : base(KeyExchangeHeader.KEYEX_TYPE_PADDING, paddingBytes+SGPacket.SIZE)
        {
            Padding=new byte[paddingBytes];
        }
    }

    public class KeyExchangeTsPadding : KeyExchangeHeader
    {
        //public short                    Type            = KeyExchangeHeader.KEYEX_TYPE_PADDING;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(WriteOnlyVarLenString=true)]
        public byte[]                   Padding         = new byte[0];

        public KeyExchangeTsPadding(int paddingBytes) : base(KeyExchangeHeader.KEYEX_TYPE_PADDING, paddingBytes+SGPacket.SIZE)
        {
            Padding=new byte[paddingBytes];
        }
    }

    // This is not defined in xonline.x.  It's a glob of other types and represents the actual packet
    // sent to the SG.
    public class KeyExchangeRequestPacket : SendablePacket
    {
        // Data    ------------------------------------------------------------------------------
        public uint                     SPI             = 0;                                // Should be 0, otherwise SG won't recognize it
        public KeyExchangeInit          keyexInit       = new KeyExchangeInit();
        public KeyExchangeDHGx          keyexDhgx       = new KeyExchangeDHGx();
        public KeyExchangeAPReq         keyexAPReq      = new KeyExchangeAPReq();
        public KeyExchangePadding       keyexPadding    = new KeyExchangePadding(0);

        public void Reset()
        {
            keyexInit.Reset();
        }

        //we need to pad up to at least sg_MinXbToSGInitPacketSize size total
        //we override these so we can fix the packet length field to the correct size just before it gets serialized
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            FixPadding();
            base.WriteStream(binaryWriter);
        }
        private void FixPadding()
        {
            int padAmount = (int)(SGC.sg_MinXbToSGInitPacketSize - (KeyExchangeInit.SIZE + KeyExchangeDHGx.SIZE + keyexAPReq.CURRENT_SIZE));
            if (padAmount<0) padAmount=0;

            keyexPadding = new KeyExchangePadding(padAmount);
        }

        /// <summary>
        /// Build the Kerberos AP portion of the key exchange request packet.
        /// </summary>
        /// <param name="context">The context to use when building the AP.</param>
        /// <returns>A byte array containing the Kerberos AP portion of the key exchange request packet.</returns>
        public byte[] BuildAP (AuthContext context)
        {
            long APTime;
            byte[] pb = new byte[1500];
            int cb = (int) pb.Length;

            // Build byte array of pre-AP data
            // Consists of:
            //     KeyexInit
            //     KeyexDhgx
            BinaryWriter bw = new BinaryWriter(new MemoryStream(pb));
            keyexInit.WriteStream(bw);
            keyexDhgx.WriteStream(bw);

            byte[] sha = new byte[AuthClientBase.k_Sha_Digest_Len];
            byte[] key;
            byte[] bytesServiceCtx;

            if (context.IsXenonTitle || context.IsPanorama)
            {
                key = context.ServiceCtxXe.SessionKey;
                bytesServiceCtx = (byte[]) context.ServiceCtxXe;
            }
            else
            {
                key = context.ServiceCtxXbox.SessionKey;
                bytesServiceCtx = (byte[]) context.ServiceCtxXbox;
            }

            // Compute SHA of pre-AP data
            AuthClientBase.XcHmac4(
                key,
                key.Length,
                pb,
                (int)bw.BaseStream.Position,
                null, 0,
                null, 0,
                null, 0,
                sha,
                sha.Length);

            try
            {
                AuthClientBase.DLL_BuildAp(
                    bytesServiceCtx,
                    out APTime,
                    sha,
                    AuthClientBase.k_Sha_Digest_Len,
                    pb,
                    out cb);
            }
            finally
            {
                AuthClientBase.SpewKerbclientDebug();
            }

            byte[] returnPacket = new byte[cb];
            Buffer.BlockCopy(pb, 0, returnPacket, 0, cb);

            return returnPacket;
        }
    }

    // This is not defined in xonline.x.  It's a glob of other types and represents the actual packet
    // received from the SG.
    public class KeyExchangeResponsePacket : SendablePacket
    {
        // Data    ------------------------------------------------------------------------------
        public uint                     SPI             = 0;                                // 4 bytes
        public KeyExchangeInitResponse  keyexResp       = new KeyExchangeInitResponse();    // 64 bytes
        public KeyExchangeDHGy          keyexDhgy       = new KeyExchangeDHGy();            // 100 bytes
        public KeyExchangeSgToXbChallenge keyexChal     = null;                             // 284+codesize bytes (optional)
        public KeyExchangeAPRep         keyexAPRep      = new KeyExchangeAPRep();           // 119-ish bytes

        public const int SIZE = (4 + KeyExchangeInitResponse.SIZE + KeyExchangeDHGy.SIZE + KeyExchangeAPRep.SIZE);

        protected uint ExpectedSPI = 0;
        public int totalLength = 0;

        public KeyExchangeResponsePacket(uint expectedSPI)
        {
            this.ExpectedSPI = expectedSPI;
        }

        public override bool Check()
        {
            // Sometimes this returns a packet 1 byte short.  I don't know why but it doesn't seem
            // to hurt anything.
            if (recvSize < SIZE-1)
                return false;

            uint spi = (uint)(recvBuf[0] + (recvBuf[1] << 8) + (recvBuf[2] << 16) + (recvBuf[3] << 24));
            if (spi != ExpectedSPI)
                return false;

            return base.Check();
        }


        public override WireData ReadStream(BinaryReader br)
        {
            totalLength = (int)br.BaseStream.Length;
            int bytesRemaining;

            this.SPI = (uint)br.ReadInt32();
            this.keyexResp.ReadStream(br);
            this.keyexDhgy.ReadStream(br);

            // Peek at type and size
            // Read Challenge if it is available. It may not be.
            short type = br.ReadInt16();
            short size = br.ReadInt16();
            br.BaseStream.Seek(-4, SeekOrigin.Current);
            if (type == KeyExchangeHeader.KEYEX_TYPE_SGTOXB_CHAL)
            {
                if (size < KeyExchangeSgToXbChallenge.SIZE_WITHOUT_PKSIG)
                {
                    throw new SGException("SgToXbChal.cbEnt cannot be less than {0}, it was {1}",
                        KeyExchangeSgToXbChallenge.SIZE_WITHOUT_PKSIG, size);
                }

                bytesRemaining = (int)(br.BaseStream.Length - br.BaseStream.Position);
                if (bytesRemaining < size)
                {
                    // Since we read them, may as well set them, handy for debugging
                    //this.keyexChal.Type = type;
                    //this.keyexChal.cbEnt = size;
                    throw new SGException("{0} bytes available in stream, need at least {1} for SgToXb Challenge (plus APRep) (keyexresp size={2}, chal.cbEnt={3})",
                        bytesRemaining, size, totalLength, size);
                }
                this.keyexChal = new KeyExchangeSgToXbChallenge();
                this.keyexChal.ReadStream(br);
            }

            // Read APReply
//            bytesRemaining = (int)(br.BaseStream.Length - br.BaseStream.Position);
//            // sometimes it is 1 byte short
//            if (bytesRemaining < KeyExchangeAPRep.SIZE-1)
//            {
//                throw new SGException("{0} bytes available in stream, need at least {1} for APReply structure", bytesRemaining, KeyExchangeAPRep.SIZE);
//            }
            this.keyexAPRep.ReadStream(br);
            return this;
        }

    }

    
    // This is not defined in xonline.x.  It's a glob of other types and represents the actual packet
    // sent to the LSP (TS) server.
    public class KeyExchangeTsRequestPacket : SendablePacket
    {
        // Data    ------------------------------------------------------------------------------
        public uint                     SPI             = 0;                                // Should be 0, otherwise SG won't recognize it
        public KeyExchangeTsInit        keyexInit       = new KeyExchangeTsInit();
        public KeyExchangeAPReq         keyexAPReq      = new KeyExchangeAPReq();
        public KeyExchangeTsPadding     keyexPadding    = new KeyExchangeTsPadding(0);

        public void Reset()
        {
            keyexInit.Reset();
        }

        //we need to pad up to at least sg_MinXbToSGInitPacketSize size total
        //we override these so we can fix the packet length field to the correct size just before it gets serialized
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            FixPadding();
            base.WriteStream(binaryWriter);
        }
        private void FixPadding()
        {
            int padAmount = (int)(SGC.sg_MinXbToSGInitPacketSize - (KeyExchangeInit.SIZE + keyexAPReq.CURRENT_SIZE));
            if (padAmount<0) padAmount=0;

            keyexPadding = new KeyExchangeTsPadding(padAmount);
        }
    }

    // This is not defined in xonline.x.  It's a glob of other types and represents the actual packet
    // received from the LSP (TS) server.
    public class KeyExchangeTsResponsePacket : SendablePacket
    {
        // Data    ------------------------------------------------------------------------------
        public uint                     SPI             = 0;                                // 4 bytes
        public KeyExchangeTsInitResponse  keyexResp     = new KeyExchangeTsInitResponse();  // 36 bytes
        public KeyExchangeAPRep         keyexAPRep      = new KeyExchangeAPRep();           // 119-ish bytes

        public const int SIZE = (4 + KeyExchangeTsInitResponse.SIZE + KeyExchangeAPRep.SIZE);

        [WireInfo(Serialize=false)]
        protected uint ExpectedSPI = 0;
        
        [WireInfo(Serialize=false)]
        public int totalLength = 0;

        public KeyExchangeTsResponsePacket(uint expectedSPI)
        {
            this.ExpectedSPI = expectedSPI;
        }

        public override bool Check()
        {
            // Sometimes this returns a packet 1 byte short.  I don't know why but it doesn't seem
            // to hurt anything.
            if (recvSize < SIZE-1)
                return false;

            uint spi = (uint)(recvBuf[0] + (recvBuf[1] << 8) + (recvBuf[2] << 16) + (recvBuf[3] << 24));
            if (spi != ExpectedSPI)
                return false;

            return base.Check();
        }
    }

    #endregion

    #region SGMSG packets (SGInfo / SPIDATA)

    public class SgMsgHeader : SGPacket
    {
        public const int    SGMSG_TYPE_KICK_REQ             = 0x4705;  // CSgMsgKickReq
        public const int    SGMSG_TYPE_KICK_REP             = 0x4706;  // CSgMsgKickRep
        public const int    SGMSG_TYPE_SPIDATA_REQ          = 0x4710;  // CSgMsgSpiReq
        public const int    SGMSG_TYPE_SPIDATA_REP          = 0x4711;  // CSgMsgSpiRep
        public const int    SGMSG_TYPE_NOTIFY_CLI_DEL       = 0x4712;  // CSgMsgNotifyCliDelete
        public const int    SGMSG_TYPE_NOTIFY_CLI_UPD       = 0x4713;  // CSgMsgNotifyCliUpdate
        public const int    SGMSG_TYPE_NOTIFY_CLI_TCHG      = 0x4714;  // CSgMsgNotifyCliTitleChange
        public const int    SGMSG_TYPE_SPIDATA_REQ2         = 0x4716;  // CSgMsgSpiReq2
        public const int    SGMSG_TYPE_NOTIFY_CLI_UCHG      = 0x4717;  // CSgMsgNotifyCliUserChange
        public const int    SGMSG_TYPE_NOTIFY_SPI_UPD       = 0x4718;  // CSgMsgNotifySpiUpdate
        public const int    SGMSG_TYPE_SPIDATA              = 0x4782;  // CSgMsgSpiData in the payload
        public const int    SGMSG_TYPE_AUTHDATA             = 0x4783;  // CAuthData3 in the payload
        
        public SgMsgHeader(int type, int cbent) : base(type, cbent)
        {
        }
    }

    public class SgMsgKickReq : SgMsgHeader
    {
        public SGAddress SgAddr;

        public new const int SIZE = SgMsgHeader.SIZE + SGAddress.SIZE;

        public SgMsgKickReq () : base(SgMsgHeader.SGMSG_TYPE_KICK_REQ, SIZE) { }

        public override string ToString ()
        {
            return "SgMsgKickReq: " + SgAddr.ToString();
        }
    }

    public class SgMsgKickRep : SgMsgHeader
    {
        public SGAddress SgAddr;
        public byte NotFound;

        public new const int SIZE = SgMsgHeader.SIZE + SGAddress.SIZE + 1;

        public SgMsgKickRep () : base(SgMsgHeader.SGMSG_TYPE_KICK_REP, SIZE) { }

        public override string ToString ()
        {
            return "SgMsgKickRep: [" + (NotFound != 0 ? "NOT " : "") + "FOUND] " + SgAddr.ToString();
        }
    }

    public class SgMsgSpiData : SgMsgHeader
    {
        public ushort                   ClientPort      = 0;                // IP port of the client on the Internet
        public IpAddr                   ClientAddr      = new IpAddr();     // IP address of the client on the Internet
        public SGAddress                ClientSGAddr    = new SGAddress();  // SGADDR of the client
        public ushort                   VersionKeyEx    = 0;                // KeyEx version of the client
        public ushort                   FlagsKeyEx      = 0;                // Flags sent in KeyEx initiator
        [WireInfo(ArraySize=8)]
        public byte[]                    Nonce           = new byte[8]; 
        public long                     TimeInit        = 0;                // FILETIME marking session initiation
        public int                      fCs             = 0;                // TRUE if SG is providing connection services

        public new const int SIZE = SgMsgHeader.SIZE + 50;
        public SgMsgSpiData() : base(SgMsgHeader.SGMSG_TYPE_SPIDATA, SIZE)
        {
        }

        public override string ToString()
        {
            return String.Format("SpiData: Ip={0}, Port=0x{1:X4}, KeyexVersion={2}, KeyexFlags={3}, Nonce={4}, TimeInit=0x{5:X16}, fCs={6}",
                ClientAddr.ToString(),
                ClientPort,
                VersionKeyEx,
                FlagsKeyEx,
                ServerTestFramework.Utilities.Hexer.tohex(Nonce),
                TimeInit,
                fCs);
        }

    }

    public class SgMsgSpiReq : SgMsgHeader
    {
        public uint                     ReqNum          = 0;                // Request number from requester
        public IpAddr                   ClientAddr      = new IpAddr();     // IP address of the client on the DMZ
        public ushort                   ClientPort      = 0;                // IP port of the client on the DMZ

        public new const int SIZE = SgMsgHeader.SIZE + 10;
        public SgMsgSpiReq() : base(SgMsgHeader.SGMSG_TYPE_SPIDATA_REQ, SIZE)
        {
        }
    }

    public class SgMsgSpiReq2 : SgMsgHeader
    {
        public uint                     ReqNum          = 0;                // Request number from requester
        public IpAddr                   ClientAddr      = new IpAddr();     // IP address of the client on the DMZ
        public ushort                   ClientPort      = 0;                // IP port of the client on the DMZ
        public ushort                   AuthdataVersion = 0;                // Max supported authdata version

        public new const int SIZE = SgMsgHeader.SIZE + 12;
        public SgMsgSpiReq2() : base(SgMsgHeader.SGMSG_TYPE_SPIDATA_REQ2, SIZE)
        {
        }
    }

    public class SgMsgSpiRep : SgMsgHeader
    {
        //#define CBSGSPIREPMSG  (sizeof(CSgMsgSpiRep)+sizeof(CSgMsgSpiData)+sizeof(CSgMsgHdr)+sizeof(CAuthData3))

        public uint                     ReqNum          = 0;                // Copy of _dwReqNum from request
        public IpAddr                   ClientAddr      = new IpAddr();     // IP address of the client on the DMZ
        public ushort                   ClientPort      = 0;                // IP port of the client on the DMZ
        public byte                     fNotFound       = 0;                // TRUE if client not found (no auth-data enclosed)

        public new const int SIZE = SgMsgHeader.SIZE + 11;
        public SgMsgSpiRep() : base(SgMsgHeader.SGMSG_TYPE_SPIDATA_REP, SIZE)
        {
        }

        public override string ToString()
        {
            string s = String.Format("SpiRep: ReqNum=0x{0:X8}, fNotFound={1}, Ip={2}, Port=0x{3:X4}",
                ReqNum,
                fNotFound,
                ClientAddr.ToString(),
                ClientPort);
            return s;
        }

    }

    public class SgMsgAuthData : SgMsgHeader
    {
        public Authdata_Base AuthData = null;

#if false
        public override bool Check()
        {
            if (recvSize < 8)
                return false;

            short type = (short)(recvBuf[0] + (recvBuf[1] << 8));
            short cbent = (short)(recvBuf[2] + (recvBuf[3] << 8));
            short version = (short)(recvBuf[4] + (recvBuf[5] << 8));
            short size = (short)(recvBuf[6] + (recvBuf[7] << 8));
            
            if (type != SgMsgHeader.SGMSG_TYPE_AUTHDATA || cbEnt < 8)
                return false;

            authdataVersion = (int)version;

            return true;
        }
#endif

        public override WireData ReadStream(BinaryReader br)
        {
            // Check the size
            if (br.BaseStream.Length < 8)
            {
                throw new SGException("Stream length is less than 4, the minimum required for an Authdata packet");
            }
            
            // Read base header info
            this.Type = br.ReadInt16();
            this.cbEnt = br.ReadInt16();

            // Now peek at authdata fields
            short authdataVersion = br.ReadInt16();
            short size = br.ReadInt16();

            // Rewind to beginning of authdata section
            br.BaseStream.Seek(-4, SeekOrigin.Current);

            switch(authdataVersion)
            {
                case 2:
                    AuthData = new Authdata_Xbox2();
                    break;
                case 3:
                    AuthData = new Authdata_Xenon();
                    break;
                case 4:
                    AuthData = new Authdata_Xenon2();
                    break;
                default:
                    throw new SGException("Unknown authdata version {0}", authdataVersion);
            }

            AuthData.ReadStream(br);
            
            return this;
        }

        public SgMsgAuthData() : base(SgMsgHeader.SGMSG_TYPE_AUTHDATA, 4)
        {
        }
    }

    // This is not defined in xonline.x.  It's a glob of other types and represents the actual packet
    // received from the SG.
    //
    // The reply is actually of the form:
    // {
    //   CSgMsgSpiRep
    //   CSgMsgSpiData2
    //   CSgMsgHdr+CAuthData[2,3]
    // }
    //
    // where the last 2 structures are optional, depending on whether the user was found.
    //
    public class SgMsgSpiDataRepPacket : SendablePacket
    {
        public SgMsgSpiRep          SpiRep      = new SgMsgSpiRep();
        public SgMsgSpiData         SpiData     = null;  
        public SgMsgAuthData        SpiAuth     = null;

        public override bool Check()
        {
            if (recvSize < SgMsgSpiRep.SIZE)
                return false;

            short type = (short)(recvBuf[0] + (recvBuf[1] << 8));
            short cbent = (short)(recvBuf[2] + (recvBuf[3] << 8));

            if (type != SgMsgHeader.SGMSG_TYPE_SPIDATA_REP || cbent != SgMsgSpiRep.SIZE)
                return false;

            return true;
        }

        public override WireData ReadStream(BinaryReader br)
        {
            // Read #1
            SpiRep.ReadStream(br);

            // If user wasn't found, there will be no more data in the stream, otherwise we
            /// should read it.
            if (SpiRep.fNotFound == 0)
            {
                // Read the rest
                SpiData = new SgMsgSpiData();
                SpiData.ReadStream(br);

                SpiAuth = new SgMsgAuthData();
                SpiAuth.ReadStream(br);
            }
          
            return this;
        }

        public override void WriteStream(BinaryWriter bw)
        {
            SpiRep.WriteStream(bw);
            if (SpiData != null)
                SpiData.WriteStream(bw);
            if (SpiAuth != null)
                SpiAuth.WriteStream(bw);
        }

#if false
            // Check the size
            if (br.BaseStream.Length < SgMsgSpiRep.SIZE)
            {
                throw new SGException("Stream length is less than {0}, the minimum required for an SgMsgSpiRep packet", SgMsgSpiRep.SIZE);
            }

            int length = (int)br.BaseStream.Length;

            // Read #1
            SpiRep.ReadStream(br);
            length -= SpiRep.cbEnt;

            // If user wasn't found, there will be no more data in the stream
            if (SpiRep.fNotFound != 0)
            {
                throw new SGException("User (ip=0x{0:X}, port=0x{1:X}) not found in SpiData request",
                    SpiRep.ClientAddr.S_addr, SpiRep.ClientPort);
            }

            if (length <= SgMsgSpiData.SIZE + SGPacket.SIZE)
            {
                throw new SGException("Returned stream is too short, only have {0} bytes", br.BaseStream.Length);
            }

            // Read #2
            SpiData.ReadStream(br);
            length -= SpiData.cbEnt;

            // Read #3
            SpiAuth.ReadStream(br);
            
            return this;
        }
#endif

        public override string ToString()
        {
            string s = SpiRep.ToString();
            if (SpiData != null)
                s += "\n" + SpiData.ToString();
            if (SpiAuth != null)
                s += "\n" + SpiAuth.AuthData.ToString();
            return s;
        }
    }

    public class SgMsgNotifyHeader : SgMsgHeader
    {
        public SGAddress SgAddr;

        public new const int SIZE = SgMsgHeader.SIZE + SGAddress.SIZE;
        
        public SgMsgNotifyHeader (int type, int cbent) : base(type, cbent)
        {
        }
    }

    public class SgMsgNotifyCliDelete : SgMsgNotifyHeader
    {
        public UInt32 TitleId;

        public new const int SIZE = SgMsgNotifyHeader.SIZE + 4;

        public override int Size ()
        {
            return SIZE;
        }

        public SgMsgNotifyCliDelete () : base(SgMsgHeader.SGMSG_TYPE_NOTIFY_CLI_DEL, SIZE) { }
    }

    public class SgMsgNotifyCliUpdate : SgMsgNotifyHeader
    {
        public UInt64 UserId;
        public UInt64 Xnkid;
        public UInt32 AuthFlags;
        public UInt32 State;
        public UInt32 TitleId;
        public UInt16 TitleDataSize;
        [WireInfo(ArraySize = 256)]
        public byte[] TitleData;

        public new const int SIZE = SgMsgNotifyHeader.SIZE + 286;

        public override int Size ()
        {
            return SIZE;
        }

        public SgMsgNotifyCliUpdate () : base(SgMsgHeader.SGMSG_TYPE_NOTIFY_CLI_UPD, SIZE) { }
    }

    public class SgMsgNotifyCliTitleChange : SgMsgNotifyHeader
    {
        public UInt32 OldTitleId;
        public UInt32 NewTitleId;

        public new const int SIZE = SgMsgNotifyHeader.SIZE + 8;

        public override int Size ()
        {
            return SIZE;
        }

        public SgMsgNotifyCliTitleChange () : base(SgMsgHeader.SGMSG_TYPE_NOTIFY_CLI_TCHG, SIZE) { }
    }

    public class SgMsgNotifyCliUserChange : SgMsgNotifyHeader
    {
        public const UInt32 SECMSG_CLIUSERCHANGE_TYPE_ADD = 0x000000000; // Bit 0
        public const UInt32 SECMSG_CLIUSERCHANGE_TYPE_DEL = 0x000000001; // Bit 0

        [WireInfo(ArraySize = 4)]
        public ulong[] Users;
        public IpAddr InternetIp;
        public UInt32 Flags;

        public new const int SIZE = SgMsgNotifyHeader.SIZE + 40;

        public override int Size ()
        {
            return SIZE;
        }

        public SgMsgNotifyCliUserChange () : base(SgMsgHeader.SGMSG_TYPE_NOTIFY_CLI_UCHG, SIZE) { }
    }

    public class SgMsgNotifySpiUpdate : SgMsgNotifyHeader
    {
        public UInt32 OldSpi;

        public new const int SIZE = SgMsgNotifyHeader.SIZE + 4;

        public override int Size ()
        {
            return SIZE;
        }

        public SgMsgNotifySpiUpdate() : base(SgMsgHeader.SGMSG_TYPE_NOTIFY_SPI_UPD, SIZE) { }
    }
    #endregion

    #region SECMSG packets

    //[StructLayout(LayoutKind.Sequential, Pack=1)]
    public class SecMsgHeader : SGPacket
    {
        // Definitions (0x53 is 'S') ---------------------------------------------------------
        public const int    SECMSG_TYPE_DELETE              = 0x5300;  // CSecMsgDelete
        public const int    SECMSG_TYPE_PULSE               = 0x5301;  // CSecMsgPulse
        public const int    SECMSG_TYPE_XBTOSG_PULSE        = 0x5302;  // CSecMsgXbToSgPulse
        public const int    SECMSG_TYPE_SGTOXB_PULSE        = 0x5303;  // CSecMsgSgToXbPulse (Obsolete)
        public const int    SECMSG_TYPE_XBTOXB_FORWARD      = 0x5304;  // CSecMsgXbToXbForward
        public const int    SECMSG_TYPE_CHANGE_USERS_REQ    = 0x5305;  // CSecMsgChangeUsersReq
        public const int    SECMSG_TYPE_CHANGE_USERS_REP    = 0x5306;  // CSecMsgChangeUsersRep
        public const int    SECMSG_TYPE_XBTOSG_QOS_INIT     = 0x5307;  // CSecMsgXbToSgQosInit
        public const int    SECMSG_TYPE_SGTOXB_QOS_RESP     = 0x5308;  // CSecMsgSgToXbQosResp
        public const int    SECMSG_TYPE_SGTOXB_PULSE_2      = 0x5309;  // CSecMsgSgToXbPulse
        public const int    SECMSG_TYPE_XBTOSG_CHALRESP     = 0x530A;  // CSecMsgXbToSgChalResp
        public const int    SECMSG_TYPE_XBTOSG_NATDET_REQ   = 0x530B;  // No payload
        public const int    SECMSG_TYPE_SGTOXB_NATDET_REP   = 0x530C;  // No payload
        public const int    SECMSG_TYPE_CHANGE_USERS_NULL   = 0x530D;  // CSecMsgChangeUsersReq; insecure; test only
        public const int    SECMSG_TYPE_SGTOXB_CHAL         = 0x530E;  // New async challenge
        public const int    SECMSG_TYPE_XBTOSG_CHALRESP_2   = 0x530F;  // New async challenge response
        public const int    SECMSG_TYPE_XBTOSG_CHAL_ACK     = 0x5310;  // Ack sent by client to confirm SGTOXB_CHAL
        public const int    SECMSG_TYPE_SGTOXB_CHALRESP_ACK = 0x5311;  // Ack sent by SG to confirm XBTOSG_CHALRESP_2
        public const int    SECMSG_TYPE_XBTOXB_FORWARD2     = 0x5312;  // CSecMsgXbToXbForward2
        public const int    SECMSG_TYPE_XBTOSG_CHALRESP_3   = 0x5313;  // CSecMsgXbToSgChalResp3, New sync challenge response

        // These used to be defined separately
        public const int    QPF_EMPTY_FLAGS                 = 0x00;    // Empty flags set
        public const int    QPF_PAIR_TWO                    = 0x01;    // This is the second packet of the pair
        public const int    QPF_DATA_REQ                    = 0x02;    // This is a Qos data request only
        public const int    QPF_DATA_REP                    = 0x04;    // This ia a Qos data reply only
        public const int    QPF_DATA_NONE                   = 0x08;    // The host has no Qos data (sent in probe response)
        public const int    QPF_DISABLED                    = 0x10;    // This host has disabled its Qos listener

        public SecMsgHeader(int type, int cbent) : base(type, cbent)
        {
        }
        
        public static SecMsgHeader CreatePacket(byte[] data)
        {
            int type = 0;
            int size = 0;

            if (data == null || data.Length < 4)
            {
                throw new SGException("CreatePacket failed, data is too short or null");
            }
            type = (int)(data[0] + (data[1] << 8));
            size = (int)(data[2] + (data[3] << 8));

            return CreatePacket(data, 0, data.Length, type);
        }

        public static SecMsgHeader CreatePacket (byte[] data, int offset, int length, int type)
        {
            SecMsgHeader packet = null;

            if (data == null || data.Length < (offset + length))
            {
                throw new SGException("CreatePacket failed, data is too short or null");
            }

            switch (type)
            {
                case SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP:
                    packet = new SecMsgChangeUsersRep();
                    break;
                case SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP:
                    packet = new SecMsgQosResp();
                    break;
                case SecMsgHeader.SECMSG_TYPE_SGTOXB_PULSE_2:
                    packet = new SecMsgDataPulseResp();
                    break;
                case SecMsgHeader.SECMSG_TYPE_SGTOXB_NATDET_REP:
                    packet = new SecMsgNatDetRep();
                    break;
                case SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD:
                    packet = new SecMsgXbToXbForward();
                    break;
                case SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD2:
                    packet = new SecMsgXbToXbForward2();
                    break;
                case SecMsgHeader.SECMSG_TYPE_DELETE:
                    packet = new SecMsgDelete();
                    break;
                case SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL:
                    packet = new SecMsgSgToXbChal();
                    break;
                case SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK:
                    packet = new SecMsgSgToXbChalRespAck();
                    break;
                default:
                    throw new SGException("Don't know how to create packet of type 0x{0:X}, data.Length={1}", type, data.Length);
            }

            packet.ReadStream(new MemoryStream(data, offset, length));
            return packet;
        }
    }

    public class SecMsgSgToXbChal : SecMsgHeader, IEquatable<SecMsgSgToXbChal>
    {
        public const int ChallengeFlagBitType           = 0x00000001;   // 0=>HV, 1=>SV
        public const int ChallengeFlagBitSize           = 0x00000002;   // 0=>Small, 1=>Large

        /// <summary>
        /// Returns whether or not the flags indicate that the challenge can be used
        /// for the key exchange challenge or not
        /// </summary>
        public static bool ChallengeFlagKeyexSafe(uint ChallengeFlags)
        {
            return (ChallengeFlags & 0x3) == 0 ? true : false;
        }

        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     ChallengeNonce  = 0;
        public uint                     ChallengeFlags  = 0;
        [WireInfo(ArraySize=16)]
        public byte[]                    Params          = new byte[16];     // Challenge parameters
        [WireInfo(ArraySize=256)]
        public byte[]                    PkSig           = new byte[256];    // Digest of the rest of this entry
        
        // The rest of this entry is filled with challenge code that needs to be run
        // on the challenged xbox.  The challenge consists of the PkSig field above plus 
        // whatever spills into this section.  It may be 0.
        // Thus PkSig + ChalCode will either be a SupervisorChallenge or a HypervisorChallenge.

        [WireInfo(ArraySize=0)]
        public byte[]                   ChalCode        = null;

        public new const int SIZE = SecMsgHeader.SIZE + 280;
        public SecMsgSgToXbChal() : base(SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL, SIZE)
        {
        }

        public override string ToString()
        {
            return String.Format("[SgToXbChal] Nonce=0x{0:X8}, Flags=0x{1:X}, Params=0x{2}, ChalSize={3} ({4} extra)",
                ChallengeNonce,
                ChallengeFlags,
                Utilities.Hexer.tohex(Params),
                cbEnt - 28,
                cbEnt - SIZE);
        }

        public bool IsLargeSupervisorChallenge()
        {
            return (ChallengeFlags & 0x3) == 0x3;
        }

        public LargeSupervisorChallenge GetLargeSupervisorChallenge()
        {
            if (!IsLargeSupervisorChallenge())
                return null;
            return new LargeSupervisorChallenge(PkSig, ChalCode);
        }

        public override WireData ReadStream(BinaryReader br)
        {
            this.Type           = (short)br.ReadInt16();
            this.cbEnt          = (short)br.ReadInt16();
            this.ChallengeNonce = (uint)br.ReadInt32();
            this.ChallengeFlags = (uint)br.ReadInt32();
            this.Params         = (byte[])br.ReadBytes(16);
            this.PkSig          = (byte[])br.ReadBytes(256);

            int remaining       = this.cbEnt - SIZE;
            if (remaining > 0)
            {
                this.ChalCode       = (byte[])br.ReadBytes(remaining);
            }

            return this;
        }

        #region IEquatable<SecMsgSgToXbChal> Members

        public bool Equals (SecMsgSgToXbChal other)
        {
            return (
                ChallengeNonce == other.ChallengeNonce &&
                ChallengeFlags == other.ChallengeFlags &&
                ArrayEx.Equals<byte>(Params, other.Params) &&
                ArrayEx.Equals<byte>(PkSig, other.PkSig) &&
                ArrayEx.Equals<byte>(ChalCode, other.ChalCode)
                );
        }

        #endregion
    }

    public class LargeSupervisorChallenge
    {
        public byte[]       PkSig;              // 256 bytes
        public short        Version;
        public short        Size;
        public short        ChalId;
        public short        ChalVer;
        public int          ChalSize;
        public int          Context;

        public const int SIZE = 272;

        /// <summary>
        /// Allows for easy conversion from the way the challenge is stored in the input
        /// packet to a handy SupervisorChallenge structure.
        /// </summary>
        public LargeSupervisorChallenge(byte[] PkSig, byte[] ChalCode)
        {
            //System.Diagnostics.Debug.Assert(PkSig.Length == 256, "PkSig should be 256 bytes long");
            System.Diagnostics.Debug.Assert(ChalCode.Length >= 16, "ChalCode should be >= 16 bytes long");

            this.PkSig = PkSig;
            
            BinaryReader br = new BinaryReader(new MemoryStream(ChalCode));
            this.Version = br.ReadInt16();
            this.Size = br.ReadInt16();
            this.ChalId = br.ReadInt16();
            this.ChalVer = br.ReadInt16();
            this.ChalSize = br.ReadInt32();
            this.Context = br.ReadInt32();
        }

        public override string ToString()
        {
            return String.Format("[LargeSupervisorChal] Version={0}, Size={1}, ChalId=0x{2:X8}, ChalVer=0x{3:X}, ChalSize={4}, Context={5}",
                Version,
                Size,
                ChalId,
                ChalVer,
                ChalSize,
                Context);
        }
    }

    public class SecMsgXbToSgChalResp2 : SecMsgHeader
    {
        // The number of valid bytes in the packet can be determined by looking for the 
        // first non-zero byte from the end of the array.

        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP_2 ;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     ChallengeNonce  = 0;
        [WireInfo(ArraySize=1024)]
        public byte[]                   Execute         = null;    // 1024 byte answer from the client
        
        public new const int SIZE = SecMsgHeader.SIZE + 1028;
        public SecMsgXbToSgChalResp2() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP_2 , SIZE)
        {
            ManualArraySize = true;
        }

        public override void WriteStream(BinaryWriter bw)
        {
            if (Execute == null)
                Execute = new byte[1024];
            base.WriteStream(bw);
        }
    }

    public class SecMsgXbToSgChalAck : SecMsgHeader
    {
        // This packet is sent from the client to the server in order to acknowledge that a 
        // challenge with _dwSeqAck sequence number has been received. If the server does not 
        // receive this message in a timely fashion, it will resend the challenge.

        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_CHAL_ACK ;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     ChallengeNonce  = 0;
        
        public new const int SIZE = SecMsgHeader.SIZE + 4;
        public SecMsgXbToSgChalAck() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_CHAL_ACK , SIZE)
        {
        }
    }

    public class SecMsgSgToXbChalRespAck : SecMsgHeader
    {
        // This packet is sent from the server to the client in oder to acknowledge that a 
        // challenge response with _dwSeqAck sequence number has been received. If the client 
        // does not receive this message in a timely fashion, it will resend the challenge response.

        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     ChallengeNonce  = 0;
        
        public new const int SIZE = SecMsgHeader.SIZE + 4;
        public SecMsgSgToXbChalRespAck() : base(SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK, SIZE)
        {
        }
    }

    //[StructLayout(LayoutKind.Sequential, Pack=1)]
    public class SecMsgQosInit : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_QOS_INIT;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(ArraySize=8)]
        public byte[]                    Nonce           = new byte[8]; //AuthUtils.GetNewNonce(); // Nonce assigned by the initiator (8 bytes)
        public ushort                   QosIdx          = 0;            // Index assigned by the initiator
        public byte                     PktIdx          = 0;            // Packet sequence number
        public byte                     Flags           = 0;            // See QPF_* above

        public new const int SIZE = SecMsgHeader.SIZE + 12;
        public SecMsgQosInit() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_QOS_INIT, SIZE)
        {
        }

        public override void WriteStream(BinaryWriter bw)
        {
            bw.Write(base.Type);
            bw.Write(base.cbEnt);
            bw.Write(Nonce);
            bw.Write(QosIdx);
            bw.Write(PktIdx);
            bw.Write(Flags);

            byte[] arr = new byte[16] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            for (int i = SIZE, j = (int) cbEnt; i < j; i += 16)
            {
                bw.Write(arr, 0, (j > i + 16 ? 16 : j - i));
            }
        }
    }

    public class SecMsgQosResp : SecMsgHeader
    {
        // This is a response packet, let's not assign the correct values; instead, verify what gets returned.
        //public short                    Type            = 0;            // SecMsgHeader.SECMSG_TYPE_XBTOSG_QOS_INIT;
        //public short                    cbEnt           = 0;            // (short)SIZE;
        [WireInfo(ArraySize=8)]
        public byte[]                    Nonce           = new byte[8];  // Nonce assigned by the initiator (8 bytes)
        public ushort                   QosIdx          = 0;            // Index assigned by the initiator
        public byte                     PktIdx          = 0;            // Packet sequence number
        public byte                     Flags           = 0;            // See QPF_* above
        public uint                     Rtt             = 0;            // Time between recv of xmit of corresponding pkt in pair
        public uint                     Gap             = 0;            // Time between recv of pkt1 and pkt2 (less traffic)

        public new const int SIZE = SecMsgHeader.SIZE + 20;
        public SecMsgQosResp() : base(SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP, SIZE)
        {
        }

        // The rest of this entry contains the Qos data (if QPF_DATA_REP)
        
        public override string ToString()
        {
            return String.Format("QosResponse: nonce={0:X}, qosidx={1}, pktidx={2}, rtt={3}, gap={4}, flags={5:X}",
                                 Hexer.tohex(Nonce),
                                 QosIdx,
                                 PktIdx,
                                 Rtt,
                                 Gap,
                                 Flags);
        }
    }

    public class SecMsgPulse : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_PULSE;
        //public short                    cbEnt           = (short)SIZE;

        public new const int SIZE = SecMsgHeader.SIZE;
        public SecMsgPulse() : base(SecMsgHeader.SECMSG_TYPE_PULSE, SIZE)
        {
        }    
    }

    public class SecMsgDataPulse : SecMsgHeader
    {
        // Definitions -----------------------------------------------------------------------

        public const int XBPULSE_STATE_CHANGE           = 0x01;         // dwUserState changed
        public const int XBPULSE_XNKID_CHANGE           = 0x02;         // xnkidSession changed
        public const int XBPULSE_TDATA_CHANGE           = 0x04;         // abTitleData changed
        public const int XBPULSE_TITLE_CHANGE           = 0x08;         // dwTitleId changed

        // Data ------------------------------------------------------------------------------
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_PULSE;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     SeqAck          = 0;            // Acknowledgement sequence number

        public new const int SIZE = SecMsgHeader.SIZE + 4;
        public SecMsgDataPulse() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_PULSE, SIZE)
        {
        }

        // The rest of this entry is filled with a padded series of changes.
        //
        // Byte 0    - change type
        // Byte 1-8  - user PUID
        //
        // Type XBPULSE_STATE_CHANGE:
        // Byte 9-12 - new state
        //
        // Type XBPULSE_XNKID_CHANGE:
        // Byte 9-16 - new XNKID
        //
        // Type XBPULSE_TDATA_CHANGE:
        // Byte 9    - size in bytes of title data
        // Byte 10-x - new title data
        //
        // Type XBPULSE_TITLE_CHANGE:
        // Byte 9-12 - new title ID
    }

    public class SecMsgDataPulse_TitleChange : SecMsgDataPulse
    {
        public byte                     ChangeType      = SecMsgDataPulse.XBPULSE_TITLE_CHANGE;
        public ulong                    UserPuid        = 0;
        public uint                     TitleId         = 0;

        public new const int SIZE = SecMsgDataPulse.SIZE + 9 + 4;
        public SecMsgDataPulse_TitleChange()
        {
            this.cbEnt = SIZE;
        }
    }

    public class SecMsgDataPulse_StateChange : SecMsgDataPulse
    {
        public byte                     ChangeType      = SecMsgDataPulse.XBPULSE_STATE_CHANGE;
        public ulong                    UserPuid        = 0;
        public uint                     State           = 0;

        public new const int SIZE = SecMsgDataPulse.SIZE + 9 + 4;
        public SecMsgDataPulse_StateChange()
        {
            this.cbEnt = SIZE;
        }
    }

    public class SecMsgDataPulseResp : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_SGTOXB_PULSE_2;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     SeqAck          = 0;            // Acknowledgement sequence number

        public new const int SIZE = SecMsgHeader.SIZE + 4;
        public SecMsgDataPulseResp() : base(SecMsgHeader.SECMSG_TYPE_SGTOXB_PULSE_2, SIZE)
        {
        }

        // The rest of this entry contains a series of _qwUserId / CQVal-list pairs.
        // The end of the CQVal list specified by a zero DWORD or the end of this
        // entry, whichever comes first.
    }

    public class SecMsgDelete : SecMsgHeader
    {
        // Reasons for Delete
        public const int    SHUTDOWN        = 0x0000;   // Client is shutting down or logging off 
        public const int    UNREGISTER      = 0x0001;   // Client unregistered key
        public const int    KICK            = 0x0002;   // Client has been kicked for duplicate logon
        public const int    QOS             = 0x0003;   // Client finished Qos lookup
        public const int    KILL            = 0x0004;   // Server is terminating the session

        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_DELETE;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     Reason          = 0;

        public new const int SIZE = SecMsgHeader.SIZE + 4;
        public SecMsgDelete() : base(SecMsgHeader.SECMSG_TYPE_DELETE, SIZE)
        {
        }
    }

    public class SecMsgChangeUsersReq : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REQ;
        //public short                    cbEnt           = (short)SIZE;
        public uint                     UserPerm        = 0;            // Permutation and guest bits for all 4 users
        public long                     Time            = 0;            // Kerberos time of AP request

        // The rest of this entry contains the Kerberos AP request.

        [WireInfo(WriteOnlyVarLenString=true)]
        public byte[]                   APReqData       = new byte[0];  // Kerberos AP request

        public int CURRENT_SIZE
        {
            get
            {
                return SecMsgHeader.SIZE + 12 + APReqData.Length;
            }
        }

        public SecMsgChangeUsersReq() : base(SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REQ, SIZE)
        {
        }

        //we override these so we can fix the packet length to the correct field just before it gets serialized
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            cbEnt = (short)(CURRENT_SIZE);
            base.WriteStream(binaryWriter);
        }
    }

    public class SecMsgChangeUsersRep : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP;
        //public short                    cbEnt           = (short)SIZE;
        public long                     Time            = 0;            // Kerberos time of AP request

        public new const int SIZE = SecMsgHeader.SIZE + 8;
        public SecMsgChangeUsersRep() : base(SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP, SIZE)
        {
        }
    }

    public class SecMsgXbToSgChalResp : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(ArraySize=20)]
        public byte[]                   DvdHash         = new byte[20];     // Hash of part of DVD block
        [WireInfo(ArraySize=20)]
        public byte[]                   DvdCopy         = new byte[20];     // Copy of part of DVD block
        [WireInfo(ArraySize=256)]
        public byte[]                   Execute         = new byte[256];     // Result of executing the challenge code

        public new const int SIZE = SecMsgHeader.SIZE + 296;
        public SecMsgXbToSgChalResp() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP, SIZE)
        {
            ManualArraySize = true;
        }
    }

    public class SecMsgXbToSgChalResp3 : SecMsgHeader
    {
        //public short                    Type            = SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP;
        //public short                    cbEnt           = (short)SIZE;
        [WireInfo(ArraySize=1024)]
        public byte[]                   Execute         = new byte[1024];     // Result of executing the challenge code

        public new const int SIZE = SecMsgHeader.SIZE + 1024;
        public SecMsgXbToSgChalResp3 () : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_CHALRESP_3, SIZE)
        {
            ManualArraySize = true;
        }
    }

    public class SecMsgNatDetReq : SecMsgHeader
    {
        // no payload
        public new const int SIZE = SecMsgHeader.SIZE;
        public SecMsgNatDetReq() : base(SecMsgHeader.SECMSG_TYPE_XBTOSG_NATDET_REQ, SIZE)
        {
        }
    }

    public class SecMsgNatDetRep : SecMsgHeader
    {
        // no payload
        public new const int SIZE = SecMsgHeader.SIZE;
        public SecMsgNatDetRep() : base(SecMsgHeader.SECMSG_TYPE_SGTOXB_NATDET_REP, SIZE)
        {
        }
    }

    public class SecMsgXbToXbForward : SecMsgHeader
    {
        public SGAddress                sgaddr          = new SGAddress();

        // The rest of this entry contains the actual message being forwarded
        [WireInfo(ArraySize=0)]
        public byte[]                   message         = null;

        public new const int SIZE = SecMsgHeader.SIZE + SGAddress.SIZE;
        public SecMsgXbToXbForward() : base(SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD, SIZE)
        {
        }

        public override WireData ReadStream(BinaryReader br)
        {
            this.Type = (short)br.ReadInt16();
            this.cbEnt = (short)br.ReadInt16();
            sgaddr.ReadStream(br);

            int remaining = (int)(br.BaseStream.Length - br.BaseStream.Position);
            int messageLength = cbEnt - 4 - 20;  // the header + the SGADDR
            System.Diagnostics.Debug.Assert(messageLength <= remaining);
            message = br.ReadBytes(messageLength);

            return this;
        }

        public override void WriteStream(BinaryWriter bw)
        {
            base.cbEnt = (short)(SIZE + (message != null ? message.Length : 0));
            bw.Write(base.Type);
            bw.Write(base.cbEnt);
            sgaddr.WriteStream(bw);

            if (message != null && message.Length > 0)
            {
                bw.Write(message);
            }

        }
    }
    
    public class SecMsgXbToXbForward2 : SecMsgHeader
    {
        public SGAddress                sgaSender        = new SGAddress();
        public SGAddress                sgaTarget        = new SGAddress();

        // The rest of this entry contains the actual message being forwarded
        [WireInfo(ArraySize=0)]
        public byte[]                   message         = null;

        public new const int SIZE = SecMsgHeader.SIZE + (SGAddress.SIZE * 2);
        public SecMsgXbToXbForward2() : base(SecMsgHeader.SECMSG_TYPE_XBTOXB_FORWARD2, SIZE)
        {
        }

        public void SetMessage(byte[] payload)
        {
            message = payload;
            if (message != null)
            {
                this.cbEnt = (short)(SIZE + message.Length);
            }
        }

        public override WireData ReadStream(BinaryReader br)
        {
            this.Type = (short)br.ReadInt16();
            this.cbEnt = (short)br.ReadInt16();
            sgaSender.ReadStream(br);
            sgaTarget.ReadStream(br);

            int remaining = (int)(br.BaseStream.Length - br.BaseStream.Position);
            int messageLength = cbEnt - 4 - 40;  // the header + the 2*SGADDR
            System.Diagnostics.Debug.Assert(messageLength <= remaining);
            message = br.ReadBytes(messageLength);

            return this;
        }

        public override void WriteStream(BinaryWriter bw)
        {
            //base.cbEnt = (short)(SIZE + (message != null ? message.Length : 0));
            bw.Write(base.Type);
            bw.Write(base.cbEnt);
            sgaSender.WriteStream(bw);
            sgaTarget.WriteStream(bw);

            if (message != null && message.Length > 0)
            {
                bw.Write(message);
            }
        }
    }






    #endregion


}
