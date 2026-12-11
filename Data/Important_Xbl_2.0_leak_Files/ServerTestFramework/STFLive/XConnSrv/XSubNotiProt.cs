using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using xonline.common.protocol.SubNoti;
using xonline.common.service.reflection;

namespace ServerTestFramework.LiveService.XConnSrv
{
    // The below is wire data for responses. The above should be identical to the XSubNotiProt in the server directory
    // and may be removed at some point.

    public class SUBSCRIPTION_DATA : WireData
    {
        // Schema version identifier.
        public ushort wObjectSize;

        // schema identifier.  see DATA_TYPES.
        public ushort wDataType;

        // optional subtype for data.  e.g. TitleID for data specific to a title.  Zero if unused.
        public uint dwDataSubType;

        // User who owns the data
        public ulong qwOwnerXUID;

        // Extra flags for this piece of data.
        public uint dwHeaderFlags;

        // the data
        [WireInfo(SizeParam = "wObjectSize")]
        public byte[] data;
        
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            wObjectSize = binaryReader.ReadUInt16();
            wDataType = binaryReader.ReadUInt16();
            dwDataSubType = binaryReader.ReadUInt32();
            qwOwnerXUID = binaryReader.ReadUInt64();
            dwHeaderFlags = binaryReader.ReadUInt32();

            // the rest of wObjectSize is data.. 20 is ushort + ushort + uint + ulong
            data = binaryReader.ReadBytes((int)(wObjectSize - 20));

            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // 20 == sizeof(BASE_DATA_HEADER)
            wObjectSize = (ushort)(20 + data.Length);

            binaryWriter.Write(wObjectSize);
            binaryWriter.Write(wDataType);
            binaryWriter.Write(dwDataSubType);
            binaryWriter.Write(qwOwnerXUID);
            binaryWriter.Write(dwHeaderFlags);
            binaryWriter.Write(data);
        }
    }

    public class CONNECT_REPLY : WireData
    {
        // return code.
        public int hr;
    }

    public class DISCONNECT_REPLY : WireData
    {
        // return code.
        public int hr;
    }

    public class SUBSCRIBE_REPLY : WireData
    {
        public int hr;

        // number of objects returned.
        public uint dwNumDataObjects;

        [WireInfo(Serialize = false)]
        public BASE_MESSAGE_HEADER header;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        [WireInfo(SizeParam = "dwNumDataObjects")]
        public SUBSCRIPTION_DATA[] rgDataObjects;
    }

    public class UNSUBSCRIBE_REPLY : WireData
    {
        // return code.
        public int hr;
        [WireInfo(Serialize = false)]
        public BASE_MESSAGE_HEADER header;
    }

    public class QUERY_REPLY : WireData
    {
        public int hr;

        // number of objects returned.
        public uint dwNumDataObjects;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        [WireInfo(SizeParam = "dwNumDataObjects")]
        public SUBSCRIPTION_DATA[] rgDataObjects;
    }

    public class PUBLISH_REPLY : WireData
    {
        // return code.
        public int hr;
    }

    public class DATA_NOTIFICATION : WireData
    {
        [WireInfo(Serialize = false)]
        public BASE_MESSAGE_HEADER header;

        // number of objects returned.
        public uint dwNumDataObjects;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        [WireInfo(SizeParam = "dwNumDataObjects")]
        public SUBSCRIPTION_DATA[] rgDataObjects;
    }

}