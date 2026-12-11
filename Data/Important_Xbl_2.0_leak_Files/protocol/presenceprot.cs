// 
// PresenceProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Presence Service Integration
// Xbox Online Service
// 
// Author: phansen, masonb
//

using System.IO;
using System.Text;
using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;

[assembly: XomAreaDefinition(XomAreaName.PresenceProxy)]


namespace xonline.common.protocol 
{
    //
    // Enum of message types. 
    //  Maps to Q_MSG_TYPES in xonline.x
    //  
    public enum Q_MSG_TYPES
    {
        //
        // Incoming messages
        //
        QMSG_MIN_REQ_TYPE                  =  0,
        QMSG_HELLO                         =  0,
        QMSG_USER_INFO                     =  1,
        QMSG_ADD                           =  2,
        QMSG_DELETE                        =  3,
        QMSG_DELETE_MATCHES                =  4,
        QMSG_DEAD_XBOX                     =  5,
        QMSG_DEAD_SG                       =  6,
        QMSG_LIST                          =  7,
        QMSG_DEQUEUE                       =  8,
        QMSG_DEAD_USER                     =  9,
        QMSG_WEB_USER_INFO                 = 10,
        QMSG_WEB_PRESENCE                  = 11,
        QMSG_WEB_LIST                      = 12,
        QMSG_ENUM_MESSAGES                 = 13,
        QMSG_MESSAGE_SUMMARY               = 14,
        QMSG_MESSAGE_DETAILS               = 15,
        QMSG_DELETE_MESSAGE                = 16,
        QMSG_SEND_MESSAGE                  = 17,
        QMSG_REVOKE_MESSAGE                = 18,
        QMSG_DELETE_TITLE                  = 19,
        QMSG_ENUM_TITLES                   = 20,
        QMSG_MESSAGE_FLAGS                 = 21,
        QMSG_ENUM_SYSTEM_MESSAGES          = 22,
        QMSG_SYSTEM_MESSAGE_DETAILS        = 23,
        QMSG_DELETE_SYSTEM_MESSAGE         = 24,
        QMSG_SEND_SYSTEM_MESSAGE           = 25,
        QMSG_REVOKE_MESSAGE_EX             = 26,
        QMSG_ENUM_MESSAGES_2               = 27,
        QMSG_MESSAGE_SUMMARY_2             = 28,
        QMSG_MAX_REQ_TYPE                  = 28,

        //
        // Outgoing messages
        //
        QMSG_MIN_REPLY_TYPE                = 100,
        QMSG_LIST_REPLY                    = 100,
        QMSG_WEB_LIST_REPLY                = 101,
        QMSG_ENUM_MESSAGES_REPLY           = 102,
        QMSG_MESSAGE_SUMMARY_REPLY         = 103,
        QMSG_MESSAGE_DETAILS_REPLY         = 104,
        QMSG_DELETE_MESSAGE_REPLY          = 105,
        QMSG_SEND_MESSAGE_REPLY            = 106,
        QMSG_REVOKE_MESSAGE_REPLY          = 107,
        QMSG_DELETE_TITLE_REPLY            = 108,
        QMSG_ENUM_TITLES_REPLY             = 109,
        QMSG_MESSAGE_FLAGS_REPLY           = 110,
        QMSG_ENUM_SYSTEM_MESSAGES_REPLY    = 111,
        QMSG_SYSTEM_MESSAGE_DETAILS_REPLY  = 112,
        QMSG_DELETE_SYSTEM_MESSAGE_REPLY   = 113,
        QMSG_SEND_SYSTEM_MESSAGE_REPLY     = 114,
        QMSG_ENUM_MESSAGES_2_REPLY         = 115,
        QMSG_MESSAGE_SUMMARY_2_REPLY       = 116,
        QMSG_LIST_REPLY_2                  = 117,
        QMSG_MAX_REPLY_TYPE                = 117
    };       


    public enum P_MSG_TYPES
    {
        //
        // Incoming messages
        //
        PMSG_MIN_REQ_TYPE                  = 1000,
        PMSG_HELLO                         = 1000,
        PMSG_ALIVE                         = 1001,
        PMSG_SYNC                          = 1002,
        PMSG_REFRESH                       = 1003,
        PMSG_ADD                           = 1004,
        PMSG_DELETE                        = 1005,
        PMSG_ACCEPT                        = 1006,
        PMSG_REJECT                        = 1007,
        //Mute is the right name which is used internally. Adding PMSG_MUTE. Leaving PMSG_BLOCK so that if we do a search, we still find it.
        //PMSG_BLOCK                         = 1008, 
        PMSG_MUTE                          = 1008,
        //UnMute is the right name which is used internally. Adding PMSG_UNMUTE. Leaving PMSG_UNBLOCK so that if we do a search, we still find it.
        //PMSG_UNBLOCK                       = 1009, 
        PMSG_UNMUTE                        = 1009,
        PMSG_INVITE                        = 1010,
        PMSG_CANCEL                        = 1011,
        PMSG_INVITE_ANSWER                 = 1012,
        PMSG_NICKNAME                      = 1013,
        PMSG_STATE                         = 1014,
        PMSG_DEAD_XBOX                     = 1015,
        PMSG_DEAD_SG                       = 1016,
        PMSG_ANNOUNCE                      = 1017,
        PMSG_SUBSCRIBED                    = 1018,
        PMSG_UNSUBSCRIBE                   = 1019,
        PMSG_ADDED                         = 1020,
        PMSG_ACCEPTED                      = 1021,
        PMSG_REMOVED                       = 1022,
        PMSG_KICK                          = 1023,
        PMSG_DEAD_USER                     = 1024,
        PMSG_ALIVE_2                       = 1025,
        PMSG_WEB_FRIENDS                   = 1026,
        PMSG_WEB_ALIVE                     = 1027,
        PMSG_WEB_ANNOUNCE                  = 1028,
        PMSG_WEB_SUBSCRIBED                = 1029,
        PMSG_WEB_UNSUBSCRIBE               = 1030,
        PMSG_PEER_SESSION                  = 1031,
        PMSG_TEAM_LIST_TEAMS               = 1032,
        PMSG_TEAM_LIST_MEMBERS             = 1033,
        PMSG_TEAM_CREATE                   = 1034,
        PMSG_TEAM_DELETE                   = 1035,
        PMSG_TEAM_REMOVE                   = 1036,
        PMSG_TEAM_MANAGE_TEAM              = 1037,
        PMSG_TEAM_MANAGE_MEMBER            = 1038,
        PMSG_TEAM_RECRUIT                  = 1039,
        PMSG_TEAM_JOIN                     = 1040,
        PMSG_TEAM_GET_TICKET               = 1041,
        PMSG_PEER_SUBSCRIBE                = 1042,
        PMSG_PEER_UNSUBSCRIBE              = 1043,
        PMSG_WATCH_START                   = 1044,
        PMSG_WATCH_STOP                    = 1045,
        PMSG_ADD_2                         = 1046,
        PMSG_INVITE_2                      = 1047,
        PMSG_ALIVE_INTERNAL                = 1048,
        PMSG_STATE_2                       = 1049,        
        PMSG_GET_STATE                     = 1050,
        PMSG_TEAM_CREATE_XE                = 1051,
        PMSG_TEAM_MANAGE_TEAM_XE           = 1052,
        PMSG_ADD_AFFILIATES                = 1053,
        PMSG_IS_AFFILIATE                  = 1054,
        PMSG_QUERY_AFFILIATES              = 1055,
        PMSG_GET_PRESENCE_INFO             = 1056,
        PMSG_PRESENCE_INFO_REPLY            =1057,
        PMSG_INVALIDATE_USER               = 1058,
        PMSG_FIND_USER                     = 1059,
        PMSG_CHECK_TITLE_MESSAGES          = 1060,
        PMSG_TEAM_LIST_USER_TEAMS          = 1061,
        PMSG_USER_PRE_MIGRATION            = 1062,
        PMSG_USER_FULL_MIGRATION           = 1063,
        PMSG_LOGON_CHECK                   = 1064,
        PMSG_FIND_USERS                    = 1065,
        PMSG_ALIVE_INTERNAL_2              = 1066,
        PMSG_PEER_SUBSCRIBE_EX             = 1067,
        PMSG_PURGE_USER                    = 1068,
        PMSG_GET_FRIENDS_LIST              = 1069,
        PMSG_CONTINUATION                  = 1070,
        PMSG_CONNECTION_HEALTH             = 1071,
        PMSG_ADD_USERS_TO_NEVERLIST        = 1072,
        PMSG_REMOVE_USERS_FROM_NEVERLIST   = 1073,
        PMSG_CAN_SEND_MESSAGE              = 1074,
        PMSG_WEB_ALIVE2                    = 1075,
        PMSG_GET_FRIENDS_NO_PRESENCE       = 1076,
        PMSG_GET_FRIENDS_LIMITED_PRESENCE  = 1077,
        PMSG_TITLE_CHANGE                  = 1078,
        PMSG_MAX_REQ_TYPE                  = 1078,
        


        //
        // Outgoing messages
        //
        PMSG_MIN_REPLY_TYPE                = 1101,
        PMSG_ALIVE_REPLY                   = 1101,
        PMSG_SYNC_REPLY                    = 1102,
        PMSG_WEB_FRIENDS_REPLY             = 1103,
        PMSG_WEB_ALIVE_REPLY               = 1104,
        PMSG_PEER_SESSION_REPLY            = 1105,
        PMSG_INVITE_REPLY                  = 1106,
        PMSG_TEAM_LIST_TEAMS_REPLY         = 1107,
        PMSG_TEAM_LIST_MEMBERS_REPLY       = 1108,
        PMSG_TEAM_CREATE_REPLY             = 1109,
        PMSG_TEAM_DELETE_REPLY             = 1110,
        PMSG_TEAM_REMOVE_REPLY             = 1111,
        PMSG_TEAM_MANAGE_TEAM_REPLY        = 1112,
        PMSG_TEAM_MANAGE_MEMBER_REPLY      = 1113,
        PMSG_TEAM_RECRUIT_REPLY            = 1114,
        PMSG_TEAM_JOIN_REPLY               = 1115,
        PMSG_TEAM_GET_TICKET_REPLY         = 1116,
        PMSG_PEER_SUBSCRIBE_REPLY          = 1117,
        PMSG_PEER_UNSUBSCRIBE_REPLY        = 1118,
        PMSG_GET_STATE_REPLY               = 1119,
        PMSG_IS_AFFILIATE_REPLY            = 1120,
        PMSG_QUERY_AFFILIATES_REPLY        = 1121,
        PMSG_FIND_USER_REPLY               = 1122,
        PMSG_CHECK_TITLE_MESSAGES_REPLY    = 1123,
        PMSG_TEAM_LIST_USER_TEAMS_REPLY    = 1124,
        PMSG_LOGON_CHECK_REPLY             = 1125,
        PMSG_FIND_USERS_REPLY              = 1126,
        PMSG_PEER_SUBSCRIBE_EX_REPLY       = 1127,
        PMSG_PURGE_USER_REPLY              = 1128,
        PMSG_GET_FRIENDS_LIST_REPLY        = 1129,
        PMSG_CONNECTION_HEALTH_REPLY       = 1130,
        PMSG_CAN_SEND_MESSAGE_REPLY        = 1131,
        PMSG_GET_FRIENDS_NO_PRESENCE_REPLY = 1132,
        PMSG_GET_FRIENDS_LIMITED_PRESENCE_REPLY = 1133,
        PMSG_MAX_REPLY_TYPE                = 1133
    };

