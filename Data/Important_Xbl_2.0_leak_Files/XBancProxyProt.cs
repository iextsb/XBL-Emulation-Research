using System;
using System.IO;

namespace xonline.common.service
{
    public class XBancDefs
    {
        public const uint XBANC_PROTOCOL_VERSION_CURRENT = 1;
        public const uint XBANC_MESSAGE_HEADER_SIZE = 16;
        public const uint XBANC_MAX_PACKET_SIZE = 16384;
        public const uint XBANC_INCREMENT_HALFLIFE_INFINITE = 0xFFFFFFFF;
    }

    public enum XBANC_MSG_TYPES
    {
        // request types:
        XBMSG_MIN_REQ                    = 1000,
        XBMSG_QUERY_REQ                  = 1000,
        XBMSG_INSERT_REQ                 = 1001,
        XBMSG_REMOVE_REQ                 = 1002,
        XBMSG_SET_DATA_REQ               = 1003,
        XBMSG_CONTINUATION_REQ           = 1004,
        XBMSG_INCREMENT_REQ              = 1005,
        XBMSG_MAX_REQ                    = 1005,

        // response types:
        XBMSG_MIN_RESP                   = 1100,
        XBMSG_EMPTY_RESP                 = 1100,
        XBMSG_QUERY_RESP                 = 1101,
        XBMSG_INSERT_RESP                = 1102,
        XBMSG_REMOVE_RESP                = 1103,
        XBMSG_SET_DATA_RESP              = 1104,
        XBMSG_INCREMENT_RESP             = 1105,
        XBMSG_MAX_RESP                   = 1105,
    };
    
    public class XBancMessageHeader : WireData
    {
        public uint dwProtocolVersion;
        public uint dwMsgType;
        public uint dwMsgLen;
        public uint dwSeqNum;

        public XBancMessageHeader()
        {
        }

        public XBancMessageHeader(XBANC_MSG_TYPES eType)
        {
            dwProtocolVersion = XBancDefs.XBANC_PROTOCOL_VERSION_CURRENT;
            dwMsgType = (uint)eType;
        }

        public override int Size()
        {
            return (int)XBancDefs.XBANC_MESSAGE_HEADER_SIZE;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancMessageHeader::WriteStream binaryWriter is null");
            }

            if ((dwMsgType < (uint)XBANC_MSG_TYPES.XBMSG_MIN_REQ) ||
                (dwMsgType > (uint)XBANC_MSG_TYPES.XBMSG_MAX_REQ))
            {
                throw new Exception("Fatal Error - XBancMessageHeader::WriteStream dwMsgType not a valid request type.");                
            }

            dwMsgLen = (uint)Size();
            
