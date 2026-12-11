// 
// SgProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// SG Service Integration
// Xbox Online Service
// 
// Author: phansen
//

using System.IO;
using xonline.common.service;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.SGProxy)]


namespace xonline.common.protocol 
{
    public class SgDefs
    {
        public const int XONLINE_MAX_LOGON_USERS                = 4;
        public const int XONLINE_MAX_ALTERNATE_TITLE_ID         = 4;
        public const int XONLINE_KEY_LENGTH                     = 16;
        public const int XONLINE_NUM_PRIVILEGE_DWORDS           = 8;
        public const int XONLINE_MAX_DWORD_SERVICEIDS           = 4;
    }

    //
    // Structure Representing the SGADDR info
    //  Maps to SGADDR in xonline.x
    //  
    public class SGADDR : WireData
    {
        public uint                 inaSg;
        public uint                 dwSpiSg;
        public ulong                qwXboxId;
        public uint                 abReserved;
        
        /// <summary
        /// Function to Compare this to another SGADDR
        /// Could be part of IEquatable but don't know
        /// how that works with serialization.
        /// Returns true if the two are equal.
        /// </summary>
        public bool IsEqual(SGADDR sgaddr)
        {
            return (inaSg == sgaddr.inaSg && dwSpiSg == sgaddr.dwSpiSg && 
                    qwXboxId == sgaddr.qwXboxId && abReserved == sgaddr.abReserved);
        }
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(inaSg);
            binaryWriter.Write(dwSpiSg);
            binaryWriter.Write(qwXboxId);
            binaryWriter.Write(abReserved);
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                inaSg = (uint)binaryReader.ReadInt32();
                dwSpiSg = (uint)binaryReader.ReadInt32();
                qwXboxId = (ulong)binaryReader.ReadInt64();
                abReserved = (uint)binaryReader.ReadInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_24, 
                    "Reached end of stream trying to read SGADDR", e);
            }
            return this;
        }
    }

    public class XBOX_LIBRARY_VERSION : WireData
    {
        public ushort               wMajorVersion;
        public ushort               wMinorVersion;
        public ushort               wBuildNumber;
        public ushort               wQFENumber;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(wMajorVersion);
            binaryWriter.Write(wMinorVersion);
            binaryWriter.Write(wBuildNumber);
            binaryWriter.Write(wQFENumber);
         }

    }

    public class XUID : WireData
    {
        public ulong                qwUserId;                   // or qwTeamId
        public uint                 dwUserFlags;                // The high 16 bits should come from the UODB User Table.
    }

    public enum SG_MSG_TYPES : ushort
    {
        // Definitions (0x47 is 'G') ---------------------------------------------------------
        SGMSG_TYPE_KICK_REQ         = 0x4705,  // CSgMsgKickReq
        SGMSG_TYPE_KICK_REP         = 0x4706,  // CSgMsgKickRep
        SGMSG_TYPE_XBTOXB_FORWARD   = 0x470A,  // CSgMsgXbToXbForward
        SGMSG_TYPE_SET_QVALS_LAZY   = 0x470B,  // CSgMsgSetQValsReq
        SGMSG_TYPE_SET_QVALS_PUSH   = 0x470C,  // CSgMsgSetQValsReq
        SGMSG_TYPE_SET_QVALS_REP    = 0x470D,  // CSgMsgSetQValsRep
        SGMSG_TYPE_SPIDATA_REQ      = 0x4710,  // CSgMsgSpiReq
        SGMSG_TYPE_SPIDATA_REP      = 0x4711,  // CSgMsgSpiRep
        SGMSG_TYPE_NOTIFY_CLI_DEL   = 0x4712,  // CSgMsgNotifyCliDelete
        SGMSG_TYPE_NOTIFY_CLI_UPD   = 0x4713,  // CSgMsgNotifyCliUpdate
        SGMSG_TYPE_NOTIFY_CLI_TCHG  = 0x4714,  // CSgMsgNotifyCliTitleChange
        SGMSG_TYPE_XBTOXB_FORWARD2  = 0x4715,  // CSgMsgXbToXbForward2
        SGMSG_TYPE_SPIDATA_REQ2     = 0x4716,  // CSgMsgSpiReq2 

        SGMSG_TYPE_SPIDATA          = 0x4782,  // CSgMsgSpiData in the payload
        SGMSG_TYPE_AUTHDATA         = 0x4783,  // CAuthData in the payload
    }

    // Base class that other SG messages derive from
    //
    public class CSgMsgHdr : WireData
    {
        // WireData requires a default constructor with no args for deserialization, so this must exist
        public CSgMsgHdr()
        {
        }
        
        // When creating WireData headers to serialize, it's convenient to set the type automagically
        public CSgMsgHdr( SG_MSG_TYPES msgType, ushort size )
        {
            _wType = (ushort) msgType;
            _cbEnt = size;
        }

        public ushort           _wType;                         // See SGMSG_TYPE_* above
        public ushort           _cbEnt;                         // Size of this entry (including header)

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                _wType = (ushort)binaryReader.ReadInt16();
                _cbEnt = (ushort)binaryReader.ReadInt16();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_25, 
                    "Reached end of stream trying to read CSgMsgHdr", e);
            }
            return this;
        }

    }

    public class CAuthData : WireData
    {
        public CAuthData()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_AUTHDATA, 218 );
            wAuthDataVersion = 3;
            wAuthDataSize = 214;
        }

        public CSgMsgHdr            header;
        public ushort               wAuthDataVersion;
        public ushort               wAuthDataSize;
        public XBOX_LIBRARY_VERSION clientVersion;
        public uint                 dwTitleID;
        public uint                 dwTitleVersion;
        public uint                 dwTitleRegion;
        public uint                 dwConsoleRegion;
        public uint                 dwMediaID;
        public uint                 dwLanguageID;
        public uint                 dwAuthDataFlags;
        public ushort               wNumPrivileges;
        [WireInfo(ArraySize=SgDefs.XONLINE_NUM_PRIVILEGE_DWORDS)]
        public uint[]               dwPrivileges;
        public ulong                qwXboxID;
        [WireInfo(ArraySize=SgDefs.XONLINE_MAX_LOGON_USERS)]
        public XUID[]               users;
        [WireInfo(ArraySize=SgDefs.XONLINE_MAX_LOGON_USERS)]
        public float[]              afltTrustFactor;
        public uint                 wNumDwordServices;
        [WireInfo(ArraySize=SgDefs.XONLINE_MAX_DWORD_SERVICEIDS)]
        public uint[]               dwServiceID;
        [WireInfo(ArraySize=SgDefs.XONLINE_MAX_ALTERNATE_TITLE_ID)]
        public uint[]               dwAltTitleID;
        [WireInfo(ArraySize=SgDefs.XONLINE_KEY_LENGTH)]
        public byte[]               abKey;
    }

    public class CSgMsgSpiData : WireData
    {
        public CSgMsgSpiData()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SPIDATA, 54 );
        }

        public CSgMsgHdr            header;
        public ushort               _ipportI;                   // IP port of the client on the Internet
        public uint                 _ipaI;                      // IP address of the client on the Internet
        public SGADDR               _sgaddr;                    // SGADDR of the client
        public ushort               _wVersionKeyEx;             // KeyEx version of the client
        public ushort               _wFlagsKeyEx;               // Flags sent in KeyEx initiator
        public long                 _liNonce;                   // A random nonce associated with this session
        public long                 _liTimeInit;                // FILETIME marking session initiation
        public uint                 _fCs;                       // TRUE if SG is providing connection services
    }

    public class CSgMsgSpiReq : WireData
    {
        public CSgMsgSpiReq()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SPIDATA_REQ, 14 );
        }

        public CSgMsgHdr            header;
        public uint                 _dwReqNum;                  // Request number from requester
        public uint                 _ipaZ;                      // IP address of the client on the DMZ
        public ushort               _ipportZ;                   // IP port of the client on the DMZ
    }

    public class CSgMsgSpiReq2 : WireData
    {
        public CSgMsgSpiReq2()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SPIDATA_REQ2, 16 );
        }

        public CSgMsgHdr            header;
        public uint                 _dwReqNum;                  // Request number from requester
        public uint                 _ipaZ;                      // IP address of the client on the DMZ
        public ushort               _ipportZ;                   // IP port of the client on the DMZ
        public ushort               _wAuthDataVersion;          // Maximum supported authdata version
    }

    public class CSgMsgSpiRep : WireData
    {
        public CSgMsgSpiRep()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SPIDATA_REP, 15 );
        }

        public CSgMsgHdr            header;
        public uint                 _dwReqNum;                  // Copy of _dwReqNum from request
        public uint                 _ipaZ;                      // IP address of the client on the DMZ
        public ushort               _ipportZ;                   // IP port of the client on the DMZ
        public bool                 _fNotFound;                 // TRUE if client not found (no auth-data enclosed)

        [WireInfo(Serialize=false)]
        public CSgMsgSpiData        _spiData;                   // only present if _fNotFound is FALSE

        [WireInfo(Serialize=false)]
        public CAuthData            _authData;

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( !_fNotFound )
            {
                _spiData = new CSgMsgSpiData();
                _spiData.ReadStream( binaryReader );
                _authData = new CAuthData();
                _authData.ReadStream( binaryReader );
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );

            if( !_fNotFound )
            {
                _spiData.WriteStream( binaryWriter );
                _authData.WriteStream( binaryWriter );
            }
        }
    }

    public class CSgMsgSetQValsReq : WireData
    {
        public CSgMsgSetQValsReq()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SET_QVALS_LAZY, 36 );
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the client
        public ulong                _qwUserId;                  // User id of the user
        public uint                 _dwContext;                 // Sender's context to be returned in reply

        // The rest of this entry contains a packed series of CQVal structures.
        [WireInfo(Serialize=false)]
        public uint[]               _qvals;

        public void SetPush()
        {
            header._wType = (ushort) SG_MSG_TYPES.SGMSG_TYPE_SET_QVALS_PUSH;
        }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( header._cbEnt > 36 )
            {
                ushort cbQVals = (ushort)( header._cbEnt - 36 );
                ushort cQVals = (ushort)( cbQVals / 4 );
                _qvals = new uint[ cQVals ];
                for( int iQVal = 0; iQVal < cQVals; iQVal++ )
                {
                    _qvals[ iQVal ] = binaryReader.ReadUInt32();
                }
            }
            else
            {
                // Make _qvals.Length valid even when there aren't any
                _qvals = new uint[ 0 ];
            }

            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            header._cbEnt = (ushort)(36 + (_qvals.Length * 4));
            base.WriteStream(binaryWriter);
            for (int iQVal = 0; iQVal < _qvals.Length; iQVal++)
            {
                binaryWriter.Write(_qvals[iQVal]);
            }
        }
    }

    public class CSgMsgSetQValsRep : WireData
    {
        public CSgMsgSetQValsRep()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_SET_QVALS_REP, 38 );
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the client
        public ulong                _qwUserId;                  // User id of the user
        public uint                 _dwContext;                 // Sender's context from corresponding request
        public bool                 _fNotFound;                 // TRUE if client not found
        public bool                 _fNoSuchUser;               // TRUE if SG doesn't know about qwUserId
    }

    public class CSgMsgKickReq : WireData
    {
        public CSgMsgKickReq()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_KICK_REQ, 24 );
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the client to kick
    }

    public class CSgMsgKickRep : WireData
    {
        public CSgMsgKickRep()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_KICK_REP, 25 );
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the client that was kicked
        public bool                 _fNotFound;                 // TRUE if client not found
    }

    public class CSgMsgXbToXbForward : WireData
    {
        public CSgMsgXbToXbForward()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_XBTOXB_FORWARD, 24 );
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the target client

        // The rest of this entry contains the actual message being forwarded.
    }

    // If _sgaddr._dwSpiSg and _sgaddr._qwXboxId are zero, then the whole SG is going offline
    public class CSgMsgNotifyCliDelete : XRLObject2
    {
        public CSgMsgNotifyCliDelete()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_NOTIFY_CLI_DEL, 28 );
            _sgaddr = new SGADDR();
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;                    // SGADDR of the client that is going offline
        public uint                 _dwTitleId;                 // The title the client was last in

        public override int Size()
        {
            return 28;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header = new CSgMsgHdr();
                header.ReadStream(binaryReader);
                _sgaddr = new SGADDR();
                _sgaddr.ReadStream(binaryReader);
                _dwTitleId = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_26, 
                    "Reached end of stream trying to read CSgMsgNotifyCliDelete", e);
            }
            return this;
        }
    }

    public class CSgMsgNotifyCliUpdate : XRLObject2
    {
        public CSgMsgNotifyCliUpdate()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_NOTIFY_CLI_UPD, 310 );
            _sgaddr = new SGADDR();
            _rgbTitleData = new byte[ 256 ];
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr; // SGADDR of the client that was updated
        public ulong                _qwUserId;
        public ulong                _qwXnkid;
        public uint                 _dwAuthFlags;
        public uint                 _dwState;
        public uint                 _dwTitleId;
        public ushort               _cbTitleData;

        [WireInfo(ArraySize=256)]
        public byte[]               _rgbTitleData;

        public override int Size()
        {
            return 310;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header = new CSgMsgHdr();
                header.ReadStream(binaryReader);
                _sgaddr = new SGADDR();
                _sgaddr.ReadStream(binaryReader);
                _qwUserId = binaryReader.ReadUInt64();
                _qwXnkid = binaryReader.ReadUInt64();
                _dwAuthFlags = binaryReader.ReadUInt32();
                _dwState = binaryReader.ReadUInt32();
                _dwTitleId = binaryReader.ReadUInt32();
                _cbTitleData = binaryReader.ReadUInt16();
                _rgbTitleData = binaryReader.ReadBytes(256);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_27, 
                    "Reached end of stream trying to read CSgMsgNotifyCliUpdate", e);
            }
            return this;
        }
    }

    public class CSgMsgNotifyCliTitleChange : XRLObject2
    {
        public CSgMsgNotifyCliTitleChange()
        {
            header = new CSgMsgHdr( SG_MSG_TYPES.SGMSG_TYPE_NOTIFY_CLI_TCHG, 32 );
            _sgaddr = new SGADDR();
        }

        public CSgMsgHdr            header;
        public SGADDR               _sgaddr;
        public uint                 _dwOldTitleId;
        public uint                 _dwNewTitleId;

        public override int Size()
        {
            return 32;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header = new CSgMsgHdr();
                header.ReadStream(binaryReader);
                _sgaddr = new SGADDR();
                _sgaddr.ReadStream(binaryReader);
                _dwOldTitleId = (uint)binaryReader.ReadInt32();
                _dwNewTitleId = (uint)binaryReader.ReadInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_28, 
                    "Reached end of stream trying to read SGADDR", e);
            }
            return this;
        }

    }

} // namespace xonline.common.protocol
