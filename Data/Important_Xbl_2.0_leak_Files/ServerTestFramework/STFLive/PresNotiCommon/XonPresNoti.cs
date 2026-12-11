// XonPresNoti.cs
//
//  Duplication of constants found in Presence and Notification
//  sectoin of Xonlinep.h
//
//  NOTE: Does not include internal constants not usefull for testing purposes.

using System;


namespace ServerTestFramework.LiveService.PresNotiCommon
{
    //////////////////////////////////////
    // XonPresNoti
    //
    //  Container for constants
    //
    public class XonPresNoti
    {
        // XPNF Service Urls
        // -----------------
        public static readonly string PRESENCE_URL    = "/xpnfront/xpresence.srf";
        public static readonly string NOIFICATION_URL = "/xpnfront/xnotification.srf";
        public static readonly string TEAMS_URL       = "/xpnfront/xteams.srf";
        public static readonly string MESSAGING_URL   = "/xpnfront/xmessaging.srf";
        public static readonly string STATE_URL       = "/xpnfront/state.ashx";

        // Current protocol versions
        // -------------------------
        public const uint   CURRENT_XPPROTOCOL_VER = 0x00010000; // v1.0
        public const ushort PresProt_VER_MAJOR = 1;
        public const ushort PresProt_VER_MINOR = 0;

        // Current service versions
        // ------------------------
        public const uint   PRESENCE_SERVICE_VER = 0x00010000; //  1 = XONLINE_PRESENCE_SERVICE
        public const ushort PresServ_VER_MAJOR = 1;
        public const ushort PresServ_VER_MINOR = 0;
        public const uint MESSAGING_SERVICE_VER  = 0x00010000; // 18 = XONLINE_MESSAGING_SERVICE
        public const ushort MessServ_VER_MAJOR = 1;
        public const ushort MessServ_VER_MINOR = 0;
        public const uint TEAM_SERVICE_VER       = 0x00010000; // 19 = XONLINE_TEAM_SERVICE
        public const ushort TeamServ_VER_MAJOR = 1;
        public const ushort TeamServ_VER_MINOR = 0;

        // Presence Message Types (IDs)
        // ----------------------------
        // ... Incoming
        public const uint PMSG_HELLO              = 1000;
        public const uint PMSG_ALIVE              = 1001;
        public const uint PMSG_SYNC               = 1002;
        public const uint PMSG_REFRESH            = 1003;
        public const uint PMSG_ADD                = 1004;
        public const uint PMSG_DELETE             = 1005;
        public const uint PMSG_ACCEPT             = 1006;
        public const uint PMSG_REJECT             = 1007;
        public const uint PMSG_BLOCK              = 1008;
        public const uint PMSG_UNBLOCK            = 1009;
        public const uint PMSG_INVITE             = 1010;
        public const uint PMSG_CANCEL             = 1011;
        public const uint PMSG_INVITE_ANSWER      = 1012;
        public const uint PMSG_NICKNAME           = 1013;
        public const uint PMSG_STATE              = 1014;
        public const uint PMSG_DEAD_XBOX          = 1015;
        public const uint PMSG_DEAD_SG            = 1016;
        public const uint PMSG_DEAD_USER          = 1024;
        public const uint PMSG_ALIVE_2            = 1025;
        public const uint PMSG_WEB_FRIENDS        = 1026;
        public const uint PMSG_WEB_ALIVE          = 1027;
        public const uint PMSG_PEER_SESSION       = 1031;
        public const uint PMSG_TEAM_LIST_TEAMS    = 1032;
        public const uint PMSG_TEAM_LIST_MEMBERS  = 1033;
        public const uint PMSG_TEAM_CREATE        = 1034;
        public const uint PMSG_TEAM_DELETE        = 1035;
        public const uint PMSG_TEAM_REMOVE        = 1036;
        public const uint PMSG_TEAM_MANAGE_TEAM   = 1037;
        public const uint PMSG_TEAM_MANAGE_MEMBER = 1038;
        public const uint PMSG_TEAM_RECRUIT       = 1039;
        public const uint PMSG_TEAM_JOIN          = 1040;
        public const uint PMSG_TEAM_GET_TICKET    = 1041;
        public const uint PMSG_PEER_SUBSCRIBE     = 1042;
        public const uint PMSG_PEER_UNSUBSCRIBE   = 1043;
        public const uint PMSG_WATCH_START        = 1044;
        public const uint PMSG_WATCH_STOP         = 1045;
        public const uint PMSG_ADD_2              = 1046;
        public const uint PMSG_INVITE_2           = 1047;
        public const uint PMSG_ALIVE_INTERNAL     = 1048;
        public const uint PMSG_STATE_2            = 1049;
        public const uint PMSG_GET_STATE          = 1050;
        public const uint PMSG_TEAM_CREATE_TEAM_XE= 1051;
        public const uint PMSG_TEAM_MANAGE_TEAM_XE= 1052;
        public const uint PMSG_ADD_AFFILIATES     = 1053;
        public const uint PMSG_IS_AFFILIATE       = 1054;
        public const uint PMSG_QUERY_AFFILIATES         = 1055;
        public const uint PMSG_GET_PRESENCE_INFO        = 1056;
        public const uint PMSG_PRESENCE_INFO_REPLY             = 1057;
        public const uint PMSG_INVALIDATE_USER          = 1058;
        public const uint PMSG_FIND_USER                = 1059;
        public const uint PMSG_CHECK_TITLE_MESSAGES     = 1060;
        public const uint PMSG_TEAM_LIST_USER_TEAMS     = 1061;
        public const uint PMSG_USER_PRE_MIGRATION            = 1062;
        public const uint PMSG_USER_FULL_MIGRATION           = 1063;
        public const uint PMSG_LOGON_CHECK                   = 1064;
        public const uint PMSG_FIND_USERS                    = 1065;
        public const uint PMSG_ALIVE_INTERNAL_2              = 1066;
        public const uint PMSG_PEER_SUBSCRIBE_EX             = 1067;
        public const uint PMSG_PURGE_USER                    = 1068;
        public const uint PMSG_GET_FRIENDS_LIST              = 1069;
        public const uint PMSG_WEB_ALIVE2                    = 1075;
        public const uint PMSG_FRIENDSLIST_NO_PRECENSE  = 1076;
        public const uint PMSG_FRIENDSLIST_LIMITED_PRECENSE  = 1077;

