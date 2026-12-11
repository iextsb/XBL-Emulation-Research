// 
// MessageProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Messaging Service Integration
// Xbox Online Service
// 
// Author: phansen, masonb
//

using System;
using System.IO;
using xonline.common.service;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.MessageProxy)]


namespace xonline.common.protocol 
{    
    //
    // Messaging definitions
    //
    public class MsgDefs
    {
        public const uint XONLINE_MAX_TRANSIENT_MESSAGES              = 25;
        public const uint XONLINE_MAX_PERSISTENT_MESSAGES             = 100;
        public const uint XONLINE_MAX_NUM_MESSAGES                    = (XONLINE_MAX_TRANSIENT_MESSAGES + XONLINE_MAX_PERSISTENT_MESSAGES);
        public const uint XONLINE_MAX_MESSAGE_RECIPIENTS              = 100;
        public const uint XONLINE_MAX_MESSAGE_DETAILS                 = 4096;
        public const uint XONLINE_MAX_SYSTEM_MSGS                     = 100; // max that QMSG_ENUM_SYSTEM_MESSAGES will return

        //
        // Message Flags
        //
        public const uint XONLINE_MSG_FLAG_REQUIRED                   = 0x00000001; // The user is required to read this message
        public const uint XONLINE_MSG_FLAG_RECOMMENDED                = 0x00000002; // The user has a system recommended message
        public const uint XONLINE_MSG_FLAG_HAS_VOICE                  = 0x00000004; // This message contains a voice attachment
        public const uint XONLINE_MSG_FLAG_HAS_TEXT                   = 0x00000008; // This message contains a text body
        public const uint XONLINE_MSG_FLAG_READ                       = 0x00000010; // This message has been read
        public const uint XONLINE_MSG_FLAG_NON_EXPORTABLE             = 0x00000020; // This message should only be displayed on Xbox consoles, not the web
        public const uint XONLINE_MSG_FLAG_TEAM_CONTEXT               = 0x00000040; // This message's sender context refers to a team ID
        public const uint XONLINE_MSG_FLAG_COMP_CONTEXT               = 0x00000080; // This message's sender context refers to a competition event ID
        public const uint XONLINE_MSG_FLAG_ALTERNATE_TITLE            = 0x00000100; // This message is from an alternate Title of the currently logged on title (only available on Xbox consoles)
        public const uint XONLINE_MSG_FLAG_MARKETING                  = 0x00000200; // Used on title-wide messages to indicate the message is marketing related and opt-in settings should be checked
        public const uint XONLINE_MSG_FLAG_MS_MARKETING               = 0x00000400; // Used on title-wide messages to indicate the message is Microsoft marketing related and ms opt-in settings should be checked
        public const uint XONLINE_MSG_FLAG_HAS_PHOTO                  = 0x00000800; // This message has a photo attachment
        public const uint XONLINE_MSG_FLAG_XENON_COMPATIBLE           = 0x00001000; // This message is xenon only
        public const uint XONLINE_MSG_FLAGS_TITLE_RESERVED            = 0xFF000000; // Flags reserved for title custom messages
        public const uint XONLINE_MSG_FLAG_SENDER_IS_FRIEND           = 0x00800000; // Used by Notification to detect invites that should go to V1 clients
        public const uint XONLINE_MSG_FLAG_RECV_DETAILS_NEEDED        = 0x00200000; // Used by the client on received summaries to indicate that the title has requested downloading details
        public const uint XONLINE_MSG_FLAG_SEND_MSG_OWNED             = 0x00200000; // Used by the client on message sends to indicate that the message handle is owned by the Send operation
        public const uint XONLINE_MSG_FLAGS_RESERVED                  = 0x005FF000; // Flags reserved for future use
        public const uint XONLINE_MSG_FLAGS_VALID_SEND_MASK           = ( XONLINE_MSG_FLAGS_TITLE_RESERVED | 
                                                                          XONLINE_MSG_FLAG_NON_EXPORTABLE |
                                                                          XONLINE_MSG_FLAG_REQUIRED |
                                                                          XONLINE_MSG_FLAG_RECOMMENDED |
                                                                          XONLINE_MSG_FLAG_HAS_VOICE |
                                                                          XONLINE_MSG_FLAG_HAS_TEXT |
                                                                          XONLINE_MSG_FLAG_TEAM_CONTEXT |
                                                                          XONLINE_MSG_FLAG_COMP_CONTEXT |
                                                                          XONLINE_MSG_FLAG_MARKETING |
                                                                          XONLINE_MSG_FLAG_MS_MARKETING |
                                                                          XONLINE_MSG_FLAG_HAS_PHOTO | 
                                                                          XONLINE_MSG_FLAG_XENON_COMPATIBLE); // Flags valid in a call to send a message
        public const uint XONLINE_MSG_FLAGS_TITLE_SETABLE             = ( XONLINE_MSG_FLAG_READ |
                                                                          XONLINE_MSG_FLAGS_TITLE_RESERVED ); // Flags a title is allowed to set on an already sent message
        public const uint XONLINE_MSG_FLAGS_TITLE_CLEARABLE           = ( XONLINE_MSG_FLAGS_TITLE_RESERVED ); // Flags a title is allowed to clear on an already sent message

        //
        // Message Property Types
        //
        public const byte XONLINE_MSG_PROP_TYPE_NULL                  = 1;   // The property contains no data
        public const byte XONLINE_MSG_PROP_TYPE_I1                    = 2;   // The property value points to 8-bits of data
        public const byte XONLINE_MSG_PROP_TYPE_I2                    = 3;   // The property value points to 16-bits of data
        public const byte XONLINE_MSG_PROP_TYPE_I4                    = 4;   // The property value points to 32-bits of data
        public const byte XONLINE_MSG_PROP_TYPE_I8                    = 5;   // The property value points to 64-bits of data
        public const byte XONLINE_MSG_PROP_TYPE_STRING                = 6;   // The property value points to a NULL-terminated wide character string
        public const byte XONLINE_MSG_PROP_TYPE_FILETIME              = 7;   // The property value points to a time value
        public const byte XONLINE_MSG_PROP_TYPE_BINARY                = 8;   // The property value points to a binary blob that fits in the message details
        public const byte XONLINE_MSG_PROP_TYPE_ATTACHMENT            = 9;   // The property value points to a binary blob (or directory path, depending on attachment flags) that will be uploaded to storage during XOnlineMessageSend
        public const byte XONLINE_MSG_PROP_TYPE_BOOL                  = 10;  // The property value points to a boolean value (1=TRUE, 0=FALSE)
        public const byte XONLINE_MSG_PROP_TYPE_STRING_ID             = 11;  // The property value contains a string ID whose text can be requested from the string service

