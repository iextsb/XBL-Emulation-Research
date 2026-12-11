using System;
using System.IO;
using System.Text;
using System.Collections;
using xonline.common.service;
using xonline.common.mgmt;

namespace xonline.common.protocol
{
    public class ProtocolConstant
    {
        public const uint   MaxNicknameLength = 31;
        public const uint   MaxSpecsPerRequest = 101;
        public const uint   MaxSpecsPerSetDataRequest = 20;
        public const uint   MaxAttrPerSpec = 64;
        public const uint   MaxAttrPerUnitSpec = 70;
        public const string AttachStorageDomain = "Stats";

        // BUGBUG: review V2 protocol parameters:
        public const uint   MaxProcedureCount = 1000;
        public const uint   MaxUtf8StringParamSize = 1024;
        public const uint   MaxStatPostParamCount = 256;
        public const uint   MaxStatUnitGetSpecs   = 5;
        public const uint   MaxStatUnitEnumEntries = 100;
    }

    // Reserved attribute ids for special types of stats
    public class SpecialAttrib
    {
        public const ushort Rank                = 0xFFFF;
        public const ushort Rating              = 0xFFFE;
        public const ushort Nickname            = 0xFFFD;
        public const ushort LeaderboardSize     = 0xFFFC;
        public const ushort AttachmentPathName  = 0xFFFB;
        public const ushort AttachmentSize      = 0xFFFA;
        public const ushort UnitActivity        = 0xFFF9;
        public const ushort UnitLastPlayedDate  = 0xFFF8;

        // MuSigma attributes
        public const ushort Skill               = 61;
        public const ushort GamesPlayed         = 62;
        public const ushort Mu                  = 63;
        public const ushort Sigma               = 64;
    }

    public class StatParam
    {
        public const byte Null         = 0;
        public const byte Int8         = 1;
        public const byte Int16        = 2;
        public const byte Int32        = 3;
        public const byte Int64        = 4;
        public const byte Float        = 5;
        public const byte Utf8string   = 6;
        public const byte Puid         = 7;

        static public byte MapFromAttrType(AttrType attrType)
        {
            byte statParamType = 0;

            switch (attrType)
            {
                case AttrType.None:
                    statParamType = StatParam.Null;
                    break;

                case AttrType.Long:
                    statParamType = StatParam.Int32;
                    break;

                case AttrType.LongLong:
                    statParamType = StatParam.Int64;
                    break;

                case AttrType.Double:
                    statParamType = StatParam.Float;
                    break;

                case AttrType.String:
                    statParamType = StatParam.Utf8string;
                    break;

                default:
                    throw new Exception("Invalid AttrType " + attrType.ToString() + " to StatParam");
            }

            return statParamType;
        }

        static public AttrType MapToAttrType(byte statParamType)
        {
            AttrType attrType = AttrType.None;

            switch (statParamType)
            {
                case StatParam.Null:
                    attrType = AttrType.None;
                    break;

                case StatParam.Int8:
                case StatParam.Int16:
                case StatParam.Int32:
                    attrType = AttrType.Long;
                    break;

                case StatParam.Puid:
                case StatParam.Int64:
                    attrType = AttrType.LongLong;
                    break;

                case StatParam.Float:
                    attrType = AttrType.Double;
                    break;

                case StatParam.Utf8string:
                    attrType = AttrType.String;
                    break;

                default:
                    throw new Exception("Invalid StatParam " + statParamType.ToString() + " to AttrType");
            }

            return attrType;
        }
    }

    public class StatPostProcedure
    {
        public const ushort Replace     = 0x8001;
        public const ushort ReplaceUnit = 0x8002;
        public const ushort Add         = 0x8003;
        public const ushort AddUnit     = 0x8004;
        public const ushort Elo         = 0x8005;
        public const ushort EloUnit     = 0x8006;
        public const ushort If          = 0x8007;
        public const ushort IfUnit      = 0x8008;
        public const ushort Min         = 0x8009;
        public const ushort MinUnit     = 0x800A;
        public const ushort Max         = 0x800B;
        public const ushort MaxUnit     = 0x800C;
        public const ushort MuSigma     = 0x800D;
        public const ushort MuSigmaEx   = 0x800E;
    }

    public class StatPostIfComparisonType
    {
        public const byte Equal             = 1;
        public const byte Greater           = 2;
        public const byte GreaterOrEqual    = 3;
        public const byte Less              = 4;
        public const byte LessOrEqual       = 5;
        public const byte Exist             = 6;
        public const byte NotExist          = 7;
        public const byte NotEqual          = 8;
    }

    public class UnitEnumFlags
    {
        public const uint   SortActivity = 1;
        public const uint   SortRating   = 2;
        //public const uint   NoTags       = 4; // BUGBUG: implement this back someday
    }

    // Attribute types
    public enum AttrType
    {
        None        = 0,
        Long        = 1,
        LongLong    = 2,
        Double      = 3,
        String      = 4
    }

    /// <summary>
    /// StatLbIdParser
    /// </summary>
    /// <remarks>
    /// Leaderboard ID parser helper class
    /// </remarks>
    public class StatLbIdParser
    {
        public const int MaxCompetitionPartitions = 4;
        public const uint PartitionMask           = 0xC0000000;
        public const uint TemplateMask            = 0x3C000000;
        public const uint CompetitionMask         = PartitionMask | TemplateMask;
        public const int  TemplateShift           = 26;
        public const int  PartitionShift          = 30;
        public const uint SkillMask               = 0x02000000;

        public const uint SkillModeMask           = 0x0000ffff;
        public const uint SkillTypeMask           = 0xffff0000;

        public const uint SkillTypeRanked         = 0xffff0000;
        public const uint SkillTypeStandard       = 0xfffe0000;


        static public bool IsCompetition(uint uiLbId)
        {
            return ((uiLbId & CompetitionMask) != 0) && !IsSkill(uiLbId);
        }

        static public bool IsSkill(uint uiLbId)
        {
            return ((uiLbId & SkillMask) != 0);
        }

        static public bool IsRankedSkill(uint uiLbId)
        {
            return ((uiLbId & SkillTypeMask) == SkillTypeRanked);
        }
        static public bool IsStandardSkill(uint uiLbId)
        {
            return ((uiLbId & SkillTypeMask) == SkillTypeStandard);
        }
        static public uint GetGameModeId(uint uiLbId)
        {
            return (uiLbId & SkillModeMask);
        }

        static public byte GetPartition(uint uiLbId)
        {
            return (byte)((uiLbId & PartitionMask) >> PartitionShift);
        }

        static public uint GetTemplateId(uint uiLbId)
        {
            return (uiLbId & TemplateMask) >> TemplateShift;
        }

    }

    #region Stats/Leaderboard V1 (XBOX) Protocol

    /// <summary>
    /// MsgSetData
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserId">User PUID</param>
    /// <param name="LbId">Leaderboard ID</param>
    /// <param name="AttrCount">Count of attributes</param>
    /// <param name="Attribs">Attribute data message</param>
    /// <returns>
    /// RepSetDataCanUploadAtt for S_CAN_UPLOAD_ATT
    /// </returns>
    public class MsgSetData
    {
        public uint             _uiTitleId;     // Title Id
        public ulong            _ulUserId;      // User PUID
        public uint             _uiLbId;        // Leaderboard Id
        public uint             _uiAttrCount;   // Attribute count
        public MsgAttribData[]  _attribs;       // Attributes. Number of objects is _uiAttrCount

        public void ReadFrom(BinaryReader reader)
        {
            _uiTitleId      = reader.ReadUInt32();
            _ulUserId       = reader.ReadUInt64();

            if(_ulUserId == 0)
                throw new Exception("_ulUserId cannot be zero.");

            _uiLbId         = reader.ReadUInt32();
            _uiAttrCount    = reader.ReadUInt32();

            if(_uiAttrCount < 1)
                throw new Exception("_uiAttrCount cannot be zero.");

            if(_uiAttrCount > ProtocolConstant.MaxAttrPerSpec)
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_STATS, XEvent.Id.XSTATSFD_INVALID_REQUEST,
                    "_uiAttrCount ("+_uiAttrCount+") > " + ProtocolConstant.MaxAttrPerSpec);

            _attribs        = new MsgAttribData[_uiAttrCount];
            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                _attribs[ndx] = new MsgAttribData();
                _attribs[ndx].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            _uiAttrCount = (uint) _attribs.Length;

            writer.Write(_uiTitleId);
            writer.Write(_ulUserId);
            writer.Write(_uiLbId);
            writer.Write(_uiAttrCount);

            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                _attribs[ndx].WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId=0x"+_uiTitleId.ToString("x")+
                "\n_ulUserId=0x"+_ulUserId.ToString("x")+
                "\n_uiLbId="+_uiLbId+
                "\n_uiAttrCount="+_uiAttrCount+
                "\n_attribs:");

            for(int ndx=0; ndx < _attribs.Length; ndx++)
            {
                str.Append("\n " + ndx.ToString().PadLeft(2,'0') + ": " + _attribs[ndx].ToString());
            }