        // ... Outgoing
        public const uint PMSG_ALIVE_REPLY              = 1101;
        public const uint PMSG_SYNC_REPLY               = 1102;
        public const uint PMSG_WEB_FRIENDS_REPLY        = 1103;
        public const uint PMSG_WEB_ALIVE_REPLY          = 1104;
        public const uint PMSG_PEER_SESSION_REPLY       = 1105;
        public const uint PMSG_INVITE_REPLY             = 1106;
        public const uint PMSG_TEAM_LIST_TEAMS_REPLY    = 1107;
        public const uint PMSG_TEAM_LIST_MEMBERS_REPLY  = 1108;
        public const uint PMSG_TEAM_CREATE_REPLY        = 1109;
        public const uint PMSG_TEAM_DELETE_REPLY        = 1110;
        public const uint PMSG_TEAM_REMOVE_REPLY        = 1111;
        public const uint PMSG_TEAM_MANAGE_TEAM_REPLY   = 1112;
        public const uint PMSG_TEAM_MANAGE_MEMBER_REPLY = 1113;
        public const uint PMSG_TEAM_RECRUIT_REPLY       = 1114;
        public const uint PMSG_TEAM_JOIN_REPLY          = 1115;
        public const uint PMSG_TEAM_GET_TICKET_REPLY    = 1116;
        public const uint PMSG_PEER_SUBSCRIBE_REPLY     = 1117;
        public const uint PMSG_PEER_UNSUBSCRIBE_REPLY   = 1118;
        public const uint PMSG_GET_STATE_REPLY          = 1119;
        public const uint PMSG_IS_AFFILIATE_REPLY       = 1120;
        public const uint PMSG_QUERY_AFFILIATES_REPLY   = 1121;
        public const uint PMSG_FIND_USER_REPLY          = 1122;
        public const uint PMSG_CHECK_TITLE_MESSAGES_REPLY= 1123;
        public const uint PMSG_TEAM_LIST_USER_TEAMS_REPLY = 1124;
        public const uint PMSG_LOGON_CHECK_REPLY             = 1125;
        public const uint PMSG_FIND_USERS_REPLY              = 1126;
        public const uint PMSG_PEER_SUBSCRIBE_EX_REPLY       = 1127;
        public const uint PMSG_PURGE_USER_REPLY              = 1128;
        public const uint PMSG_GET_FRIENDS_LIST_REPLY        = 1129;
        public const uint PMSG_GET_FRIENDS_NO_PRESENCE_REPLY = 1132;
        public const uint PMSG_GET_FRIENDS_LIMITED_PRESENCE_REPLY = 1133;

        // Notification Message Types (IDs)
        // --------------------------------
        // ... Incoming
        public const uint QMSG_HELLO                  = 0;
        public const uint QMSG_USER_INFO              = 1;
        public const uint QMSG_ADD                    = 2;
        public const uint QMSG_DELETE                 = 3;
        public const uint QMSG_DELETE_MATCHES         = 4;
        public const uint QMSG_DEAD_XBOX              = 5;
        public const uint QMSG_DEAD_SG                = 6;
        public const uint QMSG_LIST                   = 7;
        public const uint QMSG_DEQUEUE                = 8;
        public const uint QMSG_DEAD_USER              = 9;
        public const uint QMSG_WEB_USER_INFO          = 10;
        public const uint QMSG_WEB_PRESENCE           = 11;
        public const uint QMSG_WEB_LIST               = 12;
        public const uint QMSG_ENUM_MESSAGES          = 13;
        public const uint QMSG_MESSAGE_SUMMARY        = 14;
        public const uint QMSG_MESSAGE_DETAILS        = 15;
        public const uint QMSG_DELETE_MESSAGE         = 16;
        public const uint QMSG_SEND_MESSAGE           = 17;
        public const uint QMSG_REVOKE_MESSAGE         = 18;
        public const uint QMSG_DELETE_TITLE           = 19;
        public const uint QMSG_ENUM_TITLES            = 20;
        public const uint QMSG_MESSAGE_FLAGS          = 21;
        public const uint QMSG_ENUM_SYSTEM_MESSAGES   = 22;
        public const uint QMSG_SYSTEM_MESSAGE_DETAILS = 23;
        public const uint QMSG_DELETE_SYSTEM_MESSAGE  = 24;
        public const uint QMSG_SEND_SYSTEM_MESSAGE    = 25;
        public const uint QMSG_REVOKE_MESSAGE_EX      = 26;
        public const uint QMSG_ENUM_MESSAGES_2        = 27;
        public const uint QMSG_MESSAGE_SUMMARY_2      = 28;