    public enum P_QUEUE_TYPES : ushort
    {
        //
        // Outgoing queued response items
        //
        PQUEUE_BUDDY_REQ            = 0,
        PQUEUE_LIST_CHANGE          = 1,
        PQUEUE_PRESENCE             = 2,
        PQUEUE_INVITE               = 3,
        PQUEUE_INVITE_ANSWER        = 4,
        PQUEUE_TRANSIENT_MSGS       = 5,
        PQUEUE_PEER_PRESENCE        = 6,
        PQUEUE_PRESENCE_2           = 7,
       
        PQUEUE_NUM_TYPES            = 8
    };


    public class PresDefs
    {
        public const int CURRENT_XPPROTOCOL_VER = 0x00010000;
        
        public const int XONLINE_GAMERTAG_SIZE             = 16;
        public const int XONLINE_PRESENCE_LOCALE_SIZE      = 40;
        public const int MAX_TITLE_STATE_BYTES             = 32;

        // public system set state flags
        public const uint P_STATE_FLAG_NONE                = 0;
        public const uint P_STATE_FLAG_ONLINE              = 0x00000001; // Set if online
        public const uint P_STATE_FLAG_PLAYING             = 0x00000002; // Set if playing a game
        public const uint P_STATE_FLAG_CLOAKED             = 0x00000004; // Set to fake being offline
        public const uint P_STATE_FLAG_VOICE               = 0x00000008; // Set if supports voice
        public const uint P_STATE_FLAG_JOINABLE            = 0x00000010; // Set if session is joinable
        public const uint P_STATE_MASK_GUESTS              = 0x00000060;
        public const uint P_STATE_FLAG_RESERVED0           = 0x00000080;
        public const uint P_STATE_MASK_JOINABLE_FRIENDS_ONLY = 0x00000100;
        public const uint P_STATE_MASK_PARTY_JOINABLE = 0x00000200;
        public const uint P_STATE_MASK_PARTY_JOINABLE_FRIENDS_ONLY = 0x00000400;
        public const uint P_STATE_MASK_PARTY_PLAYING = 0x00000800;

        // reuse of client flags for server-specific flags
        public const uint P_STATE_MASK_CLIENTFLAGS   = 0xFC000000;
        public const uint P_STATE_MASK_TITLEID_CHANGED = 0x80000000;
        public const uint P_STATE_MASK_TITLEDATA_CHANGED = 0x40000000;
        public const uint P_STATE_MASK_SESSIONID_CHANGED = 0x20000000;
        public const uint P_STATE_MASK_RICHPRES_CHANGED = 0x10000000;

        // private user set state enumeration
        public const uint P_STATE_ENUM_ONLINE              = 0x00000000;
        public const uint P_STATE_ENUM_AWAY                = 0x00010000;
        public const uint P_STATE_ENUM_BUSY                = 0x00020000;
        public const uint P_STATE_ENUM_WEB                 = 0x00030000;
        public const uint P_STATE_ENUM_RESERVED2           = 0x00040000;
        public const uint P_STATE_ENUM_RESERVED3           = 0x00050000;
        public const uint P_STATE_ENUM_RESERVED4           = 0x00060000;
        public const uint P_STATE_MASK_USER_STATE          = 0x000F0000;

        // console types
        public const uint P_STATE_MASK_CONSOLE_TYPE        = 0x00007000;
        public const uint P_STATE_ENUM_CONSOLE_XBOX        = 0x00000000;
        public const uint P_STATE_ENUM_CONSOLE_XENON       = 0x00001000;
        public const uint P_STATE_ENUM_CONSOLE_WINPC       = 0x00002000;
        public const uint P_STATE_ENUM_CONSOLE_RSVD1       = 0x00003000;
        public const uint P_STATE_ENUM_CONSOLE_RSVD2       = 0x00004000;
        public const uint P_STATE_ENUM_CONSOLE_RSVD3       = 0x00005000;
        public const uint P_STATE_ENUM_CONSOLE_RSVD4       = 0x00006000;
        public const uint P_STATE_ENUM_CONSOLE_RSVD5       = 0x00007000;

        // messaging/notification state flags
        public const uint P_STATE_FLAG_VOICE_TV            = 0x02000000;
        public const uint P_STATE_FLAG_SENTINVITE          = 0x04000000;
        public const uint P_STATE_FLAG_RECEIVEDINVITE      = 0x08000000;
        public const uint P_STATE_FLAG_INVITEACCEPTED      = 0x10000000;
        public const uint P_STATE_FLAG_INVITEREJECTED      = 0x20000000;
        public const uint P_STATE_FLAG_SENTREQUEST         = 0x40000000;
        public const uint P_STATE_FLAG_RECEIVEDREQUEST     = 0x80000000;

        // User buddy status
        public const uint P_BUDDY_STATUS_OK                = 0; // Mutually accepted buddy
        public const uint P_BUDDY_STATUS_PENDING           = 1; // Buddy request pending acceptance
        public const uint P_BUDDY_STATUS_REQUEST           = 2; // Buddy request to accept or reject
 
        // Invite answers
        public const ushort PINVITE_REPLY_NO               = 0;
        public const ushort PINVITE_REPLY_YES              = 1;
        public const ushort PINVITE_REPLY_NEVER            = 2;

        // Affiliate flags for valid list types
        public const uint X_AFFILIATE_ENCOUNTERED_INDEX         = 0;
        public const uint X_AFFILIATE_COMPLETED_GAME_INDEX      = 1;
        public const uint X_AFFILIATE_POSITIVE_FEEDBACK_INDEX   = 2;
        public const uint X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX   = 3;
        public const uint X_AFFILIATE_AVOIDING_ME_INDEX         = 4;
        public const uint X_AFFILIATE_FAVORITES_INDEX           = 5;
        // Affiliate flags for other types
        public const uint X_AFFILIATE_FRIEND_INDEX              = 16;
        public const uint X_AFFILIATE_BLOCK_INDEX               = 17;
        public const uint X_AFFILIATE_MUTE_INDEX                = 18;

        public const uint X_AFFILIATE_INDEX_ERROR = 0xFFFFFFFF;

        public const uint NUM_STORED_AFFILIATE_LISTS            = 6;

