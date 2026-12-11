/*==========================================================================
 *
 *  XCacheProxyProt.cs -- This module defines the wire protocol for cache service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.IO;
using System.Text;

namespace xonline.common.service
{

    public enum XCacheLookupType : uint
    {
        eXUIDLookup = 1,
        eGamertagLookup,
        ePassportLookup,
        eTeamIDLookup,
        eTeamNameLookup
    };

    public enum XCacheResponseType : uint
    {
        eUserDataResponse = 1,
        eTeamDataResponse
    };

    public class XCacheDefs
    {
        public const uint XCACHE_PROTOCOL_VERSION_CURRENT = 1;
    }

// ------------------------------------------
//      Request messages
// ------------------------------------------

    public class XCacheRequestMsg : WireData
    {
        public uint dwTotalMsgSize;

        [WireInfo(Min=XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT, Max=XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT)]
        public uint dwVersion = XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT;

        public uint cdwRequests;

        [WireInfo(SizeParam="cdwRequests")]
        public XCacheLookupRequestHeader[] rgRequests;

        public override void WriteStream(BinaryWriter writer)
        {
            WriteStream(writer.BaseStream);
        }
        
        public override void WriteStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            // write the object.
            base.WriteStream(new BinaryWriter(stream));

            // calculate the total size of the object.
            dwTotalMsgSize = (uint)(stream.Position - startPos);

            // grab the output stream's internal byte array.
            MemoryStream memoryStream = (MemoryStream)stream;

            // overwrite the size field.  assumes size is 4 bytes and goes at offset 0.
            System.Buffer.BlockCopy(BitConverter.GetBytes(dwTotalMsgSize), 0, memoryStream.GetBuffer(), (int)(startPos + 0), 4);
        }
    };

    public class XCacheLookupRequestHeader : WireData
    {
        public uint dwMsgSize;
        public XCacheLookupType eLookupType;
        public uint cdwLookups;

        public XCacheLookupRequestHeader()
        {
        }
        public XCacheLookupRequestHeader(XCacheLookupType eType)
        {
            eLookupType = eType;
        }

        public override void WriteStream(BinaryWriter writer)
        {
            WriteStream(writer.BaseStream);
        }
        
        public override void WriteStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            // write the object.
            base.WriteStream(new BinaryWriter(stream));

            // calculate the total size of the object.
            dwMsgSize = (uint)(stream.Position - startPos);

            // grab the output stream's internal byte array.
            MemoryStream memoryStream = (MemoryStream)stream;

            // overwrite the size field.  assumes size is 4 bytes and goes at offset 0.
            System.Buffer.BlockCopy(BitConverter.GetBytes(dwMsgSize), 0, memoryStream.GetBuffer(), (int)(startPos + 0), 4);
        }

        public override WireData ReadStream(BinaryReader reader)
        {
            return ReadStream(reader.BaseStream);
        }

        public override WireData ReadStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            base.ReadStream(new BinaryReader(stream));

            XCacheLookupRequestHeader derived = null;
            
            switch (eLookupType)
            {
            case XCacheLookupType.eXUIDLookup:
                derived = new XCacheXUIDLookupRequest();
                break;
            case XCacheLookupType.eGamertagLookup:
                derived = new XCacheGamertagLookupRequest();
                break;
            case XCacheLookupType.ePassportLookup:
                derived = new XCachePassportLookupRequest();
                break;
            case XCacheLookupType.eTeamIDLookup:
                derived = new XCacheTeamIDLookupRequest();
                break;
            case XCacheLookupType.eTeamNameLookup:
                derived = new XCacheTeamNameLookupRequest();
                break;
            default:
                throw new ApplicationException("XCacheLookupRequestHeader::ReadStream() unknown request type!");
            }

            stream.Position = startPos;
            return derived.ReadStreamInternal(stream);
        }

        public virtual WireData ReadStreamInternal(Stream stream)
        {
            return base.ReadStream(new BinaryReader(stream));
        }
    }

    public class XCacheXUIDLookupRequest : XCacheLookupRequestHeader
    {        
        [WireInfo(SizeParam="cdwLookups")]
        public ulong[] rgqwXUIDs;

        public XCacheXUIDLookupRequest() : base(XCacheLookupType.eXUIDLookup)
        {
        }
    }

    public class XCacheGamertag : WireData
    {
        [WireInfo(ArraySize=(int)XOn.XONLINE_GAMERTAG_SIZE)]
        public string sGamertag;

        public XCacheGamertag()
        {
        }
        
        public XCacheGamertag(string gamertag)
        {
            sGamertag = gamertag;
        }
        
        public static implicit operator XCacheGamertag(string gamertag)
        {
            return  new XCacheGamertag(gamertag);
        }

        public static implicit operator string(XCacheGamertag xcgt)
        {
            return xcgt.sGamertag;
        }
    }

    public class XCacheGamertagLookupRequest : XCacheLookupRequestHeader
    {
        [WireInfo(Serialize=false)]
        public string[] rgszGamertags;

        [WireInfo(SizeParam="cdwLookups")]
        public XCacheGamertag[] rgXCGTs;

        public XCacheGamertagLookupRequest() : base(XCacheLookupType.eGamertagLookup)
        {
        }

        public override void WriteStream(BinaryWriter writer)
        {
            if (rgszGamertags != null)
            {
                rgXCGTs = Array.ConvertAll(rgszGamertags, delegate(string s) { return (XCacheGamertag)s; });
            }

            base.WriteStream(writer);
        }

        public override WireData ReadStreamInternal(Stream stream)
        {
            base.ReadStreamInternal(stream);

            rgszGamertags = Array.ConvertAll(rgXCGTs, delegate(XCacheGamertag xcgt) { return (string)xcgt; });

            return this;
        }
    }

    public class XCachePassportLookupRequest : XCacheLookupRequestHeader
    {        
        [WireInfo(SizeParam="cdwLookups")]
        public ulong[] rgqwPassportPUIDs;

        public XCachePassportLookupRequest() : base(XCacheLookupType.ePassportLookup)
        {
        }
    }

    public class XCacheTeamNameLookupKey : WireData
    {
        [WireInfo(ArraySize=(int)XOn.MAX_TEAM_NAME_SIZE)]
        public string wszTeamName;
        public uint dwTitleID;

        public XCacheTeamNameLookupKey()
        {
        }
    }

    public class XCacheTeamIDLookupKey : WireData
    {
        public ulong qwTeamID;
        public uint dwTitleID;

        public XCacheTeamIDLookupKey()
        {
        }
    }

    public class XCacheTeamIDLookupRequest : XCacheLookupRequestHeader
    {        
        [WireInfo(SizeParam="cdwLookups")]
        public XCacheTeamIDLookupKey[] rgTeams;

        public XCacheTeamIDLookupRequest() : base(XCacheLookupType.eTeamIDLookup)
        {
        }
    }

    public class XCacheTeamNameLookupRequest : XCacheLookupRequestHeader
    {       
        [WireInfo(SizeParam="cdwLookups")]
        public XCacheTeamNameLookupKey[] rgTeams;

        public XCacheTeamNameLookupRequest() : base(XCacheLookupType.eTeamNameLookup)
        {
        }
    }

// ------------------------------------------
//  Response messages
// ------------------------------------------

    public class XCacheResponseMsg : WireData
    {
        public uint dwTotalMsgSize;

        [WireInfo(Min=XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT, Max=XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT)]
        public uint dwVersion = XCacheDefs.XCACHE_PROTOCOL_VERSION_CURRENT;

        public uint cdwResponses;

        [WireInfo(SizeParam="cdwResponses")]
        public XCacheLookupResponseHeader[] rgResponses;

        public override void WriteStream(BinaryWriter writer)
        {
            WriteStream(writer.BaseStream);
        }
        
        public override void WriteStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            // write the object.
            base.WriteStream(new BinaryWriter(stream));

            // calculate the total size of the object.
            dwTotalMsgSize = (uint)(stream.Position - startPos);

            // grab the output stream's internal byte array.
            MemoryStream memoryStream = (MemoryStream)stream;

            // overwrite the size field.  assumes size is 4 bytes and goes at offset 0.
            System.Buffer.BlockCopy(BitConverter.GetBytes(dwTotalMsgSize), 0, memoryStream.GetBuffer(), (int)(startPos + 0), 4);
        }
    }

    public class XCacheLookupResponseHeader : WireData
    {
        public uint dwMsgSize;
        public XCacheResponseType eResponseType;
        public uint cdwResponses;

        public XCacheLookupResponseHeader()
        {
        }
        public XCacheLookupResponseHeader(XCacheResponseType eType)
        {
            eResponseType = eType;
        }

        public override void WriteStream(BinaryWriter writer)
        {
            WriteStream(writer.BaseStream);
        }
        
        public override void WriteStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            // write the object.
            base.WriteStream(new BinaryWriter(stream));

            // calculate the total size of the object.
            dwMsgSize = (uint)(stream.Position - startPos);

            // grab the output stream's internal byte array.
            MemoryStream memoryStream = (MemoryStream)stream;

            // overwrite the size field.  assumes size is 4 bytes and goes at offset 0.
            System.Buffer.BlockCopy(BitConverter.GetBytes(dwMsgSize), 0, memoryStream.GetBuffer(), (int)(startPos + 0), 4);
        }

        public override WireData ReadStream(BinaryReader reader)
        {
            return ReadStream(reader.BaseStream);
        }

        public override WireData ReadStream(Stream stream)
        {
            // mark the original stream position.
            long startPos = stream.Position;

            base.ReadStream(new BinaryReader(stream));

            XCacheLookupResponseHeader derived = null;
            
            switch (eResponseType)
            {
            case XCacheResponseType.eUserDataResponse:
                derived = new XCacheUserLookupResponse();
                break;
            case XCacheResponseType.eTeamDataResponse:
                derived = new XCacheTeamLookupResponse();
                break;
            default:
                throw new ApplicationException("XCacheLookupResponseHeader::ReadStream() unknown response type!");
            }

            stream.Position = startPos;
            return derived.ReadStreamInternal(stream);
        }

        public WireData ReadStreamInternal(Stream stream)
        {
            return base.ReadStream(new BinaryReader(stream));
        }
    }

    public class XCacheUserLookupResponse : XCacheLookupResponseHeader
    {       
        [WireInfo(SizeParam="cdwResponses")]
        public XCacheUserResponseData[] rgUsers;

        public XCacheUserLookupResponse() : base(XCacheResponseType.eUserDataResponse)
        {
        }
    }

    public class XCacheTeamLookupResponse : XCacheLookupResponseHeader
    {       
        [WireInfo(SizeParam="cdwResponses")]
        public XCacheTeamResponseData[] rgTeams;

        public XCacheTeamLookupResponse() : base(XCacheResponseType.eTeamDataResponse)
        {
        }
    }

    public class XCacheUserResponseData : WireData
    {
        public ulong qwUserID;

        [WireInfo(ArraySize=(int)XOn.XONLINE_GAMERTAG_SIZE)]
        public string szGamertag;

        public ulong qwPassportPUID;
    }

    public class XCacheTeamResponseData : WireData
    {
        public ulong qwTeamID;

        [WireInfo(ArraySize=(int)XOn.MAX_TEAM_NAME_SIZE)]
        public string wszTeamName;

        public uint dwTitleID;
    }

}