        // ... Outgoing
        public const uint QMSG_LIST_REPLY                   = 100;
        public const uint QMSG_WEB_LIST_REPLY               = 101;
        public const uint QMSG_ENUM_MESSAGES_REPLY          = 102;
        public const uint QMSG_MESSAGE_SUMMARY_REPLY        = 103;
        public const uint QMSG_MESSAGE_DETAILS_REPLY        = 104;
        public const uint QMSG_DELETE_MESSAGE_REPLY         = 105;
        public const uint QMSG_SEND_MESSAGE_REPLY           = 106;
        public const uint QMSG_REVOKE_MESSAGE_REPLY         = 107;
        public const uint QMSG_DELETE_TITLE_REPLY           = 108;
        public const uint QMSG_ENUM_TITLES_REPLY            = 109;
        public const uint QMSG_MESSAGE_FLAGS_REPLY          = 110;
        public const uint QMSG_ENUM_SYSTEM_MESSAGES_REPLY   = 111;
        public const uint QMSG_SYSTEM_MESSAGE_DETAILS_REPLY = 112;
        public const uint QMSG_DELETE_SYSTEM_MESSAGE_REPLY  = 113;
        public const uint QMSG_SEND_SYSTEM_MESSAGE_REPLY    = 114;
        public const uint QMSG_ENUM_MESSAGES_2_REPLY        = 115;
        public const uint QMSG_MESSAGE_SUMMARY_2_REPLY      = 116;
        public const uint QMSG_LIST_REPLY_2                 = 117;

        // Misc protocol related constants
        // --------------------------------
        // ... Max Sizes
        public const uint MAX_HELLO_DESCRIPTION_LEN  = 80;
        public const uint MAX_ACCTNAME_BYTES         = 16; // XONLINE_GAMERTAG_SIZE
        public const uint MAX_NICKNAME_BYTES         = 24;
        public const uint MAX_TITLE_STATE_BYTES      = 32;
        public const uint MAX_TITLE_DATA_BYTES       = 256;
        public const uint MAX_NOT_TITLE_STATE_BYTES  = 8;  // Constants for spliting state
        public const uint MAX_NOT_NICKNAME_BYTES     = 24; //   into the old notification message
        public const uint MAX_BUDDIES                = 100;
        public const uint MAX_BLOCKS                 = 250;
        public const uint MAX_PEER_SUBSCRIPTIONS     = 1000;
        public const uint MAX_NUM_MESSAGES           = 125;
        public const uint MAX_MESSAGE_RECIPIENTS     = 100;
        public const uint MAX_MESSAGE_DETAILS        = 4096;
        public const uint MAX_RETURNED_USER_TITLES   = 100; // max that QMSG_ENUM_TITLES will return
        public const uint MAX_RETURNED_SYSTEM_MSGS   = 100; // max that QMSG_ENUM_SYSTEM_MESSAGES will return
        public const uint MAX_TRANSIENT_MESSAGES     = 25;
        public const uint MAX_PERSISTENT_MESSAGES    = 100;
        public const uint MAX_TOTAL_USER_MESSAGES    = (MAX_TRANSIENT_MESSAGES + MAX_PERSISTENT_MESSAGES);
        public const uint MAX_SYSTEM_MSG_DESC_LEN    = 64;
        public const uint MAX_TEAM_COUNT             = 8;
        public const uint MAX_TEAM_RECRUIT_COUNT     = 100;
        public const uint MAX_TEAM_MEMBER_COUNT      = 64;
        public const uint MIN_MAX_TEAM_MEMBER_COUNT  = 2;
        public const uint MAX_TEAM_NAME_SIZE         = 16;
        public const uint MAX_TEAM_NAME_BYTES        = 32;
        public const uint MAX_TEAM_DESCRIPTION_SIZE  = 256;
        public const uint MAX_TEAM_DESCRIPTION_BYTES = 512;
        public const uint MAX_TEAM_MOTTO_SIZE        = 256;
        public const uint MAX_TEAM_MOTTO_BYTES       = 512;
        public const uint MAX_TEAM_URL_SIZE          = 256;
        public const uint MAX_TEAM_URL_BYTES         = 512;
        public const uint MAX_TEAM_DATA_SIZE         = 100;
        public const uint MAX_TEAM_MEMBER_DATA_SIZE  = 100;
        public const uint MAX_SUBJECT_SIZE           = 20;
        // ... Invites expire after 1-day
        public const uint INVITE_EXPIRATION_MINUTES = 1440;
        // ... Friend requests and Team recruits expire after 30 days
        public const uint FRIEND_REQUEST_EXPIRATION_MINUTES  = 43200;
        public const uint TEAM_RECRUIT_EXPIRATION_MINUTES    = 43200;
        // ... Invalid Match Session ID
        public const ulong IGNOREME_SESSID = 0;
        // ... Common Ack Message Type (ID)
        public const uint MSGTYPE_ACK = 0xffffffff;
        // ... Flag to block a sender when deleting a message
        public const uint DELETE_MESSAGE_FLAG_BLOCK_SENDER = 0x00000001;
        // ... Flags for Revoke Ex messages
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER = 0x00000001;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID       = 0x00000002;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER   = 0x00000004;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT  = 0x00000008;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP     = 0x00000010;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE     = 0x00000020;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAGS_RESERVED    = 0xFFFFFFC0;
        // ... Flag to clean our user queues as well when deleting a system message
        public const uint DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL = 0x00000001;
        // ... Flag that user has opted in to marketing for a title when enrumerating titles
        public const uint USER_TITLE_FLAG_ACCEPT_MARKETING = 0x00000001;

        /// <summary>
        /// Gets the default expiration time, in minutes, for the given message type
        /// </summary>
        /// <param name="bMsgType">Message type</param>
        /// <returns>Default expiration time, in minutes</returns>
        public static uint GetDefaultExpirationForMsgType(byte bMsgType)
        {
            switch (bMsgType)
            {
                // 30 days
                case MSG_TYPE_TITLE_CUSTOM:
                case MSG_TYPE_FRIEND_REQUEST:
                case MSG_TYPE_TEAM_RECRUIT:
                case MSG_TYPE_LIVE_MESSAGE:
                case MSG_TYPE_PERSONAL_MESSAGE:
                case MSG_TYPE_VIDEO_MESSAGE:
                    return 43200;

                // 1 day
                case MSG_TYPE_GAME_INVITE:
                case MSG_TYPE_COMP_REMINDER:
                case MSG_TYPE_QUICK_CHAT_INVITE:
                case MSG_TYPE_VIDEO_CHAT_INVITE:
                case MSG_TYPE_PARTY_CHAT_INVITE:
                    return 1440;

                // 7 days
                case MSG_TYPE_COMP_REQUEST:
                    return 10080;

                default:
                    return 0;
            }
        }

