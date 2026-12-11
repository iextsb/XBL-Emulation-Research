using System;
using System.IO;
using System.Collections;
using System.Web;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ServerTestFramework.LiveService.XConnSrv.FakeMC
{
    public class MCDefs
    {
        public const uint MC_PROTOCOL_VERSION_CURRENT = 1;
        public const uint MC_MESSAGE_HEADER_SIZE = 16;
    }

    public enum MC_MSG_TYPES
    {
        // request types:
        MCMSG_MIN_REQ           = 1000,
        MCMSG_HELLO_REQ         = 1000,
        MCMSG_GET_SINGLE_REQ    = 1001,
        MCMSG_SET_SINGLE_REQ    = 1002,
        MCMSG_MAX_REQ           = 1002,

        // response types:
        MCMSG_MIN_RESP          = 1100,
        MCMSG_GET_SINGLE_RESP   = 1100,
        MCMSG_NOTIFICATION_RESP = 1101,
        MCMSG_MAX_RESP          = 1101,
    };

    public class MCMessage : global::xonline.common.service.reflection.WireData
    {
        public MCMessageHeader _Header;
        public MCMessageData   _Data;

        public MCMessage()
        {
        }

        public MCMessage(MC_MSG_TYPES eType, MCMessageData Data)
        {
            _Header = new MCMessageHeader(eType);
            _Data = Data;
            _Header.dwMsgLen = (uint)(_Data.Size());
        }

        public override int Size()
        {
            return (_Header != null ? _Header.Size() : 0) + (_Data != null ? _Data.Size() : 0);
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            _Header.WriteStream(binaryWriter);
            _Data.WriteStream(binaryWriter);
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            _Header = new MCMessageHeader();
            _Header.ReadStream(binaryReader);

            _Data = MCMessageData.GetInstance(_Header);
            _Data.ReadStream(binaryReader);
            return this;
        }
    }

    public class MCMessageHeader : global::xonline.common.service.reflection.WireData
    {
        public uint dwProtocolVersion;
        public uint dwMsgType;
        public uint dwMsgLen;
        public uint dwSeqNum;

        public MCMessageHeader()
        {
        }

        public MCMessageHeader(MC_MSG_TYPES eType)
        {
            dwProtocolVersion = MCDefs.MC_PROTOCOL_VERSION_CURRENT;
            dwMsgType = (uint)eType;
        }

        public override int Size()
        {
            return (int)MCDefs.MC_MESSAGE_HEADER_SIZE;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - IGMessageHeader::WriteStream binaryWriter is null");
            }

            binaryWriter.Write(dwProtocolVersion);
            binaryWriter.Write(dwMsgType);
            binaryWriter.Write(dwMsgLen);
            binaryWriter.Write(dwSeqNum);
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - XBancMessageHeader::ReadStream binaryReader is null");
            }

            dwProtocolVersion = binaryReader.ReadUInt32();
            dwMsgType = binaryReader.ReadUInt32();
            dwMsgLen = binaryReader.ReadUInt32();
            dwSeqNum = binaryReader.ReadUInt32();
           
            return this;
        }
    }

    public class MCMessageData : global::xonline.common.service.reflection.WireData
    {
        public static MCMessageData GetInstance(MCMessageHeader Header)
        {
            MCMessageData data = null;
            switch (Header.dwMsgType)
            {
                case (uint)MC_MSG_TYPES.MCMSG_HELLO_REQ:
                    data = new MCHelloMsgData();
                    break;
                case (uint)MC_MSG_TYPES.MCMSG_GET_SINGLE_REQ:
                    data = new MCGetSingleMsgData();
                    break;
                case (uint)MC_MSG_TYPES.MCMSG_SET_SINGLE_REQ:
                    data = new MCSetSingleMsgData();
                    break;
                case (uint)MC_MSG_TYPES.MCMSG_GET_SINGLE_RESP:
                    data = new MCGetSingleResponseData();
                    break;
                case (uint)MC_MSG_TYPES.MCMSG_NOTIFICATION_RESP:
                    data = new MCNotificationResponseData();
                    break;
            }

            return data;
        }
    }

    public class MCHelloMsg : MCMessage
    {
        public MCHelloMsg(string Description)
            : base(MC_MSG_TYPES.MCMSG_HELLO_REQ, new MCHelloMsgData(Description))
        {
        }
    }

    public class MCHelloMsgData : MCMessageData
    {
        [global::xonline.common.service.reflection.WireInfo(NullTerminate = true, ArraySize = 79)]
        public string szDescription;

        public MCHelloMsgData()
        {
        }

        public MCHelloMsgData(string Description)
        {
            szDescription = Description;
        }

        public override int Size()
        {
            return 80;
        }
    }

    public class MCGetSingleMsg : MCMessage
    {
        public MCGetSingleMsg(string key) : base(MC_MSG_TYPES.MCMSG_GET_SINGLE_REQ, new MCGetSingleMsgData(key))
        {
        }
    }

    public class MCGetSingleMsgData : MCMessageData
    {
        public ushort _keyLength; // Includes the '\0'
        [global::xonline.common.service.reflection.WireInfo(SizeParam = "_keyLength", NullTerminate = true)]
        public string _key; // ASCII Null terminated

        public MCGetSingleMsgData()
        {
        }

        public MCGetSingleMsgData(string key)
        {
            if (key != null)
                _keyLength = (ushort)key.Length;
            else
                _keyLength = 0;
            _key = key;
        }

        public override int Size()
        {
            return sizeof(ushort) +
                   ((_key == null) ? 0 : _key.Length);
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - WriteStream binaryWriter is null");
            }

            binaryWriter.Write(_keyLength);

            if (_key != null)
            {
                binaryWriter.Write(Encoding.ASCII.GetBytes(_key));
            }
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - ReadStream binaryReader is null");
            }

            _keyLength = binaryReader.ReadUInt16();

            if (_keyLength > 0)
            {
                _key = Encoding.ASCII.GetString(binaryReader.ReadBytes((int)_keyLength));
            }

            return this;
        }
    }

    public class MCSetSingleMsg : MCMessage
    {
        public MCSetSingleMsg(string key, byte[] data)
            : base(MC_MSG_TYPES.MCMSG_SET_SINGLE_REQ, new MCSetSingleMsgData(key, data))
        {
        }
    }

    public class MCSetSingleMsgData : MCMessageData
    {
        public ushort _keyLength; // Includes the '\0'
        [global::xonline.common.service.reflection.WireInfo(SizeParam = "_keyLength", NullTerminate = true)]
        public string _key; // ASCII Null terminated

        public uint _dataSize;
        [WireInfo(SizeParam = "_dataSize")]
        public byte[] _data;

        public MCSetSingleMsgData()
        {
        }

        public MCSetSingleMsgData(string key, byte[] data)
        {
            if (key != null)
                _keyLength = (ushort)key.Length;
            else
                _keyLength = 0;
            _key = key;

            if (data != null)
                _dataSize = (uint)data.Length;
            else
                _dataSize = 0;
            _data = data;
        }

        public override int Size()
        {
            return sizeof(ushort) +
                   ((_key == null) ? 0 : _key.Length) +
                   sizeof(uint) +
                   ((_data == null) ? 0 : _data.Length);
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - WriteStream binaryWriter is null");
            }

            binaryWriter.Write(_keyLength);

            if (_key != null)
            {
                binaryWriter.Write(Encoding.ASCII.GetBytes(_key));
            }

            binaryWriter.Write(_dataSize);

            if (_data != null)
            {
                binaryWriter.Write(_data);
            }
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - ReadStream binaryReader is null");
            }

            _keyLength = binaryReader.ReadUInt16();

            if (_keyLength > 0)
            {
                _key = Encoding.ASCII.GetString(binaryReader.ReadBytes((int)_keyLength));
            }

            _dataSize = binaryReader.ReadUInt32();
            _data = new byte[_dataSize];
            if (_dataSize > 0)
            {
                _data = binaryReader.ReadBytes((int)_dataSize);
            }

            return this;
        }
    }

    public class MCGetSingleResponse : MCMessage
    {
        public MCGetSingleResponse(string key, byte[] data)
            : base(MC_MSG_TYPES.MCMSG_GET_SINGLE_RESP, new MCGetSingleResponseData(key, data))
        {
        }
    }

    public class MCGetSingleResponseData : MCMessageData
    {
        public ushort _keyLength; // Includes the '\0'
        [global::xonline.common.service.reflection.WireInfo(SizeParam = "_keyLength", NullTerminate = true)]
        public string _key; // ASCII Null terminated

        public uint _dataSize;
        [WireInfo(SizeParam = "_dataSize")]
        public byte[] _data;

        public MCGetSingleResponseData()
        {
        }

        public MCGetSingleResponseData(string key, byte[] data)
        {
            if (key != null)
                _keyLength = (ushort)key.Length;
            else
                _keyLength = 0;
            _key = key;

            if (data != null)
                _dataSize = (uint)data.Length;
            else
                _dataSize = 0;
            _data = data;
        }

        public override int Size()
        {
            return sizeof(ushort) +
                   ((_key == null) ? 0 : _key.Length) +
                   sizeof(uint) +
                   ((_data == null) ? 0 : _data.Length);
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - WriteStream binaryWriter is null");
            }

            binaryWriter.Write(_keyLength);

            if (_key != null)
            {
                binaryWriter.Write(Encoding.ASCII.GetBytes(_key));
            }

            binaryWriter.Write(_dataSize);

            if (_data != null)
            {
                binaryWriter.Write(_data);
            }
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - ReadStream binaryReader is null");
            }

            _keyLength = binaryReader.ReadUInt16();

            if (_keyLength > 0)
            {
                _key = Encoding.ASCII.GetString(binaryReader.ReadBytes((int)_keyLength));
            }

            _dataSize = binaryReader.ReadUInt32();
            _data = new byte[_dataSize];
            if (_dataSize > 0)
            {
                _data = binaryReader.ReadBytes((int)_dataSize);
            }

            return this;
        }
    }

    public class MCNotificationResponse : MCMessage
    {
        public MCNotificationResponse(string[] keys)
            : base(MC_MSG_TYPES.MCMSG_NOTIFICATION_RESP, new MCNotificationResponseData(keys))
        {
        }
    }

    public class MCNotificationResponseData : MCMessageData
    {
        public uint _keysSize;

        [WireInfo(SizeParam = "_keysSize")]
        public ushort[] _keysLengths;

        [WireInfo(SizeParam = "_keysSize")]
        public string[] _keys;

        public MCNotificationResponseData()
        {
        }

        public MCNotificationResponseData(string[] keys)
        {
            if (keys != null)
                _keysSize = (ushort)keys.Length;
            else
                _keysSize = 0;

            _keys = keys;

            // Store the lengths of each string
            _keysLengths = new ushort[_keysSize];
            for (int i = 0; i < _keysSize; ++i)
                _keysLengths[i] = (ushort)_keys[i].Length;
        }

        public override int Size()
        {
            int totalSize = 0;

            totalSize += sizeof(uint);

            for (int i = 0; i < _keysSize; ++i)
            {
                if (_keys[i] != null)
                    totalSize += sizeof(ushort) + _keysLengths[i];
            }

            return totalSize;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (binaryWriter == null)
            {
                throw new Exception("Fatal Error - WriteStream binaryWriter is null");
            }

            binaryWriter.Write(_keysSize);

            foreach (ushort length in _keysLengths)
                binaryWriter.Write(length);

            foreach(string key in _keys)
                if(key != null)
                    binaryWriter.Write(Encoding.ASCII.GetBytes(key));
        }

        public override global::xonline.common.service.reflection.WireData ReadStream(BinaryReader binaryReader)
        {
            if (binaryReader == null)
            {
                throw new Exception("Fatal Error - ReadStream binaryReader is null");
            }

            _keysSize = binaryReader.ReadUInt32();

            if (_keysSize > 0)
            {
                _keysLengths = new ushort[_keysSize];
                _keys = new string[_keysSize];

                for (int i = 0; i < _keysSize; ++i)
                {
                    _keysLengths[i] = binaryReader.ReadUInt16();
                }

                for (int i = 0; i < _keysSize; ++i)
                {
                    _keys[i] = Encoding.ASCII.GetString(binaryReader.ReadBytes((int)_keysLengths[i]));
                }
            }

            return this;
        }
    }
}
