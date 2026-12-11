// 
// CleanserProtocol.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// The ideal location for this file is in private/common/protocol
// However, that would require CommonConfig to pull in all of the
// protocols in building out the dll, and for C++ components using
// CommonConfig.tlh, we'll get duplicate struct definitions.
// Alternatively, we could specify a new XLUSE macro in the sources
// files (either to pull in just this file or to pull in a new 
// directory for reporting protocols), but that adds a step to component
// creation. Since any component that wants instrumentation will 
// have to pull in the management infrastructure, this is the best
// middle ground.
//

using System;
using System.Runtime.InteropServices;
using STF.common.service;
using STF.common.utilities2;

namespace STF.common.mgmt 
{    
    using WireData = STF.common.service.WireData;
    
    [ComVisible(false)]
    public enum RPT_MSG_TYPE : byte
    {
        RPT_MSG_NONE = 0,
        RPT_MSG_CONNECT = 1,
        RPT_MSG_DISCONNECT = 2,
        RPT_MSG_DATA = 3,
        RPT_MSG_KEEPALIVE = 4,
        RPT_MSG_DATA_2 = 5,
        RPT_MSG_DATA_3 = 6
    }

    [ComVisible(false)]
    public class ReportMessageBase : WireData
    {
	static public int cMinMessageSizeBytes = 12;

        public ReportMessageBase() 
            : this(0)
        {
        }

        public ReportMessageBase(RPT_MSG_TYPE msgType)
        {
            bMsgType = (byte)msgType;
            bReserved = 0;
            usSize = 0;
            llTime = DateTime.UtcNow.ToFileTimeUtc( );
        }

        public byte bMsgType;
        public byte bReserved;

        // Note: this is normally supposed to be the size of the payload after the 12 
        // bytes of headers. There seem to be some exceptions to this rule, such as for 
        // ReportMessageConnect. Head's up, here be dragons.

        public ushort usSize;
        public long llTime;
    }

    [ComVisible(false)]
    public class ReportMessageConnect : ReportMessageBase
    {
        public ReportMessageConnect( ) 
            : base(RPT_MSG_TYPE.RPT_MSG_CONNECT)
        {
            vcServer = "Unknown";
            iComponentID = 0;
        }
    
        public Int32 iComponentID;

        // Note: using usSize for this is WRONG, but we have to maintain back-compat, so 
        // it is what it is.
        [WireInfo(SizeParam = "usSize")]
        public string vcServer;  // NPDB t_Servers.VC_SERVER nvarchar(64)
    }

    [ComVisible(false)]
    public class ReportMessageData : ReportMessageBase
    {
        public ReportMessageData( ) 
            : base(RPT_MSG_TYPE.RPT_MSG_DATA)
        {
            szMessage = null;
        }

        // Note: this is lazy... but it works.
        [WireInfo(SizeParam="usSize")]
        public string szMessage;
    }

    [ComVisible(false)]
    public class ReportMessageData2 : ReportMessageBase 
    {
        public ReportMessageData2( ) 
            : base(RPT_MSG_TYPE.RPT_MSG_DATA_2)
        {
            szMessageSize = 0;
            szMessage = null;
            LogStringIdSize = 0;
            EtxEventFingerprintSize = 0;
            WebRepGroupId = 0;
            EtxEventHeaderVersion = 0;
            EtxEventFingerprint = null;
            LogStringId = null;
        }

        public ReportMessageData2(ReportMessageData md)
            : this()
        {
            szMessageSize = md.usSize;
            szMessage = md.szMessage;
        }

        public ushort szMessageSize;
        [WireInfo(SizeParam="szMessageSize")]
        public string szMessage;

        public ushort LogStringIdSize;
        [WireInfo(Max=16)]
        public ushort EtxEventFingerprintSize;
        public uint WebRepGroupId;
        public byte EtxEventHeaderVersion;

        [WireInfo(SizeParam="EtxEventFingerprintSize")]
        public byte[] EtxEventFingerprint;
        [WireInfo(SizeParam="LogStringIdSize")]
        public string LogStringId;
    }

    [ComVisible(false)]
    public class ReportMessageData3 : ReportMessageBase
    {
        public ReportMessageData3()
            : base(RPT_MSG_TYPE.RPT_MSG_DATA_3)
        {
            szMessageSize = 0;
            szMessage = null;
            LogStringIdSize = 0;
            EtxEventFingerprintSize = 0;
            EtxEventHeaderVersion = 0;
            EtxEventFingerprint = null;
            LogStringId = null;
            FileNameKeySize = 0;
            FileNameKey = null;
        }

        public ReportMessageData3(ReportMessageData md)
            : this()
        {
            szMessageSize = md.usSize;
            szMessage = md.szMessage;
        }

        public ReportMessageData3(ReportMessageData2 md)
            : this()
        {
            szMessageSize = md.usSize;
            szMessage = md.szMessage;
            LogStringIdSize = md.LogStringIdSize;
            EtxEventFingerprintSize = md.EtxEventFingerprintSize;
            EtxEventHeaderVersion = md.EtxEventHeaderVersion;
            EtxEventFingerprint = md.EtxEventFingerprint;
            LogStringId = md.LogStringId;

            if (md.EtxEventFingerprint != null && md.EtxEventFingerprint.Length > 0)
            {
                FileNameKey = String.Format("{0}-{1}", (Blob)md.EtxEventFingerprint, EtxEventHeaderVersion);
            }
            else
            {
                FileNameKey = String.Format("EMPTY-{0}", EtxEventHeaderVersion); 
            }

            FileNameKeySize = (ushort)FileNameKey.Length;
        }

        public ushort szMessageSize;
        [WireInfo(SizeParam = "szMessageSize")]
        public string szMessage;

        public ushort LogStringIdSize;
        [WireInfo(Max = 16)]
        public ushort EtxEventFingerprintSize;
        public byte EtxEventHeaderVersion;

        [WireInfo(SizeParam = "EtxEventFingerprintSize")]
        public byte[] EtxEventFingerprint;
        [WireInfo(SizeParam = "LogStringIdSize")]
        public string LogStringId;

        public ushort FileNameKeySize;
        [WireInfo(SizeParam = "FileNameKeySize")]
        public string FileNameKey;
    }
}