        // Presence State Masks
        // --------------------
        public const uint P_STATE_MASK_NONE                         = 0x00000000;
        public const uint P_STATE_MASK_ONLINE                       = 0x00000001;
        public const uint P_STATE_MASK_PLAYING                      = 0x00000002;
        public const uint P_STATE_MASK_CLOAKED                      = 0x00000004;
        public const uint P_STATE_MASK_VOICE                        = 0x00000008;
        public const uint P_STATE_MASK_JOINABLE                     = 0x00000010;
        public const uint P_STATE_MASK_GUESTS                       = 0x00000060;
        public const uint P_STATE_MASK_RESERVED0                    = 0x00000080;
        public const uint P_STATE_MASK_JOINABLE_FRIENDS_ONLY        = 0x00000100;
        public const uint P_STATE_MASK_PARTY_JOINABLE               = 0x00000200;
        public const uint P_STATE_MASK_PARTY_JOINABLE_FRIENDS_ONLY  = 0x00000400;
        public const uint P_STATE_MASK_PARTY_PLAYING                = 0x00000800;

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

        public const uint P_STATE_MASK_PARTY_COUNTER       = 0x00300000;

        public const uint P_STATE_MASK_SENTREQUEST     = 0x40000000;
        public const uint P_STATE_MASK_RECEIVEDREQUEST = 0x80000000;

        // Buddy Status
        // ------------
        public const byte NOT_A_BUDDY            = 0xff;
        public const byte P_BUDDY_STATUS_OK      = 0;  // Mutualy accepted buddy
        public const byte P_BUDDY_STATUS_PENDING = 1;  // Buddy request pending acceptance
        public const byte P_BUDDY_STATUS_REQUEST = 2;  // Buddy request to accept or reject
        public const byte P_BUDDY_STATUS_ACCEPTED = 3; // Client only status to avoid multiple accepts


        /// <summary>
        /// Get the friendly name for a buddy status byte
        /// </summary>
        public static string BuddyStatusToString(byte status)
        {
            switch(status)
            {
                case NOT_A_BUDDY:
                    return "NotABuddy";
                case P_BUDDY_STATUS_OK:
                    return "BuddyOk";
                case P_BUDDY_STATUS_PENDING:
                    return "BuddyPending";
                case P_BUDDY_STATUS_REQUEST:
                    return "BuddyRequested";
                default:
                    return "Unknown";
            }
        }

        // Invitation Replies
        // ------------------
        public const ushort PINVITE_REPLY_NO    = 0;
        public const ushort PINVITE_REPLY_YES   = 1;
        public const ushort PINVITE_REPLY_NEVER = 2;

        // Generic Reply Values
        // ------------------
        public const byte REPLY_NO    = 0;
        public const byte REPLY_YES   = 1;
        public const byte REPLY_NEVER = 2;

        // Team Member Privliges
        // ---------------------
        public const uint TEAM_DELETE                    = 0x00000001;
        public const uint TEAM_MODIFY_DATA               = 0x00000002;
        public const uint TEAM_MODIFY_MEMBER_PERMISSIONS = 0x00000004;
        public const uint TEAM_DELETE_MEMBER             = 0x00000008;
        public const uint TEAM_RECRUIT_MEMBERS           = 0x00000010;
        public const uint TEAM_LIVE_PERMISSIONS_FORCE_DWORD = 0xFFFFFFFF;

        // Notification Queue Types and Masks
        // ----------------------------------
        // ... Request IDs
        public const ushort PQUEUE_BUDDY_REQ      = 0;
        public const ushort PQUEUE_LIST_CHANGE    = 1;
        public const ushort PQUEUE_PRESENCE       = 2;
        public const ushort PQUEUE_INVITE         = 3;
        public const ushort PQUEUE_INVITE_ANSWER  = 4;
        public const ushort PQUEUE_TRANSIENT_MSGS = 5;
        public const ushort PQUEUE_PEER_PRESENCE  = 6;
        public const ushort PQUEUE_PRESENCE_2     = 7;


        /// <summary>
        /// Get the friendly name for a presence QType ID
        /// </summary>
        public static string QTypeToString(uint qType)
        {
            switch(qType)
            {
                case PQUEUE_BUDDY_REQ:
                    return "BuddyRequest";
                case PQUEUE_LIST_CHANGE:
                    return "ListChange";
                case PQUEUE_PRESENCE:
                    return "Presence";
                case PQUEUE_INVITE:
                    return "Invite";
                case PQUEUE_INVITE_ANSWER:
                    return "InviteAnswer";
                case PQUEUE_TRANSIENT_MSGS:
                    return "TransientMessages";
                case PQUEUE_PEER_PRESENCE:
                    return "PeerPresence";
                case PQUEUE_PRESENCE_2:
                    return "RichPresence";
                default:
                    return "Unknown";
            }
        }

        // ... Qflag Masks
        public const uint QFLAG_MASK_BUDDY_REQ      = 0x00000001;
        public const uint QFLAG_MASK_LIST_CHANGE    = 0x00000002;
        public const uint QFLAG_MASK_PRESENCE       = 0x00000004;
        public const uint QFLAG_MASK_INVITE         = 0x00000008;
        public const uint QFLAG_MASK_INVITE_ANSWER  = 0x00000010;
        public const uint QFLAG_MASK_TRANSIENT_MSGS = 0x00000020;
        public const uint QFLAG_MASK_PEER_PRESENCE  = 0x00000040;
        public const uint QFLAG_MASK_PRESENCE_2     = 0x00000080;
        public const uint QFLAG_MASK_ANY            = 0x000000FF;