            return str.ToString();
        }
    }

    /// <summary>
    /// RepSetDataCanUploadAtt
    /// </summary>
    /// <param name="AccessToken">Storage access token</param>
    /// <param name="RefCount">Count of objects in Refs</param>
    /// <param name="Refs">Leaderboard/User pairs</param>
    /// <remarks>
    /// Response object with a storage access token that allows an attachment to be uploaded
    /// <para>
    /// Response for MsgSetData request that returns S_CAN_UPLOAD_ATT
    /// </para>
    /// </remarks>
    public class RepSetDataCanUploadAtt
    {
        public WriteFileToken   _accessToken;               // Storage access token
        public ushort                   _usRefCount;        // # of objects in _refs
        public RepSetDataReference[]    _refs;              // Lb/User pairs that will have a reference to this attachment. Size is _usRefCount

        public void WriteTo(BinaryWriter writer)
        {
            _usRefCount = (ushort) _refs.Length;

            _accessToken.WriteTo(writer);
            writer.Write(_usRefCount);
            foreach(RepSetDataReference reference in _refs)
            {
                reference.WriteTo(writer);
            }
        }

        public void ReadFrom(BinaryReader reader)
        {
            _accessToken        = new WriteFileToken();
            _accessToken.ReadFrom(reader);
            _usRefCount         = reader.ReadUInt16();
            _refs               = new RepSetDataReference[_usRefCount];
            for(uint ndx=0; ndx < _usRefCount; ndx++)
            {
                _refs[ndx] = new RepSetDataReference();
                _refs[ndx].ReadFrom(reader);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_accessToken: " + _accessToken.ToString() +
                "\n_usRefCount=" + _usRefCount);

            for(int ndx=0; ndx < _usRefCount; ndx++)
            {
                str.Append("\n " + ndx + ":" + _refs[ndx].ToString());
            }

            return str.ToString();
        }
    }

    /// <summary>
    /// RepSetDataReference
    /// </summary>
    /// <param name="Lb">Leaderboard id</param>
    /// <param name="User">User PUID</param>
    /// <remarks>
    /// Attachment part of RepSetDataCanUploadAtt
    /// <para>
    /// Response for MsgSetData request that returns S_CAN_UPLOAD_ATT
    /// </para>
    /// </remarks>
    public class RepSetDataReference
    {
        public uint     _uiLb;      // Leaderboard Id
        public ulong    _ulUser;    // User PUID

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_uiLb);
            writer.Write(_ulUser);
        }

        public void ReadFrom(BinaryReader reader)
        {
            _uiLb           = reader.ReadUInt32();
            _ulUser         = reader.ReadUInt64();
        }

        public override string ToString()
        {
            return string.Format("_uiLb={0} _ulUser=0x{1}", _uiLb, _ulUser);
        }
    }

    /// <summary>
    /// ReqGetData
    /// </summary>
    /// <param name="Messages">Request messages</param>
    /// <returns>RepGetData response</returns>
    /// <remarks>
    /// Reads data from leaderboard server as described in the request messages
    /// </remarks>
    public class ReqGetData
    {
        public MsgGetData[]    _messages;

        public void ReadFrom(BinaryReader reader)
        {
            ArrayList messages = new ArrayList((int)ProtocolConstant.MaxSpecsPerRequest);

            try
            {
                while(true)
                {
                    MsgGetData newMsg = new MsgGetData();
                    newMsg.ReadFrom(reader);

                    if(messages.Count == ProtocolConstant.MaxSpecsPerRequest)
                        throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_SPECS, XEvent.Id.XSTATSFD_INVALID_REQUEST_1,
                            "Too many specs in request");
                        // BUGBUG: hr=HResult.XONLINE_E_STAT_TOO_MANY_SPECS
                        
                    messages.Add(newMsg);
                }
            }
            catch (PeekCharEndOfStreamException)
            {
                //We are not using peek char anymore to detetect end of stream.
            }

            if(messages.Count == 0)
                throw new Exception("Request cannot be empty.");

            _messages = (MsgGetData[]) messages.ToArray(typeof(MsgGetData));
        }

        public void WriteTo(BinaryWriter writer)
        {
            foreach(MsgGetData msg in _messages)
            {
                msg.WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder();

            for(int ndx=0; ndx < _messages.Length; ndx++)
            {
                str.Append(_messages[ndx]);
            }

            return str.ToString();
        }
    }

    /// <summary>
    /// MsgGetData
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserId">User PUID</param>
    /// <param name="LbId">Leaderboard ID</param>
    /// <param name="AttrCount">Attribute count</param>
    /// <param name="AttrIds">Array of attribute ids (size==AttrCount)</param>
    /// <remarks>
    /// Leaderboard query message.  Specifies title, leaderboard, and attributes to retrieve.
    /// </remarks>
    public class MsgGetData
    {
        public uint     _uiTitleId;     // Title Id
        public ulong    _ulUserId;      // User PUID
        public uint     _uiLbId;        // Leaderboard Id
        public uint     _uiAttrCount;   // Attribute Count
        public ushort[] _attrIds;       // Array of attribute ids. Size is _uiAttrCount.

        public void ReadFrom(BinaryReader reader)
        {
            try
            {
                _uiTitleId      = reader.ReadUInt32();
            }
            catch (EndOfStreamException)
            {
                //only the first element following a previous peekchar
                throw new PeekCharEndOfStreamException();
            }
            
            _ulUserId       = reader.ReadUInt64();
            _uiLbId         = reader.ReadUInt32();
            _uiAttrCount    = reader.ReadUInt32();

            if(_uiAttrCount < 1)
                throw new Exception("_uiAttrCount is zero.");

            if( _uiAttrCount > ProtocolConstant.MaxAttrPerSpec )
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_STATS, XEvent.Id.XSTATSFD_INVALID_REQUEST_2,
                    "_uiAttrCount (" +_uiAttrCount+" > " + ProtocolConstant.MaxAttrPerSpec);

            _attrIds = new ushort[_uiAttrCount];
            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                _attrIds[ndx] = reader.ReadUInt16();
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            _uiAttrCount = (uint) _attrIds.Length;

            writer.Write(_uiTitleId);
            writer.Write(_ulUserId);
            writer.Write(_uiLbId);
            writer.Write(_uiAttrCount);

            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                writer.Write(_attrIds[ndx]);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId=0x"+_uiTitleId.ToString("x")+
                "\n_ulUserId=0x"+_ulUserId.ToString("x")+
                "\n_uiLbId="+_uiLbId+
                "\n_uiAttrCount="+_uiAttrCount+
                "\n_attrIds: ");

            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                str.Append(_attrIds[ndx] + " ");
            }

            return str.ToString();
        }
    }

    // RepGetData
    public class RepGetData
    {
        public MsgRepGetData[] _reps = null;

        public void WriteTo(BinaryWriter writer)
        {
            foreach(MsgRepGetData msg in _reps)
            {
                msg.WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder();

            for(int ndx=0; ndx < _reps.Length; ndx++)
            {
                str.Append(_reps[ndx]);
            }

            return str.ToString();
        }
    }

    // MsgRepGetData
    // GetData reply
    public class MsgRepGetData
    {
        public ulong            _ulUserId;  // User PUID
        public uint             _uiLbId;    // Leaderboard Id
        public MsgAttribData[]  _attribs;   // Attributes

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_ulUserId);
            writer.Write(_uiLbId);
            foreach(MsgAttribData attribData in _attribs)
            {
                attribData.WriteTo(writer);
            }
        }

        public void ReadFrom(BinaryReader reader)
        {
            _ulUserId   = reader.ReadUInt64();
            _uiLbId     = reader.ReadUInt32();

            for(int ndx=0; ndx < _attribs.Length; ndx++)
            {
                _attribs[ndx] = new MsgAttribData();
                _attribs[ndx].ReadFrom(reader);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_ulUserId=0x"+_ulUserId.ToString("x")+
                "\n_uiLbId="+_uiLbId+
                "\n_attribs:");

            for(int ndx=0; ndx < _attribs.Length; ndx++)
            {
                str.Append("\n " + ndx.ToString().PadLeft(2,'0') + ": " + _attribs[ndx].ToString());
            }

            return str.ToString();
        }
    }

    // MsgEnumLB
    // Message Enumerate Leaderboard
    public class MsgEnumLB
    {
        public uint     _uiTitleId;             // Title ID
        public uint     _uiLb;                  // Leaderboard id
        public ulong    _ulPivotOrPageStart;    // if _bIsPivotUser == 0, this is the page start, otherwise this is the pivot user
        public byte     _bIsPivotUser;          // Defines if _ulPivotOrPageStart is the page start or the pivot user
        public uint     _uiPageSize;            // Page size
        public uint     _uiAttrCount;           // Size of _attrIds
        public ushort[] _attrIds;               // Array of attribute ids. Size is _uiAttrCount.

        public void ReadFrom(BinaryReader reader)
        {
            _uiTitleId      = reader.ReadUInt32();
            _uiLb           = reader.ReadUInt32();
            _ulPivotOrPageStart = reader.ReadUInt64();
            _bIsPivotUser   = reader.ReadByte();
            _uiPageSize     = reader.ReadUInt32();
            _uiAttrCount    = reader.ReadUInt32();

            if( _uiAttrCount > ProtocolConstant.MaxAttrPerSpec )
            {
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_STATS, XEvent.Id.XSTATSFD_INVALID_REQUEST_3,
                    "Invalid MsgEnumLb. _uiAttrCount("+_uiAttrCount+") > ProtocolConstant.MaxAttrPerSpec("+ProtocolConstant.MaxAttrPerSpec+")");
            }

            if ( _uiPageSize == 0)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.COMMON_HACK_33,
                    "Invalid MsgEnumLb.   _uiPageSize was 0!");
            }

            _attrIds        = new ushort[_uiAttrCount];
            for(uint ndx=0; ndx < _uiAttrCount; ndx++)
            {
                _attrIds[ndx] = reader.ReadUInt16();
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_uiTitleId);
            writer.Write(_uiLb);
            writer.Write(_ulPivotOrPageStart);
            writer.Write(_bIsPivotUser);
            writer.Write(_uiPageSize);
            writer.Write(_uiAttrCount);

            for(uint ndx=0; ndx < _uiAttrCount; ndx++)
            {
                writer.Write(_attrIds[ndx]);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId=0x"+_uiTitleId.ToString("x")+
                "\n_uiLb="+_uiLb+
                "\n_ulPivotOrPageStart="+_ulPivotOrPageStart+
                "\n_bIsPivotUser="+_bIsPivotUser+
                "\n_uiPageSize="+_uiPageSize+
                "\n_uiAttrCount="+_uiAttrCount+
                "\n_attrIds: ");

            for(int ndx=0; ndx < _uiAttrCount; ndx++)
            {
                str.Append(_attrIds[ndx] + " ");
            }

            return str.ToString();
        }
    }

    // RepEnumLB
    // Reply to Enumerate Leaderboard
    public class RepEnumLB
    {
        public uint             _uiLbSize;
        public uint             _uiRepUserCount;
        public uint             _uiAttrPerUser;
        public RepEnumLBUser[]  _users;

        public void ReadFrom(BinaryReader reader)
        {
            _uiLbSize           = reader.ReadUInt32();
            _uiRepUserCount     = reader.ReadUInt32();
            _uiAttrPerUser      = reader.ReadUInt32();

            _users              = new RepEnumLBUser[_uiRepUserCount];
            for(uint ndx=0; ndx<_uiRepUserCount; ndx++)
            {
                _users[ndx] = new RepEnumLBUser((int)_uiAttrPerUser);
                _users[ndx].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            _uiRepUserCount = (uint)_users.Length;

            writer.Write(_uiLbSize);
            writer.Write(_uiRepUserCount);
            writer.Write(_uiAttrPerUser);

            for(uint ndx=0; ndx<_uiRepUserCount; ndx++)
            {
                _users[ndx].WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiLbSize=" + _uiLbSize+
                "\n_uiRepUserCount=" + _uiRepUserCount+
                "\n_uiAttrPerUser=" + _uiAttrPerUser +
                "\n_users:\n");

            for(uint ndx=0; ndx < _users.Length; ndx++)
            {
                str.Append("\n "+ndx+":" + _users[ndx].ToString());
            }

            return str.ToString();
        }
    }

    // RepEnumLBUser
    // Single row in a reply to Enumerate Leaderboard (part ot RepEnumLB)
    public class RepEnumLBUser
    {
        public RepEnumLBUser(int iAttrCount)
        {
            _attribs = new MsgAttribData[iAttrCount];
        }

        public ulong            _ulUser;
        public uint             _uiRank;
        public long             _lRating;
        public byte             _bSizeXName;
        public byte             _bSizeNickname;
        public string           _xName;
        public string           _nickname;
        public MsgAttribData[]  _attribs;

        public void ReadFrom(BinaryReader reader)
        {
            _ulUser             = reader.ReadUInt64();
            _uiRank             = reader.ReadUInt32();
            _lRating            = reader.ReadInt64();
            _bSizeXName         = reader.ReadByte();
            _bSizeNickname      = reader.ReadByte();

            byte [] arrByte     = reader.ReadBytes(_bSizeXName);
            if (arrByte.Length != (int)_bSizeXName)
                throw new Exception("Error - RepEnumLBUser:: Bytes Read is not equal _bSizeXName");

            _xName              = Encoding.UTF8.GetString(arrByte);
            _nickname           = Encoding.Unicode.GetString(reader.ReadBytes(_bSizeNickname));

            for(int ndx=0; ndx<_attribs.Length; ndx++)
            {
                _attribs[ndx] = new MsgAttribData();
                _attribs[ndx].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            byte[] encXName = Encoding.UTF8.GetBytes(_xName);
            _bSizeXName     = (byte) encXName.Length;

            byte[] encNick  = Encoding.Unicode.GetBytes(_nickname);
            _bSizeNickname  = (byte) encNick.Length;

            writer.Write(_ulUser);
            writer.Write(_uiRank);
            writer.Write(_lRating);
            writer.Write(_bSizeXName);
            writer.Write(_bSizeNickname);
            writer.Write(encXName);
            writer.Write(encNick);

            foreach(MsgAttribData attrib in _attribs)
            {
                attrib.WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_ulUser=0x" + _ulUser.ToString("x") +
                "\n_uiRank=" + _uiRank +
                "\n_lRating=" + _lRating +
                "\n_bSizeXName=" + _bSizeXName +
                "\n_bSizeNickname=" + _bSizeNickname +
                "\n_xName=" + _xName +
                "\n_nickname=" + _nickname +
                "\n_attribs=");

            for(int ndx=0; ndx < _attribs.Length; ndx++)
            {
                str.Append("\n" + _attribs[ndx].ToString());
            }

            return str.ToString();
        }
    }

    // MsgAttribData
    // Attribute with data. Used in several messages.
    public class MsgAttribData
    {
        public ushort   _usAttrId;
        public byte     _bAttrType;
        public object   _value;

        public void ReadFrom(BinaryReader reader)
        {
            _usAttrId   = reader.ReadUInt16();
            _bAttrType  = reader.ReadByte();

            switch((AttrType)_bAttrType)
            {
                case AttrType.None:
                    break;
                case AttrType.Long:
                    _value = (object) reader.ReadInt32();
                    break;
                case AttrType.LongLong:
                    _value = (object) reader.ReadInt64();
                    break;
                case AttrType.Double:
                    _value = (object) reader.ReadDouble();
                    break;
                case AttrType.String:
                    if(_usAttrId == SpecialAttrib.Nickname)
                    {
                        // Handle nickname's special case
                        byte bNickSize = reader.ReadByte();
                        _value = (object) Encoding.Unicode.GetString(reader.ReadBytes(bNickSize));
                    }
                    else
                    {
                        ushort usSize = reader.ReadUInt16();
                        _value = (object) Encoding.UTF8.GetString(reader.ReadBytes(usSize));
                    }
                    break;
                default:
                    throw new Exception("Invalid attribute type "+_bAttrType);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_usAttrId);
            writer.Write(_bAttrType);

            switch((AttrType)_bAttrType)
            {
                case AttrType.None:
                    break;
                case AttrType.Long:
                    writer.Write((int)_value);
                    break;
                case AttrType.LongLong:
                    writer.Write((long)_value);
                    break;
                case AttrType.Double:
                    writer.Write((double)_value);
                    break;
                case AttrType.String:
                    if(_usAttrId == SpecialAttrib.Nickname)
                    {
                        // Handle nickname's special case
                        byte[] nickbin = Encoding.Unicode.GetBytes((string)_value);
                        writer.Write((byte)nickbin.Length);
                        writer.Write(nickbin);
                    }
                    else
                    {
                        byte[] stringbin = Encoding.UTF8.GetBytes((string)_value);
                        writer.Write((ushort)stringbin.Length);
                        writer.Write(stringbin);
                    }
                    break;
                default:
                    throw new Exception("Invalid attribute type "+_bAttrType);
            }
        }

        public override string ToString()
        {
            return string.Format("_usAttrId={0} _bAttrType={1} _value={2}",
                _usAttrId, _bAttrType, (_value != null ? _value : "(null)"));
        }
    }

    // MsgReset
    // Reset message
    public class MsgReset
    {
        public uint titleId;
        public ulong userId;
        public uint leaderBoardType;
        public xonline.common.protocol.TeamTickets _teamTickets = null;

        public void ReadFrom(BinaryReader reader)
        {
            titleId         = reader.ReadUInt32();
            userId          = reader.ReadUInt64();
            leaderBoardType = reader.ReadUInt32();

            try
            {
                _teamTickets = new xonline.common.protocol.TeamTickets(reader);
            }
            catch (PeekCharEndOfStreamException)
            {
                //This tells us there were no more data as peekchar would have told us
                //This is different than end of stream while in the middle of deserializing an object
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(titleId);
            writer.Write(userId);
            writer.Write(leaderBoardType);

            if(_teamTickets != null)
            {
                _teamTickets.WriteStream(writer);
            }
        }

        public override string ToString()
        {
            return
                "\ntitleId=0x"+titleId.ToString("x")+
                "\nuserId=0x"+userId.ToString("x")+
                "\nleaderBoardType="+leaderBoardType+
                "\n_teamTickets: "+(_teamTickets != null ? _teamTickets.ToString() : "(null)");
        }

        public string GetXRL()
        {
            return "/xstats/xstatsreset.ashx";
        }
    }

    // MsgCommitAttachment
    // CommitAttachment message.
    public class MsgCommitAttachment
    {
        public uint     _uiTitleId;
        public uint     _uiAttSize;
        public uint     _uiAttSizeUncomp;
        public ushort   _usSizePathName;
        public ushort   _usRefCount;
        public string   _pathName;
        public MsgCommitAttachmentReference[] _refs;

        public void WriteTo(BinaryWriter writer)
        {
            byte[] encPathName  = Encoding.UTF8.GetBytes(_pathName);
            _usSizePathName     = (ushort) encPathName.Length;
            _usRefCount         = (ushort) _refs.Length;

            writer.Write(_uiTitleId);
            writer.Write(_uiAttSize);
            writer.Write(_uiAttSizeUncomp);
            writer.Write(_usSizePathName);
            writer.Write(_usRefCount);
            writer.Write(encPathName);

            foreach(MsgCommitAttachmentReference reference in _refs)
            {
                reference.WriteTo(writer);
            }
        }

        public void ReadFrom(BinaryReader reader)
        {
            _uiTitleId      = reader.ReadUInt32();
            _uiAttSize      = reader.ReadUInt32();
            _uiAttSizeUncomp= reader.ReadUInt32();
            _usSizePathName = reader.ReadUInt16();
            _usRefCount     = reader.ReadUInt16();

            if(_usRefCount > ProtocolConstant.MaxSpecsPerSetDataRequest)
                throw new Exception("_usRefCount("+_usRefCount+")>ProtocolConstant.MaxSpecsPerSetDataRequest("+ProtocolConstant.MaxSpecsPerSetDataRequest+")");

            _pathName       = Encoding.UTF8.GetString(reader.ReadBytes(_usSizePathName));
            _refs           = new MsgCommitAttachmentReference[_usRefCount];

            for(uint ndx=0; ndx < _usRefCount; ndx++)
            {
                _refs[ndx] = new MsgCommitAttachmentReference();
                _refs[ndx].ReadFrom(reader);
            }
        }

        public override string ToString()
        {
            return
                " _uiTitleId:0x"+_uiTitleId.ToString("x")+
                " _uiAttSize:"+_uiAttSize+
                " _uiAttSizeUncomp:"+_uiAttSizeUncomp+
                " _usSizePathName:"+_usSizePathName+
                " _usRefCount:"+_usRefCount+
                " _pathName:"+_pathName+
                " _refs:"+MsgCommitAttachmentReference.ToString(_refs);
        }
    }

    // MsgCommitAttachmentReference
    // Attachment reference part of MsgCommitAttachment
    public class MsgCommitAttachmentReference
    {
        public uint     _uiLb;
        public ulong    _ulUser;

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_uiLb);
            writer.Write(_ulUser);
        }

        public void ReadFrom(BinaryReader reader)
        {
            _uiLb           = reader.ReadUInt32();
            _ulUser         = reader.ReadUInt64();
        }

        public override string ToString()
        {
            return
                " _uiLb:"+_uiLb+
                " _ulUser:"+_ulUser;
        }

        public static string ToString(IList msgs)
        {
            StringBuilder str = new StringBuilder();
            foreach(MsgCommitAttachmentReference msg in msgs)
            {
                str.Append(msg.ToString());
            }
            return str.ToString();
        }
    }

    // MsgWebEnumLB
    // Message Web Enumerate Leaderboard
    public class MsgWebEnumLB
    {
        public uint     _uiTitleId;             // Title ID
        public uint     _uiLb;                  // Leaderboard id
        public ulong    _ulPivotOrPageStart;    // if _bIsPivotUser == 0, this is the page start, otherwise this is the pivot user
        public byte     _bIsPivotUser;          // Defines if _ulPivotOrPageStart is the page start or the pivot user
        public uint     _uiPageSize;            // Page size

        public void ReadFrom(BinaryReader reader)
        {
            _uiTitleId      = reader.ReadUInt32();
            _uiLb           = reader.ReadUInt32();
            _ulPivotOrPageStart = reader.ReadUInt64();
            _bIsPivotUser   = reader.ReadByte();
            _uiPageSize     = reader.ReadUInt32();

            if ( _uiPageSize == 0)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.COMMON_HACK_34,
                    "Invalid MsgEnumLb.   _uiPageSize was 0!");
            }


        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_uiTitleId);
            writer.Write(_uiLb);
            writer.Write(_ulPivotOrPageStart);
            writer.Write(_bIsPivotUser);
            writer.Write(_uiPageSize);
        }

        public override string ToString()
        {
            return
                "\n_uiTitleId=0x"+_uiTitleId.ToString("x")+
                "\n_uiLb="+_uiLb+
                "\n_ulPivotOrPageStart="+_ulPivotOrPageStart+
                "\n_bIsPivotUser="+_bIsPivotUser+
                "\n_uiPageSize="+_uiPageSize;
        }
    }

    // RepWebEnumLB
    // Reply to Web Enumerate Leaderboard
    public class RepWebEnumLB
    {
        public uint                 _uiLbSize;
        public ulong                _ulLastResetTime;
        public uint                 _uiRepUserCount;
        public RepWebEnumLBUser[]   _users;

        public void ReadFrom(BinaryReader reader)
        {
            _uiLbSize           = reader.ReadUInt32();
            _ulLastResetTime    = reader.ReadUInt64();
            _uiRepUserCount     = reader.ReadUInt32();

            _users              = new RepWebEnumLBUser[_uiRepUserCount];
            for(uint ndx=0; ndx<_uiRepUserCount; ndx++)
            {
                _users[ndx] = new RepWebEnumLBUser();
                _users[ndx].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            _uiRepUserCount = (uint)_users.Length;

            writer.Write(_uiLbSize);
            writer.Write(_ulLastResetTime);
            writer.Write(_uiRepUserCount);

            for(uint ndx=0; ndx<_uiRepUserCount; ndx++)
            {
                _users[ndx].WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder();

            str.AppendFormat(
                "\n_uiLbSize={0}"+
                "\n_ulLastResetTime={1}"+
                "\n_uiRepUserCount={2}" +
                "\n_users:\n",
                _uiLbSize,
                _ulLastResetTime,
                _uiRepUserCount);

            for(uint ndx=0; ndx < _users.Length; ndx++)
            {
                str.AppendFormat("\n {0}:{1}", ndx.ToString(), _users[ndx].ToString());
            }

            return str.ToString();
        }
    }

    // RepEnumLBUser
    // Single row in a reply to Enumerate Leaderboard (part ot RepEnumLB)
    public class RepWebEnumLBUser
    {
        public ulong            _ulUser;
        public uint             _uiRank;
        public long             _lRating;
        public byte             _bAttribCount;
        public MsgAttribData[]  _attribs;

        public void ReadFrom(BinaryReader reader)
        {
            _ulUser             = reader.ReadUInt64();
            _uiRank             = reader.ReadUInt32();
            _lRating            = reader.ReadInt64();
            _bAttribCount       = reader.ReadByte();

            _attribs = new MsgAttribData[_bAttribCount];
            for(int ndx=0; ndx<_attribs.Length; ndx++)
            {
                _attribs[ndx] = new MsgAttribData();
                _attribs[ndx].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_ulUser);
            writer.Write(_uiRank);
            writer.Write(_lRating);
            writer.Write(_bAttribCount);

            foreach(MsgAttribData attrib in _attribs)
            {
                attrib.WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder();

            str.AppendFormat(
                "\n_ulUser=0x{0}" +
                "\n_uiRank={1}" +
                "\n_lRating={2}" +
                "\n_attribs=",
                _ulUser.ToString("x"),
                _uiRank.ToString(),
                _lRating.ToString());

            for(int ndx=0; ndx < _attribs.Length; ndx++)
            {
                str.Append("\n" + _attribs[ndx].ToString());
            }

            return str.ToString();
        }
    }

    // ReqRemoveAtt
    // Remove Attachment request
    public class MsgRemoveAtt
    {
        public ushort       _usSizeAttachPathName = 0;
        public string       _attachPathName       = null;

        public void ReadFrom(BinaryReader reader)
        {
            _usSizeAttachPathName = reader.ReadUInt16();
            _attachPathName = Encoding.UTF8.GetString(reader.ReadBytes(_usSizeAttachPathName));
        }

        public void WriteTo(BinaryWriter writer)
        {
            byte[] encAttachPathName = Encoding.UTF8.GetBytes(_attachPathName);
            _usSizeAttachPathName = (ushort) encAttachPathName.Length;

            writer.Write(_usSizeAttachPathName);
            writer.Write(encAttachPathName);
        }

        public override string ToString()
        {
            return
                "\n_usSizeAttachPathName=" + _usSizeAttachPathName +
                "\n_attachPathName=" + _attachPathName != null ? _attachPathName : "(null)";
        }
    }

    // RepRemoveAtt
    public class RepRemoveAtt
    {
        public ushort   _usPuidCount    = 0;
        public ulong[]  _puids          = null;

        public void ReadFrom(BinaryReader br)
        {
            _usPuidCount = br.ReadUInt16();
            _puids = new ulong[_usPuidCount];

            for(int i=0; i < _puids.Length; i++)
            {
                _puids[i] = br.ReadUInt64();
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usPuidCount = (ushort) _puids.Length;

            bw.Write(_usPuidCount);

            for(int i=0; i < _puids.Length; i++)
            {
                bw.Write(_puids[i]);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_usPuidCount=" + _usPuidCount +
                "\n_puids=");

            if(_puids != null)
            {
                for(int i=0; i < _puids.Length; i++)
                {
                    str.Append(" 0x"+_puids[i].ToString("x"));
                }
            }

            return str.ToString();
        }
    }

    /// <summary>
    /// ReqStatPost
    /// </summary>
    /// <param name="TitleID">Title ID</param>
    /// <param name="ProcCount">Count of procedures</param>
    /// <param name="Procs">Procedure calls</param>
    /// <param name="TeamTickets">Team Tickets objects</param>
    /// <remarks>
    /// Supports running leaderboard operator procedures as defined in StatPostProcedure
    /// </remarks>
    public class ReqStatPost
    {
        public uint         _uiTitleId   = 0;
        public ushort       _usProcCount = 0;
        public MsgStatPostProcedureCall[] _procs = null;
        public xonline.common.protocol.TeamTickets _teamTickets = null;

        public string GetXRL()
        {
            return "/xstats/statpost.ashx";
        }

        public void ReadFrom(BinaryReader reader)
        {
            _uiTitleId      = reader.ReadUInt32();
            _usProcCount    = reader.ReadUInt16();

            if(_usProcCount > ProtocolConstant.MaxProcedureCount)
            {
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_PROCEDURES, XEvent.Id.XSTATSFD_INVALID_REQUEST_4,
                    "Too many procedures (" + _usProcCount + ")");
            }

            _procs = new MsgStatPostProcedureCall[_usProcCount];
            for(ushort i=0; i < _procs.Length; i++)
            {
                _procs[i] = new MsgStatPostProcedureCall();
                _procs[i].ReadFrom(reader);
            }

            try
            {
                _teamTickets = new xonline.common.protocol.TeamTickets(reader);
            }
            catch (PeekCharEndOfStreamException)
            {
                //We are not using peek char anymore to detetect end of stream.
            }
            

            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_LOW, ToString());

        }

        public void WriteTo(BinaryWriter writer)
        {
            _usProcCount = (ushort) _procs.Length;

            writer.Write(_uiTitleId);
            writer.Write(_usProcCount);

            for(ushort i=0; i < _usProcCount; i++)
            {
                _procs[i].WriteTo(writer);
            }

            if(_teamTickets != null)
            {
                _teamTickets.WriteStream(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId="+_uiTitleId+
                "\n_usProcCount="+_usProcCount+
                "\n_procs: ");

            if(_procs != null)
            {
                for(ushort i=0; i < _procs.Length; i++)
                {
                    str.Append(_procs[i].ToString());
                }
            }

            str.Append("\n_teamTickets: "+(_teamTickets != null ? _teamTickets.ToString() : "(null)"));

            return str.ToString();
        }
    }


    // MsgStatPostProcedureCall
    public class MsgStatPostProcedureCall
    {
        public ushort       _usProcId = 0;
        public ushort       _usParamCount = 0;
        public MsgStatPostParameter[] _params = null;

        public void ReadFrom(BinaryReader reader)
        {
            _usProcId = reader.ReadUInt16();
            _usParamCount = reader.ReadUInt16();

            if(_usParamCount > ProtocolConstant.MaxStatPostParamCount)
            {
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_PARAMETERS, XEvent.Id.XSTATSFD_INVALID_REQUEST_5,
                    "Procedure id: "+_usProcId+" has too many parameters ("+ _usParamCount +")");
            }

            _params = new MsgStatPostParameter[_usParamCount];

            for(ushort i=0; i < _usParamCount; i++)
            {
                _params[i] = new MsgStatPostParameter();
                _params[i].ReadFrom(reader);
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            _usParamCount = (ushort) _params.Length;

            writer.Write(_usProcId);
            writer.Write(_usParamCount);

            for(ushort i=0; i < _usParamCount; i++)
            {
                _params[i].WriteTo(writer);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_usProcId="+_usProcId+
                "\n_usParamCount="+_usParamCount+
                "\n_params: ");

            if(_params != null)
            {
                for(ushort i=0; i < _params.Length; i++)
                {
                    // BUGBUG: add extra check on _param[i] != null. Repeat this on the rest of the file.
                    str.Append(_params[i].ToString());
                }
            }

            return str.ToString();
        }
    }

    // MsgStatPostParameter
    public class MsgStatPostParameter
    {
        public byte         _bParamType = 0;
        public object       _data = null;

        public void ReadFrom(BinaryReader reader)
        {
            _bParamType = reader.ReadByte();

            switch(_bParamType)
            {
                case StatParam.Null:
                    // Eat a byte.  It's unused but the console marshaller
                    // requires something to be written.
                    reader.ReadByte();
                    break;
                case StatParam.Int8:
                    _data = (object) reader.ReadByte(); // BUGBUG: sign?
                    break;
                case StatParam.Int16:
                    _data = (object) reader.ReadInt16();
                    break;
                case StatParam.Int32:
                    _data = (object) reader.ReadInt32();
                    break;
                case StatParam.Int64:
                    _data = (object) reader.ReadInt64();
                    break;
                case StatParam.Float:
                    _data = (object) reader.ReadDouble();
                    break;
                case StatParam.Utf8string:
                {
                    ushort strsize = reader.ReadUInt16();

                    if(strsize > ProtocolConstant.MaxUtf8StringParamSize)
                    {
                        throw new Exception(
                            "Utf8String parameter size greater than allowed max (" +
                            ProtocolConstant.MaxUtf8StringParamSize + ")");
                    }

                    _data = (object) Encoding.UTF8.GetString(reader.ReadBytes(strsize));
                    break;
                }
                case StatParam.Puid:
                    _data = (object) reader.ReadUInt64();
                    break;
                default:
                    throw new Exception(
                        "Invalid parameter type " + _bParamType.ToString());
            }
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(_bParamType);

            switch(_bParamType)
            {
                case StatParam.Null:
                    // Write a byte.  It's unused but the console unmarshaller
                    // requires something to be present.
                    writer.Write((byte)0);
                    break;
                case StatParam.Int8:
                    writer.Write((byte)_data);
                    break;
                case StatParam.Int16:
                    writer.Write((short)Convert.ToInt16(_data));
                    break;
                case StatParam.Int32:
                    writer.Write((int)_data);
                    break;
                case StatParam.Int64:
                    writer.Write((long)_data);
                    break;
                case StatParam.Float:
                    writer.Write((double)_data);
                    break;
                case StatParam.Utf8string:
                {
                    byte[] encstring = Encoding.UTF8.GetBytes((string)_data);
                    writer.Write((ushort) encstring.Length);
                    writer.Write(encstring);
                    break;
                }
                case StatParam.Puid:
                    writer.Write((ulong)_data);
                    break;
                default:
                    throw new Exception(
                        "Invalid parameter type " + _bParamType.ToString());
            }
        }

        public override string ToString()
        {
            return "("+_bParamType+")"+
                (_data == null ? "(null)" : _data.ToString()) + " ";
        }
    }

    // ReqStatUnitGet
    public class ReqStatUnitGet // BUGBUG: name doesn't match with reply's. words inverted.
    {
        public uint     _uiTitleId  = 0;
        public ulong    _ulPuid1    = 0;
        public ulong    _ulPuid2    = 0;
        public ulong    _ulPuid3    = 0;
        public ulong    _ulPuid4    = 0;
        public ushort   _usSpecCount= 0;
        public MsgUnitStatGetSpec[] _specs = null;

        public void ReadFrom(BinaryReader br)
        {
            _uiTitleId  = br.ReadUInt32();
            _ulPuid1    = br.ReadUInt64();
            _ulPuid2    = br.ReadUInt64();
            _ulPuid3    = br.ReadUInt64();
            _ulPuid4    = br.ReadUInt64();
            _usSpecCount= br.ReadUInt16();

            if(_usSpecCount > ProtocolConstant.MaxStatUnitGetSpecs)
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_SPECS, XEvent.Id.XSTATSFD_INVALID_REQUEST_6,
                    "_usSpecCount("+_usSpecCount+" > MaxStatUnitGetSpecs("+ProtocolConstant.MaxStatUnitGetSpecs+")");

            _specs = new MsgUnitStatGetSpec[_usSpecCount];
            for(ushort i=0; i < _usSpecCount; i++)
            {
                _specs[i] = new MsgUnitStatGetSpec();
                _specs[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usSpecCount = (ushort) _specs.Length;

            bw.Write(_uiTitleId);
            bw.Write(_ulPuid1);
            bw.Write(_ulPuid2);
            bw.Write(_ulPuid3);
            bw.Write(_ulPuid4);
            bw.Write(_usSpecCount);

            for(ushort i=0; i < _usSpecCount; i++)
            {
                _specs[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId=0x"+ _uiTitleId.ToString("x")+
                "\n_ulPuid1=0x" +  _ulPuid1.ToString("x")+
                "\n_ulPuid2=0x" +  _ulPuid2.ToString("x")+
                "\n_ulPuid3=0x" +  _ulPuid3.ToString("x")+
                "\n_ulPuid4=0x" +  _ulPuid4.ToString("x")+
                "\n_usSpecCount="+ _usSpecCount +
                "\n_specs:");

            if(_specs != null)
            {
                for(int i=0; i < _specs.Length; i++)
                {
                    if(_specs[i] != null)
                    {
                        str.Append(_specs[i].ToString());
                    }
                }
            }

            return str.ToString();
        }
    }

    // MsgUnitStatGetSpec
    public class MsgUnitStatGetSpec
    {
        public uint         _uiLbId     = 0;
        public ushort       _usNumStats = 0;
        public ushort[]     _statIds    = null;

        public void ReadFrom(BinaryReader br)
        {
            _uiLbId     = br.ReadUInt32();
            _usNumStats = br.ReadUInt16();

            if(_usNumStats > ProtocolConstant.MaxAttrPerUnitSpec)
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_STATS, XEvent.Id.XSTATSFD_INVALID_REQUEST_7,
                    "_usNumStats("+_usNumStats+" > MaxAttrPerSpec("+ProtocolConstant.MaxAttrPerUnitSpec+")");

            _statIds = new ushort[_usNumStats];

            for(ushort i=0; i < _usNumStats; i++)
            {
                _statIds[i] = br.ReadUInt16();
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usNumStats = (ushort) _statIds.Length;

            bw.Write(_uiLbId);
            bw.Write(_usNumStats);

            for(ushort i=0; i < _usNumStats; i++)
            {
                bw.Write(_statIds[i]);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "_uiLbId = " + _uiLbId +
                "_usNumStats = " + _usNumStats +
                "_statIds: ");

            if(_statIds != null)
            {
                for(int i=0; i < _statIds.Length; i++)
                {
                    str.Append(" "+i);
                }
            }

            return str.ToString();
        }
    }

    // RepUnitStatGet
    public class RepUnitStatGet
    {
        public ushort                   _usSpecCount = 0;
        public MsgUnitStatGetSpecData[] _specs       = null;

        public void ReadFrom(BinaryReader br)
        {
            _usSpecCount = br.ReadUInt16();
            _specs = new MsgUnitStatGetSpecData[_usSpecCount];

            for(ushort i=0; i < _usSpecCount; i++)
            {
                _specs[i] = new MsgUnitStatGetSpecData();
                _specs[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usSpecCount = (ushort) _specs.Length;
            bw.Write(_usSpecCount);

            for(ushort i=0; i < _usSpecCount; i++)
            {
                _specs[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_usSpecCount="+_usSpecCount+
                "\n_specs: ");

            if(_specs != null)
            {
                for(int i=0; i < _specs.Length; i++)
                {
                    if(_specs[i] != null)
                    {
                        str.Append(_specs[i].ToString());
                    }
                }
            }

            return str.ToString();
        }
    }

    // MsgUnitStatGetSpecData
    public class MsgUnitStatGetSpecData
    {
        public uint             _uiLbId;
        public ushort           _usNumStats;
        public MsgAttribData[]  _stats;

        public void ReadFrom(BinaryReader br)
        {
            _uiLbId = br.ReadUInt32();
            _usNumStats = br.ReadUInt16();
            _stats = new MsgAttribData[_usNumStats];
            for(ushort i=0; i < _usNumStats; i++)
            {
                _stats[i] = new MsgAttribData();
                _stats[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usNumStats = (ushort) _stats.Length;

            bw.Write(_uiLbId);
            bw.Write(_usNumStats);

            for(ushort i=0; i < _usNumStats; i++)
            {
                _stats[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiLbId="+_uiLbId+
                "\n_usNumStats="+_usNumStats+
                "\n_stats:");

            if(_stats != null)
            {
                for(int i=0; i < _stats.Length; i++)
                {
                    if(_stats[i] != null)
                    {
                        str.Append(" " + _stats[i].ToString());
                    }
                }
            }

            return str.ToString();
        }
    }

    // ReqUnitEnum
    public class ReqUnitEnum
    {
        public uint     _uiTitleId      = 0;
        public uint     _uiLbId         = 0;
        public uint     _uiFlags        = 0;
        public ulong    _ulPuid         = 0;
        public ushort   _usPageSize     = 0;
        public ushort   _usStatCount    = 0;
        public ushort[] _statIds        = null;

        public void ReadFrom(BinaryReader br)
        {
            _uiTitleId      = br.ReadUInt32();
            _uiLbId         = br.ReadUInt32();
            _uiFlags        = br.ReadUInt32();

            if( (_uiFlags & UnitEnumFlags.SortActivity) != 0
                && (_uiFlags & UnitEnumFlags.SortRating) != 0 )
                throw new Exception("Invalid flags. SortActivity and SortRating flags are mutually exclusive.");

            if((_uiFlags & ~(UnitEnumFlags.SortActivity |
                           UnitEnumFlags.SortRating)) != 0)
            {
                throw new Exception("Invalid flags.");
            }

            _ulPuid         = br.ReadUInt64();
            _usPageSize     = br.ReadUInt16();

            if(_usPageSize == 0)
                throw new Exception("Error: _usPageSize is zero");

            _usStatCount    = br.ReadUInt16();

            if(_usStatCount > ProtocolConstant.MaxAttrPerUnitSpec)
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_STATS, XEvent.Id.XSTATSFD_INVALID_REQUEST_8,
                    "_usStatCount (" + _usStatCount + ") > MaxAttrPerSpec ("+
                    ProtocolConstant.MaxAttrPerUnitSpec + ")");

            _statIds        = new ushort[_usStatCount];
            for(ushort i=0; i < _usStatCount; i++)
            {
                _statIds[i] = br.ReadUInt16();
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usStatCount = (ushort) _statIds.Length;

            bw.Write(_uiTitleId);
            bw.Write(_uiLbId);
            bw.Write(_uiFlags);
            bw.Write(_ulPuid);
            bw.Write(_usPageSize);
            bw.Write(_usStatCount);

            for(ushort i=0; i < _usStatCount; i++)
            {
                bw.Write(_statIds[i]);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_uiTitleId=0x"+  _uiTitleId.ToString("x")+
                "\n_uiLbId="+       _uiLbId+
                "\n_uiFlags="+      _uiFlags+
                "\n_ulPuid=0x"+     _ulPuid.ToString("x")+
                "\n_usPageSize="+   _usPageSize+
                "\n_usStatCount="+  _usStatCount+
                "\n_statIds: ");

            if(_statIds != null)
            {
                for(ushort i=0; i < _usStatCount; i++)
                {
                    str.Append(" "+_statIds[i]);
                }
            }

            return str.ToString();
        }
    }

    // RepUnitEnum
    public class RepUnitEnum
    {
        public ushort               _usNumEntries   = 0;
        public MsgUnitEnumEntry[]   _entries        = null;

        public void ReadFrom(BinaryReader br)
        {
            _usNumEntries = br.ReadUInt16();
            _entries = new MsgUnitEnumEntry[_usNumEntries];

            for(ushort i=0; i < _usNumEntries; i++)
            {
                _entries[i] = new MsgUnitEnumEntry();
                _entries[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usNumEntries = (ushort) _entries.Length;
            bw.Write(_usNumEntries);

            for(ushort i=0; i < _usNumEntries; i++)
            {
                _entries[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_usNumEntries=" + _usNumEntries +
                "\n_entries: ");

            if(_entries != null)
            {
                for(ushort i=0; i < _entries.Length; i++)
                {
                    str.Append(_entries[i].ToString());
                }
            }

            return str.ToString();
        }
    }

    // MsgUnitEnumEntry
    public class MsgUnitEnumEntry
    {
        public ulong            _puid1          = 0;
        public ulong            _puid2          = 0;
        public ulong            _puid3          = 0;
        public ulong            _puid4          = 0;
        public ushort           _usSizeName1    = 0;
        public string           _name1          = String.Empty;
        public ushort           _usSizeName2    = 0;
        public string           _name2          = String.Empty;
        public ushort           _usSizeName3    = 0;
        public string           _name3          = String.Empty;
        public ushort           _usSizeName4    = 0;
        public string           _name4          = String.Empty;
        public ushort           _usStatCount    = 0;
        public MsgAttribData[]  _stats          = null;

        public void ReadFrom(BinaryReader br)
        {
            _puid1        = br.ReadUInt64();
            _puid2        = br.ReadUInt64();
            _puid3        = br.ReadUInt64();
            _puid4        = br.ReadUInt64();
            _usSizeName1  = br.ReadUInt16();
            _name1        = Encoding.UTF8.GetString(br.ReadBytes(_usSizeName1));
            _usSizeName2  = br.ReadUInt16();
            _name2        = Encoding.UTF8.GetString(br.ReadBytes(_usSizeName2));
            _usSizeName3  = br.ReadUInt16();
            _name3        = Encoding.UTF8.GetString(br.ReadBytes(_usSizeName3));
            _usSizeName4  = br.ReadUInt16();
            _name4        = Encoding.UTF8.GetString(br.ReadBytes(_usSizeName4));
            _usStatCount  = br.ReadUInt16();
            _stats        = new MsgAttribData[_usStatCount];
            for(ushort i=0; i < _usStatCount; i++)
            {
                _stats[i] = new MsgAttribData();
                _stats[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            byte[] encName1 = Encoding.UTF8.GetBytes(_name1);
            _usSizeName1 = (ushort) encName1.Length;
            byte[] encName2 = Encoding.UTF8.GetBytes(_name2);
            _usSizeName2 = (ushort) encName2.Length;
            byte[] encName3 = Encoding.UTF8.GetBytes(_name3);
            _usSizeName3 = (ushort) encName3.Length;
            byte[] encName4 = Encoding.UTF8.GetBytes(_name4);
            _usSizeName4 = (ushort) encName4.Length;

            bw.Write(_puid1);
            bw.Write(_puid2);
            bw.Write(_puid3);
            bw.Write(_puid4);
            bw.Write(_usSizeName1);
            bw.Write(encName1);
            bw.Write(_usSizeName2);
            bw.Write(encName2);
            bw.Write(_usSizeName3);
            bw.Write(encName3);
            bw.Write(_usSizeName4);
            bw.Write(encName4);
            bw.Write(_usStatCount);

            for(ushort i=0; i < _usStatCount; i++)
            {
                _stats[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_puid1=0x"+      _puid1.ToString("x")+
                "\n_puid2=0x"+      _puid2.ToString("x")+
                "\n_puid3=0x"+      _puid3.ToString("x")+
                "\n_puid4=0x"+      _puid4.ToString("x")+
                "\n_usSizeName1="+  _usSizeName1+
                "\n_name1="+        _name1+
                "\n_usSizeName2="+  _usSizeName2+
                "\n_name2="+        _name2+
                "\n_usSizeName3="+  _usSizeName3+
                "\n_name3="+        _name3+
                "\n_usSizeName4="+  _usSizeName4+
                "\n_name4="+        _name4+
                "\n_usStatCount="+  _usStatCount+
                "\n_stats: ");

            if(_stats != null)
            {
                for(ushort i=0; i < _usStatCount; i++)
                {
                    if(_stats[i] != null)
                    {
                        str.Append(" " + _stats[i].ToString());
                    }
                }
            }

            return str.ToString();
        }
    }

    public class ReqCompCreateLb
    {
        public uint     _uiTitleId      = 0;
        public uint     _uiTemplateId   = 0;

        public void ReadFrom(BinaryReader br)
        {
            _uiTitleId      = br.ReadUInt32();
            _uiTemplateId   = br.ReadUInt32();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_uiTitleId);
            bw.Write(_uiTemplateId);
        }

        public override string ToString()
        {
            return
                "\n_uiTitleId: 0x" + _uiTitleId.ToString("x")+
                "\n_uiTemplateId: "+ _uiTemplateId;
        }
    }

    public class RepCompCreateLb
    {
        public uint     _uiLbId     = 0;

        public void ReadFrom(BinaryReader br)
        {
            _uiLbId = br.ReadUInt32();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_uiLbId);
        }

        public override string ToString()
        {
            return
                "\n_uiLbId: 0x" + _uiLbId.ToString("x");
        }
    }

    public class ReqCompDeleteLb
    {
        public uint     _uiTitleId      = 0;
        public uint     _uiLbId         = 0;

        public void ReadFrom(BinaryReader br)
        {
            _uiTitleId      = br.ReadUInt32();
            _uiLbId         = br.ReadUInt32();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_uiTitleId);
            bw.Write(_uiLbId);
        }

        public override string ToString()
        {
            return
                "\n_uiTitleId: 0x" + _uiTitleId.ToString("x")+
                "\n_uiLbId: "+ _uiLbId;
        }
    }

    public class ReqFindRating
    {
        public uint     _uiTitleId      = 0;
        public uint     _uiLbId         = 0;
        public long     _lRating        = 0;

        public void ReadFrom(BinaryReader br)
        {
            _uiTitleId  = br.ReadUInt32();
            _uiLbId     = br.ReadUInt32();
            _lRating    = br.ReadInt64();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_uiTitleId);
            bw.Write(_uiLbId);
            bw.Write(_lRating);
        }

        public override string ToString()
        {
            return
                "\n_uiTitleId: 0x" + _uiTitleId.ToString("x")+
                "\n_uiLbId: " + _uiLbId+
                "\n_lRating: " + _lRating;
        }
    }

    public class RepFindRating
    {
        public ulong    _ulPuid     = 0;
        public uint     _uiRank     = 0;
        public long     _lRating    = 0;

        public void ReadFrom(BinaryReader br)
        {
            _ulPuid = br.ReadUInt64();
            _uiRank = br.ReadUInt32();
            _lRating = br.ReadInt64();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_ulPuid);
            bw.Write(_uiRank);
            bw.Write(_lRating);
        }

        public override string ToString()
        {
            return
                "\n_ulPuid: 0x"+_ulPuid.ToString("x")+
                "\n_uiRank: "+_uiRank+
                "\n_lRating: "+_lRating;
        }
    }

    public class ReqCertReset
    {
        public ulong    _ulPuid     = 0;

        public void ReadFrom(BinaryReader br)
        {
            _ulPuid = br.ReadUInt64();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_ulPuid);
        }

        public override string ToString()
        {
            return
                "\n_ulPuid: 0x"+_ulPuid.ToString("x");
        }
    }

    public class ReqCertVerify
    {
        public ulong    _ulPuid     = 0;

        public void ReadFrom(BinaryReader br)
        {
            _ulPuid = br.ReadUInt64();
        }

        public void WriteTo(BinaryWriter bw)
        {
            bw.Write(_ulPuid);
        }

        public override string ToString()
        {
            return
                "\n_ulPuid: 0x"+_ulPuid.ToString("x");
        }
    }

    public class RepCertVerify
    {
        public ushort               _usEntryCount = 0;
        public MsgCertVerifyEntry[] _entries = null;

        public void ReadFrom(BinaryReader br)
        {
            _usEntryCount = br.ReadUInt16();
            _entries = new MsgCertVerifyEntry[_usEntryCount];
            for(int i=0; i < _entries.Length; i++)
            {
                _entries[i] = new MsgCertVerifyEntry();
                _entries[i].ReadFrom(br);
            }
        }

        public void WriteTo(BinaryWriter bw)
        {
            _usEntryCount = (ushort) _entries.Length;
            bw.Write(_usEntryCount);
            for(int i=0; i < _entries.Length; i++)
            {
                _entries[i].WriteTo(bw);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\n_usEntryCount:"+_usEntryCount+
                "\n_entries:");

            for(int i=0; i < _entries.Length; i++)
            {
                str.Append((_entries[i] != null ? _entries[i].ToString() : "(null)"));
            }

            return str.ToString();
        }
    }

    public class MsgCertVerifyEntry
    {
        public byte     _bLevel;
        public ushort   _usSizeDescription = 0;
        public string   _description;

        public void ReadFrom(BinaryReader br)
        {
            _bLevel = br.ReadByte();
            _usSizeDescription  = br.ReadUInt16();
            _description = Encoding.UTF8.GetString(br.ReadBytes((int)_usSizeDescription));
        }

        public void WriteTo(BinaryWriter bw)
        {
            byte[] binDescription = Encoding.UTF8.GetBytes(_description);
            _usSizeDescription = (ushort) binDescription.Length;

            bw.Write(_bLevel);
            bw.Write(_usSizeDescription);
            bw.Write(binDescription);
        }
    }
    #endregion

    #region Stats/Leaderboard V2 (Xenon) Protocol

    /// <summary>
    /// StatsColumn
    /// </summary>
    /// <param name="ColumnId">Stats column id (usually ordinal)</param>
    /// <param name="Type">Stats column datatype</param>
    /// <param name="Data">Stat data value</param>
    /// <remarks>
    /// Data object for holding the contents of a stat column.
    /// </remarks>
    public class StatsColumn : WireData
    {
        public ushort ColumnId;
        public byte Type = 0;
        protected object _data = null;

        public StatsColumn()
        {
        }

        public StatsColumn(ushort ColumnId, byte Type, object Data)
        {
            this.ColumnId = ColumnId;
            this.Type     = Type;
            this._data    = Data;
        }

        public object Data
        {
            get { return _data; }
            set { _data = value; }
        }

        /// <summary>
        /// ReadStream
        /// </summary>
        /// <param name="binaryReader">BinaryReader object that has the input stream</param>
        /// <returns>WireData object</returns>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            ColumnId = binaryReader.ReadUInt16();
            Type = binaryReader.ReadByte();

            switch(Type)
            {
                case StatParam.Null:
                case StatParam.Int8:
                    _data = (object) binaryReader.ReadByte();
                    break;
                case StatParam.Int16:
                    _data = (object) binaryReader.ReadInt16();
                    break;
                case StatParam.Int32:
                    _data = (object) binaryReader.ReadInt32();
                    break;
                case StatParam.Int64:
                    _data = (object) binaryReader.ReadInt64();
                    break;
                case StatParam.Float:
                    _data = (object) binaryReader.ReadDouble();
                    break;
                case StatParam.Utf8string:
                {
                    ushort strsize = binaryReader.ReadUInt16();

                    if(strsize > ProtocolConstant.MaxUtf8StringParamSize)
                    {
                        throw new Exception(
                            "Utf8String parameter size greater than allowed max (" +
                            ProtocolConstant.MaxUtf8StringParamSize + ")");
                    }

                    _data = (object) Encoding.UTF8.GetString(binaryReader.ReadBytes(strsize));
                    break;
                }
                case StatParam.Puid:
                    _data = (object) binaryReader.ReadUInt64();
                    break;
                default:
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST,
                                           XEvent.Id.COMMON_CODE_53,
                                           "Unexpected type: " + Type.ToString());
            }

            return this;
        }

        /// <summary>
        /// WriteStream
        /// </summary>
        /// <param name="binaryWriter">BinaryWriter object that has the output stream</param>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(ColumnId);
            binaryWriter.Write(Type);

            switch(Type)
            {
                case StatParam.Null:
                    binaryWriter.Write((Byte) 0);
                    break;
                case StatParam.Int8:
                    binaryWriter.Write((Byte) _data);
                    break;
                case StatParam.Int16:
                    binaryWriter.Write((Int16) _data);
                    break;
                case StatParam.Int32:
                    binaryWriter.Write((Int32) _data);
                    break;
                case StatParam.Int64:
                    binaryWriter.Write((Int64) _data);
                    break;
                case StatParam.Float:
                    binaryWriter.Write((Double) _data);
                    break;
                case StatParam.Utf8string:
                {
                    byte[] encstring = Encoding.UTF8.GetBytes((string) _data);
                    binaryWriter.Write((UInt16) encstring.Length);
                    binaryWriter.Write(encstring);
                    break;
                }
                case StatParam.Puid:
                    binaryWriter.Write((UInt64) _data);
                    break;
                default:
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST,
                                           XEvent.Id.COMMON_CODE_54,
                                           "Unexpected type: " + Type.ToString());
            }
        }
    }

    /// <summary>
    /// </summary>
    /// <param name="Puid">User PUID</param>
    /// <param name="Rating">User rating</param>
    /// <param name="GamerTagLength">Length of gamer tag string</param>
    /// <param name="GamerTag">Gamer tag string</param>
    /// <param name="ColumnCount">Count of columns</param>
    /// <param name="Columns">Stats columns collection</param>
    /// <remarks>
    /// Data object for a stats result row
    /// </remarks>
    public class StatsRow : WireData
    {
        public ulong Puid   = 0;
        public uint  Rank   = 0;
        public ulong Rating = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_OP_PARAM_DATA)]
        public uint GamerTagLength = 0;

        [WireInfo(SizeParam="GamerTagLength")]
        public string GamerTag = null;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_COL_COUNT)]
        public uint ColumnCount = 0;

        [WireInfo(SizeParam="ColumnCount")]
        public StatsColumn[] Columns = null;

        public StatsRow()
        {
        }

        /// <summary>
        /// StatsRow constructor
        /// </summary>
        /// <param name="puid">User ID for row</param>
        /// <param name="rank">Rank of row</param>
        /// <param name="rating">Rating of row</param>
        /// <param name="gamerTag">GamerTag for row</param>
        /// <param name="columns">Count of columns of data in row</param>
        /// <remarks>
        /// Constructor that sets values for row and allocates an array for column data
        /// </remarks>
        public StatsRow(ulong puid, uint rank, ulong rating, string gamerTag, uint columns)
        {
            Puid        = puid;
            Rank        = rank;
            Rating      = rating;
            GamerTag    = gamerTag;
            ColumnCount = columns;
            Columns     = new StatsColumn[columns];
        }
    }

    /// <summary>
    /// StatsResultSet
    /// </summary>
    /// <param name="ViewId">View id (leaderboard ID)</param>
    /// <param name="RowCount">Stat row count</param>
    /// <param name="Rows">Stat rows collection</param>
    /// <remarks>
    /// Data object for result set of stat query
    /// </remarks
    public class StatsResultSet : WireData
    {
        public ulong ViewId;
        public uint ViewSize = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ROW_COUNT)]
        public uint RowCount = 0;

        [WireInfo(SizeParam="RowCount")]
        public StatsRow[] Rows = null;
    }

    /// <summary>
    /// StatsSpec
    /// </summary>
    /// <param name="ViewId">View id (leaderboard id)</param>
    /// <param name="ColumnCount">Count of column id's</param>
    /// <param name="ColumnIds">Collection of column id's to query</param>
    /// <remarks>
    /// Data object representing a stats query
    /// </remarks>
    public class StatsSpec : WireData
    {
        public uint ViewId = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_COL_COUNT)]
        public uint ColumnCount = 0;

        [WireInfo(SizeParam="ColumnCount")]
        public ushort[] ColumnIds = null;
    }

    /// <summary>
    /// StatsOperatorParameter
    /// </summary>
    /// <param name="Type">Paramter data type (StatParamType)</param>
    /// <param name="Data">Parameter data</param>
    /// <remarks>
    /// Data object for a stats operator parameter
    /// </remarks>
    public class StatsOperatorParameter : WireData
    {
        public byte Type = 0;
        protected object _data = null;

        public StatsOperatorParameter()
        {
        }

        public StatsOperatorParameter(byte Type, object Data)
        {
            this.Type  = Type;
            this._data = Data;
        }

        public object Data
        {
            get { return _data; }
            set { _data = value; }
        }

        /// <summary>
        /// ReadStream
        /// </summary>
        /// <param name="binaryReader">BinaryReader object that has the input stream</param>
        /// <returns>WireData object</returns>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            Type = binaryReader.ReadByte();

            switch(Type)
            {
                case StatParam.Null:
                    // Eat a byte.  It's unused but the console marshaller
                    // requires something to be written.
                    binaryReader.ReadByte();
                    break;
                case StatParam.Int8:
                    _data = (object) binaryReader.ReadByte();
                    break;
                case StatParam.Int16:
                    _data = (object) binaryReader.ReadInt16();
                    break;
                case StatParam.Int32:
                    _data = (object) binaryReader.ReadInt32();
                    break;
                case StatParam.Int64:
                    _data = (object) binaryReader.ReadInt64();
                    break;
                case StatParam.Float:
                    _data = (object) binaryReader.ReadDouble();
                    break;
                case StatParam.Utf8string:
                {
                    ushort strsize = binaryReader.ReadUInt16();

                    if(strsize > ProtocolConstant.MaxUtf8StringParamSize)
                    {
                        throw new Exception(
                            "Utf8String parameter size greater than allowed max (" +
                            ProtocolConstant.MaxUtf8StringParamSize + ")");
                    }

                    _data = (object) Encoding.UTF8.GetString(binaryReader.ReadBytes(strsize));
                    break;
                }
                case StatParam.Puid:
                    _data = (object) binaryReader.ReadUInt64();
                    break;
                default:
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST,
                                           XEvent.Id.COMMON_CODE_55,
                                           "Unexpected _datatype: " + Type.ToString());
            }

            return this;
        }

        /// <summary>
        /// WriteStream
        /// </summary>
        /// <param name="binaryWriter">BinaryWriter object that has the output stream</param>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(Type);

            switch(Type)
            {
                case StatParam.Null:
                    // Write a byte.  It's unused but the console unmarshaller
                    // requires something to be present.
                    binaryWriter.Write((Byte) 0);
                    break;
                case StatParam.Int8:
                    binaryWriter.Write((Byte) _data);
                    break;
                case StatParam.Int16:
                    binaryWriter.Write((Int16) _data);
                    break;
                case StatParam.Int32:
                    binaryWriter.Write((Int32) _data);
                    break;
                case StatParam.Int64:
                    binaryWriter.Write((Int64) _data);
                    break;
                case StatParam.Float:
                    binaryWriter.Write((Double) _data);
                    break;
                case StatParam.Utf8string:
                {
                    byte[] encstring = Encoding.UTF8.GetBytes((string) _data);
                    binaryWriter.Write((UInt16) encstring.Length);
                    binaryWriter.Write(encstring);
                    break;
                }
                case StatParam.Puid:
                    binaryWriter.Write((UInt64) _data);
                    break;
                default:
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST,
                                           XEvent.Id.COMMON_CODE_56,
                                           "Unexpected _datatype: " + Type.ToString());
            }
        }

        public override string ToString(int indent)
        {
            StringBuilder bldr = new StringBuilder();

            bldr.Append("\n" + "".PadLeft(indent));
            bldr.Append("Type=" + Type + "\n");
            bldr.Append("".PadLeft(indent));
            bldr.Append("_data=");

            switch(Type)
            {
                case StatParam.Null:
                    bldr.Append("NULL");
                    break;
                case StatParam.Int8:
                    bldr.Append((Byte) _data);
                    break;
                case StatParam.Int16:
                    bldr.Append((Int16) _data);
                    break;
                case StatParam.Int32:
                    bldr.Append((Int32) _data);
                    break;
                case StatParam.Int64:
                    bldr.Append((Int64) _data);
                    break;
                case StatParam.Float:
                    bldr.Append((Double) _data);
                    break;
                case StatParam.Utf8string:
                {
                    byte[] encstring = Encoding.UTF8.GetBytes((string) _data);
                    bldr.Append((UInt16) encstring.Length);
                    bldr.Append(encstring);
                    break;
                }
                case StatParam.Puid:
                    bldr.Append((UInt64) _data);
                    break;
                default:
                    bldr.Append("UNKNOWN!");
                    break;
            }

            return bldr.ToString();
        }
    }

    /// <summary>
    /// StatsOperator
    /// </summary>
    /// <param name="OperatorId">Operator type</param>
    /// <param name="ParameterCount">Count of operator parameters</param>
    /// <param name="Parameters">Collection of parameters</param>
    /// <remarks>
    /// Data object for a stats operator
    /// </remarks>
    public class StatsOperator : WireData
    {
        public ushort OperatorId = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_OP_PARAMS)]
        public ushort ParameterCount = 0;

        [WireInfo(SizeParam="ParameterCount")]
        public StatsOperatorParameter[] Parameters = null;

        public StatsOperator()
        {
        }

        public StatsOperator(BinaryReader binaryReader)
        {
            base.ReadStream(binaryReader);
        }
    }

    /// <summary>
    /// StatsPostRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="OperatorCount">Count of operators</param>
    /// <param name="Operators">Collection of operators</param>
    /// <param name="TeamTickets">Collection of team tickets (optional)</param>
    /// <returns>StatsPostResponse</returns>
    /// <remarks>
    /// Batch of stat operator requests that generates StatsPostResponse.
    /// Operators dictate the functionality.
    /// Typical operators include REPLACE, ADD, MIN, MAX
    /// </remarks>
    public class StatsPostRequest : XRLObject2
    {
        public uint TitleId = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_OP_COUNT)]
        public ushort OperatorCount = 0;

        [WireInfo(SizeParam="OperatorCount")]
        public StatsOperator[] Operators = null;

        public TeamTickets TeamTickets = null;

        public override string Xrl
        {
            get { return "/xstats/xstatpostxe.ashx"; }
        }

        /// <summary>
        /// ReadStream
        /// </summary>
        /// <param name="binaryReader">BinaryReader object that has the input stream</param>
        /// <returns>WireData object</returns>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            TitleId       = binaryReader.ReadUInt32();
            OperatorCount = binaryReader.ReadUInt16();

            if (OperatorCount > XOn.XONLINE_MAX_STATS_OP_COUNT)
            {
                throw new XRLException(HResult.XONLINE_E_STAT_TOO_MANY_PROCEDURES, XEvent.Id.COMMON_HACK_40,
                    "Operators exceed max allowed (" + OperatorCount + ")");
            }
            ArrayList operators = new ArrayList();
            for (ushort i = 0; i < OperatorCount; i++)
            {
                operators.Add(new StatsOperator(binaryReader));
            }
            Operators = new StatsOperator[OperatorCount];
            operators.CopyTo(Operators);

            // Check to see if there are any team tickets
            try
            {
                
                TeamTickets = new TeamTickets(binaryReader);
            }
            catch (PeekCharEndOfStreamException)
            {
                //We are not using peek char anymore to detetect end of stream.
            }

            return this;
        }

        /// <summary>
        /// WriteStream
        /// </summary>
        /// <param name="binaryWriter">BinaryWriter object that has the output stream</param>
        /// <remarks>
        /// Overrride of default WireData implementation.
        /// </remarks>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(TitleId);

            if (OperatorCount == 0 && Operators.Length > 0)
            {
                OperatorCount = (ushort) Operators.Length;
            }

            binaryWriter.Write(OperatorCount);

            foreach (StatsOperator op in Operators)
            {
                op.WriteStream(binaryWriter);
            }

            if (TeamTickets != null)
            {
                TeamTickets.WriteStream(binaryWriter);
            }
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(
                "\nTitleId=" + TitleId +
                "\nOperatorCount=" + OperatorCount +
                "\nOperators: ");

            if (Operators != null)
            {
                foreach (StatsOperator op in Operators)
                {
                    str.Append(op.ToString());
                }
            }

            str.Append("\nTeamTickets: " + (TeamTickets != null ? TeamTickets.ToString() : "(null)"));

            return str.ToString();
        }
    }

    /// <summary>
    /// StatsPostResponse
    /// </summary>
    /// <returns>TitleId</returns>
    /// <remarks>
    /// Response for StatPostRequest.
    /// </remarks>
    public class StatsPostResponse : XRLObject2
    {
        public uint TitleId = 0;

        // TODO: Return array of operation return codes
    }

    /// <summary>
    /// StatsReadRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserCount">Count of users</param>
    /// <param name="Users">Collection of user id's</param>
    /// <param name="SpecCount">Count of query specs</param>
    /// <param name="Specs">Collection of query specs</param>
    /// <returns>StatsReadResponse</returns>
    /// <remarks>
    /// Query for users and specific view columns.
    /// Results are generated with one result set per query spec with
    /// each user having a record in the result set.
    /// </remarks>
    public class StatsReadRequest : XRLObject2
    {
        public uint TitleId;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_USER_COUNT)]
        public uint UserCount;

        [WireInfo(SizeParam="UserCount")]
        public ulong[] Users = null;

        // TODO: make the spec count NPDB configurable
        [WireInfo(Max=XOn.XONLINE_MAX_STATS_SPEC_COUNT)]
        public uint SpecCount;

        [WireInfo(SizeParam="SpecCount")]
        public StatsSpec[] Specs = null;

        public override string Xrl
        {
            get { return "/xstats/xstatread.ashx"; }
        }
    }

    /// <summary>
    /// StatsEnumByUserRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserId">User id for beginning of page</param>
    /// <param name="PageSize">Count of max rows to retrieve for enum</param>
    /// <param name="Spec">Query spec</param>
    /// <returns>StatsReadResponse</returns>
    /// <remarks>
    /// Enumerate list of users starting with specified user id and
    /// including up to the number of rows specified by page size
    /// </remarks>
    public class StatsEnumByUserRequest : XRLObject2
    {
        public uint  TitleId  = 0;
        public ulong UserId   = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_COUNT, Min=1)]
        public uint  PageSize = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_SPEC_COUNT)]
        public uint  SpecsLen = 0;
        public StatsSpec[] Specs = null;

        public override string Xrl
        {
            get { return "/xstats/xstatenumbyuser.ashx"; }
        }
    }

    /// <summary>
    /// StatsEnumByRankRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Rank">Rank value for beginning of page</param>
    /// <param name="PageSize">Count of max rows to retrieve for enum</param>
    /// <param name="Spec">Query spec</param>
    /// <returns>StatsReadResponse</returns>
    /// <remarks>
    /// Enumerate list of users starting with specified rank and
    /// including up to the number of rows specified by page size
    /// </remarks>
    public class StatsEnumByRankRequest : XRLObject2
    {
        public uint  TitleId  = 0;
        public ulong Rank     = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_COUNT, Min=1)]
        public uint  PageSize = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_SPEC_COUNT)]
        public uint  SpecsLen = 0;
        public StatsSpec[] Specs = null;

        public override string Xrl
        {
            get { return "/xstats/xstatenumbyrank.ashx"; }
        }
    }

    /// <summary>
    /// StatsEnumByRatingRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Rating">Rating for beginning of page</param>
    /// <param name="PageSize">Count of max rows to retrieve for enum</param>
    /// <param name="Spec">Query spec</param>
    /// <returns>StatsReadResponse</returns>
    /// <remarks>
    /// Enumerate list of users starting with specified rating and
    /// including up to the number of rows specified by page size
    /// </remarks>
    public class StatsEnumByRatingRequest : XRLObject2
    {
        public uint  TitleId  = 0;
        public ulong Rating   = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_COUNT, Min=1)]
        public uint  PageSize = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ENUM_SPEC_COUNT)]
        public uint SpecsLen = 0;
        public StatsSpec[] Specs = null;

        public override string Xrl
        {
            get { return "/xstats/xstatenumbyrating.ashx"; }
        }
    }

    /// <summary>
    /// StatsReadResponse
    /// </summary>
    /// <param name="ResultsCount">Count of result sets</param>
    /// <param name="Results">Collection of result sets</param>
    /// <remarks>
    /// Response to StatsReadRequest.
    /// Contains collection of result sets for the corresponding query specs.
    /// </remarks>
    public class StatsReadResponse : XRLObject2
    {
        [WireInfo (Max=XOn.XONLINE_MAX_STATS_SPEC_COUNT)]
        public uint ResultsCount = 0;

        [WireInfo(SizeParam="ResultsCount")]
        public StatsResultSet[] Results = null;
    }

    public class StatsEnumResponse : XRLObject2
    {
        public ushort StatsResultSetLen = 0;
        [WireInfo(SizeParam="StatsResultSetLen")]
        public StatsResultSet[] Results = null;
    }

    public class StatsEstimateRankRequestStruct:XRLObject2
    {
        public int   m_nLbId = 0;
        public ulong m_ulRating = 0;
    }
    
    public class StatsEstimateRankForRatingsRequest:XRLObject2
    {
        public int  m_nTitleId = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ESTIMATE_RATING_COUNT)]
        public uint m_uRatingRequestCount = 0;

        [WireInfo(SizeParam="m_uRatingRequestCount")]
        public StatsEstimateRankRequestStruct[] m_arrRatingStruct = null;

        public override string Xrl
        {
            get { return "/xstats/xstatestimaterankforratings.ashx"; }
        }
    }

    public class StatsEstimateRankForRatingsResponse:XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_MAX_STATS_ESTIMATE_RATING_COUNT)]
        public uint m_uRankForRatingReplyCount = 0;

        [WireInfo(SizeParam="m_uRankForRatingReplyCount")]
        public uint[] m_arruiRankForRating = null;
    }

    #endregion

    #region Achievements Protocol (Xenon)

    /// <summary>
    /// Achievement
    /// </summary>
    /// <param name="AchievementId">Achievement ID</param>
    /// <param name="Achieved">Achieved datetime</param>
    /// <param name="Flags">Flags</param>
    /// <remarks>
    /// Data object for an achievement
    /// </remarks>
    public class Achievement : WireData
    {
        public uint  AchievementId = 0;
        public DateTime Achieved   = XOn.MinDateTime;
        public uint  Sequence      = 0;
        public int   Flags         = 0;
        public byte  Type          = 0;
        public int   Cred          = 0;

        public uint  ImageId       = 0;

        public byte TitleLen       = 0;
        public string Title        = "";

        public byte DescriptionLen = 0;
        public string Description  = "";

        public byte HowToLen       = 0;
        public string HowTo        = "";

        public byte NextIdsLen     = 0;
        public uint[] NextIds      = null;

        public byte ReplaceIdsLen  = 0;
        public uint[] ReplaceIds      = null;


        public Achievement()
        {
        }

        /// <summary>
        /// Achievement
        /// </summary>
        /// <param name="achievementId">Achievement ID</param>
        /// <param name="achieved">Achieved datetime</param>
        /// <param name="flags">Flags</param>
        /// <remarks>
        /// Achievement constructor
        /// </remarks>
        public Achievement(uint achievementId, DateTime achieved, int flags)
        {
            this.AchievementId = achievementId;
            this.Achieved      = achieved;
            this.Flags         = flags;
        }

        public static int SetPlatformTypeInFlags(int existingFlags, int platformType)
        {
            uint newFlags = (uint)existingFlags & ~(XOn.XACHIEVEMENT_DETAILS_PLATFORM_MASK);
            uint avatarFlag = (uint)MapPlatformTypeFlags(platformType);
            newFlags |= (uint)avatarFlag & XOn.XACHIEVEMENT_DETAILS_PLATFORM_MASK;
            return (int)newFlags;
        }
        // Function added to map the XPL_* platform flags to the XAVATAR_DETAILS_* flags
        // which was needed when we added Windows Mobile and WebGames Platforms that can now earn avatar awards
        public static int MapPlatformTypeFlags(int platformType)
        {
            return (int)ProfileDefs.XOnPlatformToXProfilePlatform((uint)platformType) << XOn.XACHIEVEMENT_DETAILS_PLATFORM_SHIFT;
        }

        public static int GetPlatformTypeFromFlags(int flags)
        {
            uint platformFlags = (uint)flags & XOn.XACHIEVEMENT_DETAILS_PLATFORM_MASK;
            uint platform = (uint)platformFlags >> XOn.XACHIEVEMENT_DETAILS_PLATFORM_SHIFT;
            return (int)ProfileDefs.XProfilePlatformToXOnPlatform(platform);
        }
    }

    /// <summary>
    /// AchievementWriteRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <param name="AchievementCount">Count of achievements</param>
    /// <param name="Achievements">Collection of achievements</param>
    /// <returns>AchievementWriteResponse</returns>
    /// <remarks>
    /// Request to write a set of achievements to the database for a specific user + title.
    /// </remarks>
    public class SyncAchievementsRequest : XRLObject2
    {
        public uint  TitleId = 0;
        public ulong UserId  = 0;
        public DateTime Version = XOn.MinDateTime;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_ACHIEVEMENTS)]
        public ushort AchievementCount = 0;

        [WireInfo(SizeParam="AchievementCount")]
        public Achievement[] Achievements = null;

        public override string Xrl
        {
            get { return "/xstats/syncachievements.ashx"; }
        }
    }

    /// <summary>
    /// AchievementWriteResponse
    /// </summary>
    /// <returns>TitleId</returns>
    /// <remarks>
    /// Response to a AchievementWriteRequest.
    /// </remarks>
    public class SyncAchievementsResponse : XRLObject2
    {
        public DateTime Version = XOn.MinDateTime;
        public ushort TotalAchievements = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_ACHIEVEMENTS)]
        public ushort  AchievementCount = 0;

        [WireInfo(SizeParam="AchievementCount")]
        public Achievement[] Achievements = null;
    }

    /// <summary>
    /// AchievementEnumRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <returns>AchievementEmumResponse</returns>
    /// <remarks>
    /// Request to read all achievements for a specific user
    /// </remarks>
    public class AchievementEnumRequest : XRLObject2
    {
        public uint  TitleId = 0;
        public ulong Puid    = 0;
        public ulong ForPuid = 0;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;
        public ushort MaxAchievements = XOn.XONLINE_MAX_ACHIEVEMENTS;


        public override string Xrl
        {
            get { return "/xstats/xachievementenum.ashx"; }
        }
    }

    /// <summary>
    /// AchievementEnumResponse
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <param name="AchievementsCount">Count of achievements</param>
    /// <param name="Achievements">Collection of achievement descriptions</param>
    /// <remarks>
    /// Response to AchievementEnumRequest.
    /// </remarks>
    public class AchievementEnumResponse : XRLObject2
    {
        public ushort AchievementsCount = 0;

        [WireInfo(SizeParam="AchievementsCount")]
        public Achievement[] Achievements = null;
    }

    /// <summary>
    /// AchievementClearRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <returns>AchievementClearResponse</returns>
    /// <remarks>
    /// Request to clear all achievements for a specific user
    /// for the specified title id
    /// </remarks>
    public class AchievementClearRequest : XRLObject2
    {
        public uint  TitleId = 0;
        public ulong Puid    = 0;

        public override string Xrl
        {
            get { return "/xstats/xachievementclear.ashx"; }
        }
    }

    /// <summary>
    /// AchievementClearResponse
    /// </summary>
    /// <returns>TitleId</returns>
    /// <returns>Puid</returns>
    /// <remarks>
    /// Response to a AchievementWriteRequest.
    /// </remarks>
    public class AchievementClearResponse : XRLObject2
    {
        public uint  TitleId = 0;
        public ulong Puid    = 0;
    }

    #endregion

    #region Avatar Assets Protocol (Xenon)

    /// <summary>
    /// AvatarAsset
    /// </summary>
    /// <param name="AvatarAssetOrdinal">Avatar Asset Ordinal</param>
    /// <param name="Awarded">Awarded datetime</param>
    /// <param name="Flags">Flags</param>
    /// <remarks>
    /// Data object for an avatar asset
    /// </remarks>
    public class AvatarAsset : WireData
    {
        public uint AvatarAssetOrdinal = 0;
        public DateTime Awarded = XOn.MinDateTime;
        public uint Sequence = 0;
        public int Flags = 0;

        // guid assigned to asset by XLAST
        [WireInfo(ArraySize = 16)]
        public byte[] AvatarAssetId;

        public uint ImageId = 0;

        public byte TitleLen = 0;
        public string Title = "";

        public byte DescriptionLen = 0;
        public string Description = "";

        public byte HowToLen = 0;
        public string HowTo = "";

        public byte BodyTypeMask = 0;
        public uint BodyComponent = 0;
        public uint SubCategory = 0;

        public AvatarAsset()
        {
        }

        /// <summary>
        /// AvatarAsset
        /// </summary>
        /// <param name="avatarAssetOrdinal">Avatar Asset Ordinal</param>
        /// <param name="avatarAssetBodyTypeMask">Avatar Asset Body Type mask</param>
        /// <param name="awarded">Awarded datetime</param>
        /// <param name="flags">Flags</param>
        /// <remarks>
        /// AvatarAsset constructor
        /// </remarks>
        public AvatarAsset(uint avatarAssetOrdinal, byte avatarAssetBodyTypeMask, DateTime awarded, int flags)
        {
            this.AvatarAssetOrdinal = avatarAssetOrdinal;
            this.BodyTypeMask = avatarAssetBodyTypeMask;
            this.Awarded = awarded;
            this.Flags = flags;
        }

        public static int SetPlatformTypeInFlags(int existingFlags, int platformType)
        {
            uint newFlags = (uint)existingFlags & ~(XOn.XAVATAR_DETAILS_PLATFORM_MASK);
            uint avatarFlag = (uint)MapPlatformTypeFlags(platformType);
            newFlags |= (uint)avatarFlag & XOn.XAVATAR_DETAILS_PLATFORM_MASK;
            return (int)newFlags;
        }
        // Function added to map the XPL_* platform flags to the XAVATAR_DETAILS_* flags
        // which was needed when we added Windows Mobile and WebGames Platforms that can now earn avatar awards
        public static int MapPlatformTypeFlags(int platformType)
        {
            return (int)ProfileDefs.XOnPlatformToXProfilePlatform((uint)platformType) << XOn.XAVATAR_DETAILS_PLATFORM_SHIFT;
        }

        public static int GetPlatformTypeFromFlags(int flags)
        {
            uint platformFlags = (uint)flags & XOn.XAVATAR_DETAILS_PLATFORM_MASK;
            uint platform = (uint)platformFlags >> XOn.XAVATAR_DETAILS_PLATFORM_SHIFT;
            return (int)ProfileDefs.XProfilePlatformToXOnPlatform(platform);
        }
    }

    /// <summary>
    /// SyncAvatarAssetRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <param name="AvatarAssetCount">Count of avatar assets</param>
    /// <param name="AvatarAssets">Collection of avatar assets</param>
    /// <returns>SyncAvatarAssetResponse</returns>
    /// <remarks>
    /// Request to write a set of avatar assets to the database for a specific user + title.
    /// </remarks>
    public class SyncAvatarAssetRequest : XRLObject2
    {
        public uint TitleId = 0;
        public ulong UserId = 0;
        public DateTime Version = XOn.MinDateTime;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;

        [WireInfo(Max = XOn.XONLINE_MAX_AVATAR_ASSETS)]
        public ushort AvatarAssetCount = 0;

        [WireInfo(SizeParam = "AvatarAssetCount")]
        public AvatarAsset[] AvatarAssets = null;

        public override string Xrl
        {
            get { return "/xstats/syncavatarassets.ashx"; }
        }
    }

    /// <summary>
    /// SyncAvatarAssetResponse
    /// </summary>
    /// <returns>TitleId</returns>
    /// <remarks>
    /// Response to a SyncAvatarAssetRequest.
    /// </remarks>
    public class SyncAvatarAssetResponse : XRLObject2
    {
        public DateTime Version = XOn.MinDateTime;
        public uint MoreAvatarAssetPending = 0;

        [WireInfo(Max = XOn.XONLINE_MAX_AVATAR_ASSETS)]
        public ushort AvatarAssetCount = 0;

        [WireInfo(SizeParam = "AvatarAssetCount")]
        public AvatarAsset[] AvatarAssets = null;
    }

    /// <summary>
    /// AvatarAssetEnumRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="Puid">User PUID</param>
    /// <returns>AvatarAssetEnumResponse</returns>
    /// <remarks>
    /// Request to read all avatar assets for a specific user
    /// </remarks>
    public class AvatarAssetEnumRequest : XRLObject2
    {
        public uint TitleId = 0;
        public ulong Puid = 0;
        public ulong ForPuid = 0;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;
        public ushort MaxAssets = XOn.XONLINE_MAX_AVATAR_ASSETS;


        public override string Xrl
        {
            get { return "/xstats/xavatarassetenum.ashx"; }
        }
    }

    /// <summary>
    /// AvatarAssetEnumResponse
    /// </summary>
    /// <param name="AvatarAssetsCount">Count of avatar assets</param>
    /// <param name="AvatarAssets">Collection of avatar asset information</param>
    /// <remarks>
    /// Response to AvatarAssetEnumRequest.
    /// </remarks>
    public class AvatarAssetEnumResponse : XRLObject2
    {
        public ushort AvatarAssetsCount = 0;

        [WireInfo(SizeParam = "AvatarAssetsCount")]
        public AvatarAsset[] AvatarAssets = null;
    }

    /// <summary>
    /// ValidateAvatarManifestRequest
    /// </summary>
    /// <param name="UserId">User PUID</param>
    /// <param name="ValidationFlags">Types of validation requested by client. 0 means default.</param>
    /// <returns>ValidateAvatarManifestResponse</returns>
    /// <remarks>
    /// Request to read all avatar assets for a specific user
    /// </remarks>
    public class ValidateAvatarManifestRequest : XRLObject2
    {
        public ulong UserId = 0;

        // flags that can be set with ValidationFlags
        public const int XAVATAR_VALIDATE_AVATAR_AWARDS = 0x00000001;

        public uint ValidationFlags = 0;

        [WireInfo(Max = XOn.XONLINE_MAX_SETTING_VALUE_BYTES)]
        public ushort AvatarManifestLen = 0;

        [WireInfo(SizeParam = "AvatarManifestLen")]
        public byte[] AvatarManifest = null;

        public override string Xrl
        {
            get { return "/xstats/validateavatarmanifest.ashx"; }
        }
    }

    /// <summary>
    /// ValidateAvatarManifestResponse
    /// </summary>
    /// <param name="ValidationResult">Zero for failure, non-zero for success.</param>
    /// <remarks>
    /// Response to ValidateAvatarManifestRequest.
    /// </remarks>
    public class ValidateAvatarManifestResponse : XRLObject2
    {
        public byte ValidationResult = 0;
    }

    #endregion

    public class ProfileDefs
    {
        public const uint XPROFILE_PERMISSIONS                          = 0x10040000;
        public const uint XPROFILE_GAMER_TYPE                           = 0x10040001;
        public const uint XPROFILE_GAMER_YAXIS_INVERSION                = 0x10040002;
        public const uint XPROFILE_OPTION_CONTROLLER_VIBRATION          = 0x10040003;
        public const uint XPROFILE_TITLE_SPECIFIC1                      = 0x63E83FFF;
        public const uint XPROFILE_TITLE_SPECIFIC2                      = 0x63E83FFE;
        public const uint XPROFILE_TITLE_SPECIFIC3                      = 0x63E83FFD;
        public const uint XPROFILE_GAMERCARD_ZONE                       = 0x10040004;
        public const uint XPROFILE_GAMERCARD_REGION                     = 0x10040005;
        public const uint XPROFILE_GAMERCARD_CRED                       = 0x10040006;
        public const uint XPROFILE_GAMER_PRESENCE_USER_STATE            = 0x10040007;
        public const uint XPROFILE_GAMERCARD_HAS_VISION                 = 0x10040008;
        public const uint XPROFILE_GAMERCARD_REP                        = 0x5004000B;
        public const uint XPROFILE_OPTION_VOICE_MUTED                   = 0x1004000C;
        public const uint XPROFILE_OPTION_VOICE_THRU_SPEAKERS           = 0x1004000D;
        public const uint XPROFILE_OPTION_VOICE_VOLUME                  = 0x1004000E;
        public const uint XPROFILE_GAMERCARD_PICTURE_KEY                = 0x4064000F;
        public const uint XPROFILE_GAMERCARD_PERSONAL_PICTURE           = 0x40640010;
        public const uint XPROFILE_GAMERCARD_MOTTO                      = 0x402C0011;
        public const uint XPROFILE_GAMERCARD_TITLES_PLAYED              = 0x10040012;
        public const uint XPROFILE_GAMERCARD_ACHIEVEMENTS_EARNED        = 0x10040013;
        public const uint XPROFILE_GAMER_DIFFICULTY                     = 0x10040015;
        public const uint XPROFILE_GAMER_CONTROL_SENSITIVITY            = 0x10040018;
        public const uint XPROFILE_GAMER_PREFERRED_COLOR_FIRST          = 0x1004001d;
        public const uint XPROFILE_GAMER_PREFERRED_COLOR_SECOND         = 0x1004001e;
        public const uint XPROFILE_GAMER_ACTION_AUTO_AIM                = 0x10040022;
        public const uint XPROFILE_GAMER_ACTION_AUTO_CENTER             = 0x10040023;
        public const uint XPROFILE_GAMER_ACTION_MOVEMENT_CONTROL        = 0x10040024;
        public const uint XPROFILE_GAMER_RACE_TRANSMISSION              = 0x10040026;
        public const uint XPROFILE_GAMER_RACE_CAMERA_LOCATION           = 0x10040027;
        public const uint XPROFILE_GAMER_RACE_BRAKE_CONTROL             = 0x10040028;
        public const uint XPROFILE_GAMER_RACE_ACCELERATOR_CONTROL       = 0x10040029;
        public const uint XPROFILE_GAMERCARD_TITLE_CRED_EARNED          = 0x10040038;
        public const uint XPROFILE_GAMERCARD_TITLE_ACHIEVEMENTS_EARNED  = 0x10040039;
        public const uint XPROFILE_GAMER_TIER                           = 0x1004003A;
        public const uint XPROFILE_MESSENGER_SIGNUP_STATE               = 0x1004003B;
        public const uint XPROFILE_MESSENGER_AUTO_SIGNIN                = 0x1004003C;
        public const uint XPROFILE_SAVE_WINDOWS_LIVE_PASSWORD           = 0x1004003D;
        public const uint XPROFILE_FRIENDSAPP_SHOW_BUDDIES              = 0x1004003E;
        public const uint XPROFILE_GAMERCARD_SERVICE_TYPE_FLAGS         = 0x1004003F;
        public const uint XPROFILE_GAMERCARD_USER_NAME                  = 0x41040040;
        public const uint XPROFILE_GAMERCARD_USER_LOCATION              = 0x40520041;
        public const uint XPROFILE_GAMERCARD_USER_URL                   = 0x41900042;
        public const uint XPROFILE_GAMERCARD_USER_BIO                   = 0x43E80043;
        public const uint XPROFILE_GAMERCARD_AVATAR_INFO_1              = 0x63E80044;
        public const uint XPROFILE_GAMERCARD_AVATAR_INFO_2              = 0x63E80045;
        public const uint XPROFILE_GAMERCARD_PARTY_INFO                 = 0x61000046;
        public const uint XPROFILE_TENURE_LEVEL                         = 0x10040047;
        public const uint XPROFILE_TENURE_MILESTONE                     = 0x10040048;
        public const uint XPROFILE_TENURE_NEXT_MILESTONE_DATE           = 0x70080049; // client-only setting 
        public const uint XPROFILE_SUBSCRIPTION_TYPE_LENGTH_IN_MONTHS   = 0x1004004B; // client-only setting
        public const uint XPROFILE_SUBSCRIPTION_PAYMENT_TYPE            = 0x1004004C; // client-only setting
        public const uint XPROFILE_VIDEO_METADATA                       = 0x6020004A;
        public const uint XPROFILE_JUMP_IN_LIST                         = 0x63E80051;

        // Web-only settings
        public const uint WEB_EMAIL_FORMAT                              = 0x10042000;
        public const uint WEB_FLAGS                                     = 0x10042001;
        public const uint WEB_SPAM                                      = 0x10042002;
        public const uint WEB_FAVORITE_GENRE                            = 0x10042003;
        public const uint WEB_FAVORITE_GAME                             = 0x10042004;
        public const uint WEB_FAVORITE_GAME1                            = 0x10042005;
        public const uint WEB_FAVORITE_GAME2                            = 0x10042006;
        public const uint WEB_FAVORITE_GAME3                            = 0x10042007;
        public const uint WEB_FAVORITE_GAME4                            = 0x10042008;
        public const uint WEB_FAVORITE_GAME5                            = 0x10042009;
        public const uint WEB_PLATFORMS_OWNED                           = 0x1004200a;
        public const uint WEB_CONNECTION_SPEED                          = 0x1004200b;
        public const uint WEB_FLASH                                     = 0x1004200c;
        public const uint WEB_VIDEO_PREFERENCE                          = 0x1004200d;

        // Argo/Crux settings
        public const uint XPROFILE_CRUX_MEDIA_PICTURE                   = 0x406403E8;
        public const uint XPROFILE_CRUX_MEDIA_STYLE1                    = 0x100403EA;
        public const uint XPROFILE_CRUX_MEDIA_STYLE2                    = 0x100403EB;
        public const uint XPROFILE_CRUX_MEDIA_STYLE3                    = 0x100403EC;
        public const uint XPROFILE_CRUX_TOP_ALBUM1                      = 0x100403ED;
        public const uint XPROFILE_CRUX_TOP_ALBUM2                      = 0x100403EE;
        public const uint XPROFILE_CRUX_TOP_ALBUM3                      = 0x100403EF;
        public const uint XPROFILE_CRUX_TOP_ALBUM4                      = 0x100403F0;
        public const uint XPROFILE_CRUX_TOP_ALBUM5                      = 0x100403F1;
        public const uint XPROFILE_CRUX_OFFLINE_ID                      = 0x603403F2;
        public const uint XPROFILE_CRUX_BKGD_IMAGE                      = 0x100403F3;
        public const uint XPROFILE_CRUX_LAST_CHANGE_TIME                = 0x700803F4;
        public const uint XPROFILE_CRUX_TOP_MUSIC                       = 0x60A803F5;
        public const uint XPROFILE_CRUX_MEDIA_MOTTO                     = 0x410003F6;
        public const uint XPROFILE_CRUX_TOP_MEDIAID1                    = 0x601003F7;
        public const uint XPROFILE_CRUX_TOP_MEDIAID2                    = 0x601003F8;
        public const uint XPROFILE_CRUX_TOP_MEDIAID3                    = 0x601003F9;
        public const uint XPROFILE_CRUX_BIO                             = 0x43E803FA;
        public const uint XPROFILE_CRUX_BG_SMALL_PUBLIC                 = 0x406403FD;
        public const uint XPROFILE_CRUX_BG_LARGE_PUBLIC                 = 0x406403FE;

        // Bit defines for XPROFILE_GAMER_TYPE
        public const uint XPROFILE_GAMER_TYPE_TEAM                      = 0x00000001;
        public const uint XPROFILE_GAMER_TYPE_CHEATER                   = 0x00000002;
        public const uint XPROFILE_GAMER_TYPE_NXE_TEAM                  = 0x00000004;

        // Service Types
        // (service type flag) = 0x1 << (service type id)
        // service type ids are found in t_service_types
        // 1 = Xbox Live
        // 2 = Zune
        public const uint XPROFILE_SERVICE_TYPE_FLAG_XBOX = 0x2;
        public const uint XPROFILE_SERVICE_TYPE_FLAG_ZUNE = 0x4;


        // Platform conversion stuff
        public const uint XPROFILE_PLATFORM_TYPE_360 = 1;
        public const uint XPROFILE_PLATFORM_TYPE_PC = 2;
        public const uint XPROFILE_PLATFORM_TYPE_MOBILE = 3;
        public const uint XPROFILE_PLATFORM_TYPE_WEB_GAMES = 4;

        public static uint XOnPlatformToXProfilePlatform(uint xop)
        {
            switch (xop)
            {
                case XOn.XPLT_XBOX360:
                    return XPROFILE_PLATFORM_TYPE_360;
                case XOn.XPLT_PC:
                    return XPROFILE_PLATFORM_TYPE_PC;
                case XOn.XPLT_MOBILE:
                    return XPROFILE_PLATFORM_TYPE_MOBILE;
                case XOn.XPLT_WEB_GAMES:
                    return XPROFILE_PLATFORM_TYPE_WEB_GAMES;
                default:
                    return 0;
            }
        }

        public static uint XProfilePlatformToXOnPlatform(uint xpp)
        {
            switch (xpp)
            {
                case XPROFILE_PLATFORM_TYPE_360:
                    return XOn.XPLT_XBOX360;
                case XPROFILE_PLATFORM_TYPE_PC:
                    return XOn.XPLT_PC;
                case XPROFILE_PLATFORM_TYPE_MOBILE:
                    return XOn.XPLT_MOBILE;
                case XPROFILE_PLATFORM_TYPE_WEB_GAMES:
                    return XOn.XPLT_WEB_GAMES;
                default:
                    return 0;
            }
        }
        

        // cache stuff
        public static byte[] BuildCacheKey(uint settingId, uint titleId, ulong userId)
        {
            MemoryStream ms = new MemoryStream();
            BinaryWriter br = new BinaryWriter(ms);
            br.Write(ProfileDefs.CachePrefix);
            br.Write(titleId);
            br.Write(settingId);
            br.Write(userId);
            return ms.ToArray();
        }
        
        public static byte[] CachePrefix
        {
            get
            {
                return _CachePrefix;
            }
        }
        public static byte[] CacheNoValue
        {
            get 
            {
                return _CacheNoValue;
            }
        }

        private static byte[] _CachePrefix;
        private static byte[] _CacheNoValue;

        static ProfileDefs()
        {
            _CachePrefix = new byte[] {(byte)'P', (byte)'r', (byte)'o', (byte)'f', (byte)'i', (byte)'l', (byte)'e'};
            _CacheNoValue = new byte[] {(byte)'N', (byte)'o', (byte)' ', (byte)'V', (byte)'a', (byte)'l', (byte)'u', (byte)'e'};
        }
    }

    #region Gamer Profile Protocol (Xenon)

    /// <summary>
    /// UserSetting
    /// </summary>
    /// <remarks>
    /// Describes a single setting.  Used in both setting and getting values.
    /// </remarks>
    public class UserSetting : WireData
    {
        public UserSetting() {}
        public UserSetting(ulong userId, uint settingId)
        {
            UserId = userId;
            SettingId = settingId;
        }
        public UserSetting(ulong userId, uint source, uint settingId, byte[] value)
        {
            UserId = userId;
            SettingId = settingId;
            Source = source;
            Value = value;
        }

        public uint Source = XOn.XSOURCE_NO_VALUE;
        public ulong UserId = 0;
        public uint SettingId = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_VALUE_BYTES)]
        public ushort ValueLen = 0;

        [WireInfo(SizeParam="ValueLen")]
        public byte[] Value = null;
    }

    /// <summary>
    /// ReadSettingsRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserId">User ID</param>
    /// <param name="ForUserIdsLen">Count of user id's</param>
    /// <param name="ForUserIds">User ids to read</param>
    /// <param name="SettingsIdsLen">Count of settings</param>
    /// <param name="SettingsIds">Setting ids to read</param>
    /// <remarks>
    /// Retrieves a list of settings for a list of users
    /// </remarks>
    public class ReadSettingsRequest : XRLObject2
    {
        public uint TitleId;
        public ulong UserId;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_USERS)]
        public ushort ForUserIdsLen;
        [WireInfo(SizeParam="ForUserIdsLen")]
        public ulong[] ForUserIds;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort SettingIdsLen;
        [WireInfo(SizeParam="SettingIdsLen")]
        public uint[] SettingIds;

        public override string Xrl
        {
            get { return "/xstats/readsettings.ashx"; }
        }
     }

    /// <summary>
    /// ReadSettingsResponse
    /// </summary>
    /// <param name="SettingsLen">Count of settings</param>
    /// <param name="Settings">User settings collection</param>
    /// <remarks>
    /// Returned in response to ReadSettingsRequest
    /// </remarks>
    public class ReadSettingsResponse : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT * XOn.XONLINE_MAX_SETTING_USERS)]
        public ushort SettingsLen = 0;

        [WireInfo(SizeParam="SettingsLen")]
        public UserSetting[] Settings = null;
    }





    public class UserTitle : WireData
    {
        public UserTitle() {}
        public UserTitle(uint titleId, DateTime lastPlayed, uint sequence, uint creds, ushort achievements)
        {
            TitleId = titleId;
            LastPlayed = lastPlayed;
            Sequence = sequence;
            NumCreds = creds;
            NumAchievements = achievements;
        }


        public uint TitleId = 0;

        [WireInfo(Max=XOn.MAX_TITLE_NAME_LEN)]
        public ushort TitleNameLen = 0;

        [WireInfo(SizeParam="TitleNameLen")]
        public string TitleName = "";

        public DateTime LastPlayed = DateTime.MinValue;
        public uint NumCreds = 0;
        public ushort NumAchievements = 0;
        public ushort TotalAchievements = 0;
        public uint TotalCred = 0;
        public uint Sequence = 0;
        public byte HasExtendedData = 0;
        public byte TitleType = 0;
        public ushort PlatformFlags = 0;

        public void SetPlatformFlag(uint xplatformid, bool value)
        {
            uint xprofileid = ProfileDefs.XOnPlatformToXProfilePlatform(xplatformid);
            ushort mask = (ushort)(1 << (int)xprofileid);
            PlatformFlags &= (ushort)~mask;
            PlatformFlags |= (ushort)(value ? mask : 0);
        }

        public bool HasPlatformFlag(uint xplatformid)
        {
            uint xprofileid = ProfileDefs.XOnPlatformToXProfilePlatform(xplatformid);
            ushort mask = (ushort)(1 << (int)xprofileid);
            return (PlatformFlags & mask) != 0;
        }

        public bool ShouldAppearInUserHistory()
        {
            if (TotalAchievements > 0) return true;  // title has achievements, so it must be public.

            if (HasExtendedData == 0) return true;  // no extended data to base on.  can't do any further filtering.

            // for anything that's made it this far, filter out title type (system, demo, app).
            if (TitleType == XOn.TITLE_TYPE_SYSTEM) return false;
            if (TitleType == XOn.TITLE_TYPE_DEMO) return false;
            if (TitleType == XOn.TITLE_TYPE_APPLICATION) return false;

            // else
            return true;
        }
    }

    public class SyncTitlesRequest : XRLObject2
    {
        public SyncTitlesRequest() {}
        public SyncTitlesRequest(ulong userId, DateTime version)
        {
            UserId = userId;
            Version = version;
        }

        public ulong UserId = 0;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;

        public DateTime Version = DateTime.MinValue;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort TitlesLen = 0;

        [WireInfo(SizeParam="TitlesLen")]
        public UserTitle[] Titles = null;



        public override string Xrl
        {
            get { return "/xstats/synctitles.ashx"; }
        }
    }


    public class SyncTitlesResponse : XRLObject2
    {
        public DateTime Version = DateTime.MinValue;
        public ushort TotalTitles = 0;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort TitlesLen = 0;

        [WireInfo(SizeParam="TitlesLen")]
        public UserTitle[] Titles = null;
    }




    public class EnumTitlesRequest : XRLObject2
    {
        public EnumTitlesRequest() {}
        public EnumTitlesRequest(ulong userId, ulong forUserId, ushort startingIndex, ushort maxTitles)
        {
            UserId = userId;
            ForUserId = forUserId;
            StartingIndex = startingIndex;
            MaxTitles = maxTitles;
        }

        public ulong UserId;
        public ulong ForUserId;
        public ushort LocaleId;
        public ushort StartingIndex;
        public ushort MaxTitles;

        public override string Xrl
        {
            get { return "/xstats/enumtitles.ashx"; }
        }


    }

    public class EnumTitlesResponse : XRLObject2
    {
        public ushort TitlesLen;
        [WireInfo(SizeParam="TitlesLen")]
        public UserTitle[] Titles;
    }



    public class TitleClearRequest : XRLObject2
    {
        public ulong UserId;
        public uint TitleId;

        public override string Xrl
        {
            get { return "/xstats/cleartitle.ashx"; }
        }

    }






    /// <summary>
    /// SyncSettingsRequest
    /// </summary>
    /// <param name="TitleId">Title ID</param>
    /// <param name="UserId">User ID</param>
    /// <param name="Version">Version</param>
    /// <param name="SettingsLen">Count of settings</param>
    /// <param name="Settings">User settings collection</param>
    /// <remarks>
    /// Updates one or more of a single user's profile settings
    /// </remarks>
    public class SyncSettingsRequest : XRLObject2
    {
        public uint TitleId;
        public ulong UserId;
        public DateTime Version;
        public ushort StartinIndex;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort SettingsLen;

        [WireInfo(SizeParam="SettingsLen")]
        public UserSetting[] Settings;

        public override string Xrl
        {
            get { return "/xstats/syncsettings.ashx"; }
        }
    }

    /// <summary>
    /// SyncSettingsResponse
    /// </summary>
    /// <param name="Version">Version</param>
    /// <param name="SettingsLen">Count of settings</param>
    /// <param name="Settings">User settings collection</param>
    /// <remarks>
    /// Returned in response to SyncSettingsRequest
    /// </remarks>
    public class SyncSettingsResponse : XRLObject2
    {
        public DateTime Version;
        public ushort TotalSettings;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_RESPONSE_COUNT)]
        public ushort SettingsLen = 0;

        [WireInfo(SizeParam="SettingsLen")]
        public UserSetting[] Settings = null;
    }




    public class SyncAllRequest : XRLObject2
    {
        public SyncAllRequest() {}
        public SyncAllRequest(ulong userId, uint titleId, ushort localeId, byte[] guid)
        {
            UserId = userId;
            TitleId = titleId;
            LocaleId = localeId;
            Guid = guid;
        }


        public uint TitleId;
        public ulong UserId;
        public ushort LocaleId;

        [WireInfo(ArraySize=16)]
        public byte[] Guid;


        // settings
        //
        public DateTime SettingsVersion;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort SettingsLen;

        [WireInfo(SizeParam="SettingsLen")]
        public UserSetting[] Settings;

        // titles
        //
        public DateTime TitlesVersion;

        [WireInfo(Max=XOn.XONLINE_MAX_SETTING_COUNT)]
        public ushort TitlesLen = 0;

        [WireInfo(SizeParam="TitlesLen")]
        public UserTitle[] Titles = null;


        // achievements
        //
        public DateTime AchievementsVersion;

        [WireInfo(Max=XOn.XONLINE_MAX_ACHIEVEMENTS)]
        public ushort AchievementsCount = 0;

        [WireInfo(SizeParam="AchievementsCount")]
        public Achievement[] Achievements = null;


        public override string Xrl
        {
            get { return "/xstats/syncall.ashx"; }
        }
    }

    /// <summary>
    /// SyncSettingsResponse
    /// </summary>
    /// <param name="Version">Version</param>
    /// <param name="SettingsLen">Count of settings</param>
    /// <param name="Settings">User settings collection</param>
    /// <remarks>
    /// Returned in response to SyncSettingsRequest
    /// </remarks>
    public class SyncAllResponse : XRLObject2
    {
        public SyncSettingsResponse Settings = new SyncSettingsResponse();
        public SyncTitlesResponse Titles = new SyncTitlesResponse();
        public SyncAchievementsResponse Achievements = new SyncAchievementsResponse();
    }


    public class ContextString : WireData
    {
        public uint ContextId;
        public uint NameLen;
        public string Name;
    }

    public class ContextEnumRequest : XRLObject2
    {
        public uint TitleId;
        public uint ContextId;
        public ushort LocaleId;
        public uint StartingIndex;
        public uint MaxContexts;

        public override string Xrl
        {
            get { return "/xstats/contextenum.ashx"; }
        }

    }

    public class ContextEnumResponse : XRLObject2
    {
        public uint TotalContexts;

        public uint ContextsLen;
        public ContextString[] Contexts;
    }

    #endregion

    #region Console Audit List(Xenon)

    public class ConsoleIdData : WireData
    {
        [WireInfo(ArraySize = 5)]
        public byte[] ConsoleId = null;

        public static ulong GetDecimalValue(byte[] consoleIdBytes)
        {
            if (consoleIdBytes == null)
            {
                return 0;
            }

            ulong result = 0;
            for (int i = consoleIdBytes.Length - 1; i >= 0; --i)
            {
                result = (result << 8) + consoleIdBytes[i];
            }
            return result;
        }

        public ConsoleIdData()
        {
        }

        public ConsoleIdData(byte[] ConsoleId)
        {
            this.ConsoleId = ConsoleId;
        }
    }

    /// <summary>
    /// UploadConsoleListRequest
    /// </summary>
    /// <param name="UploadingConsole">Console Id for console doing the upload</param>
    /// <param name="SigningConsole">Console Id of console that signed the PEC</param>
    /// <param name="ConsoleCount">Count of consoles</param>
    /// <param name="ConsoleList">Collection of console ids</param>
    /// <returns>nothing</returns>
    /// <remarks>
    /// Upload a list of consoles that have modified the PEC on the console
    /// </remarks>
    public class UploadConsoleListRequest : XRLObject2
    {
        public ulong UserId = 0;

        public ConsoleIdData UploadingConsoleId = new ConsoleIdData();
        public ConsoleIdData SigningConsoleId = new ConsoleIdData();

        [WireInfo(Max = XOn.XONLINE_MAX_CONSOLE_AUDIT_LIST)]
        public byte ConsoleCount = 0;

        [WireInfo(SizeParam = "ConsoleCount")]
        public ConsoleIdData[] ConsoleIdList = null;

        public override string Xrl
        {
            get { return "/xstats/uploadconsoleauditlist.ashx"; }
        }
    }

    #endregion
}

