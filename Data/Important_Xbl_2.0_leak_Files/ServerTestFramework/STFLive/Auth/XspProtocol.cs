using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;
using System.Diagnostics;
using System.Threading;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Auth
{

// The following diagram, stolen from ip.cpp in the client tree, shows the layout of the 
// secure packet format. Note that the CryptPad is 0 to 7 for DES/DES3, or 0 to 15 for 
// AES.
//
//    +CXspHdr----------+cbDat-------------+      +cbTvo+CXspTail--------------------------+ 
// +---------------------------------------------------------------------------------------+
// |IP|UDP|dwSpiAndFlags|CryptData|CryptPad|      |Voice|wSeqLo|abHash                     |
// |20|8  |4            |Var      |0 thru 7|      |Var  |2     |10                         |
// |      |bFlags                   |Ports|TcpInfo|     |      |wSeqHi|dwSpiAndFlags|dwZero|
// |      |1                        |0/2/4|12     |     |      |2     |4            |4     |
// +---------------------------------------------------------------------------------------+
//                                +cbPad---+      |
//                                  +cbTov-+      |
//                                  +cbTex--------+
//
// The max allowed UDP or TCP packet that a client is allowed to send is 1264 bytes. The 
// true max is a bit larger, 1400 bytes.
//
// Our XspPacket class does not have to worry about IP or UDP headers. It only has to 
// worry about:
//
//     SpiAndFlags               [4 bytes]
//     Encrypted data            [var]
//     Extra data (ports, voice) [var]
//     Tail                      [12 bytes]
//


// ----------------------------------------------------------------------------------
// class XspBuffer 
//
// This class should be used to represent an xsp packet. It contains a single buffer that 
// is the size of the max udp payload size (1472 bytes). 
// 
// The Encode() method will encode a payload into this buffer and set up all the various 
// xsp offsets and sizes. The Encrypt() method will take this encoding information and 
// actually encrypt the packet in place. Using your own transport, you can then send this 
// buffer as a udp packet using the "RawBuffer" and "RawBufferLength" properties.
//
// Receiving should be done similarly. It's recommended to receive directly into 
// "RawBuffer", then set "RawBufferLength" correctly. Then call Decode() to make sense of 
// the packet, then call Decrypt() to decrypt it in place. Decrypt() is optional, of 
// course.
//
// Memory is only allocated once by this class. All work is done in place. The only copy 
// is when encoding a payload into the buffer.
//
// Using the properties to access the various chunks of the xsp packet will also allocate 
// and copy memory, so if you are going to re-use them, please cache the results.
//
// ----------------------------------------------------------------------------------
public class XspBuffer
{

    public const uint PAYLOAD_MAXUNSAFESIZE = 1440;  // max payload possible to send
    public const uint PAYLOAD_MAXSAFESIZE   = 1264;  // max payload client will send
    public const uint XSPBUFFER_MAXSIZE     = 1472;  // 1500 max enet - ip hdr - udp hdr

    public const int DATA_START_OFFSET = 4;

    private static readonly byte[] _ZeroArray = new byte[15];  // max block size minus 1

    /// <summary>The value of the port is unknown.</summary>
    private const uint UNKNOWN_PORT = 0x10000;
    /// <summary>The port used for SecMsg traffic.</summary>
    private const uint SECMSG_PORT = 0;

    private byte[]      _Buffer;
    private uint        _BufferLength;

    private uint        _SpiAndFlags;       // helper
    private uint        _SourcePort;
    private uint        _DestPort;
    private bool        _fEncrypted;

    private uint        _cbData;
    private uint        _cbPad;
    private uint        _cbTov;
    private uint        _cbTex;
    private uint        _cbVoi;
    private uint        _cbTvo;

    private int         _SequenceNumber;

    /// <summary>Used by the XspBufferManager to create a linked list.</summary>
    public XspBuffer Next = null;
    /// <summary>Used by the XspBufferManager to prevent double frees.</summary>
    internal int IsFree = 0;

#if XSPBUFFER_DEBUG
    // useful for debugging
    private static int _counter = 0;
    public int MyCounter;
#endif

    public XspBuffer()
    {
        _Buffer = null;
        _BufferLength = 0;
        _SpiAndFlags = 0;
        _SourcePort = 0;
        _DestPort = 0;
        _fEncrypted = false;
        _cbData = 0;
        _cbPad = 0;
        _cbTov = 0;
        _cbTex = 0;
        _cbVoi = 0;
        _cbTvo = 0;
        
#if XSPBUFFER_DEBUG
        MyCounter = Interlocked.Increment(ref _counter);
#endif
    }

    public byte[] RawBuffer
    {
        get 
        { 
            if (_Buffer == null)
            {
                _Buffer = new byte[XSPBUFFER_MAXSIZE];
            }
            return _Buffer; 
        }
    }

    public uint RawBufferLength
    {
        get { return _BufferLength; }
        set { _BufferLength = value; }
    }

    public uint Spi
    {
        get { return _SpiAndFlags & XspHeader.XSP_SPI_MASK; }
    }

    public uint XspType
    {
        get { return _SpiAndFlags & XspHeader.XSP_TYPE_MASK; }
    }

    public uint XspPadding
    {
        get 
        { 
            return ((_SpiAndFlags & XspHeader.XSP_DATPAD_MASK) >> XspHeader.XSP_DATPAD_SHIFT) |
                   ((_SpiAndFlags & XspHeader.XSP_DATPADEX_MASK) >> XspHeader.XSP_DATPADEX_SHIFT); 
        }
    }

    public bool IsKeyExchangeResponse
    {
        get
        {
            return (_SpiAndFlags == 0);
        }
    }

    public uint SourcePort
    {
        get { return _SourcePort; }
    }

    public uint DestPort
    {
        get { return _DestPort; }
    }

    /// <summary>
    /// The sequence number given for the last Encode or determined from the last Decode.
    /// </summary>
    public int SequenceNumber
    {
        get { return _SequenceNumber; }
    }

    public byte[] DataBuffer
    {
        get 
        {
            byte[] b = new byte[_cbData];
            uint idx = 4;
            Array.Copy(_Buffer, idx, b, 0, _cbData);
            return b;
        }
    }

    public uint DataBufferLength
    {
        get
        {
            return _cbData;
        }
        set
        {
            _cbData = value;
        }
    }

    public byte[] TexBuffer
    {
        get
        {
            byte[] b = new byte[_cbTex];
            uint idx = 4 + _cbData + _cbPad - _cbTov;
            Array.Copy(_Buffer, idx, b, 0, _cbTex);
            return b;
        }
    }
    
    public XspTcpInfo TcpInfo
    {
        get 
        { 
            if (_cbTex < XspTcpInfo.SIZE || 
                XspType < XspHeader.XSP_TYPE_TCP_0 ||
                XspType > XspHeader.XSP_TYPE_TCP_2)
            {
                // not tcp
                return null;
            }
            uint idx = TcpInfoOffset;
            if (idx + XspTcpInfo.SIZE >= _BufferLength)
            {
                // not yet parsed?
                return null;
            }
            XspTcpInfo tcpInfo = new XspTcpInfo();
            BinaryReader br = new BinaryReader(new MemoryStream(_Buffer));
            br.BaseStream.Position = idx;
            tcpInfo.ReadFromStream(br);
            return tcpInfo;
        }
    }

    public uint TcpInfoOffset
    {
        get
        {
            uint bytesPerPort = (XspType - XspHeader.XSP_TYPE_TCP_0) % 3;
            return (4 + _cbData + _cbPad - _cbTov + bytesPerPort * 2);
        }
    }

    public byte[] VoiceBuffer
    {
        get 
        {
            byte[] b = new byte[_cbVoi];
            uint idx = 4 + _cbData + _cbPad - _cbTov + _cbTex;
            Array.Copy(_Buffer, idx, b, 0, _cbVoi);
            return b;
        }
    }

    public byte[] TailBuffer
    {
        get 
        {
            byte[] b = new byte[12];
            uint idx = _BufferLength - 12;
            Array.Copy(_Buffer, idx, b, 0, 12);
            return b;
        }
    }

    #region Encode and writing to the buffer

    /// <summary>
    /// Fills the buffer with the provided information, ready for encryption.
    /// </summary>
    public void Encode(
        uint        blockSize,
        uint        baseXspType,
        uint        spi,
        byte[]      data,
        uint        dataIdx,
        uint        dataLength,
        byte[]      voice,
        uint        voiceIdx,
        uint        voiceLength,
        uint        sourcePort,
        uint        destPort,
        XspTcpInfo  tcpInfo,
        int         sequenceNumber)
    {
        if (data != null && dataLength > 0)
        {
            Buffer.BlockCopy(data, (int)dataIdx, RawBuffer, DATA_START_OFFSET, (int)dataLength);
        }
        EncodeWithDataInPlace(blockSize, baseXspType, spi, dataLength, voice, voiceIdx, voiceLength, sourcePort,
            destPort, tcpInfo, 0, sequenceNumber);
    }

    /// <summary>
    /// Fills the buffer with the provided information, ready for encryption.
    /// Uses the data that is already in the buffer.
    /// </summary>
    public void EncodeWithDataInPlace (
        uint        blockSize,
        uint        baseXspType,
        uint        spi,
        uint        dataLength,
        byte[]      voice,
        uint        voiceIdx,
        uint        voiceLength,
        uint        sourcePort,
        uint        destPort,
        object      tcpInfo,
        uint        tcpInfoIdx,
        int         sequenceNumber)
    {

        _fEncrypted = false;
        _SourcePort = sourcePort;
        _DestPort = destPort;

        //
        // Prep work
        //

        // How many bytes per port?
        // Sec Msgs don't use the ports, so always default to 0 bytes here
        uint bytesPerPort;
        if ((baseXspType == XspHeader.XSP_TYPE_SEC) || (sourcePort == 1000 && destPort == 1000))
        {
            bytesPerPort = 0;
        }
        else if (sourcePort > 1000 && sourcePort <= 1255 &&
                 destPort   > 1000 && destPort   <= 1255)
        {
            bytesPerPort = 1;
        }
        else
        {
            bytesPerPort = 2;
        }

        // Streams
        MemoryStream ms = new MemoryStream(RawBuffer);
        BinaryWriter bw = new BinaryWriter(ms);

        //
        // Adjust pointers and sizes
        //

        _cbData = dataLength;
        _cbPad = dataLength % blockSize;
        _cbPad = (_cbPad > 0) ? blockSize - _cbPad : 0;
        _cbTex = bytesPerPort * 2 + (tcpInfo == null ? 0 : XspTcpInfo.SIZE);
        _cbTov = Math.Min(_cbPad, _cbTex);
        _cbVoi = voiceLength;
        _cbTvo = (uint)(voiceLength + ((voiceLength > 0 && dataLength > 0) ? 1 : 0)); // that extra byte before tail

        Debug.Assert(((_cbData + _cbPad) % blockSize) == 0, "Data plus pad is not a multiple of block size.");
        // This Assert is invalid as a TCP ACK packet will often have no data
        //Debug.Assert(dataLength > 0 || voiceLength > 0, "No data!");

        // SpiAndFlags - spi, type, pad
        _SpiAndFlags = 0;
        _SpiAndFlags = spi & XspHeader.XSP_SPI_MASK;
        _SpiAndFlags |= baseXspType + bytesPerPort;
        _SpiAndFlags |= (_cbPad << XspHeader.XSP_DATPAD_SHIFT) & XspHeader.XSP_DATPAD_MASK |
                        (_cbPad << XspHeader.XSP_DATPADEX_SHIFT) & XspHeader.XSP_DATPADEX_MASK;


        //
        // Begin encoding
        //
       
        // spi
        bw.Write(_SpiAndFlags);
       
        // data
        if (_cbData > 0)
        {
            bw.Seek((int)_cbData, SeekOrigin.Current);
        }
       
        // unused padding
        uint cbPadUnused = _cbPad - _cbTov;
        if (cbPadUnused > 0)
        {
            bw.Write(_ZeroArray, 0, (int)(cbPadUnused));  // unused padding must be zeroed
        }
       
        // ports
        if (bytesPerPort == 1)
        {
            bw.Write((byte)(sourcePort - 1000));
            bw.Write((byte)(destPort - 1000));
        }
        else if (bytesPerPort == 2)
        {
            bw.Write((ushort)NetConstants.HTONS((ushort)sourcePort));
            bw.Write((ushort)NetConstants.HTONS((ushort)destPort));
        }

        // tcpinfo, it can be an XspTcpInfo or a byte array
        if (tcpInfo != null)
        {
            XspTcpInfo xti = tcpInfo as XspTcpInfo;

            if (xti != null)
            {
                xti.WriteToStream(bw);
            }
            else
            {
                byte[] tcpinfo_bytes = tcpInfo as byte[];

                if (tcpinfo_bytes != null)
                {
                    bw.Write(tcpinfo_bytes, (int)tcpInfoIdx, (int)(XspTcpInfo.SIZE));
                }
            }
        }

        // voice data
        if (_cbVoi > 0)
        {
            bw.Write(voice, (int)voiceIdx, (int)_cbVoi);
        }

        // extra byte for VDP packets specifying data size in blocks
        if (_cbTvo > _cbVoi)
        {
            byte numDataBlocks = (byte)((blockSize >> 3) * ((_cbData + (blockSize - 1)) / blockSize));
            bw.Write(numDataBlocks);
        }

        // tail
        // Does this work out to loword first then hiword?
        bw.Write(sequenceNumber);
        bw.Write(_SpiAndFlags);
        bw.Write(_ZeroArray, 0, 4);

        _BufferLength = (uint)bw.BaseStream.Position;
        _SequenceNumber = sequenceNumber;

        Debug.Assert(_BufferLength <= XSPBUFFER_MAXSIZE);
        Debug.Assert(4 + _cbData + _cbPad + (_cbTex - _cbTov) + _cbTvo + 12 == _BufferLength);
    }

    /// <summary>
    /// Creates a <c>BinaryWriter</c> for directly writing XSP body data to the buffer.
    /// </summary>
    /// <returns>A BinaryWriter that can be used to write data for use by EncodeWithDataInPlace.</returns>
    public BinaryWriter GetBinaryWriter ()
    {
        return new BinaryWriter(new MemoryStream(RawBuffer, DATA_START_OFFSET, 
            (int)XSPBUFFER_MAXSIZE - DATA_START_OFFSET));
    }

    #endregion

    #region Decode and reading from the buffer

    // ----------------------------------------------------------------------------------
    // Decode
    //
    // Decodes a buffer into meaningful xsp-related points and sizes. Does not decrypt or 
    // copy any memory.
    //
    // You must pass in the receive sequence number, and this method will update that 
    // number for you based on the loword exposed in the tail.
    // ----------------------------------------------------------------------------------
    public void Decode(
        uint        blockSize,
        ref int     sequenceNumber)
    {
        _fEncrypted = true;
        _cbData = 0;
        _cbPad = 0;
        _cbTov = 0;
        _cbTex = 0;
        _cbVoi = 0;
        _cbTvo = 0;
        _SourcePort = UNKNOWN_PORT;
        _DestPort = UNKNOWN_PORT;

        MemoryStream ms = new MemoryStream(_Buffer); 
        BinaryReader br = new BinaryReader(ms);

        _SpiAndFlags = br.ReadUInt32();

        if (_SpiAndFlags == 0)
        {
            // keyex packet, none of the normal XSP applies here
            return;
        }

        _cbPad = XspPadding;

        if (XspType == XspHeader.XSP_TYPE_SEC)
        {
            // tail is 12, spi is 4
            _cbData = _BufferLength - 12 - 4 - _cbPad;

            // set the ports
            _SourcePort = SECMSG_PORT;
            _DestPort = SECMSG_PORT;
        }
        else
        {
            uint bytesPerPort = (XspType - XspHeader.XSP_TYPE_TCP_0) % 3;
            uint baseXspType = XspType - bytesPerPort;

            _cbTex += 2 * bytesPerPort;
            if (baseXspType == XspHeader.XSP_TYPE_TCP_0)
            {
                _cbTex += XspTcpInfo.SIZE;
            }

            _cbTov = Math.Min(_cbPad, _cbTex);
            Debug.Assert(_BufferLength >= 4 + _cbPad + (_cbTex - _cbTov) + 12);

            // data + voice 
            _cbData = _BufferLength - 4 - _cbPad - (_cbTex - _cbTov) - 12; 
            
            // voice packet of some kind?
            if (baseXspType >= XspHeader.XSP_TYPE_VDP_0)
            {
                if (baseXspType == XspHeader.XSP_TYPE_VDP_0)
                {
                    // Read that bloody extra byte. It's always a multiple of 8 bytes, 
                    // even for AES.
                    byte numDataBlocks = _Buffer[_BufferLength - 12 - 1];
                    _cbData = (uint)(numDataBlocks * 8 - _cbPad);
                        
                    // Must have voice data present
                    Debug.Assert(_BufferLength >= 4 + _cbData + _cbPad + (_cbTex - _cbTov) + 1 + 12);
                    
                    _cbTvo = _BufferLength - 4 - _cbData - _cbPad - (_cbTex - _cbTov) - 12;
                    _cbVoi = _cbTvo - 1;
                }
                else if (baseXspType == XspHeader.XSP_TYPE_VDP_VO_0)
                {
                    _cbTvo = _cbData;
                    _cbVoi = _cbData;
                    _cbData = 0;
                }
            }

            // Grab the ports now, if we can
            uint idx = 4 + _cbData + _cbPad - _cbTov;
            if (bytesPerPort == 0)
            {
                _SourcePort = 1000;
                _DestPort = 1000;
            }
            if (bytesPerPort == 1)
            {
                // its the first byte in cbTex, any padding encrypts it
                if (_cbPad == 0)
                {
                    _SourcePort = (uint)(_Buffer[idx] + 1000);
                }
                if (_cbPad <= 1)
                {
                    _DestPort = (uint)(_Buffer[idx + 1] + 1000);
                }
            }
            else
            {
                // its the first two bytes in cbTex, any padding encrypts it
                if (_cbPad == 0)
                {
                    _SourcePort = (uint)NetConstants.HTONS(BitConverter.ToUInt16(_Buffer, (int)idx));
                }
                if (_cbPad <= 2)
                {
                    _DestPort = (uint)NetConstants.HTONS(BitConverter.ToUInt16(_Buffer, (int)idx + 2));
                }
            }
        }

        Debug.Assert(((_cbData + _cbPad) % blockSize) == 0);
        Debug.Assert(_BufferLength == 4 + _cbData + _cbPad + (_cbTex - _cbTov) + _cbTvo + 12);

        // Decode that sequence number. Ugh.
        uint seqLo = (uint)(sequenceNumber & 0x0000FFFF);
        uint xspSeq = (uint)BitConverter.ToUInt16(_Buffer, (int)_BufferLength - 12);
        if (xspSeq < seqLo && (xspSeq - seqLo) < 0x8000)
        {
            xspSeq += 0x10000;
        }
        xspSeq += (uint)(sequenceNumber & 0xFFFF0000);
        sequenceNumber = _SequenceNumber = (int)xspSeq;
    }

    /// <summary>
    /// Reads the Spi directly from the buffer.
    /// </summary>
    /// <returns>The Spi from the buffer.</returns>
    public uint DecodeSpi ()
    {
        if (RawBufferLength < 4)
        {
            throw new InvalidOperationException("The buffer is not long enough to contain a Spi and flags.");
        }

        return GetUInt32(0) & XspHeader.XSP_SPI_MASK;
    }

    /// <summary>
    /// Reads the Spi and flags directly from the buffer, saving them into the instance.
    /// </summary>
    /// <returns>The value of the Spi and flags.</returns>
    public uint DecodeSpiAndFlags ()
    {
        if (RawBufferLength < 4)
        {
            throw new InvalidOperationException("The buffer is not long enough to contain a Spi and flags.");
        }

        _SpiAndFlags = GetUInt32(0);
        return _SpiAndFlags;
    }

    /// <summary>
    /// Reads the Spi directly from the inner buffer of a key exchange packet.
    /// </summary>
    /// <returns>The Spi from the buffer.</returns>
    public uint DecodeSpiFromKeyExPacket ()
    {
        if (RawBufferLength < 16)
        {
            throw new InvalidOperationException("The buffer is not long enough to contain a Spi and flags in the key exchange area.");
        }

        return GetUInt32(12) & XspHeader.XSP_SPI_MASK;
    }

    /// <summary>
    /// Reads the Xsp type directly from the buffer.
    /// </summary>
    /// <returns>The Xsp type of the buffer.</returns>
    public uint DecodeXspType ()
    {
        if (RawBufferLength < 4)
        {
            throw new InvalidOperationException("The buffer is not long enough to contain a Spi and flags.");
        }

        return GetUInt32(0) & XspHeader.XSP_TYPE_MASK;
    }

    /// <summary>
    /// Gets a uint value from the buffer, correcting any endianess issues.
    /// </summary>
    /// <param name="startIndex">The first of the bytes to convert.</param>
    /// <returns>A uint value read from the buffer.</returns>
    public uint GetUInt32 (int startIndex)
    {
        if (startIndex < 0 || RawBufferLength < ((uint)startIndex) + 4)
        {
            throw new ArgumentOutOfRangeException("startIndex");
        }
        return BitConverter.ToUInt32(RawBuffer, startIndex);
    }

    /// <summary>
    /// Gets a uint value from the buffer, correcting any endianess issues.
    /// </summary>
    /// <param name="startIndex">The first of the bytes to convert.</param>
    /// <returns>A uint value read from the buffer.</returns>
    public ushort GetUInt16 (int startIndex)
    {
        if (startIndex < 0 || RawBufferLength < ((uint)startIndex) + 2)
        {
            throw new ArgumentOutOfRangeException("startIndex");
        }
        return BitConverter.ToUInt16(RawBuffer, startIndex);
    }

    /// <summary>
    /// Sets a uint value into the buffer, correcting any endianess issues.
    /// </summary>
    /// <param name="startIndex">The index of the first byte to write.</param>
    /// <param name="value">The uint value to write into the buffer.</param>
    public unsafe void SetUInt32 (int startIndex, uint value)
    {
        if (startIndex < 0 || startIndex > XSPBUFFER_MAXSIZE - 4)
        {
            throw new ArgumentOutOfRangeException("startIndex");
        }
        // copying what BitConverter does for GetBytes, just don't want to allocate a new tiny array
        fixed (byte* numRef = &(RawBuffer[startIndex]))
        {
            *((uint*)numRef) = value;
        }
    }

    #endregion

    #region Encryption/Decryption

    // ----------------------------------------------------------------------------------
    // Encrypt 
    //
    // Encrypts and hashes (the xsp tail stuff) the buffer in place. Must pass in the 
    // correct xsp send sequence number.
    // ----------------------------------------------------------------------------------
    public void Encrypt(SecReg secKeys, int sequenceNumber)
    {
        if (_fEncrypted || _BufferLength == 0)
        {
            // Already encrypted
            return;
        }

        unsafe 
        {
            fixed (byte *pb1 = &_Buffer[4])
            {
                // Any data to encrypt? a voice-only packet would have none.
                if (_cbData + _cbPad > 0)
                {
                    byte[] iv = secKeys.CalcIvAtSeq(secKeys.IvXmit, (uint)sequenceNumber);

                    // Encrypt it

                    secKeys.CryptUnsafe(
                        true, 
                        iv, 
                        pb1, _cbData + _cbPad, 
                        null, 0);
                }
               
                // Hash it, fill last 10 bytes of tail with hash. Hash the data + pad 
                // (pb2) and the rest (pb1). This is how the SG verifies it:
                //
                // cb1 = ROUNDUP4((_cbTex - _cbTov) + _cbTvo + offsetof(CXspTail, _dwZero));
                //
                // This is basically the entire packet length, minues the 4 byte spi at 
                // the beginning, minus the 4 byte dwZero at the end, rounded up to a 4 
                // byte boundary. Notice, though, that is hashed in the order of pb1 | 
                // pb2, or (rest of data) | (data).
                //

                uint dataLen = _cbData + _cbPad;
                uint nondataLen = (_cbTex - _cbTov) + _cbTvo + 8;
                nondataLen = (uint)((nondataLen + 3) & ~3);  // ROUNDUP4

                Debug.Assert(dataLen + nondataLen == (uint)((_BufferLength - 4 - 4 + 3) & ~3));

                byte[] hmacData = new byte[10];
                secKeys.HmacUnsafe(
                    true, 
                    pb1 + dataLen, nondataLen,
                    pb1, dataLen,
                    null, 0,
                    null, 0,
                    hmacData, 10);
                Array.Copy(hmacData, 0, _Buffer, _BufferLength - 10, 10);
            }
        }
    }

    // ----------------------------------------------------------------------------------
    // Decrypt 
    //
    // Decrypts the buffer in place using the supplied receive sequence number, which 
    // should have been derived from the Decode() method.
    // 
    // Does not verify the signature of the packet. It could, which may save you the cost 
    // of a decryption. Meh.
    // ----------------------------------------------------------------------------------
    public void Decrypt(SecReg secKeys, int sequenceNumber)
    {
        if (!_fEncrypted || _BufferLength == 0)
        {
            // Already decrypted
            return;
        }
        
        unsafe 
        {
            fixed (byte *pb1 = &_Buffer[4])
            {
                // Verify hash?
                //
                // don't care. too slow.


                // Decrypt it

                // Any data to decrypt?
                if (_cbData + _cbPad > 0)
                {
                    byte[] iv = secKeys.CalcIvAtSeq(secKeys.IvRecv, (uint)sequenceNumber);

                    secKeys.CryptUnsafe(
                        false,
                        iv, 
                        pb1, _cbData + _cbPad, 
                        null, 0);
                }
            }
        }

        // mark as unencrypted
        _fEncrypted = false;

        // Grab the ports now
        uint idx = 4 + _cbData + _cbPad - _cbTov;
        uint bytesPerPort = (XspType - XspHeader.XSP_TYPE_TCP_0) % 3;
        if (XspType == XspHeader.XSP_TYPE_SEC)
        {
            _SourcePort = SECMSG_PORT;
            _DestPort = SECMSG_PORT;
        }
        else if (bytesPerPort == 0)
        {
            _SourcePort = 1000;
            _DestPort = 1000;
        }
        else if (bytesPerPort == 1)
        {
            _SourcePort = (uint)(_Buffer[idx] + 1000);
            _DestPort = (uint)(_Buffer[idx + 1] + 1000);
        }
        else
        {
            _SourcePort = (uint)NetConstants.HTONS(BitConverter.ToUInt16(_Buffer, (int)idx));
            _DestPort = (uint)NetConstants.HTONS(BitConverter.ToUInt16(_Buffer, (int)idx + 2));
        }
    }

    #endregion
}


// ----------------------------------------------------------------------------------
// class XspTcpInfo
//
// This is the "tcp header" encapsulated inside xsp packets. It's quite dumb now and 
// serves as a placeholder for the user to fill in.
//
// ----------------------------------------------------------------------------------
public class XspTcpInfo
{
    public const uint SIZE = 12;

    public UInt32      _SeqNum;
    public UInt32      _AckNum;
    public byte        _HdrLen;  // number of DWORDS in TCP header, high 4 bits
    public byte        _Flags;
    public UInt16      _Window;

    public XspTcpInfo()
    {
        _SeqNum = 0;
        _AckNum = 0;
        _HdrLen = 0;
        _Flags = 0;
        _Window = 0;
    }

    public void WriteToStream(BinaryWriter bw)
    {
        bw.Write(IPAddress.HostToNetworkOrder((int)_SeqNum));
        bw.Write(IPAddress.HostToNetworkOrder((int)_AckNum));
        bw.Write(_HdrLen);
        bw.Write(_Flags);
        bw.Write(IPAddress.HostToNetworkOrder((short)_Window));
    }

    public void ReadFromStream(BinaryReader br)
    {
        _SeqNum = (uint)IPAddress.NetworkToHostOrder(br.ReadInt32());
        _AckNum = (uint)IPAddress.NetworkToHostOrder(br.ReadInt32());
        _HdrLen = br.ReadByte();
        _Flags = br.ReadByte();
        _Window = (ushort)IPAddress.NetworkToHostOrder(br.ReadInt16());
    }

    public override string ToString()
    {
        return String.Format(
            "[len={0} seq={1} ack={2} win={3} flags={4}]",
            _HdrLen,
            _SeqNum,
            _AckNum,
            _Window,
            _Flags);
    }



}

/// <summary>
/// Manages an xsp session with the SG.
///
/// The idea is this class manages the low-ish level xsp session information. It should not 
/// be aware of key exchanges, ip addresses, heartbeats, secmsgs, key information, 
/// kerberos, etc. It does one task (encode/decode & encrypt/decrypt XspBuffers) and does 
/// it well.
/// </summary>
public class XspSession 
{

    // ----------------------------------------------------------------------------------
    // Private members
    // ----------------------------------------------------------------------------------
    #region Private Members

    private SecReg      _SecKeys;

    // SequenceXmit will be the next seqnum to use; SequenceRecv is the expected seqnum.
    private int         _SequenceXmit;
    private int         _SequenceRecv;

    #endregion

    // ----------------------------------------------------------------------------------
    // Constructors
    // ----------------------------------------------------------------------------------
    #region Constructors

    /// <summary>
    /// Creates a new XSP session.
    /// </summary>
    /// <param name="secKeys">The security information necessary to encrypt/decrypt.</param>
    public XspSession(SecReg secKeys)
    {
        _SecKeys        = secKeys;
        _SequenceXmit   = 0;
        _SequenceRecv   = 1;
    }

    #endregion

    #region Private Helpers

    private int GetNextSequenceXmit ()
    {
        return Interlocked.Increment(ref _SequenceXmit);
    }

    #endregion

    #region Public Properties

    /// <summary>The next sequence number that will be used when transmitting.</summary>
    public int SequenceXmit { get { return _SequenceXmit + 1; } }

    /// <summary>The last sequence number received and decoded.</summary>
    public int SequenceRecv { get { return _SequenceRecv; } }

    /// <summary>The SPI that this session is receiving on.</summary>
    /// <remarks>The names are reversed in the SecKeys, just to make things harder...</remarks>
    public uint ReceiveSPI { get { return _SecKeys.SpiXmit; } }

    /// <summary>The SPI that this session is transmitting on.</summary>
    /// <remarks>The names are reversed in the SecKeys, just to make things harder...</remarks>
    public uint TransmitSPI { get { return _SecKeys.SpiRecv; } }

    #endregion

    #region Public Functions

    // ----------------------------------------------------------------------------------
    // SyncSequenceNumbers
    //
    // This is a dirty hack, since XspSession currently lives outside the SgClient world, 
    // but yet they share the same XSP session. Once XspSession replaces XspPacket in 
    // SgClient, this hack should be removed.
    //
    // Sigh, allow the hack to continue living for my own convenience.
    // ----------------------------------------------------------------------------------
    public void SyncSequenceNumbers(SgClient sg)
    {
        if (_SequenceXmit > sg.SequenceXmit)
            sg.SequenceXmit = (uint)_SequenceXmit;
        else
            _SequenceXmit = (int)sg.SequenceXmit;

        if (_SequenceRecv > sg.SequenceRecv)
            sg.SequenceRecv = (uint)_SequenceRecv;
        else
            _SequenceRecv = (int)sg.SequenceRecv;
    }


    /// <summary>
    /// Allocates a new XspBuffer to be used by the encoding functions. Possible allocation 
    /// options one could implement here:
    ///
    ///   * Allocate a new one each call.  
    ///   * Better would be to use a free list of buffers to save the memory allocation.  
    ///   * Or if you know your app is synchronous and/or thread-safe, it could cache a 
    ///   single instance of a buffer and keep re-using it.  
    ///   * Or make it configurable!
    /// 
    /// I think we'll go with #3 for now. Just cause.
    /// 
    /// UPDATE: Was 3, switched to use XspBufferManager, so make that a #2.
    /// </summary>
    /// <returns>An XspBuffer.</returns>
    /// <remarks>Why is this public?</remarks>
    public XspBuffer AllocateXspBuffer()
    {
        return XspBufferManager.Allocate();
    }


    // ----------------------------------------------------------------------------------
    // Encode*
    //
    // These functions take a bunch of inputs and return an encoded and encrypted 
    // XspBuffer. The SequenceXmit member will be incremented. These are very convenient 
    // wrappers around the XspBuffer.Encode() method.
    // ----------------------------------------------------------------------------------

    #region EncodeSecMsg*

    public XspBuffer EncodeSecMsg (byte[] payload, uint payloadLength)
    {
        XspBuffer xspBuffer = AllocateXspBuffer();
        EncodeSecMsg(xspBuffer, payload, payloadLength);
        return xspBuffer;
    }

    public void EncodeSecMsg(
        XspBuffer xspBuffer,
        byte[]  payload, 
        uint    payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.Encode(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_SEC,
            _SecKeys.SpiRecv,
            payload, 0, payloadLength,
            null, 0, 0,
            0, 0,
            null,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    public XspBuffer EncodeSecMsg (SecMsgHeader secMsg)
    {
        XspBuffer xspBuffer = AllocateXspBuffer();
        EncodeSecMsg(xspBuffer, secMsg);
        return xspBuffer;
    }

    public void EncodeSecMsg (XspBuffer xspBuffer, SecMsgHeader secMsg)
    {
        int seq = GetNextSequenceXmit();

        BinaryWriter bw = xspBuffer.GetBinaryWriter();
        secMsg.WriteStream(bw);

        xspBuffer.EncodeWithDataInPlace(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_SEC,
            _SecKeys.SpiRecv,
            (uint)bw.BaseStream.Position,
            null, 0, 0,
            0, 0,
            null, 0,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    #endregion

    #region EncodeUdp*

    public XspBuffer EncodeUdp (uint sourcePort, uint destPort, byte[] payload, uint payloadLength)
    {
        XspBuffer xspBuffer = AllocateXspBuffer();
        EncodeUdp(xspBuffer, sourcePort, destPort, payload, payloadLength);
        return xspBuffer;
    }
        
    public void EncodeUdp(
        XspBuffer xspBuffer,
        uint    sourcePort,
        uint    destPort,
        byte[]  payload, 
        uint    payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.Encode(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_UDP_0,
            _SecKeys.SpiRecv,
            payload, 0, payloadLength,
            null, 0, 0,
            sourcePort, destPort,
            null,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    public void EncodeUdpWithDataInPlace (
        XspBuffer xspBuffer,
        uint sourcePort,
        uint destPort,
        uint payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.EncodeWithDataInPlace(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_UDP_0,
            _SecKeys.SpiRecv,
            payloadLength,
            null, 0, 0,
            sourcePort, destPort,
            null, 0,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    #endregion

    #region EncodeTcp*

    public XspBuffer EncodeTcp (uint sourcePort, uint destPort, XspTcpInfo tcpInfo, byte[] payload, uint payloadLength)
    {
        XspBuffer xspBuffer = AllocateXspBuffer();
        EncodeTcp(xspBuffer, sourcePort, destPort, tcpInfo, payload, payloadLength);
        return xspBuffer;
    }

    public void EncodeTcp(
        XspBuffer xspBuffer,
        uint       sourcePort,
        uint       destPort,
        XspTcpInfo tcpInfo,
        byte[]     payload, 
        uint       payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.Encode(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_TCP_0,
            _SecKeys.SpiRecv,
            payload, 0, payloadLength,
            null, 0, 0,
            sourcePort, destPort,
            tcpInfo,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    public void EncodeTcpWithDataInPlace (
        XspBuffer xspBuffer,
        uint sourcePort,
        uint destPort,
        XspTcpInfo tcpInfo,
        uint payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.EncodeWithDataInPlace(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_TCP_0,
            _SecKeys.SpiRecv,
            payloadLength,
            null, 0, 0,
            sourcePort, destPort,
            tcpInfo, 0,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    public void EncodeTcpWithDataInPlace (
        XspBuffer xspBuffer,
        uint sourcePort,
        uint destPort,
        byte[] tcpInfo,
        uint tcpInfoOffset,
        uint payloadLength)
    {
        int seq = GetNextSequenceXmit();

        xspBuffer.EncodeWithDataInPlace(
            _SecKeys.BlockSize,
            XspHeader.XSP_TYPE_TCP_0,
            _SecKeys.SpiRecv,
            payloadLength,
            null, 0, 0,
            sourcePort, destPort,
            tcpInfo, tcpInfoOffset,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    #endregion

    #region EncodeVdp*

    public XspBuffer EncodeVdp (uint sourcePort, uint destPort, byte[] payload, uint payloadLength)
    {
        XspBuffer xspBuffer = AllocateXspBuffer();
        EncodeVdp(xspBuffer, sourcePort, destPort, payload, payloadLength);
        return xspBuffer;
    }

    public void EncodeVdp(
        XspBuffer xspBuffer,
        uint       sourcePort,
        uint       destPort,
        byte[]     payload, 
        uint       payloadLength)
    {
        if (payloadLength <= 2)
            throw new ArgumentException("Payload must be at least 2 bytes for VDP packets");
        
        ushort cbDat = BitConverter.ToUInt16(payload, 0);
        payloadLength -= 2;

        if (cbDat > payloadLength)
            throw new ArgumentException("Data size exceeds size of payload");
        
        uint baseXspType;
        if (cbDat == payloadLength)
        {
            baseXspType = XspHeader.XSP_TYPE_VDP_DO_0;
        }
        else if (cbDat == 0)
        {
            baseXspType = XspHeader.XSP_TYPE_VDP_VO_0;
        }
        else
        {
            baseXspType = XspHeader.XSP_TYPE_VDP_0;
        }

        int seq = GetNextSequenceXmit();

        xspBuffer.Encode(
            _SecKeys.BlockSize,
            baseXspType,
            _SecKeys.SpiRecv,
            payload, 2, cbDat,
            payload, (uint)2 + cbDat, (uint)(payloadLength - cbDat),
            sourcePort, destPort,
            null,
            seq);

        xspBuffer.Encrypt(_SecKeys, seq);
    }

    #endregion

    // ----------------------------------------------------------------------------------
    // Decode
    //
    // Decodes an XspBuffer and optionally decrypts it. Since decryption is expensive 
    // (decoding is cheap), it's optional -- maybe you don't care about the actual data.
    //
    // Returns true if decoding succeeded and the packet matches our spi, or else false if 
    // the spi mismatches. This means the packet belongs to some other XspSession. If 
    // false is returned, the packet will be decoded but not decrypted. 
    //
    // NOTE: the sequence number will be wrong when false is returned; maybe we should 
    // make a lighter-weight Decode() function that simply updates the receive sequence 
    // number.  Or maybe Decrypt() could do that, since it is the only thing that really 
    // cares about the sequence number anyway.
    // ----------------------------------------------------------------------------------
    public bool Decode (XspBuffer xspBuffer, bool fDecrypt)
    {
        if (Decode(xspBuffer))
        {
            if (fDecrypt)
            {
                Decrypt(xspBuffer);
            }
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Decodes a received XspBuffer, updating the receive sequence number.
    /// </summary>
    /// <param name="xspBuffer">The XspBuffer to decode.</param>
    /// <returns>
    /// Returns true if decoding succeeded and the packet matches our spi, or else false if 
    /// the spi mismatches. This means the packet belongs to some other XspSession. If 
    /// false is returned, the sequence number for the session will not have been updated. 
    /// </returns>
    public bool Decode (XspBuffer xspBuffer)
    {
        if (xspBuffer.RawBufferLength == 0)
            return false;

        int seqRecv = _SequenceRecv;
        xspBuffer.Decode(_SecKeys.BlockSize, ref seqRecv);

        if (xspBuffer.Spi != _SecKeys.SpiXmit)
            return false;

        // @@@ Maybe do validation on seqRecv to make sure it's within a reasonable 
        // window?
        _SequenceRecv = seqRecv;

        return true;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="xspBuffer"></param>
    public void Decrypt (XspBuffer xspBuffer)
    {
        xspBuffer.Decrypt(_SecKeys, xspBuffer.SequenceNumber);
    }

    #endregion
}

}