        /// <summary>
        /// Build a string representation of a qflags bit set
        /// </summary>
        public static string BuildQFlagsString(uint flags)
        {
            string strFlags = "";
            if((flags & XonPresNoti.QFLAG_MASK_BUDDY_REQ) != 0)
                strFlags += "+BuddyRequest";
            if((flags & XonPresNoti.QFLAG_MASK_LIST_CHANGE) != 0)
                strFlags += "+ListChange";
            if((flags & XonPresNoti.QFLAG_MASK_PRESENCE) != 0)
                strFlags += "+Presence";
            if((flags & XonPresNoti.QFLAG_MASK_INVITE) != 0)
                strFlags += "+Invite";
            if((flags & XonPresNoti.QFLAG_MASK_INVITE_ANSWER) != 0)
                strFlags += "+InviteAnswer";
            if((flags & XonPresNoti.QFLAG_MASK_TRANSIENT_MSGS) != 0)
                strFlags += "+TransientMsgs";
            if((flags & XonPresNoti.QFLAG_MASK_PEER_PRESENCE) != 0)
                strFlags += "+PeerPresence";
            if((flags & XonPresNoti.QFLAG_MASK_PRESENCE_2) != 0)
                strFlags += "+Presence2";

            return strFlags;
        }

        // List Change Operations
        // ----------------------
        public const ushort PLIST_BUDDY_NOP    = 0;
        public const ushort PLIST_BUDDY_ADD    = 1;
        public const ushort PLIST_BUDDY_ADDED  = 2;
        public const ushort PLIST_BUDDY_ACCEPT = 3;
        public const ushort PLIST_BUDDY_REJECT = 4;
        public const ushort PLIST_BUDDY_DELETE = 5;

        /// <summary>
        /// Get the friendly name for a list change operation
        /// </summary>
        public static string ListChangeOpToString(ushort listChangeOp)
        {
            switch(listChangeOp)
            {
                case PLIST_BUDDY_NOP:
                    return "Noop";
                case PLIST_BUDDY_ADD:
                    return "BuddyAdd";
                case PLIST_BUDDY_ADDED:
                    return "BuddyAdded";
                case PLIST_BUDDY_ACCEPT:
                    return "BuddyAccept";
                case PLIST_BUDDY_REJECT:
                    return "BuddyReject";
                case PLIST_BUDDY_DELETE:
                    return "BuddyDelete";
                default:
                    return "Unknown";
            }
        }

        //
        // Affiliates
        //
        public const ushort X_ADD_AFFILIATE_MAX = 16;

        // Message IDs
        // -----------
        public const uint MSG_ID_SEND_FAILED       = 0x80000000; // NOTE: This high bit must not be used so that send can use it to return failed HRESULTs
        public const uint MSG_ID_SYSTEM_MESSAGE    = 0x40000000; // A message sent by the Live service or a publisher
        public const uint MSG_ID_TRANSIENT_MESSAGE = 0x20000000; // A special type of message that goes away when the sender goes offline
        public const uint MSG_ID_BASE_MASK         = 0x00FFFFFF;
        public const uint MSG_ID_RESERVED_MASK     = 0x1F000000;

        // Message Notifications
        // ---------------------
        public const uint MSG_NOTIFICATION_FLAG_SAME_TITLE         = 0x000001;
        public const uint MSG_NOTIFICATION_FLAG_SAME_PUBLISHER     = 0x000002;
        public const uint MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND = 0x000004;
        public const uint MSG_NOTIFICATION_FLAG_HAS_VOICE          = 0x000008;
        public const uint MSG_NOTIFICATION_FLAG_HAS_TEXT           = 0x000010;
        public const uint MSG_NOTIFICATION_FLAG_ALT_TITLE          = 0x000020;
        public const uint MSG_NOTIFICATION_FLAG_TITLE_RESERVED     = 0xFF0000;
        public const uint MSG_NOTIFICATION_FLAG_RESERVED           = 0x00FFC0;

        /// <summary>
        /// Build a string representation of the messaging qval notification flags.
        /// </summary>
        public static string BuildMsgNotificationFlagsString(uint dataFlags)
        {
            string strFlags = "";

            // Pull out the type from high byte
            strFlags += "Type[" + MessageTypeToString((uint)(0xff & (dataFlags >> 24))) + "] ";

            // Pull metadata flags from flags from low 3 bytes
            strFlags += "Flags[" + (0x00ffffff & dataFlags).ToString("x8") + "] ";

            // Standard flags
            if((dataFlags & MSG_NOTIFICATION_FLAG_SAME_TITLE) != 0)
                strFlags += "+SameTitle";
            if((dataFlags & MSG_NOTIFICATION_FLAG_SAME_PUBLISHER) != 0)
                strFlags += "+SamePublisher";
            if((dataFlags & MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND) != 0)
                strFlags += "+FromFriend";
            if((dataFlags & MSG_NOTIFICATION_FLAG_HAS_VOICE) != 0)
                strFlags += "+HasVoice";
            if((dataFlags & MSG_NOTIFICATION_FLAG_HAS_TEXT) != 0)
                strFlags += "+HasText";
            if((dataFlags & MSG_NOTIFICATION_FLAG_ALT_TITLE) != 0)
                strFlags += "+AltTitle";

            return strFlags;
        }

