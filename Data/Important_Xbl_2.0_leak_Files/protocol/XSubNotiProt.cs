using System;
using System.Collections;
using System.Runtime.InteropServices;



namespace xonline.common.protocol.SubNoti
{
    // Schema identifier for messages.
    public enum MESSAGE_TYPES : uint
    {
        /* IF YOU ADD ANYTHING HERE, ALSO ADD TO SubNotiDefs.MessageTypeToString() BELOW! */
        
        // MIN_REQUEST_TYPE
        eConnect = 100,
        eDisconnect = 101,
        eSubscribe = 102,
        eUnsubscribe = 103,
        eQuery = 104,
        ePublish = 105,
        // MAX_REQUEST_TYPE

        // MIN_REPLY_TYPE
        eErrorReply = 300,
        eConnectReply = 301,
        eDisconnectReply = 302,
        eSubscribeReply = 303,
        eUnsubscribeReply = 304,
        eQueryReply = 305,
        ePublishReply = 306,
        // MAX_REPLY_TYPE

        // MIN_NOTIFICATION_TYPE
        eDataNotification = 500
        // MAX_NOTIFICATION_TYPE
    };

    public class SubNotiDefs
    {
        // protocol version.
        public const int CURRENT_PROTOCOL_VERSION = 1;
        public const uint MIN_REQUEST_TYPE = 100;
        public const uint MAX_REQUEST_TYPE = 105;
        public const uint MIN_REPLY_TYPE = 300;
        public const uint MAX_REPLY_TYPE = 306;
        public const uint MIN_NOTIFICATION_TYPE = 500;
        public const uint MAX_NOTIFICATION_TYPE = 500;
        public const ushort MIN_DATA_TYPE = 1000;
        public const ushort MAX_DATA_TYPE = 1008;
        public const ushort MIN_INTERNAL_DATA_TYPE = 2000;
        public const ushort MAX_INTERNAL_DATA_TYPE = 2008;

        // message header flags.
        public const int XONLINE_CONNSRV_SUBSCRIBE_ABSOLUTE_SYNC = 0x1;
        public const int XONLINE_CONNSRV_CONNECT_RECONNECT = 0x1;

        public static uint UserIndicesToFlags(int[] rgUserIndices)
        {
            uint dwUserIndexFlags = 0;
            for (int iIndex = 0; iIndex < rgUserIndices.Length; iIndex++)
            {
                dwUserIndexFlags |= (uint)(1 << rgUserIndices[iIndex]);
            }

            return dwUserIndexFlags;
        }

        public static int[] UserFlagsToIndices(uint dwUserIndexFlags)
        {
            ArrayList alIndices = new ArrayList();
            
            int index = 0;
            while (dwUserIndexFlags > 0)
            {
                if ((dwUserIndexFlags & 1) != 0)
                {
                    alIndices.Add(index);
                }
                
                dwUserIndexFlags >>= 1;
                index += 1;
            }

            return (int[])(alIndices.ToArray(typeof(int)));
        }

        public static string MessageTypeToString(uint dwMessageType)
        {
            switch (dwMessageType)
            {
                case (uint)MESSAGE_TYPES.eConnect: return "eConnect";
                case (uint)MESSAGE_TYPES.eDisconnect: return "eDisconnect";
                case (uint)MESSAGE_TYPES.eSubscribe: return "eSubscribe";
                case (uint)MESSAGE_TYPES.eUnsubscribe: return "eUnsubscribe";
                case (uint)MESSAGE_TYPES.eQuery: return "eQuery";
                case (uint)MESSAGE_TYPES.ePublish: return "ePublish";
                case (uint)MESSAGE_TYPES.eErrorReply: return "eErrorReply";
                case (uint)MESSAGE_TYPES.eConnectReply: return "eConnectReply";
                case (uint)MESSAGE_TYPES.eDisconnectReply: return "eDisconnectReply";
                case (uint)MESSAGE_TYPES.eSubscribeReply: return "eSubscribeReply";
                case (uint)MESSAGE_TYPES.eUnsubscribeReply: return "eUnsubscribeReply";
                case (uint)MESSAGE_TYPES.eQueryReply: return "eQueryReply";
                case (uint)MESSAGE_TYPES.ePublishReply: return "ePublishReply";
                case (uint)MESSAGE_TYPES.eDataNotification: return "eDataNotification";
                default: return dwMessageType.ToString();
            }
        }

    };

