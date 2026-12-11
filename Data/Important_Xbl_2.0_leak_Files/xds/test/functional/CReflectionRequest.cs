using System;
using System.IO;
using System.Text;

namespace xonline.server.download.test.functional 
{
    public enum XDS_REQUEST_TYPES : ushort
    {
        SAMEIPPORT = 0,
        DIFFERENTIP_SAMEPORT = 1,
        SAMEIP_DIFFERENTPORT = 2,
        ICMP,
        LOG
    }

	/// <summary>
	/// Summary description for CReflectionRequest.
	/// </summary>
	public class CReflectionRequest
	{
		public CReflectionRequest( ushort pv, ushort rt, ushort rps, string pl )
		{
            ASCIIEncoding asci = new ASCIIEncoding();

            _protocolVersion    = pv;
            _requestType        = rt;
            _returnPacketSize   = rps;
            _payload            = asci.GetBytes(pl);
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

        public byte[] GetPacket()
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

            bw.Close();
           
            packet = ms.ToArray();

            return packet;
        }

        public bool VerifyReply( CReflectionReply reply )
        {
            bool bRes = true;
            
            // ensure the size
            if ( reply.LengthOfPayload != _payload.Length )
            {
                bRes = false;
                goto Exit;
            }

            // ensure the length of the payload.
            for ( int nX = 0; nX < reply.LengthOfPayload; nX++ )
            {
                if ( reply.Payload[nX] != _payload[nX] )
                {
                    bRes = false;
                    goto Exit;
                }
            }

        Exit:
            return bRes;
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

        private ushort  _protocolVersion;
        private ushort  _requestType;
        private ushort  _returnPacketSize;
        private byte[]  _payload;
	}

    /// <summary>
    /// Summary description for CICMPRequest.
    /// </summary>
    public class CICMPRequest
    {
        public CICMPRequest( ushort pv, ushort rt, byte[] signature, ulong ts , uint packetsize )
        {
            _protocolVersion    = pv;
            _requestType        = rt;
            _signature          = signature;
            _timestamp          = ts;
            _packetsize         = packetsize;
        }

        public byte[] GetPacket()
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

            bw.Close();
           
            packet = ms.ToArray();

            return packet;
        }

        private ushort  _protocolVersion;
        private ushort  _requestType;
        private byte[]  _signature;
        private ulong   _timestamp;
        private uint    _packetsize;
    }

    /// <summary>
    /// Summary description for CLogRequest.
    /// </summary>
    public class CLogRequest
    {
        public CLogRequest( ushort pv, ushort rt, byte[] signature, ulong ts , string xsn, string ppa, ushort lenToLog, string logpayload, uint packetsize )
        {
            ASCIIEncoding asci = new ASCIIEncoding();

            _protocolVersion    = pv;
            _requestType        = rt;
            _signature          = signature;
            _timestamp          = ts;
            _xboxSerialNumber   = asci.GetBytes(xsn);
            _PPA1               = asci.GetBytes(ppa);
            _lengthToLog        = lenToLog;
            _payload            = asci.GetBytes(logpayload);
            _packetsize         = packetsize;
        }

        public byte[] GetPacket()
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
            bw.Write( _xboxSerialNumber );
            bw.Write( _PPA1 );
            bw.Write( _lengthToLog );
            bw.Write( _payload );

            bw.Close();
           
            packet = ms.ToArray();

            return packet;
        }

        public bool VerifyReply( CLogReply reply )
        {            
            // ensure the timestamp.
            return ( reply.TimeStamp == _timestamp );
        }

        private ushort  _protocolVersion;
        private ushort  _requestType;
        private byte[]  _signature;
        private ulong   _timestamp;
        private byte[]  _xboxSerialNumber;
        private byte[]  _PPA1;
        private ushort  _lengthToLog;
        private byte[]  _payload;

        private uint    _packetsize;
    }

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

        private byte[]  _signature;
        private ulong   _timestamp;
        private uint    _clientSourceIP;
        private ushort  _clientSourcePort;
        private ushort  _lengthOfPayload;
        private byte[]  _payload;
    }

    public class CLogReply
    {
        public CLogReply( byte[] reply )
        {
            MemoryStream ms     = new MemoryStream( reply, false );
            BinaryReader br     = new BinaryReader( ms );

            _timestamp          = br.ReadUInt64();
        }

        public ulong TimeStamp
        {
            get { return _timestamp; }
        }

        private ulong   _timestamp;
    }

}