        // Message Types
        // -------------
        // A message type establishes the purpose of the message and the properties that
        // are required for a message of that type.
        public const byte MSG_TYPE_TITLE_CUSTOM      = 1;  // context: title defined;    required props: title defined
        public const byte MSG_TYPE_FRIEND_REQUEST    = 2;  // context: 0;                required props: none
        public const byte MSG_TYPE_GAME_INVITE       = 3;  // context: see msg flags;    required props: XONLINE_MSG_PROP_SESSION_ID for Xbox, XONLINE_MSG_PROP_SESSION_DESCRIPTION, XONLINE_MSG_PROP_SESSION_HOST_XNADDR, XONLINE_MSG_PROP_SESSION_HOST_KEY in addition for Xenon.
        public const byte MSG_TYPE_TEAM_RECRUIT      = 4;  // context: inviting team ID; required props: none
        public const byte MSG_TYPE_COMP_REMINDER     = 5;  // context: comp event ID;    required props: MSG_PROP_COMP_NAME, MSG_PROP_COMP_EVENT_START
        public const byte MSG_TYPE_COMP_REQUEST      = 6;  // context: comp entity ID;   required props: MSG_PROP_COMP_NAME, MSG_PROP_COMP_START, MSG_PROP_COMP_REG_CLOSE
        public const byte MSG_TYPE_LIVE_MESSAGE      = 7;  // context: 0                 required props: MSG_PROP_SYSTEM_TEXT
        public const byte MSG_TYPE_PERSONAL_MESSAGE  = 8;  // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VOICE_DATA.
        public const byte MSG_TYPE_VIDEO_MESSAGE     = 9;  // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VIDEO_DATA
        public const byte MSG_TYPE_QUICK_CHAT_INVITE = 10; // context: 0
        public const byte MSG_TYPE_VIDEO_CHAT_INVITE = 11; // context: 0
        public const byte MSG_TYPE_PARTY_CHAT_INVITE = 12; // context: 0

        public static string MessageTypeToString(uint msgType)
        {
            switch(msgType)
            {
                case MSG_TYPE_TITLE_CUSTOM:
                    return "TitleCustom";
                case MSG_TYPE_FRIEND_REQUEST:
                    return "FriendRequest";
                case MSG_TYPE_GAME_INVITE:
                    return "GameInvite";
                case MSG_TYPE_TEAM_RECRUIT:
                    return "TeamRecruit";
                case MSG_TYPE_COMP_REMINDER:
                    return "CompReminder";
                case MSG_TYPE_COMP_REQUEST:
                    return "CompRequest";
                case MSG_TYPE_LIVE_MESSAGE:
                    return "LiveMessage";
                case MSG_TYPE_PERSONAL_MESSAGE:
                    return "PersonalMessage";
                case MSG_TYPE_VIDEO_MESSAGE:
                    return "VideoMessage";
                case MSG_TYPE_QUICK_CHAT_INVITE:
                    return "ChatInvite";
                case MSG_TYPE_VIDEO_CHAT_INVITE:
                    return "VideoChatInvite";
                case MSG_TYPE_PARTY_CHAT_INVITE:
                    return "PartyInvite";
                default:
                    return "UnknownType";
            }
        }

        // Message Flags
        // -------------
        public const uint MSG_FLAG_REQUIRED              = 0x00000001; // User required to read this message
        public const uint MSG_FLAG_RECOMMENDED           = 0x00000002; // User has a system recommended message
        public const uint MSG_FLAG_HAS_VOICE             = 0x00000004; // Message contains a voice attachment
        public const uint MSG_FLAG_HAS_TEXT              = 0x00000008; // Message contains a text body
        public const uint MSG_FLAG_READ                  = 0x00000010; // Message has been read
        public const uint MSG_FLAG_NON_EXPORTABLE        = 0x00000020; // Message should only be displayed on Xbox consoles, not the web
        public const uint MSG_FLAG_TEAM_CONTEXT          = 0x00000040; // Message's sender context refers to a team ID
        public const uint MSG_FLAG_COMP_CONTEXT          = 0x00000080; // This message's sender context refers to a competition event or entity ID
        public const uint MSG_FLAG_ALTERNATE_TITLE       = 0x00000100; // This message is from an alternate Title of the currently logged on title (only available on Xbox consoles)
        public const uint MSG_FLAG_MARKETING             = 0x00000200; // Used on title-sent messages to indicate the message is marketing-related and opt-in settings should be checked
        public const uint MSG_FLAG_MS_MARKETING          = 0x00000400; // Used on title-sent messages to indicate the message is MS marketing-related and opt-in settings should be checked
        public const uint MSG_FLAG_HAS_PHOTO             = 0x00000800; // Message contains a photo attachment
        public const uint MSG_FLAG_XENON_COMPATIBLE      = 0x00001000; // This message is xenon only
        public const uint MSG_FLAGS_TITLE_RESERVED       = 0xFF000000; // Flags reserved for title custom messages
        // ... Internal
        public const uint MSG_FLAG_SENDER_IS_FRIEND      = 0x00800000; // Used by Notification to detect invites that should go to V1 clients, also used by clients to allow cross-title invites
        public const uint MSG_FLAG_RECV_DETAILS_NEEDED   = 0x00200000; // Used by the client on received summaries to indicate that the title has requested downloading details
        public const uint MSG_FLAG_SEND_MSG_OWNED        = 0x00200000; // Used by the client on message sends to indicate that the message handle is owned by the Send operation
        public const uint MSG_FLAGS_RESERVED             = 0x005FF000; // Flags reserved for future use
        // ... Flags valid in a call to send a message
        public const uint MSG_FLAGS_VALID_SEND_MASK =
            MSG_FLAGS_TITLE_RESERVED |
            MSG_FLAG_NON_EXPORTABLE |
            MSG_FLAG_REQUIRED |
            MSG_FLAG_RECOMMENDED |
            MSG_FLAG_HAS_VOICE |
            MSG_FLAG_HAS_TEXT |
            MSG_FLAG_TEAM_CONTEXT |
            MSG_FLAG_COMP_CONTEXT |
            MSG_FLAG_MARKETING |
            MSG_FLAG_MS_MARKETING |
            MSG_FLAG_HAS_PHOTO |
            MSG_FLAG_XENON_COMPATIBLE;
        // ... Flags a title is allowed to set on an already sent message
        public const uint MSG_FLAGS_TITLE_SETABLE =
            MSG_FLAG_READ |
            MSG_FLAGS_TITLE_RESERVED;
        // ... Flags a title is allowed to clear on an already sent message
        public const uint MSG_FLAGS_TITLE_CLEARABLE =
            MSG_FLAGS_TITLE_RESERVED;
        // ... Test: Flags expected in a V1 iinvite message
        public const uint MSG_FLAGS_TEST_V1INVITE_EXPECTED =
            MSG_FLAG_SENDER_IS_FRIEND;