        public static int MAX_AFFILIATES(uint dwListType)
        {
            switch(dwListType)
            {
                case X_AFFILIATE_ENCOUNTERED_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesEncounteredListSize);
                case X_AFFILIATE_COMPLETED_GAME_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesCompletedGameListSize);
                case X_AFFILIATE_POSITIVE_FEEDBACK_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesPositiveFeedbackListSize);
                case X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesNegativeFeedbackListSize);
                case X_AFFILIATE_AVOIDING_ME_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesAvoidingMeListSize);
                case X_AFFILIATE_FAVORITES_INDEX:
                    return Config.GetIntSetting(Setting.presence_AffiliatesFavoritesListSize);
                default:
                    return 0;
            }
        }

        public static uint X_AFFILIATE_INDEX_TO_FLAG(uint dwIndex) { return (uint)(1 << (int)dwIndex); }
        public static uint X_AFFILIATE_FLAG_TO_INDEX(uint dwFlag)
        {
            return (
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_ENCOUNTERED_INDEX)) ? PresDefs.X_AFFILIATE_ENCOUNTERED_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_COMPLETED_GAME_INDEX)) ? PresDefs.X_AFFILIATE_COMPLETED_GAME_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_POSITIVE_FEEDBACK_INDEX)) ? PresDefs.X_AFFILIATE_POSITIVE_FEEDBACK_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX)) ? PresDefs.X_AFFILIATE_NEGATIVE_FEEDBACK_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_AVOIDING_ME_INDEX)) ? PresDefs.X_AFFILIATE_AVOIDING_ME_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_FAVORITES_INDEX)) ? PresDefs.X_AFFILIATE_FAVORITES_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_FRIEND_INDEX)) ? PresDefs.X_AFFILIATE_FRIEND_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_BLOCK_INDEX)) ? PresDefs.X_AFFILIATE_BLOCK_INDEX :
            ((dwFlag) == X_AFFILIATE_INDEX_TO_FLAG(PresDefs.X_AFFILIATE_MUTE_INDEX)) ? PresDefs.X_AFFILIATE_MUTE_INDEX : PresDefs.X_AFFILIATE_INDEX_ERROR
            );
        }

        public const uint X_AFFILIATE_MASK_POSITIVE =
            X_AFFILIATE_COMPLETED_GAME_INDEX |
            X_AFFILIATE_ENCOUNTERED_INDEX |
            X_AFFILIATE_FAVORITES_INDEX |
            X_AFFILIATE_FRIEND_INDEX |
            X_AFFILIATE_POSITIVE_FEEDBACK_INDEX;

        public const uint MAX_ADD_AFFILIATE = 16;

        public const uint MAX_FIND_USERS_REQUESTS = 100;

        public const uint XONLINE_PRESENCE_LOGON_KNOWN_CONSOLE = 0;
        public const uint XONLINE_PRESENCE_LOGON_FIRST_TIME_CONSOLE = 1;
        public const uint XONLINE_PRESENCE_LOGON_FIRST_TIME_LIVE = 2;


        public static byte GetPlatformType(uint dwState)
        {
            switch (dwState & P_STATE_MASK_CONSOLE_TYPE)
            {
                case P_STATE_ENUM_CONSOLE_XBOX:
                    return XOn.XPLT_XBOX1;
                case P_STATE_ENUM_CONSOLE_XENON:
                    return XOn.XPLT_XBOX360;
                case P_STATE_ENUM_CONSOLE_WINPC:
                    return XOn.XPLT_PC;
                default:
                    return XOn.XPLT_INVALID;
            }
        }
    };



    //
    // Structure Representing base Presence & Notification Message info
    //  Maps to BASE_MSG_HEADER in xonline.x
    //  
    public class BaseHeader : WireData
    {
        public uint     dwMsgType;
        public uint     dwMsgLen;
        [WireInfo(HexString=true)]
        public uint     dwSeqNum;
        public SGADDR   sgaddr;

        // BYTE rgbMsgData[ dwMsgLen ];

        [WireInfo(Serialize=false)]
        private WireData container;

        public WireData Container
        {
            get {return container;}
            set {container = value;}
        }
        
        // 
        // WireData requires a default constructor with no args for deserialization, so this must exist
        //        
        public BaseHeader()
        {
        }
        
        // 
        // When creating WireData headers to serialize, it's convenient to set the type automagically
        //        
        public BaseHeader( Q_MSG_TYPES msgType, WireData parent )
        {
            dwMsgType = (uint)msgType;
            container = parent;
            sgaddr = new SGADDR();
            // Default to sgAddrIgnore
            sgaddr.inaSg = 0; 
            sgaddr.dwSpiSg = 0;
            sgaddr.qwXboxId = 0;
            sgaddr.abReserved = 0;
        }

        public BaseHeader(P_MSG_TYPES msgType, WireData parent)
        {
            dwMsgType = (uint)msgType;
            container = parent;
            sgaddr = new SGADDR();
            // Default to sgAddrIgnore
            sgaddr.inaSg = 0; 
            sgaddr.dwSpiSg = 0;
            sgaddr.qwXboxId = 0;
            sgaddr.abReserved = 0;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {          
            // 
            // NOTE!! The containing WireData object MUST also override Size() otherwise
            //  this will result in an infinite recursion/stack overflow situation
            // 
            if( null != container )
            {
                dwMsgLen = (uint)( container.Size() - Size() );
            }
            else
            {
                // We allow this case for unit tests that want to simulate truncated messages by just sending 
                // the correct base header.
                dwMsgLen = 0;
            }

            binaryWriter.Write(dwMsgType);
            binaryWriter.Write(dwMsgLen);
            binaryWriter.Write(dwSeqNum);
            sgaddr.WriteStream(binaryWriter);

        }

         public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                dwMsgType = (uint)binaryReader.ReadInt32();
                dwMsgLen = (uint)binaryReader.ReadInt32();
                dwSeqNum = (uint)binaryReader.ReadInt32();
                sgaddr = new SGADDR();
                sgaddr.ReadStream(binaryReader);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_14, 
                    "Reached end of stream trying to read BaseHeader", e);
            }
            return this;
        }

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER )
            return 32;
        }        
    };

    public class PresenceXrlObject : XRLObject2
    {
        public override string Xrl
        {
            get
            {
                return "/xpnfront/xpresence.srf";
            }
        }
    }

    //
    // Structure representing a request to make a user active on the system
    //  maps to P_HELLO_MSG in xonline.x
    //
    public class PresenceHelloMsg : XRLObject2
    {
        public PresenceHelloMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_HELLO, this );
        }

        public BaseHeader       header;
        public uint             dwProtocolVersion;

        [WireInfo(NullTerminate=true, ArraySize=79)]
        public string           szDescription;      

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceHelloMsg )
            return 32 + 4 + 80;
        }        
    }


    public class PresenceConnectionHealthMsg : XRLObject2
    {
        public PresenceConnectionHealthMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_CONNECTION_HEALTH, this );
        }

        public BaseHeader       header;
        public uint             dwVersion;
        public uint             dwFlags;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceConnectionHealthMsg )
            return 32 + 8;
        }        
    }

    public class PresenceConnectionHealthReplyMsg : XRLObject2
    {
        public PresenceConnectionHealthReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_CONNECTION_HEALTH_REPLY, this );
        }

        public BaseHeader       header;
        public HResult          hr;
        public uint             dwFlags;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceConnectionHealthReplyMsg )
            return 32 + 8;
        }        
    }

    // Structures returned by APIs ///////////////////////////////////////////////////////////

    //
    // Structure representing a buddy in an Alive reply
    //  maps to P_REPLY_BUDDY in xonline.x
    //
    public class ReplyBuddy : WireData
    {
        public ulong            qwBuddyID;
        public ushort           cbAcctName; // Includes the '\0'
        public byte             bStatus;    // See P_BUDDY_STATUS_XXX
       
        [WireInfo(SizeParam="cbAcctName", NullTerminate=true)]
        public string           szAcctName; // ASCII Null terminated

        override public int Size()
        {
            // Get the correct sizes before we use them
            cbAcctName = null == szAcctName ? (ushort) 0 : (ushort)( Encoding.UTF8.GetByteCount( szAcctName ) + 1 );

            return 11 + cbAcctName;
        }
    }

    //
    // Structure representing a result from an affiliates query
    //  maps to P_QUERY_AFFILIATES_REPLY_DATA_MSG in xonline.x
    //
    public class QueryAffiliatesReplyData : WireData
    {
        [WireInfo(HexString=true)]
        public ulong            qwAffiliateID;
        [WireInfo(HexString=true)]
        public uint             dwListFlags;
        [WireInfo(HexString=true)]
        public uint             dwTitleID;
        [WireInfo(HexString=true)]
        public ulong            qwSessionID;
        [WireInfo(HexString=true)]
        public uint             mtDateUpdated;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string           szGamerTag; // ASCII Null terminated

        override public int Size()
        {
            return 44;
        }

         public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                qwAffiliateID = (ulong)binaryReader.ReadInt64();
                dwListFlags = (uint)binaryReader.ReadInt32();
                dwTitleID = (uint)binaryReader.ReadInt32();
                qwSessionID = (ulong)binaryReader.ReadInt64();
                mtDateUpdated = (uint)binaryReader.ReadInt32();
                string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(PresDefs.XONLINE_GAMERTAG_SIZE));
                int termPos = s.IndexOf((char)0);
                if (termPos > 0)
                {
                    szGamerTag = s.Substring(0, s.IndexOf((char)0));
                }
                else if (termPos == -1)
                {
                    szGamerTag = s;
                }
                else
                {
                    szGamerTag = "";
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_15, 
                    "Reached end of stream trying to read QueryAffiliatesReplyData", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(qwAffiliateID);
            binaryWriter.Write(dwListFlags);
            binaryWriter.Write(dwTitleID);
            binaryWriter.Write(qwSessionID);
            binaryWriter.Write(mtDateUpdated);

            byte[] b;
            if (szGamerTag != null)
            {
                // write the string, but only up to XONLINE_GAMERTAG_SIZE
                b = new UTF8Encoding().GetBytes(szGamerTag);
                if (b.Length <= PresDefs.XONLINE_GAMERTAG_SIZE)
                {
                    binaryWriter.Write(b);
                }
                else
                {
                    binaryWriter.Write(b, 0, PresDefs.XONLINE_GAMERTAG_SIZE);
                }
            }
            else
            {
                b = new byte[0];
            }

            // if we need to, zero pad the string out to XONLINE_GAMERTAG_SIZE
            for (int i = b.Length; i < PresDefs.XONLINE_GAMERTAG_SIZE; ++i)
            {
                binaryWriter.Write((byte)0);
            }
        }
    }


    // Externally-callable Presence APIs /////////////////////////////////////////////////////

    //
    // Structure representing a request to see if a user is already logged on.
    //  maps to P_LOGON_CHECK_MSG in xonline.x
    //
    public class PresenceLogonCheckMsg : XRLObject2
    {
        public PresenceLogonCheckMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_LOGON_CHECK, this);
        }

        public BaseHeader header;
        public ulong qwUserID;

        public override int Size()
        {
            return 32 + 8;
        }
    }

    //
    // Structure representing a the response to see if a user is already logged on.
    //  maps to P_LOGON_CHECK_REPLY_MSG in xonline.x
    //
    public class PresenceLogonCheckReplyMsg : XRLObject2
    {
        public PresenceLogonCheckReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_LOGON_CHECK_REPLY, this);
        }

        public BaseHeader header;
        public HResult hr;

        public override int Size()
        {
            return 32 + 4;
        }
    }

    //
    // Structure representing a request to make a user active on the system
    //  maps to P_ALIVE_MSG in xonline.x
    //
    public class PresenceAliveMsg : XRLObject2
    {
        public PresenceAliveMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ALIVE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ushort           cbAcctName;
        public uint             dwBuddyListVersion;
        public uint             dwBlockListVersion;
        public uint             dwState;            // Must be ( P_STATE_MASK_ONLINE | P_STATE_MASK_CLOAKED )
        public ulong            qwMatchSessionID;   // Must be zero
        public ushort           cbNickname;         // Must be zero
        public ushort           cbTitleStuff;       // Must be zero

        [WireInfo(SizeParam="cbAcctName", NullTerminate=true)]
        public string           szAcctName;

        [WireInfo(SizeParam="cbTitleStuff")]
        public byte[]           rgbTitleStuff;
 
        [WireInfo(SizeParam="cbNickname")]
        public byte[]           rgbNickName;        

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbAcctName = null == szAcctName ? (ushort) 0 : (ushort)( Encoding.UTF8.GetByteCount( szAcctName ) + 1 );
            cbTitleStuff = null == rgbTitleStuff ? (ushort) 0 : (ushort) rgbTitleStuff.Length;
            cbNickname = null == rgbNickName ? (ushort) 0 : (ushort) rgbNickName.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAliveMsg ) + cbAcctName + cbTitleStuff + cbNickname
            return 32 + 38 + cbAcctName + cbTitleStuff + cbNickname;
        }        

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header.ReadStream(binaryReader);
                qwUserID = binaryReader.ReadUInt64();
                dwTitleID = binaryReader.ReadUInt32();
                cbAcctName = binaryReader.ReadUInt16();
                dwBuddyListVersion = binaryReader.ReadUInt32();
                dwBlockListVersion = binaryReader.ReadUInt32();
                dwState = binaryReader.ReadUInt32();
                qwMatchSessionID = binaryReader.ReadUInt64();
                cbNickname = binaryReader.ReadUInt16();
                cbTitleStuff = binaryReader.ReadUInt16();

                string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(cbAcctName));
                int termPos = s.IndexOf((char)0);
                if (termPos > 0)
                {
                    szAcctName = s.Substring(0, s.IndexOf((char)0));
                }
                else if (termPos == -1)
                {
                    szAcctName = s;
                }
                else
                {
                    szAcctName = "";
                }

                rgbTitleStuff = binaryReader.ReadBytes(cbTitleStuff);
                rgbNickName = binaryReader.ReadBytes(cbNickname);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_16, 
                    "Reached end of stream trying to read PresenceAliveMsg", e);
            }
            return this;
        }

    }

    //
    // Structure representing a request to make a user active on the system, version 2
    //  maps to P_ALIVE_2_MSG in xonline.x
    //
    public class PresenceAlive2Msg : XRLObject2
    {
        public PresenceAlive2Msg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ALIVE_2, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           cbAcctName;

        public XNADDR           xnaddr;
        public ulong            xnkid;

        [WireInfo(ArraySize=16)]
        public byte[]           xnkey;

        public uint             dwBuddyListVersion;
        public uint             dwBlockListVersion;

        // These fields are filled in by SGInfo at the front door (dwTitleID must be filled in and match what the SG returns)
        public ulong            clientVersion;
        public uint             dwTitleID;
        public uint             dwTitleVersion;
        public uint             dwTitleRegion;
        public ushort           ipportI;
        public uint             ipaI;
        public ulong            liNonce;
        public ulong            liTimeInit;

        [WireInfo(SizeParam="cbAcctName", NullTerminate=true)]
        public string           szAcctName;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbAcctName = null == szAcctName ? (ushort) 0 : (ushort)( Encoding.UTF8.GetByteCount( szAcctName ) + 1 );

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAlive2Msg ) + cbAcctName
            return 32 + 120 + cbAcctName;
        }        

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header.ReadStream(binaryReader);
                qwUserID = binaryReader.ReadUInt64();
                cbAcctName = binaryReader.ReadUInt16();
                xnaddr = new XNADDR();
                xnaddr.ReadStream(binaryReader);
                xnkid = binaryReader.ReadUInt64();
                xnkey = binaryReader.ReadBytes(16);
                dwBuddyListVersion = binaryReader.ReadUInt32();
                dwBlockListVersion = binaryReader.ReadUInt32();
                clientVersion = binaryReader.ReadUInt64();
                dwTitleID = binaryReader.ReadUInt32();
                dwTitleVersion = binaryReader.ReadUInt32();
                dwTitleRegion = binaryReader.ReadUInt32();
                ipportI = binaryReader.ReadUInt16();
                ipaI = binaryReader.ReadUInt32();
                liNonce = binaryReader.ReadUInt64();
                liTimeInit = binaryReader.ReadUInt64();

                string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(cbAcctName));
                int termPos = s.IndexOf((char)0);
                if (termPos > 0)
                {
                    szAcctName = s.Substring(0, s.IndexOf((char)0));
                }
                else if (termPos == -1)
                {
                    szAcctName = s;
                }
                else
                {
                    szAcctName = "";
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_17, 
                    "Reached end of stream trying to read PresenceAlive2Msg", e);
            }
            return this;
        }

    }

    //
    // Structure representing a request to make a user active on the system, internal version
    //  maps to P_ALIVE_INTERNAL_MSG in xonline.x
    //
    public class PresenceAliveInternalMsg : XRLObject2
    {
        public PresenceAliveInternalMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ALIVE_INTERNAL, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           cbAcctName;

        public XNADDR           xnaddr;
        public ulong            xnkid;

        [WireInfo(ArraySize=16)]
        public byte[]           xnkey;

        public uint             dwBuddyListVersion;
        public uint             dwBlockListVersion;

        // These fields are filled in by SGInfo at the front door (dwTitleID must be filled in and match what the SG returns)
        public XBOX_LIBRARY_VERSION clientVersion;
        public uint             dwAuthDataFlags;
        public uint             dwTitleID;
        public uint             dwAltTitleID1;
        public uint             dwAltTitleID2;
        public uint             dwAltTitleID3;
        public uint             dwAltTitleID4;
        public uint             dwTitleVersion;
        public uint             dwTitleRegion;
        public ushort           ipportI;
        public uint             ipaI;
        public ulong            liNonce;
        public ulong            liTimeInit;

        [WireInfo(SizeParam="cbAcctName", NullTerminate=true)]
        public string           szAcctName;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbAcctName = null == szAcctName ? (ushort) 0 : (ushort)( Encoding.UTF8.GetByteCount( szAcctName ) + 1 );

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAliveInternalMsg ) + cbAcctName
            return 32 + 140 + cbAcctName;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup the string length
            if (szAcctName != null)
            {
                cbAcctName = (ushort)(Encoding.UTF8.GetByteCount(szAcctName) + 1); // null terminated
            }
            else
            {
                cbAcctName = (ushort)0;
            }

            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(cbAcctName);
            xnaddr.WriteStream(binaryWriter);
            binaryWriter.Write(xnkid);
            binaryWriter.Write(xnkey);
            binaryWriter.Write(dwBuddyListVersion);
            binaryWriter.Write(dwBlockListVersion);
            clientVersion.WriteStream(binaryWriter);
            binaryWriter.Write(dwAuthDataFlags);
            binaryWriter.Write(dwTitleID);
            binaryWriter.Write(dwAltTitleID1);
            binaryWriter.Write(dwAltTitleID2);
            binaryWriter.Write(dwAltTitleID3);
            binaryWriter.Write(dwAltTitleID4);
            binaryWriter.Write(dwTitleVersion);
            binaryWriter.Write(dwTitleRegion);
            binaryWriter.Write(ipportI);
            binaryWriter.Write(ipaI);
            binaryWriter.Write(liNonce);
            binaryWriter.Write(liTimeInit);
            if (szAcctName != null)
            {
                byte[] b = Encoding.UTF8.GetBytes(szAcctName);
                binaryWriter.Write(b);
                binaryWriter.Write((byte)0);
            }
        }

    }

    public class PresenceAliveInternal2Msg : XRLObject2
    {
        public PresenceAliveInternal2Msg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ALIVE_INTERNAL_2, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           cbAcctName;

        public XNADDR           xnaddr;
        public ulong            xnkid;

        [WireInfo(ArraySize=16)]
        public byte[]           xnkey;

        public uint             dwBuddyListVersion;
        public uint             dwBlockListVersion;

        // These fields are filled in by SGInfo at the front door (dwTitleID must be filled in and match what the SG returns)
        public XBOX_LIBRARY_VERSION clientVersion;
        public uint             dwAuthDataFlags;
        public uint             dwTitleID;
        public uint             dwAltTitleID1;
        public uint             dwAltTitleID2;
        public uint             dwAltTitleID3;
        public uint             dwAltTitleID4;
        public uint             dwTitleVersion;
        public uint             dwTitleRegion;
        public ushort           ipportI;
        public uint             ipaI;
        public ulong            liNonce;
        public ulong            liTimeInit;

        [WireInfo(ArraySize=PresDefs.XONLINE_PRESENCE_LOCALE_SIZE)]
        public string           szLocale;

        public ulong            qwVersionFlags;

        [WireInfo(SizeParam="cbAcctName", NullTerminate=true)]
        public string           szAcctName;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbAcctName = null == szAcctName ? (ushort) 0 : (ushort)( Encoding.UTF8.GetByteCount( szAcctName ) + 1 );

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAliveInternalMsg ) + cbAcctName
            return 32 + 148 + PresDefs.XONLINE_PRESENCE_LOCALE_SIZE + cbAcctName;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup the string length
            if (szAcctName != null)
            {
                cbAcctName = (ushort)(Encoding.UTF8.GetByteCount(szAcctName) + 1); // null terminated
            }
            else
            {
                cbAcctName = (ushort)0;
            }

            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(cbAcctName);
            xnaddr.WriteStream(binaryWriter);
            binaryWriter.Write(xnkid);
            binaryWriter.Write(xnkey);
            binaryWriter.Write(dwBuddyListVersion);
            binaryWriter.Write(dwBlockListVersion);
            clientVersion.WriteStream(binaryWriter);
            binaryWriter.Write(dwAuthDataFlags);
            binaryWriter.Write(dwTitleID);
            binaryWriter.Write(dwAltTitleID1);
            binaryWriter.Write(dwAltTitleID2);
            binaryWriter.Write(dwAltTitleID3);
            binaryWriter.Write(dwAltTitleID4);
            binaryWriter.Write(dwTitleVersion);
            binaryWriter.Write(dwTitleRegion);
            binaryWriter.Write(ipportI);
            binaryWriter.Write(ipaI);
            binaryWriter.Write(liNonce);
            binaryWriter.Write(liTimeInit);
            int iLocaleLen = 0;
            if (szLocale != null)
            {
                byte[] b = Encoding.UTF8.GetBytes(szLocale);
                binaryWriter.Write(b);
                iLocaleLen = b.Length;
            }
            for (int iByte = iLocaleLen; iByte < PresDefs.XONLINE_PRESENCE_LOCALE_SIZE; iByte++)
            {
                binaryWriter.Write((byte)0);
            }
            binaryWriter.Write(qwVersionFlags);
            if (szAcctName != null)
            {
                byte[] b = Encoding.UTF8.GetBytes(szAcctName);
                binaryWriter.Write(b);
                binaryWriter.Write((byte)0);
            }
        }

    }

    //
    // Structure representing a reply to an Alive request
    //  maps to P_ALIVE_REPLY_MSG in xonline.x
    //
    public class PresenceAliveReply : XRLObject2
    {
        public PresenceAliveReply()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ALIVE_REPLY, this );
        }

        public BaseHeader       header;
        public HResult          hr;                         // On fail other fields set to 0
        public uint             dwBuddyListVersion;
        public ushort           cBuddiesSent;
        public uint             dwBlockListVersion;
        public ushort           cBlocksSent;

        [WireInfo(SizeParam="cBuddiesSent")]
        public ReplyBuddy[]     rgReplyBuddies;
      
        [WireInfo(SizeParam="cBlocksSent")]
        public ulong[]          rgqwBlockIDs; // maps to P_REPLY_BLOCK in xonline.x

        public override int Size()
        {
            // Get the correct sizes before we use them
            cBuddiesSent = null == rgReplyBuddies ? (ushort) 0 : (ushort) rgReplyBuddies.Length;
            cBlocksSent = null == rgqwBlockIDs ? (ushort) 0 : (ushort) rgqwBlockIDs.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAliveReply ) + cBuddiesSent * sizeof( ReplyBuddy ) + cBlocksSent * sizeof( ulong )
            int iSize = 32 + 16 + cBlocksSent * 8;
            for( int iBuddy = 0; iBuddy < cBuddiesSent; iBuddy++ )
            {
                iSize += rgReplyBuddies[ iBuddy ].Size();
            }
            return iSize;
        }        
    }

    //
    // Structure representing a request to take a user offline
    //  maps to P_DEAD_USER_MSG/Q_DEAD_USER_MSG
    //
    public class PresenceDeadUserMsg : XRLObject2
    {
        public PresenceDeadUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_DEAD_USER, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceDeadUserMsg )
            return 32 + 8;
        }        
    }

    //
    // Structure representing a request to change a user's state
    //  maps to P_STATE_MSG in xonline.x
    //
    // NOTE: Only allowed on the datacenter port
    //
    public class PresenceStateMsg : PresenceXrlObject
    {
        public PresenceStateMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_STATE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwState;            // See P_STATE_MASK_XXX
        public ulong            qwMatchSessionID;
        public ushort           cbTitleStuff;

        [WireInfo(SizeParam="cbTitleStuff")]
        public byte[]           rgbTitleStuff;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbTitleStuff = null == rgbTitleStuff ? (ushort) 0 : (ushort) rgbTitleStuff.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceStateMsg ) + cbTitleStuff
            return 32 + 22 + cbTitleStuff;
        }        
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            cbTitleStuff = rgbTitleStuff == null ? (ushort)0 : (ushort)rgbTitleStuff.Length;
            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(dwState);
            binaryWriter.Write(qwMatchSessionID);
            binaryWriter.Write(cbTitleStuff);
            binaryWriter.Write(rgbTitleStuff);
        }
    }
    

    //
    // Structure representing a rich presence state data
    //  maps to P_RICH_PRESENCE in xonline.x
    //
    public class RichPresence : WireData
    {
        public uint             titlePresence;
        
        public ushort           cContexts;
        public ushort           cProperties;

        [WireInfo(SizeParam="cContexts")]
        public GIContext[]      rgContexts;

        [WireInfo(SizeParam="cProperties")]
        public GIProperty[]     rgProps;

        public override int Size()
        {
            cContexts = rgContexts == null ? (ushort)0 : (ushort)rgContexts.Length;
            cProperties = rgProps == null ? (ushort)0 : (ushort)rgProps.Length;            
            
            // sizeof( RichPresence )
            int cb = 8;

            // add all the contexts
            cb += cContexts * 8;
            
            // add all the props
            if (cProperties > 0)
            {
                foreach (GIProperty prop in rgProps)
                {
                    cb += prop.Size();
                }
            }

            return cb;
        }        

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                titlePresence = binaryReader.ReadUInt32();
                cContexts = binaryReader.ReadUInt16();
                cProperties = binaryReader.ReadUInt16();
                rgContexts = new GIContext[cContexts];
                for (int i = 0; i < cContexts; ++i)
                {
                    rgContexts[i] = new GIContext();
                    rgContexts[i].ReadStream(binaryReader);
                }
                rgProps = new GIProperty[cProperties];
                for (int i = 0; i < cProperties; ++i)
                {
                    rgProps[i] = new GIProperty();
                    rgProps[i].ReadStream(binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_18, 
                    "Reached end of stream trying to read RichPresence", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            cContexts = rgContexts == null ? (ushort)0 : (ushort)rgContexts.Length;
            cProperties = rgProps == null ? (ushort)0 : (ushort)rgProps.Length;

            binaryWriter.Write(titlePresence);
            binaryWriter.Write(cContexts);
            binaryWriter.Write(cProperties);
            for (int i = 0; i < cContexts; ++i)
            {
                rgContexts[i].WriteStream(binaryWriter);
            }
            for (int i = 0; i < cProperties; ++i)
            {
                rgProps[i].WriteStream(binaryWriter);
            }
        }
    }

        
    //
    // Structure representing a request to change a user's state
    //  maps to P_STATE_MSG in xonline.x
    //
    // NOTE: Only allowed on the datacenter port
    //
    public class PresenceState2Msg : PresenceXrlObject
    {
        public PresenceState2Msg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_STATE_2, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwState;            // See P_STATE_MASK_XXX
        public ulong            qwMatchSessionID;

        public uint             dwTitleId;          // Xenon state now conveys title changes
        public uint             cbRichPresence;     // Count of RP data

        public ushort           cbMemcacheData;     // Count of memcache data
        
        public RichPresence     rpData;

        [WireInfo(SizeParam="cbMemcacheData")]
        public byte[] rgbMemcacheData;

        public override int Size()
        {
            cbMemcacheData = (rgbMemcacheData == null) ? (ushort)0 : (ushort)rgbMemcacheData.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceStateMsg ) + sizeof ( RichPresence ) + sizeof(rgbMemcacheData)
            int cb = 32 + 30 + rpData.Size() + cbMemcacheData;
            
            return cb;
        }        
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            cbMemcacheData = (rgbMemcacheData == null) ? (ushort)0 : (ushort)rgbMemcacheData.Length;
            
            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(dwState);
            binaryWriter.Write(qwMatchSessionID);
            binaryWriter.Write(dwTitleId);
            binaryWriter.Write(cbRichPresence);
            binaryWriter.Write(cbMemcacheData);
            rpData.WriteStream(binaryWriter);

            if (rgbMemcacheData != null)
            {
                binaryWriter.Write(rgbMemcacheData);
            }
        }
    }

    //
    // Structure representing a request to fetch a user's state
    //  maps to P_GET_STATE_MSG in xonline.x
    //
    // NOTE: Only allowed on the datacenter port
    //
    public class PresenceGetStateMsg : PresenceXrlObject
    {
        public PresenceGetStateMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_GET_STATE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( qwUserID )
            return 32 + 8;
        }        
        
    }

    //
    // Structure representing a reply to a PresenceGetStateMsg request
    //  maps to P_GET_STATE_MSG in xonline.x
    //
    // NOTE: Only allowed on the datacenter port
    //
    public class PresenceGetStateReplyMsg : PresenceXrlObject
    {
        public PresenceGetStateReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_GET_STATE_REPLY, this );
            presenceData = new RichPresence();
        }

        public BaseHeader       header;
        public HResult          hr;
        
        public uint             dwState;            // See P_STATE_MASK_XXX
        public ulong            qwMatchSessionID;

        public uint             dwTitleId;          // Xenon state now conveys title changes
        
        RichPresence            presenceData;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceStateMsg ) + sizeof ( RichPresence )
            int cb = 32 + 20 + presenceData.Size();

            return cb;
        }                
    }
    
    //
    // Structure representing a request to add a user to another user's friends list
    //  maps to P_ADD_MSG in xonline.x
    // 
    public class PresenceAddBuddyMsg : PresenceXrlObject
    {
        public PresenceAddBuddyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ADD, this );
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwBuddyID;
        public ushort           cbBuddyAcctName;
 
        [WireInfo(SizeParam="cbBuddyAcctName", NullTerminate=true)]
        public string           szBuddyAcctName; // ASCII Null terminated, only used if qwBuddyID == 0

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbBuddyAcctName = null == szBuddyAcctName ? (ushort) 0 : (ushort) Encoding.UTF8.GetByteCount( szBuddyAcctName );
            // add one for the null terminator
            cbBuddyAcctName ++; 

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAddBuddyMsg ) + cbBuddyAcctName
            return 32 + 18 + cbBuddyAcctName;
        }        
        
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header.ReadStream(binaryReader);
                qwSenderID = binaryReader.ReadUInt64();
                qwBuddyID = binaryReader.ReadUInt64();
                cbBuddyAcctName = binaryReader.ReadUInt16();

                string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(cbBuddyAcctName));
                int termPos = s.IndexOf((char)0);
                if (termPos > 0)
                {
                    szBuddyAcctName = s.Substring(0, s.IndexOf((char)0));
                }
                else if (termPos == -1)
                {
                    szBuddyAcctName = s;
                }
                else
                {
                    szBuddyAcctName = "";
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_19, 
                    "Reached end of stream trying to read PresenceAddBuddyMsg", e);
            }
            return this;
        }
     }

    //
    // Structure representing a request to add  users to another user's affiliates list
    //  maps to P_ADD_AFFILIATES_MSG in xonline.x
    // 
    public class PresenceAddAffiliatesMsg : PresenceXrlObject
    {
        public PresenceAddAffiliatesMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ADD_AFFILIATES, this );
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public uint             dwListFlag;
        public uint             dwTitleID;
        public ushort           cwAffiliates;
 
        [WireInfo(SizeParam="cwAffiliates")]
        public ulong[]          pqwAffiliates;
        
        public override int Size()
        {
            cwAffiliates = (pqwAffiliates == null) ? (ushort)0 : (ushort)pqwAffiliates.Length;
            
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAddAffiliatesMsg ) + cwAffiliates * sizeof(ulong);
            return 32 + 18 + (8 * cwAffiliates);
        }        
    }

    //
    // Structure representing a request to test if a user is on the sender's affiliates list
    //  maps to P_IS_AFFILIATE_MSG in xonline.x
    // 
    public class PresenceIsAffiliateMsg : PresenceXrlObject
    {
        public PresenceIsAffiliateMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_IS_AFFILIATE, this );
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwAffiliateID;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceIsAffiliateMsg );
            return 32 + 16;
        }        
    }

    //
    // Structure representing a reply to test if a user is on the sender's affiliates list
    //  maps to P_IS_AFFILIATE_REPLY_MSG in xonline.x
    // 
    public class PresenceIsAffiliateReplyMsg : PresenceXrlObject
    {
        public PresenceIsAffiliateReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_IS_AFFILIATE_REPLY, this );
        }

        public BaseHeader       header;
        public HResult          hr;
        public ulong            qwAffiliateID;
        public uint             dwListFlags;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceIsAffiliateReplyMsg );
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to obtain the sender's affiliates list
    //  maps to P_QUERY_AFFILIATES_MSG in xonline.x
    // 
    public class PresenceQueryAffiliatesMsg : PresenceXrlObject
    {
        public PresenceQueryAffiliatesMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_QUERY_AFFILIATES, this );
        }

        public BaseHeader       header;
        [WireInfo(HexString=true)]
        public ulong            qwSenderID;
        [WireInfo(HexString=true)]
        public uint             dwListFlags;
        public uint             cdwLimit;
        [WireInfo(HexString=true)]
        public uint             dwOnlineTitleID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceQueryAffiliatesMsg );
            return 32 + 20;
        }        
    }

    //
    // Structure representing a reply with the sender's affiliates list
    //  maps to P_QUERY_AFFILIATES_REPLY_MSG in xonline.x
    // 
    public class PresenceQueryAffiliatesReplyMsg : PresenceXrlObject
    {
        public PresenceQueryAffiliatesReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_QUERY_AFFILIATES_REPLY, this );
        }

        public BaseHeader       header;
        [WireInfo(HexString=true)]
        public HResult          hr;
        public uint             cdwResults;

        [WireInfo(SizeParam="cdwResults")]
        public QueryAffiliatesReplyData[]      rgResults;
        
        public override int Size()
        {
            cdwResults = rgResults == null ? (uint)0 : (uint)rgResults.Length;
            
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceQueryAffiliatesReplyMsg ) + cdwResults * sizeof( QueryAffiliatesReplyData );
            return (int)(32 + 8 + (cdwResults * 44));
        }        
        
         public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                header.ReadStream(binaryReader);
                hr = (uint)binaryReader.ReadInt32();
                cdwResults = (uint)binaryReader.ReadInt32();
                rgResults = new QueryAffiliatesReplyData[cdwResults];
                for (int i = 0; i < cdwResults; ++i)
                {
                    rgResults[i] = new QueryAffiliatesReplyData();
                    rgResults[i].ReadStream(binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_20, 
                    "Reached end of stream trying to read PresenceQueryAffiliatesReplyMsg", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            cdwResults = rgResults == null ? (uint)0 : (uint)rgResults.Length;

            header.WriteStream(binaryWriter);
            binaryWriter.Write(hr);
            binaryWriter.Write(cdwResults);
            for (int i = 0; i < cdwResults; ++i)
            {
                rgResults[i].WriteStream(binaryWriter);
            }
        }
    }


    //
    // Structure representing a request to add a user to another user's friends list
    //  maps to P_ADD_2_MSG in xonline.x
    // 
    public class PresenceAddBuddy2Msg : PresenceXrlObject
    {
        public PresenceAddBuddy2Msg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ADD_2, this );
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwBuddyID;
        public uint             dwMessageFlags;
        public ushort           cbDetails;
 
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string           szBuddyAcctName; // ASCII Null terminated, only used if qwBuddyID == 0

        [WireInfo(SizeParam="cbDetails")]
        public byte[]   rgbDetails;

        public MessageDetails details
        {
            get
            {
                if ((rgbDetails != null) && (rgbDetails.Length > 0))
                {
                    MessageDetails ret = new MessageDetails();
                    ret.ReadBytes(rgbDetails);
                    return ret;
                }
                else
                {
                    return null;
                }
            }
            set
            {
                if (value == null)
                {
                    rgbDetails = null;
                }
                else
                {
                    rgbDetails = (byte[])value;
                    cbDetails = (ushort)(rgbDetails.Length);
                }
            }
        }

        public override int Size()
        {
            // Get the correct sizes before we use them
            cbDetails = (null == rgbDetails) ? (ushort) 0 : (ushort) rgbDetails.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAddBuddy2Msg ) + cbDetails
            return 32 + 38 + cbDetails;
        }        
        
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwSenderID);
            binaryWriter.Write(qwBuddyID);
            binaryWriter.Write(dwMessageFlags);
            binaryWriter.Write(cbDetails);

            byte[] b;
            if (szBuddyAcctName != null)
            {
                b = Encoding.UTF8.GetBytes(szBuddyAcctName);
                binaryWriter.Write(b);
            }
            else
            {
                b = new byte[0];
            }

            // zero pad out to PresDefs.XONLINE_GAMERTAG_SIZE length
            for (int i = b.Length; i < PresDefs.XONLINE_GAMERTAG_SIZE; ++i)
            {
                binaryWriter.Write((byte)0);
            }

            if (rgbDetails != null)
            {
                binaryWriter.Write(rgbDetails);
            }
        }
     }

    //
    // Structure representing a request to remove a user from another user's friends list
    //  maps to P_DELETE_MSG in xonline.x
    // 
    public class PresenceDeleteBuddyMsg : PresenceXrlObject
    {
        public PresenceDeleteBuddyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_DELETE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwBuddyID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceDeleteBuddyMsg )
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to accept a friend request
    //  maps to P_ACCEPT_MSG in xonline.x
    // 
    public class PresenceAcceptBuddyMsg : PresenceXrlObject
    {
        public PresenceAcceptBuddyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_ACCEPT, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwBuddyID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAcceptBuddyMsg )
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to reject a friend request
    //  maps to P_REJECT_MSG in xonline.x
    // 
    public class PresenceRejectBuddyMsg : PresenceXrlObject
    {
        public PresenceRejectBuddyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_REJECT, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwBuddyID;
        public uint             dwNever;
        
        
        public bool fNever
        {
            get { return (dwNever == 0 ? false : true); }
            set { dwNever = (uint)(value ? 1 : 0); }
        }    

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceRejectBuddyMsg )
            return 32 + 20;
        }        
    }
    
    //
    // Structure representing a request to add a user to another user's mute list
    //  maps to old P_BLOCK_MSG in xonline.x
    // 
    public class PresenceMuteUserMsg : PresenceXrlObject
    {
        public PresenceMuteUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_MUTE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwBlockID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceMuteUserMsg )
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to remove a user from another user's mute list
    //  maps to old P_UNBLOCK_MSG in xonline.x
    // 
    public class PresenceUnmuteUserMsg : PresenceXrlObject
    {
        public PresenceUnmuteUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_UNMUTE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwBlockID; // If qwBlockID == 0, clear the entire block list

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceUnmuteUserMsg )
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to add a list of users to neverlist (block communications)
    // 
    public class AddUsersToNeverListMsg : PresenceXrlObject
    {
        public AddUsersToNeverListMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_ADD_USERS_TO_NEVERLIST, this);
        }

        public BaseHeader header;
        public ulong qwUserID;

        [WireInfo(Max = MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS)]
        public ushort cNeverListUserCount;

        [WireInfo(SizeParam = "cNeverListUserCount")]
        public ulong[] rgqwNeverListUsers;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof(qwUserID) + sizeof(cNeverListUserCount) + cNeverListUserCount * sizeof (ulong)
            return header.Size() + sizeof(ulong) + sizeof(ushort) + cNeverListUserCount*sizeof(ulong);
        }     
    }


    //
    // Structure representing a request to remove a list of users from neverlist (allow previously blocked communication)
    // 
    public class RemoveUsersFromNeverListMsg : PresenceXrlObject
    {
        public RemoveUsersFromNeverListMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_REMOVE_USERS_FROM_NEVERLIST, this);
        }

        public BaseHeader header;
        public ulong qwUserID;
        
        [WireInfo(Max = MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS)]
        public ushort cNeverListUserCount;

        [WireInfo(SizeParam = "cNeverListUserCount")]
        public ulong[] rgqwNeverListUsers;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof(qwUserID) + sizeof(cNeverListUserCount) + cNeverListUserCount * sizeof (ulong)
            return header.Size() + sizeof(ulong) + sizeof(ushort) + cNeverListUserCount * sizeof(ulong);
        }   
    }


    //
    // Structure representing a request to check if a given user can send communication to another user
    // 
    public class CanSendMessageToUsersMsg : PresenceXrlObject
    {
        public CanSendMessageToUsersMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_CAN_SEND_MESSAGE, this);
        }

        public BaseHeader header;
        public ulong qwUserID;

        [WireInfo(Max = MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS)]
        public ushort cUserListCount;

        [WireInfo(SizeParam = "cUserListCount")]
        public ulong[] rgqwUsers;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof(qwUserID) + sizeof(cUserListCount) + cUserListCount * sizeof (ulong)
            return header.Size() + sizeof(ulong) + sizeof(ushort) + cUserListCount * sizeof(ulong);
        }   
    }

    public class CanSendMessageToUsersResponse : PresenceXrlObject
    {
        public CanSendMessageToUsersResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_CAN_SEND_MESSAGE_REPLY, this);
        }

        public BaseHeader header;
        public ulong qwUserID;

        [WireInfo(Max = MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS)]
        public ushort cResponseListCount;

        [WireInfo(SizeParam = "cResponseListCount")]
        public uint[] rghrResponses;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof(qwUserID) + sizeof(cResponseListCount) + cResponseListCount * sizeof (uint)
            return header.Size() + sizeof(ulong) + sizeof(ushort) + cResponseListCount * sizeof(uint);
        } 
    }

    //
    // Structure representing a request to invite users to a game session
    //  maps to P_INVITE_MSG in xonline.x
    // 
    public class PresenceInviteUserMsg : PresenceXrlObject
    {
        public PresenceInviteUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_INVITE, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwMatchSessionID;
        public ushort           cInvitees;
 
        [WireInfo(SizeParam="cInvitees")]
        public ulong[]          rgqwInvitees;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cInvitees = null == rgqwInvitees ? (ushort) 0 : (ushort) rgqwInvitees.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceInviteUserMsg ) + cInvitees * sizeof( ulong )
            return 32 + 22 + cInvitees * 8;
        }        
    }

    //
    // Structure representing a request to invite users to a game session
    //  maps to P_INVITE_2_MSG in xonline.x
    // 
    public class PresenceInviteUser2Msg : PresenceXrlObject
    {
        public PresenceInviteUser2Msg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_INVITE_2, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwSenderContext;
        public uint             dwTitleID;
        public uint             dwMessageFlags;
        public ushort           cInvitees;
        public ushort           cbDetails;
 
        [WireInfo(SizeParam="cInvitees")]
        public ulong[]          rgqwInvitees;

        public MessageDetails   details;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cInvitees = null == rgqwInvitees ? (ushort) 0 : (ushort) rgqwInvitees.Length;
            cbDetails = null == details ? (ushort) 0 : (ushort) details.Size();

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceInviteUser2Msg ) + cInvitees * sizeof( ulong ) + cbDetails
            return 32 + 28 + cInvitees * 8 + cbDetails;
        }        
    }

    //
    // Structure representing a request to cancel an invitation to a game session
    //  maps to P_CANCEL_MSG in xonline.x
    // 
    public class PresenceCancelInviteMsg : PresenceXrlObject
    {
        public PresenceCancelInviteMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_CANCEL, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwMatchSessionID;
        public ushort           cInvitees;
 
        [WireInfo(SizeParam="cInvitees")]
        public ulong[]          rgqwInvitees;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cInvitees = null == rgqwInvitees ? (ushort) 0 : (ushort) rgqwInvitees.Length;

            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceCancelInviteMsg ) + cInvitees * sizeof( ulong )
            return 32 + 18 + cInvitees * 8;
        }        
    }

    //
    // Structure representing a request to answer an invitation to a game session
    //  maps to P_INVITE_ANSWER_MSG in xonline.x
    // 
    public class PresenceAnswerInviteMsg : PresenceXrlObject
    {
        public PresenceAnswerInviteMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_INVITE_ANSWER, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwHostID;
        public ulong            qwMatchSessionID;
        public ushort           wAnswer;          // See PINVITE_REPLY_XXX

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PresenceAnswerInviteMsg )
            return 32 + 26;
        }        
    }


    // Externally-callable Notification APIs /////////////////////////////////////////////////

    //
    // Structure representing a request to dequeue notification items on behalf of a user
    //  maps to Q_DEQUEUE_MSG in xonline.x
    //  
    public class NotificationDequeueMsg : XRLObject2
    {
        public NotificationDequeueMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DEQUEUE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           wQType;
        public uint             dwStartItemID;
        public ushort           wMaxItems;
        public uint             dwMaxTotalItemDataSize;

        public override int Size()
        {
            // sizeof( Q_DEQUEUE_MSG )
            return 52;
        }
    }


    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_LIST_CHANGE
    //
    public class ListChangeItem : WireData
    {
        public uint        dwListVersion;
        public ulong       qwTargetID;
        public ushort      wOperationID;
        public HResult     hr;
        public ushort      cbTargetAcctName;
        
        [WireInfo(SizeParam="cbTargetAcctName")]  // ASCII string null terminated
        public string      szTargetAcctName;

        public override int Size()
        {
            cbTargetAcctName = (szTargetAcctName == null) ? (ushort)0 : (ushort)Encoding.UTF8.GetByteCount(szTargetAcctName);

            // sizeof( Q_LIST_ITEM ) + wItemLen
            return 20 + cbTargetAcctName;
        }        
    };

    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_PRESENCE
    //
    public class PresenceItem : WireData
    {
        public ulong      qwBuddyID;
        public uint       dwTitleID;
        public uint       dwState;
        public ulong      qwMatchSessionID;
        public ushort     cbNickname;
        public ushort     cbTitleStuff;
        
        [WireInfo(SizeParam="cbNickname")]
        public byte[]     rgbNickName;
        
        [WireInfo(SizeParam="cbTitleStuff")]
        public byte[]     rgbTitleStuff;

        public override int Size()
        {
            cbNickname = (rgbNickName == null) ? (ushort)0 : (ushort)rgbNickName.Length;
            cbTitleStuff = (rgbTitleStuff == null) ? (ushort)0 : (ushort)rgbTitleStuff.Length;
            
            // sizeof( PresenceItem ) + cbNickname + cbTitleStuff
            return 28 + cbNickname + cbTitleStuff;
        }        
    };

    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_INVITE
    //
    public class InvitationItem : WireData
    {
        public ulong      qwHostID;
        public ulong      qwMatchSessionID;
        public uint       dwTitleID;
        public ulong      ftSent;

        public override int Size()
        {
            // sizeof( InvitationItem ) 
            return 28;
        }        
    };

    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_INVITE_ANSWER
    //
    public class InvitationAnswerItem : WireData   
    {
        public ulong      qwInviteeID;
        public ulong      qwMatchSessionID;
        public ulong      ftSent;
        public ushort     wAnswer;

        public override int Size()
        {
            // sizeof( InvitationAnswerItem ) 
            return 26;
        }        
    };


    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_PEER_PRESENCE
    //
    public class PeerPresenceItem : WireData
    {
        public ulong      qwUserID;
        public uint       dwTitleID;
        public uint       dwState;
        public ulong      qwMatchSessionID;
        public ushort     cbTitleStuff;
        
        [WireInfo(SizeParam="cbTitleStuff")]
        public byte[]     rgbTitleStuff;

        public override int Size()
        {
            cbTitleStuff = (rgbTitleStuff == null) ? (ushort)0 : (ushort)rgbTitleStuff.Length;

            // sizeof( PeerPresenceItem ) + cbTitleStuff
            return 26 + cbTitleStuff;
        }        
    };

    //
    // Structure representing a single list item in a NotificationListItem
    //  object. This structure is serialized into rgbItemData for 
    //  queues of type PQUEUE_PRESENCE_2
    //
    public class Presence2Item : WireData
    {
        public ulong            qwUserID;
        public uint             dwTitleID;
        public uint             dwState;
        public ulong            qwMatchSessionID;
        public uint             mtUserTime;
        
        public ushort           cbRichPresence;
        public ushort           cbrpData;

        [WireInfo(SizeParam="cbRichPresence")]
        public string           szRichPresence;        
        
        [WireInfo(SizeParam="cbData", Serialize=false)]
        public RichPresence     rpData;

        public override int Size()
        {
            cbRichPresence = (szRichPresence == null) ? (ushort)0 : (ushort)Encoding.UTF8.GetByteCount(szRichPresence);
            cbrpData = (ushort)rpData.Size();
            
            // sizeof( Presence2Item ) + cbRichPresence + cbData
            return 32 + cbRichPresence + rpData.Size();
        }        

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                qwUserID = binaryReader.ReadUInt64();
                dwTitleID = binaryReader.ReadUInt32();
                dwState = binaryReader.ReadUInt32();
                qwMatchSessionID = binaryReader.ReadUInt64();
                mtUserTime = binaryReader.ReadUInt32();
                cbRichPresence = binaryReader.ReadUInt16();
                cbrpData = binaryReader.ReadUInt16();
                byte[] byteString = binaryReader.ReadBytes(cbRichPresence);
                szRichPresence = new UTF8Encoding().GetString(byteString);

                if (cbrpData > 0)
                {
                    rpData = new RichPresence();
                    rpData.ReadStream(binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_21, 
                    "Reached end of stream trying to read Presence2Item", e);
            }

            return this;
        }        

        public override void WriteStream( BinaryWriter binaryWriter )
        {          
            // Implement a little trickery. To the client, rgbData is an array of bytes with 
            //  cbData as the SizeParam. Set the size properly here since WireData won't
            if (null != rpData)
            {
                cbrpData = (ushort)rpData.Size();
            }
            else
            {
                cbrpData = 0;
            }

            byte[] b;
            if (szRichPresence != null)
            {
                b = new UTF8Encoding().GetBytes(szRichPresence);
            }
            else
            {
                b = new byte[0];
            }

            binaryWriter.Write(qwUserID);
            binaryWriter.Write(dwTitleID);
            binaryWriter.Write(dwState);
            binaryWriter.Write(qwMatchSessionID);
            binaryWriter.Write(mtUserTime);

            // fixup cbRichPresence before we write it
            cbRichPresence = (ushort)b.Length;

            binaryWriter.Write(cbRichPresence);
            binaryWriter.Write(cbrpData);
            if (szRichPresence != null)
            {
                binaryWriter.Write(b);
            }

        }
    };

    //
    // Structure representing a single list item in a dequeue response
    //  maps to Q_LIST_ITEM in xonline.x
    //
    public class NotificationListItem : WireData
    {
        public uint             dwItemID;
        public ushort           wItemLen;
 
        [WireInfo(SizeParam="wItemLen")]
        public byte[]           rgbItemData;

        public override int Size()
        {
            // Get the correct sizes before we use them
            wItemLen = null == rgbItemData ? (ushort) 0 : (ushort) rgbItemData.Length;

            // sizeof( Q_LIST_ITEM ) + wItemLen
            return 6 + wItemLen;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                dwItemID = binaryReader.ReadUInt32();
                wItemLen = binaryReader.ReadUInt16();
                rgbItemData = binaryReader.ReadBytes(wItemLen);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_22, 
                    "Reached end of stream trying to read NotificationListItem", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            wItemLen = rgbItemData == null? (ushort)0 : (ushort)rgbItemData.Length;

            binaryWriter.Write(dwItemID);
            binaryWriter.Write(wItemLen);
            binaryWriter.Write(rgbItemData);
        }

    }
    
    //
    // Structure representing reply to a request to dequeue notification items on behalf of a user
    //  maps to Q_LIST_REPLY_MSG in xonline.x
    //  
    public class NotificationDequeueReply : XRLObject2
    {
        public NotificationDequeueReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_LIST_REPLY,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           wQType;
        public HResult          hr;
        public uint             dwNextItemID;
        public ushort           wQLeft;
        public ushort           wNumItems;
        public uint             dwTotalItemDataSize;
        public uint             cQVals;
 
        [WireInfo(SizeParam="cQVals")]
        public uint[]           rgdwQVals;

        [WireInfo(SizeParam="wNumItems")]
        public NotificationListItem[] rgListItems;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cQVals = null == rgdwQVals ? (uint) 0 : (uint) rgdwQVals.Length;
            wNumItems = null == rgListItems ? (ushort) 0 : (ushort) rgListItems.Length;

            // sizeof( Q_LIST_REPLY_MSG ) + ( cQVals * sizeof( DWORD ) )
            int iSize = 62 + ( (int) cQVals * 4 );

            // Add up the size of the list items
            for( int iItem = 0; iItem < wNumItems; iItem++ )
            {
                iSize += rgListItems[ iItem ].Size();
            }
 
            return iSize;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                // constructor for this class already constructed the header
                header.ReadStream(binaryReader);
                qwUserID = binaryReader.ReadUInt64();
                wQType = binaryReader.ReadUInt16();
                hr = binaryReader.ReadUInt32();
                dwNextItemID = binaryReader.ReadUInt32();
                wQLeft = binaryReader.ReadUInt16();
                wNumItems = binaryReader.ReadUInt16();
                dwTotalItemDataSize = binaryReader.ReadUInt32();
                cQVals = binaryReader.ReadUInt32();
                rgdwQVals = new uint[cQVals];
                for (int i = 0; i < cQVals; ++i)
                {
                    rgdwQVals[i] = binaryReader.ReadUInt32();
                }
                rgListItems = new NotificationListItem[wNumItems];
                for (int i = 0; i < wNumItems; ++i)
                {
                    rgListItems[i] = new NotificationListItem();
                    rgListItems[i].ReadStream(binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_23, 
                    "Reached end of stream trying to read NotificationDequeueReply", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            cQVals = rgdwQVals == null ? (uint)0 : (uint)rgdwQVals.Length;
            wNumItems = rgListItems == null ? (ushort)0 : (ushort)rgListItems.Length;

            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(wQType);
            binaryWriter.Write(hr);
            binaryWriter.Write(dwNextItemID);
            binaryWriter.Write(wQLeft);
            binaryWriter.Write(wNumItems);
            binaryWriter.Write(dwTotalItemDataSize);
            binaryWriter.Write(cQVals);
            for (int i = 0; i < cQVals; ++i)
            {
                binaryWriter.Write(rgdwQVals[i]);
            }
            for (int i = 0; i < wNumItems; ++i)
            {
                rgListItems[i].WriteStream(binaryWriter);
            }
        }

    }

    public class NotificationDequeueReply2 : XRLObject2
    {
        public NotificationDequeueReply2()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_LIST_REPLY_2,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ushort           wQType;
        public HResult          hr;
        public uint             dwNextItemID;
        public ushort           wQLeft;
        public ushort           wNumItems;
        public uint             dwTotalItemDataSize;
        public uint             cQVals;
 
        [WireInfo(ArraySize=PresDefs.XONLINE_PRESENCE_LOCALE_SIZE)]
        public string           szLocale;

        [WireInfo(SizeParam="cQVals")]
        public uint[]           rgdwQVals;

        [WireInfo(SizeParam="wNumItems")]
        public NotificationListItem[] rgListItems;

        public override int Size()
        {
            // Get the correct sizes before we use them
            cQVals = null == rgdwQVals ? (uint) 0 : (uint) rgdwQVals.Length;
            wNumItems = null == rgListItems ? (ushort) 0 : (ushort) rgListItems.Length;

            // sizeof( Q_LIST_REPLY_MSG ) + ( cQVals * sizeof( DWORD ) )
            // we continue to use Q_LIST_REPLY_MSG size rather than Q_LIST_REPLY_2 size, so that writestream serializes this the same way.
            int iSize = 62 + ( (int) cQVals * 4 );

            // Add up the size of the list items
            for( int iItem = 0; iItem < wNumItems; iItem++ )
            {
                iSize += rgListItems[ iItem ].Size();
            }
 
            return iSize;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                // constructor for this class already constructed the header
                header.ReadStream(binaryReader);
                qwUserID = binaryReader.ReadUInt64();
                wQType = binaryReader.ReadUInt16();
                hr = binaryReader.ReadUInt32();
                dwNextItemID = binaryReader.ReadUInt32();
                wQLeft = binaryReader.ReadUInt16();
                wNumItems = binaryReader.ReadUInt16();
                dwTotalItemDataSize = binaryReader.ReadUInt32();
                cQVals = binaryReader.ReadUInt32();
                rgdwQVals = new uint[cQVals];
                string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(PresDefs.XONLINE_PRESENCE_LOCALE_SIZE));
                int termPos = s.IndexOf((char)0);
                if (termPos > 0)
                {
                    szLocale = s.Substring(0, s.IndexOf((char)0));
                }
                else if (termPos == -1)
                {
                    szLocale = s;
                }
                else
                {
                    szLocale = null;
                }                
                for (int i = 0; i < cQVals; ++i)
                {
                    rgdwQVals[i] = binaryReader.ReadUInt32();
                }
                rgListItems = new NotificationListItem[wNumItems];
                for (int i = 0; i < wNumItems; ++i)
                {
                    rgListItems[i] = new NotificationListItem();
                    rgListItems[i].ReadStream(binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_23, 
                    "Reached end of stream trying to read NotificationDequeueReply", e);
            }
            return this;
        }

        // write stream does not include the szLocale field.  szLocale is an internal only field.
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup array lengths
            cQVals = rgdwQVals == null ? (uint)0 : (uint)rgdwQVals.Length;
            wNumItems = rgListItems == null ? (ushort)0 : (ushort)rgListItems.Length;

            header.WriteStream(binaryWriter);
            binaryWriter.Write(qwUserID);
            binaryWriter.Write(wQType);
            binaryWriter.Write(hr);
            binaryWriter.Write(dwNextItemID);
            binaryWriter.Write(wQLeft);
            binaryWriter.Write(wNumItems);
            binaryWriter.Write(dwTotalItemDataSize);
            binaryWriter.Write(cQVals);
            for (int i = 0; i < cQVals; ++i)
            {
                binaryWriter.Write(rgdwQVals[i]);
            }
            for (int i = 0; i < wNumItems; ++i)
            {
                rgListItems[i].WriteStream(binaryWriter);
            }
        }
    }

    public class PurgeUserRequest : PresenceXrlObject
    {
        public PurgeUserRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_PURGE_USER, this);
        }
        
        public BaseHeader header;
        public ulong puid;
                
        public override int Size()
        {
            return header.Size() + 8;
        }        
    }
    
    public class PurgeUserResponse : PresenceXrlObject
    {
        public PurgeUserResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_PURGE_USER_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;
                
        public override int Size()
        {
            return header.Size() + 20;
        }        
    }
    
    public class WebAliveRequest : PresenceXrlObject
    {
        public WebAliveRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_WEB_ALIVE, this);
        }
        
        public BaseHeader header;
        public ulong puid;
                
        public override int Size()
        {
            return header.Size() + 8;
        }        
    }
    
    public class WebAliveResponse : PresenceXrlObject
    {
        public WebAliveResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_WEB_ALIVE_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        public ulong puid;
                
        public override int Size()
        {
            return header.Size() + 12;
        }        
    }

    public class WebAlive2Request : PresenceXrlObject
    {
        public WebAlive2Request()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_WEB_ALIVE2, this);
        }

        public BaseHeader header;
        public ulong puid;
        public uint titleId;

        public override int Size()
        {
            return header.Size() + 12;
        }
    }

    public class WebFriendsRequest : PresenceXrlObject
    {
        public WebFriendsRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_WEB_FRIENDS, this);
        }
        
        public BaseHeader header;
        public ulong puid;
        
        
        public override int Size()
        {
            return header.Size() + 8;
        }        
    }    
    
    public class WebFriendsResponse : PresenceXrlObject
    {
        public WebFriendsResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_WEB_FRIENDS_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        public ulong puid;
        public uint version;
        public uint cdwFriends;

        [WireInfo(SizeParam="cdwFriends")]
        public WebFriendsData[] rgFriends;
        
        public override int Size()
        {
            cdwFriends = (rgFriends == null) ? 0 : (uint)rgFriends.Length;
            
            int cbFriends = 0;
            for (int iFriend = 0; iFriend < cdwFriends; iFriend++)
            {
                cbFriends += rgFriends[iFriend].Size();
            }
            
            return header.Size() + 20 + cbFriends;
        }        
    }
    
    public class WebFriendsData : PresenceXrlObject
    {
        public ulong Puid;
        public uint FriendStatus;
        public uint OnlineState;
        public uint TitleId;
        public uint mtLastActive;
        public ushort StateDataLen;
        public uint RPDataLen;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;

        [WireInfo(SizeParam="StateDataLen")]
        public byte[] StateData;
        
        [WireInfo(SizeParam="RPDataLen")]
        public byte[] RPData;
        
        public override int Size()
        {
            StateDataLen = (StateData == null) ? (ushort)0 : (ushort)StateData.Length;
            RPDataLen = (RPData == null) ? (ushort)0 : (ushort)RPData.Length;

            return 46 + (int)RPDataLen + (int)StateDataLen;
        }        
    }

    public class GetFriendsLimitedPresenceRequest : PresenceXrlObject
    {
        public GetFriendsLimitedPresenceRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_LIMITED_PRESENCE, this);
        }
        
        public BaseHeader header;
        public ulong puid;
        
        
        public override int Size()
        {
            return header.Size() + 8;
        }        
    }    
    
    public class GetFriendsLimitedPresenceResponse : PresenceXrlObject
    {
        public GetFriendsLimitedPresenceResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_LIMITED_PRESENCE_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        public ulong puid;
        public uint cdwFriends;
        [WireInfo(SizeParam="cdwFriends")]
        public GetFriendsLimitedPresenceData[] rgFriends;
        
        public override int Size()
        {
            cdwFriends = (rgFriends == null) ? 0 : (uint)rgFriends.Length;
            
            int cbFriends = 0;
            for (int iFriend = 0; iFriend < cdwFriends; iFriend++)
            {
                cbFriends += rgFriends[iFriend].Size();
            }

            return header.Size() + 16 + cbFriends;
        }        
    }
    
    public class GetFriendsLimitedPresenceData : PresenceXrlObject
    {
        public ulong Puid;
        public uint FriendStatus;
        public uint OnlineState;
        public uint TitleId;
        public uint mtLastSeen;
        [WireInfo(ArraySize = PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;
        public override int Size()
        {
            return 24 + PresDefs.XONLINE_GAMERTAG_SIZE;
        }
    }

    public class GetFriendsNoPresenceRequest : PresenceXrlObject
    {
        public GetFriendsNoPresenceRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_NO_PRESENCE, this);
        }
        
        public BaseHeader header;
        public ulong puid;
        
        
        public override int Size()
        {
            return header.Size() + 8;
        }        
    }

    public class GetFriendsNoPresenceResponse : PresenceXrlObject
    {
        public GetFriendsNoPresenceResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_NO_PRESENCE_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        public ulong puid;
        public uint cdwFriends;

        [WireInfo(SizeParam="cdwFriends")]
        public GetFriendsNoPresenceData[] rgFriends;
        
        public override int Size()
        {
            cdwFriends = (rgFriends == null) ? 0 : (uint)rgFriends.Length;
            
            int cbFriends = 0;
            for (int iFriend = 0; iFriend < cdwFriends; iFriend++)
            {
                cbFriends += rgFriends[iFriend].Size();
            }
            
            return header.Size() + 16 + cbFriends;
        }        
    }

    public class GetFriendsNoPresenceData : PresenceXrlObject
    {
        public ulong Puid;
        public uint FriendStatus;
        public override int Size()
        {
            return 12;
        }
    }

    public class GetFriendsListRequest : PresenceXrlObject
    {
        public GetFriendsListRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_LIST, this);
        }
        
        public BaseHeader header;
        public ulong qwSender;
        public ulong qwTarget;
        
        
        public override int Size()
        {
            return header.Size() + 16;
        }        
    }    
    
    public class GetFriendsListResponse : PresenceXrlObject
    {
        public GetFriendsListResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_FRIENDS_LIST_REPLY, this);
        }
        
        public BaseHeader header;
        public HResult hr;
        public ulong puid;
        public uint version;
        public uint cdwFriends;

        [WireInfo(SizeParam="cdwFriends")]
        public GetFriendsListData[] rgFriends;
        
        public override int Size()
        {
            cdwFriends = (rgFriends == null) ? 0 : (uint)rgFriends.Length;

            int cbFriends = 0;
            for (int iFriend = 0; iFriend < cdwFriends; iFriend++)
            {
                cbFriends += rgFriends[iFriend].Size();
            }
            
            return header.Size() + 20 + cbFriends;
        }        
    }
    
    public class GetFriendsListData : PresenceXrlObject
    {
        public ulong Puid;
        public uint FriendStatus;
        public uint OnlineState;
        public uint TitleId;
        public uint mtLastActive;
        public ushort StateDataLen;
        public uint RPDataLen;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;

        [WireInfo(SizeParam="StateDataLen")]
        public byte[] StateData;
        
        [WireInfo(SizeParam="RPDataLen")]
        public byte[] RPData;
        
        public override int Size()
        {
            StateDataLen = (StateData == null) ? (ushort)0 : (ushort)StateData.Length;
            RPDataLen = (RPData == null) ? (ushort)0 : (ushort)RPData.Length;
            
            return 46 + (int)RPDataLen + (int)StateDataLen;
        }        
    }
                
    public class GetPresenceInfoRequest : PresenceXrlObject
    {
        public GetPresenceInfoRequest()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_GET_PRESENCE_INFO, this);
        }
        
        public BaseHeader header;
        public uint dwContext;
        public ulong qwSenderID;
        public uint cdwUsers;
        
        [WireInfo(SizeParam="cdwUsers")]
        public ulong[] rgUsers;        
        
        public override int Size()
        {
            cdwUsers = (rgUsers == null) ? 0 : (uint)rgUsers.Length;
            
            return header.Size() + 16 + ((int)cdwUsers * 8);
        }        
    }    
    
    public class PresenceInfoResponse : PresenceXrlObject
    {
        public PresenceInfoResponse()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_PRESENCE_INFO_REPLY, this);
        }
        
        public BaseHeader header;
        public uint dwContext;
        public ulong qwSenderID;
        public uint cdwUsers;
        
        [WireInfo(SizeParam="cdwUsers")]
        public PresenceInfoData[] rgUsers;        
        
        public override int Size()
        {
            cdwUsers = (rgUsers == null) ? 0 : (uint)rgUsers.Length;

            int cbUsers = 0;
            for (int iUser = 0; iUser < cdwUsers; iUser++)
            {
                cbUsers += rgUsers[iUser].Size();
            }
            
            return header.Size() + 16 + cbUsers;
        }        
    }    
    
    public class PresenceInfoData : PresenceXrlObject
    {
        public ulong Puid;
        public uint OnlineState;
        public uint TitleId;
        public uint mtLastActive;
        public ulong qwSessionID;
        public ushort StateDataLen;
        public uint RPDataLen;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;

        [WireInfo(SizeParam="StateDataLen")]
        public byte[] StateData;
        
        [WireInfo(SizeParam="RPDataLen")]
        public byte[] RPData;
        
        public override int Size()
        {
            StateDataLen = (StateData == null) ? (ushort)0 : (ushort)StateData.Length;
            RPDataLen = (RPData == null) ? (ushort)0 : (ushort)RPData.Length;

            return 50 + (int)RPDataLen + (int)StateDataLen;
        }        
    }
        
    //
    // Structure representing a request to invalidate a user's cached data
    //  maps to PMSG_INVALIDATE_USER
    //
    public class InvalidateUserMsg : PresenceXrlObject
    {
        public InvalidateUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_INVALIDATE_USER, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( InvalidateUserMsg )
            return 32 + 8;
        }        
    }

    //
    // Structure representing a request to obtain a users xnaddr info
    //  maps to PMSG_PEER_SESSION
    //
    public class PeerSessionMsg : PresenceXrlObject
    {
        public PeerSessionMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_PEER_SESSION, this );
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public ulong            qwHostID;       

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PeerSessionMsg )
            return 32 + 16;
        }        
    }

    //
    // Structure representing a request to obtain a users xnaddr info
    //  maps to PMSG_PEER_SESSION_REPLY
    //
    public class PeerSessionReplyMsg : PresenceXrlObject
    {
        public PeerSessionReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_PEER_SESSION_REPLY, this );
        }

        public BaseHeader       header;

        public uint dwTitleID;
        public uint dwTitleVersion;
        public uint dwTitleRegion;

        public XNADDR xnaddr;
        [WireInfo(ArraySize=8)]
        public byte[] xkid;
        [WireInfo(ArraySize=16)]
        public byte[] xnkey;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( PeerSessionReplyMsg )
            return 32 + 12 + 36 + 8 + 16;
        }        
    }


    //
    // Structure representing a request to lookup a user's PUID via gamertag
    //  maps to PMSG_FIND_USER
    //
    public class FindUserMsg : PresenceXrlObject
    {
        public FindUserMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USER, this );
        }

        public BaseHeader       header;
        
        public ulong            qwUserID;       // User making the request

        public ulong            qwFindID;       // User to be found
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string           szGamerTag;     // Gamertag to be found

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( FindUserMsg )
            return 32 + 16 + PresDefs.XONLINE_GAMERTAG_SIZE;
        }        
    }

    //
    // Structure representing a reply to lookup a user's PUID by gamertag
    //  maps to PMSG_FIND_USER_REPLY
    //
    public class FindUserReplyMsg : PresenceXrlObject
    {
        public FindUserReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USER_REPLY, this );
        }

        public BaseHeader       header;
        
        public ulong            qwFoundID;      // User found - 0 if not found
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string           szGamerTag;     // Gamertag found - only valid if qwUserID is not 0

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( FindUserMsg )
            return 32 + 8 + PresDefs.XONLINE_GAMERTAG_SIZE;
        }        
    }

    public class FindUsersData : PresenceXrlObject
    {
        public ulong qwUserID;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string szGamerTag;

        public override int Size()
        {
            return 24;
        }        
    }
    
    //
    // Structure representing a request to lookup a user's PUID via gamertag
    //  maps to PMSG_FIND_USER
    //
    public class FindUsersMsg : PresenceXrlObject
    {
        public FindUsersMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USERS, this );
        }
        
        public FindUsersMsg(uint cdwQueries)
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USERS, this );
            this.cdwQueries = cdwQueries;
            rgQueries = new FindUsersData[cdwQueries];
        }

        public BaseHeader header;
        
        public ulong qwUserID;       // User making the request

        [WireInfo(Min=1, Max=PresDefs.MAX_FIND_USERS_REQUESTS)]
        public uint cdwQueries;

        [WireInfo(SizeParam="cdwQueries")]
        public FindUsersData[] rgQueries;

        public override int Size()
        {
            cdwQueries = (rgQueries == null) ? 0 : (uint)rgQueries.Length;
            
            // sizeof( BASE_MSG_HEADER ) + sizeof( FindUsersMsg ) + ( cdwQueries * sizeof( FindUsersData ) )
            return 32 + 12 + (24 * (int)cdwQueries);
        }        
    }

    //
    // Structure representing a reply to lookup a user's PUID by gamertag
    //  maps to PMSG_FIND_USER_REPLY
    //
    public class FindUsersReplyMsg : PresenceXrlObject
    {
        public FindUsersReplyMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USERS_REPLY, this );
        }
        
        public FindUsersReplyMsg(uint cdwResults)
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_FIND_USERS_REPLY, this );
            this.cdwResults = cdwResults;
            rgResults = new FindUsersData[cdwResults];
        }

        public BaseHeader       header;

        public uint cdwResults;
        
        [WireInfo(SizeParam="cdwResults")]
        public FindUsersData[] rgResults;

        public override int Size()
        {
            cdwResults = (rgResults == null) ? 0 : (uint)rgResults.Length;
            
            // sizeof( BASE_MSG_HEADER ) + sizeof( FindUserMsg ) + ( cdwResults * sizeof( FindUsersData ) )
            return 32 + 4 + (24 * (int)cdwResults);
        }        
    }

    //
    // Structure representing a request to ick a user off the system
    //  maps to PMSG_KICK
    //
    public class KickMsg : PresenceXrlObject
    {
        public BaseHeader  header;
        public ulong       qwUserID;
        public uint        fFlushTickets;

        public KickMsg()
        {
            header = new BaseHeader( P_MSG_TYPES.PMSG_KICK, this );
        }

        public override int Size()
        {
            return header.Size() + 12;
        }
    }
    

} // namespace XBOX.Online.Protocol.Presence