        //
        // Attachment Flags
        //
        public const uint XONLINE_MSG_ATTACHMENT_FLAG_NON_EXPORTABLE  = 0x00000001; // This attachment should not be visible when the message is displayed on the web
        public const uint XONLINE_MSG_ATTACHMENT_FLAG_DIRECTORY       = 0x00000002; // The property value points to an ANSI path string to a local directory that will be uploaded to storage, instead of a binary blob
        public const uint XONLINE_MSG_ATTACHMENT_FLAGS_RESERVED       = 0xFFFFFFFC; // Flags reserved for future use

        //
        // Message Property Tags
        // Property tags occupy a word where the upper byte indicates the property's data type, and 
        // the lower byte indicates a unique identifier for the property.  Property identifiers only
        // need to be unique within a given message type.
        //
        public static ushort XONLINE_MSG_PROP_TAG( byte type, byte id ) { return (ushort)( type << 8 | id ); }
        public static byte XOnlineMessageGetPropId( ushort tag )      { return (byte)( tag & 0xFF ); }
        public static byte XOnlineMessageGetPropType( ushort tag )    { return (byte)( tag >> 8 ); }

        //
        // Message Property IDs 
        // Property IDs should adhere to the following ranges:
        //
        // Range           Purpose
        // 0x00-0x7F       Reserved for use by titles
        // 0x80-0xBF       Reserved for use by Microsoft for non-global properties
        // 0xC0-0xFF       Reserved for use by Microsoft for properties that span all message types
        public const byte XONLINE_MSG_PROP_ID_BUILTIN                 = 0x80; // Used for properties defined by Microsoft
        public const byte XONLINE_MSG_PROP_ID_GLOBAL                  = 0x40; // Used for properties that can span all message types

        //
        // Message IDs
        //
        public const uint XONLINE_MSG_ID_SEND_FAILED                  = 0x80000000; // NOTE: This high bit must not be used so that send can use it to return failed HRESULTs
        public const uint XONLINE_MSG_ID_SYSTEM_MESSAGE               = 0x40000000; // A message sent by the Live service or a publisher
        public const uint XONLINE_MSG_ID_TRANSIENT_MESSAGE            = 0x20000000; // A special type of message that goes away when the sender goes offline
        public const uint XONLINE_MSG_ID_BASE_MASK                    = 0x00FFFFFF;
        public const uint XONLINE_MSG_ID_RESERVED_MASK                = 0x1F000000;

        public static bool IsMsgTransient( uint msgid )               { return 0 != ( msgid & XONLINE_MSG_ID_TRANSIENT_MESSAGE ); }

        //
        // Message Types
        //
        // A message type establishes the purpose of the message and the properties that 
        // are required for a message of that type.
        // NOTE: xpnconfig expects these to stay fairly sequential.
        //
        public const byte XONLINE_MSG_TYPE_TITLE_CUSTOM               = 1;  // context: title defined;    required props: title defined
        public const byte XONLINE_MSG_TYPE_FRIEND_REQUEST             = 2;  // context: 0;                required props: none
        public const byte XONLINE_MSG_TYPE_GAME_INVITE                = 3;  // context: see msg flags;    required props: XONLINE_MSG_PROP_SESSION_ID for Xbox, XONLINE_MSG_PROP_SESSION_DESCRIPTION, XONLINE_MSG_PROP_SESSION_HOST_XNADDR, XONLINE_MSG_PROP_SESSION_HOST_KEY in addition for Xenon.
        public const byte XONLINE_MSG_TYPE_TEAM_RECRUIT               = 4;  // context: inviting team ID; required props: none
        public const byte XONLINE_MSG_TYPE_COMP_REMINDER              = 5;  // context: comp event ID;    required props: XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_EVENT_START
        public const byte XONLINE_MSG_TYPE_COMP_REQUEST               = 6;  // context: comp event ID;    required props: XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_START, XONLINE_MSG_PROP_COMP_REG_CLOSE
        public const byte XONLINE_MSG_TYPE_LIVE_MESSAGE               = 7;  // context: 0                 required props: XONLINE_MSG_PROP_SYSTEM_TEXT
        public const byte XONLINE_MSG_TYPE_PERSONAL_MESSAGE           = 8;  // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VOICE_DATA.
        public const byte XONLINE_MSG_TYPE_VIDEO_MESSAGE              = 9;  // context: 0                 required props: XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VIDEO_DATA
        public const byte XONLINE_MSG_TYPE_QUICK_CHAT_INVITE          = 10; // context: 0
        public const byte XONLINE_MSG_TYPE_VIDEO_CHAT_INVITE          = 11; // context: 0
        public const byte XONLINE_MSG_TYPE_PARTY_CHAT_INVITE          = 12; // context: 0

        public static bool IsNotifyMsgType( byte type )               { return ( type == XONLINE_MSG_TYPE_GAME_INVITE ); }