        // Attachment Flags
        // ----------------
        // ... This attachment should not be visible when the message is displayed on the web
        public const uint MSG_ATTACHMENT_FLAG_NON_EXPORTABLE = 0x00000001;
        // ... The property value points to an ANSI path string to a local directory that will be uploaded to storage, instead of a binary blob
        public const uint MSG_ATTACHMENT_FLAG_DIRECTORY      = 0x00000002;
        // ... Flags reserved for future use
        public const uint MSG_ATTACHMENT_FLAGS_RESERVED      = 0xFFFFFFFC;

        // Message Property Types
        // ----------------------
        public const byte MSG_PROP_TYPE_NULL       =  1; // no data
        public const byte MSG_PROP_TYPE_I1         =  2; // 8-bits of data
        public const byte MSG_PROP_TYPE_I2         =  3; // 16-bits of data
        public const byte MSG_PROP_TYPE_I4         =  4; // 32-bits of data
        public const byte MSG_PROP_TYPE_I8         =  5; // 64-bits of data
        public const byte MSG_PROP_TYPE_STRING     =  6; // NULL-terminated wide character string
        public const byte MSG_PROP_TYPE_FILETIME   =  7; // time value
        public const byte MSG_PROP_TYPE_BINARY     =  8; // binary blob that fits in the message details
        public const byte MSG_PROP_TYPE_ATTACHMENT =  9; // binary blob (or directory path, depending on attachment flags)
                                                         //  that will be uploaded to storage during XOnlineMessageSend
        public const byte MSG_PROP_TYPE_BOOL       = 10; // boolean value (1=TRUE, 0=FALSE)
        public const byte MSG_PROP_TYPE_STRING_ID  = 11; // A string ID whose text can be requested from the string service

        // Message Property IDs
        // --------------------
        // Property IDs should adhere to the following ranges:
        // Range      Purpose
        // 0x00-0x7F  Reserved for use by titles
        // 0x80-0xBF  Reserved for use by Microsoft for non-global properties
        // 0xC0-0xFF  Reserved for use by Microsoft for properties that span all message types
        public const byte MSG_PROP_ID_BUILTIN = 0x80; // Used for properties defined by Microsoft
        public const byte MSG_PROP_ID_GLOBAL  = 0x40; // Used for properties that can span all message types

        // Message Property Tags
        // ---------------------
        // ... Global property tags, allowed in any message type
        // All message types can contain a voice attachment specified in the following properties.  All three
        // of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_VOICE message
        // flag can be used to test for the presence of these properties before the message details have been
        // retrieved.
        public const ushort MSG_PROP_VOICE_DATA          = ((ushort)MSG_PROP_TYPE_ATTACHMENT << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 1);
        public const ushort MSG_PROP_VOICE_DATA_CODEC    = ((ushort)MSG_PROP_TYPE_I2         << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 2);
        public const ushort MSG_PROP_VOICE_DATA_DURATION = ((ushort)MSG_PROP_TYPE_I4         << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 3);

        // All message types can contain a text summary specified in the following properties.  Both
        // of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_TEXT message
        // flag can be used to test for the presence of these properties before the message details have been
        // retrieved.  The text should be 256 characters or less and may be used by Live anywhere that a text
        // summary of the message is useful, such as in a Messenger Alert, on the web, or in the Dashboard.
        public const ushort MSG_PROP_TEXT                = ((ushort)MSG_PROP_TYPE_STRING     << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 4);
        public const ushort MSG_PROP_TEXT_LANGUAGE       = ((ushort)MSG_PROP_TYPE_I4         << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 5);