            binaryWriter.Write(dwProtocolVersion);
            binaryWriter.Write(dwMsgType);
            binaryWriter.Write(dwMsgLen);
            binaryWriter.Write(dwSeqNum);
        }
    
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancMessageHeader::ReadStream binaryReader is null");
            }

            try
            {
                dwProtocolVersion = binaryReader.ReadUInt32();
                dwMsgType = binaryReader.ReadUInt32();
                dwMsgLen = binaryReader.ReadUInt32();
                dwSeqNum = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read response object header", e);
            }
            
            if ((dwMsgType < (uint)XBANC_MSG_TYPES.XBMSG_MIN_RESP) ||
                (dwMsgType > (uint)XBANC_MSG_TYPES.XBMSG_MAX_RESP))
            {
                throw new Exception("Fatal Error - XBancMessageHeader::ReadStream dwMsgType not a valid response type.");                
            }
            
            return this;
        }
    }

    public class XBancQueryRequest : XBancMessageHeader
    {
        public uint dwKeySize;
        public byte[] rgbKey;

        public XBancQueryRequest() : base(XBANC_MSG_TYPES.XBMSG_QUERY_REQ)
        {
        }

        public override int Size()
        {
            return base.Size() + 4 + ((rgbKey == null) ? 0 : rgbKey.Length);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancQueryRequest::WriteStream binaryWriter is null");
            }

            dwKeySize = (rgbKey == null) ? 0 : (uint)rgbKey.Length;
            base.WriteStream(binaryWriter);
            
            binaryWriter.Write(dwKeySize);

            if (rgbKey != null)
            {
                binaryWriter.Write(rgbKey);
            }
        }
    }

    public class XBancQueryResponse : XBancMessageHeader
    {
        public HResult hr;
        public uint dwValueSize;
        public uint dwValidSeconds;
        public byte[] rgbValue;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancQueryResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
                dwValueSize = binaryReader.ReadUInt32();
                dwValidSeconds = binaryReader.ReadUInt32();
                rgbValue = binaryReader.ReadBytes((int)dwValueSize);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read query response object", e);
            }

            return this;
        }
    }

    public class XBancInsertRequest : XBancMessageHeader
    {
        public uint dwKeySize;
        public uint dwValueSize;
        public uint dwAbsoluteSeconds;
        public uint dwSlidingSeconds;
        public byte[] rgbKey;
        public byte[] rgbValue;

        public XBancInsertRequest() : base(XBANC_MSG_TYPES.XBMSG_INSERT_REQ)
        {
        }

        public override int Size()
        {
            return base.Size() + 16 + ((rgbKey == null) ? 0 : rgbKey.Length) + ((rgbValue == null) ? 0 : rgbValue.Length);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancInsertRequest::WriteStream binaryWriter is null");
            }

            dwKeySize = (rgbKey == null) ? 0 : (uint)rgbKey.Length;
            dwValueSize = (rgbValue == null) ? 0 : (uint)rgbValue.Length;
            base.WriteStream(binaryWriter);
            
            binaryWriter.Write(dwKeySize);
            binaryWriter.Write(dwValueSize);
            binaryWriter.Write(dwAbsoluteSeconds);
            binaryWriter.Write(dwSlidingSeconds);

            if (rgbKey != null)
            {
                binaryWriter.Write(rgbKey);
            }

            if (rgbValue != null)
            {
                binaryWriter.Write(rgbValue);
            }
        }
    }

    public class XBancInsertResponse : XBancMessageHeader
    {
        public HResult hr;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancInsertResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read insert response object", e);
            }
            
            return this;
        }
    }

    public class XBancRemoveRequest : XBancMessageHeader
    {
        public uint dwKeySize;
        public bool fMatchExact;
        public byte[] rgbKey;

        public XBancRemoveRequest() : base(XBANC_MSG_TYPES.XBMSG_REMOVE_REQ)
        {
        }

        public override int Size()
        {
            return base.Size() + 8 + ((rgbKey == null) ? 0 : rgbKey.Length);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancRemoveRequest::WriteStream binaryWriter is null");
            }

            dwKeySize = (rgbKey == null) ? 0 : (uint)rgbKey.Length;
            base.WriteStream(binaryWriter);
            
            binaryWriter.Write(dwKeySize);
            binaryWriter.Write(fMatchExact ? (uint)1 : (uint)0);            

            if (rgbKey != null)
            {
                binaryWriter.Write(rgbKey);
            }
        }
    }

    public class XBancRemoveResponse : XBancMessageHeader
    {
        public HResult hr;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancRemoveResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read remove response object", e);
            }

            return this;
        }
    }

    public class XBancSetDataRequest : XBancMessageHeader
    {
        public uint dwKeySize;
        public uint dwValueSize;
        public uint dwAbsoluteSeconds;
        public uint dwSlidingSeconds;
        public byte[] rgbKey;
        public byte[] rgbValue;

        public XBancSetDataRequest() : base(XBANC_MSG_TYPES.XBMSG_SET_DATA_REQ)
        {
        }

        public override int Size()
        {
            return base.Size() + 16 + ((rgbKey == null) ? 0 : rgbKey.Length) + ((rgbValue == null) ? 0 : rgbValue.Length);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancSetDataRequest::WriteStream binaryWriter is null");
            }

            dwKeySize = (rgbKey == null) ? 0 : (uint)rgbKey.Length;
            dwValueSize = (rgbValue == null) ? 0 : (uint)rgbValue.Length;
            base.WriteStream(binaryWriter);
            
            binaryWriter.Write(dwKeySize);
            binaryWriter.Write(dwValueSize);
            binaryWriter.Write(dwAbsoluteSeconds);
            binaryWriter.Write(dwSlidingSeconds);

            if (rgbKey != null)
            {
                binaryWriter.Write(rgbKey);
            }

            if (rgbValue != null)
            {
                binaryWriter.Write(rgbValue);
            }
        }
    }

    public class XBancSetDataResponse : XBancMessageHeader
    {
        public HResult hr;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancSetDataResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read setdata response object", e);
            }

            return this;
        }
    }

    public class XBancIncrementRequest : XBancMessageHeader
    {
        public uint dwKeySize;
        public ulong qwIncrementAmount;
        public uint dwHalfLifeSeconds;
        public uint dwAbsoluteSeconds;
        public uint dwSlidingSeconds;
        public byte[] rgbKey;

        public XBancIncrementRequest() : base(XBANC_MSG_TYPES.XBMSG_INCREMENT_REQ)
        {
        }

        public override int Size()
        {
            return base.Size() + 24 + ((rgbKey == null) ? 0 : rgbKey.Length);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - XBancIncrementRequest::WriteStream binaryWriter is null");
            }

            dwKeySize = (rgbKey == null) ? 0 : (uint)rgbKey.Length;
            base.WriteStream(binaryWriter);
            
            binaryWriter.Write(dwKeySize);
            binaryWriter.Write(qwIncrementAmount);
            binaryWriter.Write(dwHalfLifeSeconds);
            binaryWriter.Write(dwAbsoluteSeconds);
            binaryWriter.Write(dwSlidingSeconds);

            if (rgbKey != null)
            {
                binaryWriter.Write(rgbKey);
            }
        }
    }

    public class XBancIncrementResponse : XBancMessageHeader
    {
        public HResult hr;
        public ulong qwResult;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancIncrementResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
                qwResult = binaryReader.ReadUInt64();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read increment response object", e);
            }
            
            return this;
        }
    }

    public class XBancEmptyResponse : XBancMessageHeader
    {
        public HResult hr;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancEmptyResponse::ReadStream binaryReader is null");
            }

            try
            {
                base.ReadStream(binaryReader);

                hr = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.XBANC_END_OF_STREAM, "Reached end of stream trying to read empty response object", e);
            }
            
            return this;
        }
    }


}