        //
        // Global property tags, allowed in any message type
        //
        public const ushort XONLINE_MSG_PROP_VOICE_DATA               = ( XONLINE_MSG_PROP_TYPE_ATTACHMENT << 8 ) | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 1 );
        public const ushort XONLINE_MSG_PROP_VOICE_DATA_CODEC         = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 2 ); 
        public const ushort XONLINE_MSG_PROP_VOICE_DATA_DURATION      = ( XONLINE_MSG_PROP_TYPE_I4 << 8 )         | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 3 ); 
        public const ushort XONLINE_MSG_PROP_TEXT                     = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 4 );
        public const ushort XONLINE_MSG_PROP_TEXT_LANGUAGE            = ( XONLINE_MSG_PROP_TYPE_I4 << 8 )         | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 5 );
        public const ushort XONLINE_MSG_PROP_PHOTO_DATA               = ( XONLINE_MSG_PROP_TYPE_ATTACHMENT << 8 ) | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 6 );
        public const ushort XONLINE_MSG_PROP_PHOTO_DATA_CODEC         = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_GLOBAL | XONLINE_MSG_PROP_ID_BUILTIN | 7 ); 
        public const ushort XONLINE_MAX_SUBJECT_SIZE                  = 20;

        //
        //Video Message Properties
        //
        public const ushort XONLINE_MSG_PROP_VIDEO_FRAME_DATA         = ( XONLINE_MSG_PROP_TYPE_ATTACHMENT << 8 ) | ( XONLINE_MSG_PROP_ID_BUILTIN | 1 );
        public const ushort XONLINE_MSG_PROP_VIDEO_FRAME_CODEC        = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 2 );          //This defines the First Frame of the Video as JPG, BMP…etc if we wanted to show the First Frame of the Video in the HUD.
        public const ushort XONLINE_MSG_PROP_VIDEO_DATA               = ( XONLINE_MSG_PROP_TYPE_ATTACHMENT << 8 ) | ( XONLINE_MSG_PROP_ID_BUILTIN | 3 );
        public const ushort XONLINE_MSG_PROP_VIDEO_DATA_CODEC         = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 4 );
        public const ushort XONLINE_MSG_PROP_VIDEO_DATA_DURATION      = ( XONLINE_MSG_PROP_TYPE_I4 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 5 );

        //
        // Invite message properties
        //
        public const ushort XONLINE_MSG_PROP_SESSION_ID               = ( XONLINE_MSG_PROP_TYPE_I8 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 1 );
        public const ushort XONLINE_MSG_PROP_SESSION_DESCRIPTION      = ( XONLINE_MSG_PROP_TYPE_STRING<< 8 )      | ( XONLINE_MSG_PROP_ID_BUILTIN | 2 );
        public const ushort XONLINE_MSG_PROP_SESSION_HOST_XNADDR      = ( XONLINE_MSG_PROP_TYPE_I8<< 8 )          | ( XONLINE_MSG_PROP_ID_BUILTIN | 3 );
        public const ushort XONLINE_MSG_PROP_SESSION_HOST_KEY         = ( XONLINE_MSG_PROP_TYPE_I8<< 8 )          | ( XONLINE_MSG_PROP_ID_BUILTIN | 4 );

        //
        // Custom message properties
        //
        public const ushort XONLINE_MSG_PROP_GAME_MESSAGE             = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 1 );
        public const ushort XONLINE_MSG_PROP_PLAYER_MESSAGE           = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 2 );
        public const ushort XONLINE_MSG_PROP_CUSTOM_ACTIONS           = ( XONLINE_MSG_PROP_TYPE_BINARY << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 3 );
        public const ushort XONLINE_MSG_PROP_CUSTOM_PAYLOAD           = ( XONLINE_MSG_PROP_TYPE_BINARY << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 4 );

        //
        // Live system message properties
        //
        public const ushort XONLINE_MSG_PROP_SYSTEM_TEXT              = ( XONLINE_MSG_PROP_TYPE_STRING_ID << 8 )  | ( XONLINE_MSG_PROP_ID_BUILTIN | 1 );
        public const ushort XONLINE_MSG_PROP_LINK_TO                  = ( XONLINE_MSG_PROP_TYPE_I4 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 2 );

        //
        // Competitions message properties
        //
        public const ushort XONLINE_MSG_PROP_COMP_DATASET             = ( XONLINE_MSG_PROP_TYPE_I4 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x1 );
        public const ushort XONLINE_MSG_PROP_COMP_NAME                = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x2 );
        public const ushort XONLINE_MSG_PROP_COMP_START               = ( XONLINE_MSG_PROP_TYPE_FILETIME << 8 )   | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x3 );
        public const ushort XONLINE_MSG_PROP_COMP_ROUND               = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x4 );
        public const ushort XONLINE_MSG_PROP_COMP_OPPONENT            = ( XONLINE_MSG_PROP_TYPE_STRING_ID << 8 )  | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x5 );
        public const ushort XONLINE_MSG_PROP_COMP_ADMIN               = ( XONLINE_MSG_PROP_TYPE_I8 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x6 );
        public const ushort XONLINE_MSG_PROP_COMP_REG_CLOSE           = ( XONLINE_MSG_PROP_TYPE_FILETIME << 8 )   | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x7 );
        public const ushort XONLINE_MSG_PROP_COMP_PRIVATE_SLOTS       = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x8 );
        public const ushort XONLINE_MSG_PROP_COMP_PUBLIC_SLOTS        = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x9 );
        public const ushort XONLINE_MSG_PROP_COMP_UNITS               = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0xA );
        public const ushort XONLINE_MSG_PROP_COMP_INTERVAL            = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0xB );
        public const ushort XONLINE_MSG_PROP_COMP_DAYMASK             = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0xC );
        public const ushort XONLINE_MSG_PROP_COMP_DESCRIPTION         = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 0xD );
        public const ushort XONLINE_MSG_PROP_COMP_URL                 = ( XONLINE_MSG_PROP_TYPE_STRING << 8 )     | ( XONLINE_MSG_PROP_ID_BUILTIN | 0xE );
        public const ushort XONLINE_MSG_PROP_COMP_EVENT_ID            = ( XONLINE_MSG_PROP_TYPE_I8 << 8 )         | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x10 );
        public const ushort XONLINE_MSG_PROP_COMP_EVENT_START         = ( XONLINE_MSG_PROP_TYPE_FILETIME << 8 )   | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x11 );

        //
        // Client Types
        //
        // XONLINE_MSG_TYPE_LIVE_MESSAGE may use the qwSenderContext
        //  to specify specific clients that should suppress the message 
        //  or refer the user to xbox.com to consume the message
        //
        public const byte XONLINE_MSG_CLIENT_XBOXCOM                  = 0x0000000000000001;
        public const byte XONLINE_MSG_CLIENT_XBOX360                  = 0x0000000000000002;
        public const byte XONLINE_MSG_CLIENT_ZUNE                     = 0x0000000000000004;
        public const byte XONLINE_MSG_CLIENT_PANORAMA                 = 0x0000000000000008;

        //
        // LinkTo Destinations
        //
        // XONLINE_MSG_TYPE_LIVE_MESSAGE has an optional property
        //  to specify a link to an abstract platform client destination that will allow
        //  the user to take action on the message. 
        //
        public const byte XONLINE_MSG_LINKTO_ACCOUNT_MANAGEMENT       = 0x00000001;

        //
        // Voice Codec types (values for XONLINE_MSG_PROP_VOICE_DATA_CODEC)
        //
        public const ushort XONLINE_PROP_VOICE_DATA_CODEC_WMAVOICE_V90      = 1;
        public const ushort XONLINE_PROP_VOICE_DATA_CODEC_SASE3200          = 2;

        //
        // Photo Encoding types (values for XONLINE_MSG_PROP_PHOTO_DATA_CODEC)
        //
        public const ushort XONLINE_PROP_PHOTO_DATA_CODEC_PNG      = 1;
        
        //
        //Personal Message Properties
        //None beyond the text and voice stuff above:
        //
         
        //
        //Quick Chat Invite Properties.
        //
        public const ushort XONLINE_HUD_MSG_PROP_VOICECHAT_PORT       = ( XONLINE_MSG_PROP_TYPE_I2 << 8 )           | ( XONLINE_MSG_PROP_ID_BUILTIN | 0x1 );
        
         
        //
        // Definitions that are internal only, in MSINTERNAL sections of xonline.x
        //

        public const uint XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN         = 64;

        // Valid values that can be passed in the dwFlags member of DeleteMessageMsg
        public const uint XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER       = 0x00000001;

        // Valid values that can be found in the dwFlags member of UserTitleData
        public const uint XMSG_USER_TITLE_FLAG_ACCEPT_MARKETING       = 0x00000001;

        // Valid values that can be passed in the dwFlags member of DeleteSystemMessageMsg
        public const uint XMSG_DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL  = 0x00000001;

        // Utility functions for converting message time values
        public static DateTime MsgTimeToDateTime( uint mt )
        {
            return DateTime.FromFileTimeUtc( (long)( ( (ulong) mt * 10000000 ) + 0x01C2B128BA2B4000 ) );
        }
        public static uint DateTimeToMsgTime( DateTime dt )
        {
            return (uint)( ( dt.ToFileTimeUtc() - 0x01C2B128BA2B4000 ) / 10000000 );
        }

        // RevokeMessageEx flags
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER    = 0x00000001;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID          = 0x00000002;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER      = 0x00000004;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT     = 0x00000008;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP        = 0x00000010;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE        = 0x00000020;
        public const uint XMSG_REVOKE_MESSAGE_EX_FLAGS_RESERVED       = 0xFFFFFFC0;
        
        // Message Notifications (Internal)
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_SAME_TITLE         = 0x000001;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_SAME_PUBLISHER     = 0x000002;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND = 0x000004;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_HAS_VOICE          = 0x000008;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_HAS_TEXT           = 0x000010;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_ALT_TITLE          = 0x000020;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_TITLE_RESERVED     = 0xFF0000;
        public const uint XONLINE_MSG_NOTIFICATION_FLAG_RESERVED           = 0x00FFC0;

    }; // end definitions


    public class MessagingXrlObject : XRLObject2
    {
        public override string Xrl
        {
            get
            {
                return "/xpnfront/xmessaging.srf";
            }
        }
    }
    //
    // Structure Representing a single message property. 
    //  Maps to XMSG_PROPERTY in xonline.x
    //  
    public class MessageProperty : WireData
    {
        public ushort           wPropTag;           // This property's unique identifier

        // The following 3 fields are part of the unnamed union
        //  in _XMSG_PROPERTY
        public ushort           wPropOffset;        // The offset from the start of rgbData of this property's data
        // public ushort        wData;              // For type XONLINE_MSG_PROP_TYPE_I2 this contains the actual data
        // public byte          bData;              // For type XONLINE_MSG_PROP_TYPE_I1 and XONLINE_MSG_PROP_TYPE_BOOL this contains the actual data

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(wPropTag);
            binaryWriter.Write(wPropOffset);
        }
    };

    
    //
    // Structure Representing the entire message details. 
    //  Maps to XMSG_DETAILS in xonline.x
    //  
    public class MessageDetails : WireData
    {
        public ushort           wPropCount;
        public ushort           cbData;
              
        [WireInfo(SizeParam="wPropCount")]
        public MessageProperty[]  rgProperties;     // Property descriptors
        
        [WireInfo(SizeParam="cbData")]
        public byte []          rgbData;            // Property data

        public override int Size()
        {
            // pDetails->cbData + sizeof( XMSG_DETAILS ) + ( pDetails->wPropCount * sizeof( XMSG_PROPERTY ) )
            return cbData + 4 + ( wPropCount * 4 );
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // fixup the array sizes
            wPropCount = rgProperties == null ? (ushort)0 : (ushort)rgProperties.Length;
            cbData = rgbData == null ? (ushort)0 : (ushort)rgbData.Length;

            binaryWriter.Write(wPropCount);
            binaryWriter.Write(cbData);
            for (int i = 0; i < wPropCount; ++i)
            {
                rgProperties[i].WriteStream(binaryWriter);
            }
            if (rgbData != null && cbData > 0)
            {
                binaryWriter.Write(rgbData);
            }
        }
    };


    //
    // Structure Representing a binary property.
    //  Maps to XMSG_PROPERTY_BINARY in xonline.x
    //  
    public class MessageBinaryProperty : WireData
    {
        public ushort           cbData;

        [WireInfo(SizeParam="cbData")]
        public byte []          rgbData;            // Property data
    };


    //
    // Structure Representing a binary property.
    //  Maps to XMSG_PROPERTY_STRING in xonline.x
    //  
    public class MessageStringProperty : WireData
    {
        public ushort           cbString;

        [WireInfo(SizeParam="cbString", NullTerminate=true)]
        public string           szString;           // Property data
    };


    //
    // Structure Representing an attachment property. 
    //  Maps to XMSG_PROPERTY_ATTACHMENT in xonline.x
    //  
    public class MessageAttachmentProperty : WireData
    {
        public uint             cbAttach;
        public uint             dwAttachFlags;
        public uint             cbAttachUrl;
        
        [WireInfo(SizeParam="cbAttachUrl", NullTerminate=true)]
        public string           szAttachUrl;     
    };


    //
    // Structure Representing summary message data
    //  maps to Q_MESSAGE_SUMMARY in xonline.x
    //  
    public class MessageSummary : WireData
    {
        public ulong            qwSenderID;
        public ulong            qwSenderContext;
        public uint             mtSentTime;
        public uint             dwMessageID;
        public uint             dwMessageFlags;
        public uint             dwSenderTitleID;
        public ushort           wExpireMinutes;       // An offset in minutes from the sent time
        public ushort           cbDetails;
        public byte             bMessageType;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE - 1)]
        public string           szSenderName;

        public static int StaticSize()
        {
            // sizeof( Q_MESSAGE_SUMMARY )
            return 52;
        }
    };


    //
    // Structure Representing summary message data
    //  maps to Q_MESSAGE_SUMMARY_2 in xonline.x
    //  
    public class MessageSummary2 : WireData
    {
        public ulong            qwSenderID;
        public ulong            qwSenderContext;
        public uint             mtSentTime;
        public uint             dwMessageID;
        public uint             dwMessageFlags;
        public uint             dwSenderTitleID;
        public ushort           wExpireMinutes;       // An offset in minutes from the sent time
        public ushort           cbDetails;
        public byte             bMessageType;
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE - 1)]
        public string           szSenderName;

        [WireInfo(ArraySize=MsgDefs.XONLINE_MAX_SUBJECT_SIZE * 2)]
        public byte[]           rgbSubject;

        public string szSubject
        {
            get
            {
                int iMaxIndex = 0;
                for (int i = 0; i < rgbSubject.Length; i += 2)
                {
                    if (rgbSubject[i] == 0 && rgbSubject[i+1] == 0)
                    {
                        iMaxIndex = i;
                        break;
                    }
                }

                return new System.Text.UnicodeEncoding().GetString(rgbSubject, 0, iMaxIndex);
            }

            set
            { 
                string szText = value;
                if (szText.Length >= MsgDefs.XONLINE_MAX_SUBJECT_SIZE)
                {
                    szText = szText.Substring(0, MsgDefs.XONLINE_MAX_SUBJECT_SIZE - 1);
                }

                byte[] rgbData = (new System.Text.UnicodeEncoding()).GetBytes(szText);

                rgbSubject = new byte[MsgDefs.XONLINE_MAX_SUBJECT_SIZE * 2];
                for (int i = 0; i < rgbSubject.Length; i++)
                {
                    if (i < rgbData.Length)
                    {
                        rgbSubject[i] = rgbData[i];
                    }
                    else
                    {
                        rgbSubject[i] = 0;
                    }
                }
            }
        }

        public static int StaticSize()
        {
            // sizeof( Q_MESSAGE_SUMMARY )
            return 52 + (MsgDefs.XONLINE_MAX_SUBJECT_SIZE * 2);
        }
    };


    //
    // Structure Representing a request to enumerate messages on behalf of a user
    //  maps to Q_ENUM_MESSAGES_MSG in xonline.x
    //  
    public class EnumerateMessagesMsg : MessagingXrlObject
    {
        public EnumerateMessagesMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_MESSAGES,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( Q_ENUM_MESSAGES_MSG )
            return 40;
        }        
    }

    //
    // Structure Representing the reply to an EnumerateMessages message
    //  maps to Q_ENUM_MESSAGES_REPLY_MSG in xonline.x
    //  
    public class EnumerateMessagesReply : XRLObject2
    {
        public EnumerateMessagesReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_MESSAGES_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ushort           cMessages;

        [WireInfo(SizeParam="cMessages")]        
        public MessageSummary[]  rgMessages = null;

        public override int Size()
        {
            // sizeof( Q_ENUM_MESSAGES_REPLY_MSG ) + cMessages * sizeof( Q_MESSAGE_SUMMARY )
            return 38 + ( cMessages * MessageSummary.StaticSize() );
        }        
    }


    //
    // Structure Representing a request to enumerate messages on behalf of a user
    //  maps to Q_ENUM_MESSAGES_2_MSG in xonline.x
    //  
    public class EnumerateMessages2Msg : MessagingXrlObject
    {
        public EnumerateMessages2Msg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( Q_ENUM_MESSAGES_2_MSG )
            return 40;
        }        
    }

    //
    // Structure Representing the reply to an EnumerateMessages message
    //  maps to Q_ENUM_MESSAGES_REPLY_MSG in xonline.x
    //  
    public class EnumerateMessages2Reply : XRLObject2
    {
        public EnumerateMessages2Reply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ushort           cMessages;

        [WireInfo(SizeParam="cMessages")]        
        public MessageSummary2[]  rgMessages = null;

        public override int Size()
        {
            // sizeof( Q_ENUM_MESSAGES_2_REPLY_MSG ) + cMessages * sizeof( Q_ENUM_MESSAGE_2_REPLY )
            return 38 + ( cMessages * MessageSummary2.StaticSize() );
        }        
    }


    //
    // Structure Representing the reply for the MessageSummary of a particular message
    //  maps to Q_MESSAGE_SUMMARY_MSG in xonline.x
    //  
    public class MessageSummaryMsg : XRLObject2
    {
        public MessageSummaryMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwMessageID;  

        public override int Size()
        {
            // sizeof( Q_MESSAGE_SUMMARY_MSG )
            return 44;
        }        
    };

    //
    // Structure Representing a request for the MessageSummary of a particular message
    //  maps to Q_MESSAGE_SUMMARY_REPLY_MSG in xonline.x
    //  
    public class MessageSummaryReply : XRLObject2
    {
        public MessageSummaryReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        [WireInfo(Serialize=false)]
        public MessageSummary   summary;

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );
            if( HResult.Succeeded( hr ) )
            {
                summary = new MessageSummary();
                summary.ReadStream( binaryReader );
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );
            if( HResult.Succeeded( hr ) )
            {
                summary.WriteStream( binaryWriter );
            }
        }

        public override int Size()
        {
            ushort cbSummary = 0;
            if( HResult.Succeeded( hr ) )
            {
                cbSummary = (ushort) MessageSummary.StaticSize();
            }

            // sizeof( part of Q_MESSAGE_SUMMARY_REPLY_MSG ) + sizeof( Q_MESSAGE_SUMMARY )
            return 36 + cbSummary;
        }        
    };


    //
    // Structure Representing the reply for the MessageSummary2 of a particular message
    //  maps to Q_MESSAGE_SUMMARY_2_MSG in xonline.x
    //  
    public class MessageSummary2Msg : XRLObject2
    {
        public MessageSummary2Msg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_2,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwMessageID;  

        public override int Size()
        {
            // sizeof( Q_MESSAGE_SUMMARY_2_MSG )
            return 44;
        }        
    };

    //
    // Structure Representing a request for the MessageSummary2 of a particular message
    //  maps to Q_MESSAGE_SUMMARY_REPLY_MSG in xonline.x
    //  
    public class MessageSummary2Reply : XRLObject2
    {
        public MessageSummary2Reply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_2_REPLY, this);
        }

        public BaseHeader       header;
        public HResult          hr;
        [WireInfo(Serialize=false)]
        public MessageSummary2  summary;

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            summary = new MessageSummary2();
            summary.ReadStream( binaryReader );

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );
            if( HResult.Succeeded( hr ) )
            {
                summary.WriteStream( binaryWriter );
            }
            else 
            {
                // If there is a failure, write an empty summary.  This emulates the behavior of the INH's Switchboard::SendEmptyReply() function.
                MessageSummary2 emptySummary = new MessageSummary2();
                emptySummary.WriteStream( binaryWriter );
            }
        }

        public override int Size()
        {
            // sizeof( part of Q_MESSAGE_SUMMARY_REPLY_2_MSG ) + sizeof( Q_MESSAGE_SUMMARY_2 )
            return 36 + MessageSummary2.StaticSize();
        }        
    };


    //
    // Structure Representing a request for the MessageDetails of a particular message
    //  maps to Q_MESSAGE_DETAILS_MSG in xonline.x
    //  
    public class MessageDetailsMsg : MessagingXrlObject
    {
        public MessageDetailsMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_DETAILS,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwMessageID;    
        public uint             dwSetFlags;
        public uint             dwUnsetFlags;

        public override int Size()
        {
            // sizeof( Q_MESSAGE_DETAILS_MSG )
            return 52;
        }
    };

    //
    // Structure Representing the reply or the MessageDetails of a particular message
    //  maps to Q_MESSAGE_DETAILS_REPLY_MSG in xonline.x
    //  
    public class MessageDetailsReply : XRLObject2
    {
        public MessageDetailsReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_DETAILS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        [WireInfo(Serialize=false)]
        public MessageSummary   summary;
        [WireInfo(Serialize=false)]
        public MessageDetails   details;

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            summary = new MessageSummary();
            summary.ReadStream( binaryReader );

            if( HResult.Succeeded( hr ) )
            {
                if( 0 != summary.cbDetails )
                {
                    details = new MessageDetails();
                    details.ReadStream( binaryReader );
                }
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );

            if( HResult.Succeeded( hr ) )
            {
                summary.WriteStream( binaryWriter );

                if( 0 != summary.cbDetails )
                {
                    details.WriteStream( binaryWriter );
                }
            }
            else 
            {
                // If there is a failure, write an empty summary.  This emulates the behavior of the INH's Switchboard::SendEmptyReply() function.
                MessageSummary emptySummary = new MessageSummary();
                emptySummary.WriteStream( binaryWriter );
            }
        }

        public override int Size()
        {
            // sizeof( part of Q_MESSAGE_SUMMARY_REPLY_MSG ) + sizeof( Q_MESSAGE_SUMMARY ) + cbDetails
            return 36 + MessageSummary.StaticSize() + summary.cbDetails;
        }        
    };


    //
    // Structure Representing a request to delete a particular message
    //  maps to Q_DELETE_MESSAGE_MSG in xonline.x
    //  
    public class DeleteMessageMsg : XRLObject2
    {
        public DeleteMessageMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_MESSAGE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwMessageID;    
        public uint             dwFlags;

        public override int Size()
        {
            // sizeof( Q_DELETE_MESSAGE_MSG )
            return 48;
        }        
    };

    //
    // Structure Representing the reply to a DeleteMessage message
    //  maps to Q_DELETE_MESSAGE_REPLY_MSG in xonline.x
    //  
    public class DeleteMessageReply : XRLObject2
    {
        public DeleteMessageReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_MESSAGE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( Q_DELETE_MESSAGE_REPLY_MSG )
            return 36;
        }        
    };


    //
    // Structure Representing the result of a message send to a specific PUID
    //  maps to Q_RECIPIENT_RESULT in xonline.x
    //  
    public class RecipientResult: WireData
    {
        public ulong            qwUserID;
        public uint             dwMessageID; // If the send failed, this is the error code, if it succeeded this is the message ID

        public static int StaticSize()
        {
            // sizeof( Q_RECIPIENT_RESULT )
            return 12;
        }        
    };  


    //
    // Structure Representing a request to send a message in the messaging service
    //  maps to Q_SEND_MESSAGE_MSG in xonline.x
    //  
    public class SendMessageMsg: XRLObject2
    {
        public SendMessageMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SEND_MESSAGE,this);
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwSenderContext;
        public uint             dwMessageFlags;
        public uint             dwSenderTitleID;
        public ushort           wExpireMinutes;       // An offset in minutes from the sent time
        public ushort           cbDetails;
        public ushort           cRecipients;
        public byte             bMessageType;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE - 1)]
        public string           szSenderName;

        [WireInfo(SizeParam="cRecipients")]
        public ulong []         qwRecipientIDs;

        [WireInfo(Serialize=false)]
        public MessageDetails   details;           // If there are details, they go afterwards

        public override int Size()
        {
            // sizeof( Q_SEND_MESSAGE_MSG ) + ( cRecipients * sizeof( ULONGLONG ) ) + cbDetails
            return 78 + ( cRecipients * 8 ) + cbDetails;
        }        

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( 0 != cbDetails )
            {
                details = new MessageDetails();
                details.ReadStream( binaryReader );
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );

            if( 0 != cbDetails )
            {
                details.WriteStream( binaryWriter );
            }
        }
    };
    
    
    //
    // Structure Representing a complete SendMessage response message
    //  maps to Q_SEND_MESSAGE_REPLY_MSG in xonline.x
    //  
    public class SendMessageReply: XRLObject2
    {   
        public SendMessageReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SEND_MESSAGE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ushort           cRecipients;
        
        [WireInfo(SizeParam="cRecipients")]
        public RecipientResult [] recipients;            

        public override int Size()
        {
            // sizeof( Q_SEND_MESSAGE_REPLY_MSG ) + cRecipients * sizeof( Q_RECIPIENT_RESULT )
            return 38 + ( cRecipients * RecipientResult.StaticSize() );
        }        
    }    


    //
    // Structure Representing a request to revoke a particular message
    //  maps to Q_REVOKE_MESSAGE_MSG in xonline.x
    //  
    public class RevokeMessageMsg : XRLObject2
    {
        public RevokeMessageMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_REVOKE_MESSAGE,this);
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwSenderContext;
        public ushort           cRecipients;
        public byte             bMessageType;
        
        [WireInfo(SizeParam="cRecipients")]
        public RecipientResult[] rgRecipients;            

        public override int Size()
        {
            // sizeof( Q_REVOKE_MESSAGE_MSG ) + cRecipients * sizeof( Q_RECIPIENT_RESULT )
            return 51 + ( cRecipients * RecipientResult.StaticSize() );
        }        
    };


    //
    // Structure Representing a request to revoke a particular message
    //  maps to Q_REVOKE_MESSAGE_EX_MSG in xonline.x
    //  
    public class RevokeMessageExMsg : XRLObject2
    {
        public RevokeMessageExMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_REVOKE_MESSAGE_EX,this);
        }

        public BaseHeader       header;
        public ulong            qwSenderID;
        public ulong            qwSenderContext;
        public uint             dwFlags;
        public ushort           wPropTag;
        public ushort           cRecipients;
        public ushort           cbProp;
        public byte             bMessageType;
        
        [WireInfo(SizeParam="cRecipients")]
        public RecipientResult[] rgRecipients;            

        [WireInfo(SizeParam="cbProp")]
        public byte[]           rgbProp;

        public override int Size()
        {
            // sizeof( Q_REVOKE_MESSAGE_EX_MSG ) + cRecipients * sizeof( Q_RECIPIENT_RESULT ) + cbProp
            return 59 + ( cRecipients * RecipientResult.StaticSize() ) + cbProp;
        }        
    };


    //
    // Structure Representing the reply to a RevokeMessage message
    //  maps to Q_REVOKE_MESSAGE_REPLY_MSG in xonline.x
    //  
    public class RevokeMessageReply : XRLObject2
    {
        public RevokeMessageReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_REVOKE_MESSAGE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( Q_REVOKE_MESSAGE_REPLY_MSG )
            return 36;
        }        
    };


    //
    // Structure Representing a request to delete a particular message
    //  maps to Q_DELETE_TITLE_MSG in xonline.x
    //  
    public class DeleteTitleMsg : XRLObject2
    {
        public DeleteTitleMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_TITLE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;    

        public override int Size()
        {
            // sizeof( Q_DELETE_TITLE_MSG )
            return 44;
        }        
    };

    //
    // Structure Representing the reply to a DeleteMessage message
    //  maps to Q_DELETE_TITLE_REPLY_MSG in xonline.x
    //  
    public class DeleteTitleReply : XRLObject2
    {
        public DeleteTitleReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_TITLE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( Q_DELETE_TITLE_REPLY_MSG )
            return 36;
        }        
    };


    //
    // Structure Representing a request to enumerate titles for a user
    //  maps to Q_ENUM_TITLES_MSG in xonline.x
    //  
    public class EnumerateTitlesMsg : XRLObject2
    {
        public EnumerateTitlesMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_TITLES,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;

        public override int Size()
        {
            // sizeof( Q_ENUM_TITLES_MSG )
            return 40;
        }        
    };

    //
    // Structure Representing a user-owned title
    //  maps to Q_USER_TITLE in xonline.x
    //  
    public class UserTitleData : WireData
    {
        public uint             dwTitleID;
        public DateTime         dtLastLogon;
        public uint             dwFlags;

        public static int StaticSize()
        {
            // sizeof( Q_USER_TITLE )
            return 16;
        }   
    };

    //
    // Structure Representing the reply to an EnumerateTitles message
    //  maps to Q_ENUM_TITLES_REPLY_MSG in xonline.x
    //  
    public class EnumerateTitlesReply : XRLObject2
    {
        public EnumerateTitlesReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_TITLES_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ushort           cTitles;    
    
        [WireInfo(SizeParam="cTitles")]
        public UserTitleData[]  rgTitles;

        public override int Size()
        {
            // sizeof( Q_ENUM_TITLES_REPLY_MSG ) + cTitles * sizeof( Q_USER_TITLE )
            return 38 + ( cTitles + UserTitleData.StaticSize() );
        }   
    };


    //
    // Structure Representing a request to set/unset flags on a particular message
    //  maps to Q_MESSAGE_FLAGS_MSG in xonline.x
    //  
    public class MessageFlagsMsg : XRLObject2
    {
        public MessageFlagsMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_FLAGS,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwMessageID;
        public uint             dwSetFlags;
        public uint             dwUnsetFlags;

        public override int Size()
        {
            // sizeof( Q_MESSAGE_FLAGS_MSG )
            return 52;
        }   
    };

    //
    // Structure Representing the reply to a MessageFlags message
    //  maps to Q_MESSAGE_FLAGS_REPLY_MSG in xonline.x
    //  
    public class MessageFlagsReply : XRLObject2
    {
        public MessageFlagsReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_MESSAGE_FLAGS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( Q_MESSAGE_FLAGS_REPLY_MSG )
            return 36;
        }   
    };


    //
    // Structure Representing summary system message data
    //  maps to Q_SYSTEM_MESSAGE_SUMMARY in xonline.x
    //  
    public class SystemMessageSummary : WireData
    {
        public uint             dwTitleID;

        public ulong            qwSenderContext;
        public DateTime         dtSentTime;
        public uint             dwRegion;
        public uint             dwMessageID;
        public uint             dwMessageFlags;
        public ushort           wExpireMinutes;       // An offset in minutes from the sent time
        public ushort           cbDetails;
        public byte             bMessageType;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE - 1)]
        public string           szSenderName;

        [WireInfo(ArraySize=(int)MsgDefs.XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN)]
        public string           szDescription;

        public static int StaticSize()
        {
            // sizeof( Q_SYSTEM_MESSAGE_SUMMARY )
            return 116;
        }   
    };


    //
    // Structure Representing a request to enumerate system messages on behalf of a title
    //  maps to Q_ENUM_SYSTEM_MESSAGES_MSG in xonline.x
    //  
    public class EnumerateSystemMessagesMsg : XRLObject2
    {
        public EnumerateSystemMessagesMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_SYSTEM_MESSAGES,this);
        }

        public BaseHeader       header;
        public uint             dwTitleID;

        public override int Size()
        {
            // sizeof( Q_ENUM_SYSTEM_MESSAGES_MSG )
            return 36;
        }   
    }

    //
    // Structure Representing the reply to an EnumerateSystemMessages message
    //  maps to Q_ENUM_SYSTEM_MESSAGES_REPLY_MSG in xonline.x
    //  
    public class EnumerateSystemMessagesReply : XRLObject2
    {
        public EnumerateSystemMessagesReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_ENUM_SYSTEM_MESSAGES_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ushort           cMessages;

        [WireInfo(SizeParam="cMessages")]        
        public SystemMessageSummary[]  rgMessages = null;

        public override int Size()
        {
            // sizeof( Q_ENUM_SYSTEM_MESSAGES_REPLY_MSG ) + cMessages * sizeof( Q_SYSTEM_MESSAGE_SUMMARY )
            return 38 + ( cMessages * SystemMessageSummary.StaticSize() );
        }   
    }


    //
    // Structure Representing a request for the message details of a system message
    //  maps to Q_SYSTEM_MESSAGE_DETAILS_MSG in xonline.x
    //  
    public class SystemMessageDetailsMsg : XRLObject2
    {
        public SystemMessageDetailsMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SYSTEM_MESSAGE_DETAILS,this);
        }

        public BaseHeader       header;
        public uint             dwTitleID;
        public uint             dwMessageID;

        public override int Size()
        {
            // sizeof( Q_SYSTEM_MESSAGE_DETAILS_MSG )
            return 40;
        }   
    };

    //
    // Structure Representing the reply to a SystemMessageDetails message
    //  maps to Q_SYSTEM_MESSAGE_DETAILS_REPLY_MSG in xonline.x
    //  
    public class SystemMessageDetailsReply : XRLObject2
    {
        public SystemMessageDetailsReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SYSTEM_MESSAGE_DETAILS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public SystemMessageSummary   summary;
        [WireInfo(Serialize=false)]
        public MessageDetails   details;

        public override int Size()
        {
            // sizeof( part of Q_SYSTEM_MESSAGE_DETAILS_REPLY_MSG ) + sizeof( Q_SYSTEM_MESSAGE_SUMMARY ) + cbDetails
            return 36 + SystemMessageSummary.StaticSize() + summary.cbDetails;
        }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( 0 != summary.cbDetails )
            {
                details = new MessageDetails();
                details.ReadStream( binaryReader );
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );

            if( 0 != summary.cbDetails )
            {
                details.WriteStream( binaryWriter );
            }
        }
    };


    // 
    // Structure Representing a request to delete a particular system message
    //  maps to Q_DELETE_SYSTEM_MESSAGE_MSG in xonline.x
    //  
    public class DeleteSystemMessageMsg : XRLObject2
    {
        public DeleteSystemMessageMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_SYSTEM_MESSAGE,this);
        }

        public BaseHeader       header;
        public uint             dwTitleID;
        public uint             dwMessageID;
        public uint             dwFlags;

        public override int Size()
        {
            // sizeof( Q_DELETE_SYSTEM_MESSAGE_MSG )
            return 44;
        }   
    };

    //
    // Structure Representing the reply to a DeleteSystemMessage message
    //  maps to Q_DELETE_SYSTEM_MESSAGE_REPLY_MSG in xonline.x
    //  
    public class DeleteSystemMessageReply : XRLObject2
    {
        public DeleteSystemMessageReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_DELETE_SYSTEM_MESSAGE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( Q_DELETE_SYSTEM_MESSAGE_REPLY_MSG )
            return 36;
        }   
    };


    //
    // Structure Representing a request to send a system message in the messaging service
    //  maps to Q_SEND_SYSTEM_MESSAGE_MSG in xonline.x
    //  
    public class SendSystemMessageMsg: XRLObject2
    {
        public SendSystemMessageMsg()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SEND_SYSTEM_MESSAGE,this);
        }

        public BaseHeader       header;
        public uint             dwTitleID;
        public ulong            qwSenderContext;
        public DateTime         dtSentTime;
        public uint             dwRegion;
        public uint             dwMessageFlags;
        public ushort           wExpireMinutes;       // An offset in minutes from the sent time
        public ushort           cbDetails;
        public byte             bMessageType;

        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE - 1)]
        public string           szSenderName;

        [WireInfo(ArraySize=(int)MsgDefs.XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN)]
        public string           szDescription;

        [WireInfo(Serialize=false)]
        public MessageDetails   details;           // If there are details, they go afterwards

        public override int Size()
        {
            // sizeof( Q_SEND_SYSTEM_MESSAGE_MSG ) + cbDetails
            return 144 + cbDetails;
        }        

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( 0 != cbDetails )
            {
                details = new MessageDetails();
                details.ReadStream( binaryReader );
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            base.WriteStream( binaryWriter );

            if( 0 != cbDetails )
            {
                details.WriteStream( binaryWriter );
            }
        }
    };
    
    
    //
    // Structure Representing a complete SendSystemMessage response message
    //  maps to Q_SEND_SYSTEM_MESSAGE_REPLY_MSG in xonline.x
    //  
    public class SendSystemMessageReply: XRLObject2
    {   
        public SendSystemMessageReply()
        {
            header = new BaseHeader(Q_MSG_TYPES.QMSG_SEND_SYSTEM_MESSAGE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public uint             dwMessageID;

        public override int Size()
        {
            // sizeof( Q_SEND_SYSTEM_MESSAGE_REPLY_MSG )
            return 40;
        }   
    }    
}