        // ... Invite message properties
        public const ushort MSG_PROP_SESSION_ID          = ((ushort)MSG_PROP_TYPE_I8     << 8) | (MSG_PROP_ID_BUILTIN | 1);
        public const ushort MSG_PROP_SESSION_DESCRIPTION = ((ushort)MSG_PROP_TYPE_STRING << 8) | (MSG_PROP_ID_BUILTIN | 2);
        public const ushort MSG_PROP_SESSION_HOST_XNADDR = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 3);
        public const ushort MSG_PROP_SESSION_HOST_KEY    = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 4);

        // ... Party session properties
        public const ushort MSG_PROP_PARTY_SESSION_ID          = ((ushort)MSG_PROP_TYPE_I8     << 8) | (MSG_PROP_ID_BUILTIN | 5);
        public const ushort MSG_PROP_PARTY_SESSION_HOST_XNADDR = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 6);
        public const ushort MSG_PROP_PARTY_SESSION_HOST_KEY    = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 7);

        // ... HUD message properties
        public const ushort HUD_MSG_PROP_SESSION_ID          = ((ushort)MSG_PROP_TYPE_I8     << 8) | (MSG_PROP_ID_BUILTIN | 1);
        public const ushort HUD_MSG_PROP_SESSION_DESCRIPTION = ((ushort)MSG_PROP_TYPE_STRING << 8) | (MSG_PROP_ID_BUILTIN | 2);
        public const ushort HUD_MSG_PROP_SESSION_HOST_XNADDR = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 3);
        public const ushort HUD_MSG_PROP_SESSION_HOST_KEY    = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 4);
        public const ushort HUD_MSG_PROP_VOICECHAT_PORT      = ((ushort)MSG_PROP_TYPE_I2     << 8) | (MSG_PROP_ID_BUILTIN | 5);

        // ... Custom message properties
        public const ushort MSG_PROP_GAME_MESSAGE   = ((ushort)MSG_PROP_TYPE_STRING << 8) | (MSG_PROP_ID_BUILTIN | 1);
        public const ushort MSG_PROP_PLAYER_MESSAGE = ((ushort)MSG_PROP_TYPE_STRING << 8) | (MSG_PROP_ID_BUILTIN | 2);
        public const ushort MSG_PROP_CUSTOM_ACTIONS = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 3);
        public const ushort MSG_PROP_CUSTOM_PAYLOAD = ((ushort)MSG_PROP_TYPE_BINARY << 8) | (MSG_PROP_ID_BUILTIN | 4);

        // ... Live system message properties
        public const ushort MSG_PROP_SYSTEM_TEXT         = ((ushort)MSG_PROP_TYPE_STRING_ID << 8) | (MSG_PROP_ID_BUILTIN | 1);

        // ... Team Recruit message properties
        public const ushort MSG_PROP_TEAM_NAME           = ((ushort)MSG_PROP_TYPE_STRING << 8) | (MSG_PROP_ID_BUILTIN | 1);

        // ... Competitions message properties
        public const ushort MSG_PROP_COMP_DATASET        = ((ushort)MSG_PROP_TYPE_I4        << 8) | (MSG_PROP_ID_BUILTIN | 0x1);
        public const ushort MSG_PROP_COMP_NAME           = ((ushort)MSG_PROP_TYPE_STRING    << 8) | (MSG_PROP_ID_BUILTIN | 0x2);
        public const ushort MSG_PROP_COMP_START          = ((ushort)MSG_PROP_TYPE_FILETIME  << 8) | (MSG_PROP_ID_BUILTIN | 0x3);
        public const ushort MSG_PROP_COMP_ROUND          = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0x4);
        public const ushort MSG_PROP_COMP_OPPONENT       = ((ushort)MSG_PROP_TYPE_STRING_ID << 8) | (MSG_PROP_ID_BUILTIN | 0x5);
        public const ushort MSG_PROP_COMP_ADMIN          = ((ushort)MSG_PROP_TYPE_I8        << 8) | (MSG_PROP_ID_BUILTIN | 0x6);
        public const ushort MSG_PROP_COMP_REG_CLOSE      = ((ushort)MSG_PROP_TYPE_FILETIME  << 8) | (MSG_PROP_ID_BUILTIN | 0x7);
        public const ushort MSG_PROP_COMP_PRIVATE_SLOTS  = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0x8);
        public const ushort MSG_PROP_COMP_PUBLIC_SLOTS   = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0x9);
        public const ushort MSG_PROP_COMP_UNITS          = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0xA);
        public const ushort MSG_PROP_COMP_INTERVAL       = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0xB);
        public const ushort MSG_PROP_COMP_DAYMASK        = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_BUILTIN | 0xC);
        public const ushort MSG_PROP_COMP_DESCRIPTION    = ((ushort)MSG_PROP_TYPE_STRING    << 8) | (MSG_PROP_ID_BUILTIN | 0xD);
        public const ushort MSG_PROP_COMP_URL            = ((ushort)MSG_PROP_TYPE_STRING    << 8) | (MSG_PROP_ID_BUILTIN | 0xE);
        public const ushort MSG_PROP_COMP_EVENT_ID       = ((ushort)MSG_PROP_TYPE_I8        << 8) | (MSG_PROP_ID_BUILTIN | 0x10);
        public const ushort MSG_PROP_COMP_EVENT_START    = ((ushort)MSG_PROP_TYPE_FILETIME  << 8) | (MSG_PROP_ID_BUILTIN | 0x11);

        // Voice Codec types (values for XONLINE_MSG_PROP_VOICE_DATA_CODEC)
        // ----------------------------------------------------------------
        public const ushort PROP_VOICE_DATA_CODEC_WMAVOICE_V90 = 1;
        public const ushort PROP_VOICE_DATA_CODEC_SASE3200     = 2;
        // All message types can contain a photo attachment in the following properties.  Both
        // of the following properties should be specified together.  The XONLINE_MSG_FLAG_HAS_PHOTO message
        // flag can be used to test for the presence of these properties before the message details have been
        // retrieved.
        public const ushort MSG_PROP_PHOTO_DATA          = ((ushort)MSG_PROP_TYPE_ATTACHMENT<< 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 6);
        public const ushort MSG_PROP_PHOTO_DATA_CODEC    = ((ushort)MSG_PROP_TYPE_I2        << 8) | (MSG_PROP_ID_GLOBAL | MSG_PROP_ID_BUILTIN | 7);

        public const ushort PROP_PHOTO_DATA_CODEC_PNG    = 1;

        //
        // Video Message Properties
        //
        public const ushort MSG_PROP_VIDEO_FRAME_DATA    = ((ushort)MSG_PROP_TYPE_ATTACHMENT << 8) | (MSG_PROP_ID_BUILTIN | 1);
        //This defines the First Frame of the Video as JPG, BMP�etc if we wanted to show the First Frame of the Video in the HUD.
        public const ushort MSG_PROP_VIDEO_FRAME_CODEC   = ((ushort)MSG_PROP_TYPE_I2         << 8) | (MSG_PROP_ID_BUILTIN | 2);
        public const ushort MSG_PROP_VIDEO_DATA          = ((ushort)MSG_PROP_TYPE_ATTACHMENT << 8) | (MSG_PROP_ID_BUILTIN | 3);
        public const ushort MSG_PROP_VIDEO_DATA_CODEC    = ((ushort)MSG_PROP_TYPE_I2         << 8) | (MSG_PROP_ID_BUILTIN | 4);
        public const ushort MSG_PROP_VIDEO_DATA_DURATION = ((ushort)MSG_PROP_TYPE_I4         << 8) | (MSG_PROP_ID_BUILTIN | 5);

    }
}