    // header for all API message types in the subscription/notification system.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct BASE_MESSAGE_HEADER
    {
        // Protocol version identifier.
        public uint dwProtocolVersion;
        
        // API identifier.  see MESSAGE_TYPES.
        public uint dwMessageType;

        // Sequence number.
        public uint dwSeqNum;

        // User index map for users to which this message applies.
        // 1 << (user index)
        public uint dwUserIndexFlags;

        // Total size of the message, including sizeof(BASE_MESSAGE_HEADER).
        public uint dwTotalSize;

        // Extra flags for this message.
        public uint dwHeaderFlags;
    };

    // Generic error response.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct ERROR_REPLY_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // return code.
        public int hr;
    };

    // API to log on to the XSubNoti system.
    // This message contains everything the system needs to know about a user in order to service that user's requests.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct CONNECT_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // Number of connected users.
        public ushort wNumUsers;

        // ulong rgUserIDs[wNumUsers];
    };

    // response to CONNECT_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct CONNECT_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;
    };

    // API to log off from the XSubNoti system.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct DISCONNECT_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // reason for disconnection?
        public uint dwReason;
    };

    // response to DISCONECT_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct DISCONNECT_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;
    };

    // API to create a subscription to specified data objects.
    // The current state of each subscribed object will be returned.  Additional changes made to subscribed objects
    // will be sent in further NOTIFICATION_MESSAGE packets until the objects are unsubscribed.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct SUBSCRIBE_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // number of objects requested.
        public uint dwNumDataObjects;

        // object specifiers.
        // DATA_OBJECT_SPECIFIER rgDataObjects[dwNumDataObjects];
    };

    // response to SUBSCRIBE_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct SUBSCRIBE_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;

        // number of objects returned.
        public uint dwNumDataObjects;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        // BASE_DATA_HEADER rgDataObjects[dwNumDataObjects];
    };

    // API to tear down subscriptions to specified data objects.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct UNSUBSCRIBE_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // number of objects requested.
        public uint dwNumDataObjects;

        // object specifiers.
        // DATA_OBJECT_SPECIFIER rgDataObjects[dwNumDataObjects];
    };

    // response to UNSUBSCRIBE_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct UNSUBSCRIBE_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;
    };

    // API to receive one-time value of specified data objects.  no subscription is made.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct QUERY_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // number of objects requested.
        public uint dwNumDataObjects;

        // object specifiers.
        // DATA_OBJECT_SPECIFIER rgDataObjects[dwNumDataObjects];
    };

    // response to QUERY_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct QUERY_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;

        // number of objects returned.
        public uint dwNumDataObjects;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        // BASE_DATA_HEADER rgDataObjects[dwNumDataObjects];
    };

    // API to publish value of specified data objects.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct PUBLISH_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // number of objects requested.
        public uint dwNumDataObjects;

        // object data.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        // BASE_DATA_HEADER rgDataObjects[dwNumDataObjects];
    };

    // response to PUBLISH_MESSAGE.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct PUBLISH_REPLY_MESSAGE
    {
        public ERROR_REPLY_MESSAGE errorMsg;
    }
    
    // message sent from server to client containing subscribed data objects that have changed.
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct NOTIFICATION_MESSAGE
    {
        public BASE_MESSAGE_HEADER header;
        
        // number of objects returned.
        public uint dwNumDataObjects;

        // the objects returned.  not actually a fixed size array.  each object size is held in BASE_DATA_HEAER.doSpec.dwObjectSize.
        // BASE_DATA_HEADER rgDataObjects[dwNumDataObjects];
    };

}

