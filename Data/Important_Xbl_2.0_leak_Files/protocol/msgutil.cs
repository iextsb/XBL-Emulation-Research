
using System;
using System.Collections;
using System.IO;
using System.Text;

using xonline.common.config;
using xonline.common.service;

namespace xonline.common.protocol 
{
    // Common code shared by CUserMessage and CSystemMessage for building messages
    public class CMessage
    {
        public void AddProperty( ushort wPropTag )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_NULL != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-null property type to a null value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = 0; // For NULL types there is no data
            m_alPropDescriptors.Add( prop );
        }

        public void AddProperty( ushort wPropTag, byte bData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_I1 != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-byte property type to a byte value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = bData; // For I1 types the data is held right in the offset
            m_alPropDescriptors.Add( prop );
        }

        public void AddProperty( ushort wPropTag, ushort wData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_I2 != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-ushort property type to a ushort value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = wData; // For I2 types the data is held right in the offset
            m_alPropDescriptors.Add( prop );
        }

        public void AddProperty( ushort wPropTag, uint dwData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_I4 != MsgDefs.XOnlineMessageGetPropType( wPropTag ) &&
                MsgDefs.XONLINE_MSG_PROP_TYPE_STRING_ID != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-uint property type to a uint value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            BinaryWriter writer = new BinaryWriter( m_PropDataStream );
            writer.Write( dwData );
        }

        public void AddProperty( ushort wPropTag, ulong qwData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_I8 != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-ulong property type to a ulong value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            BinaryWriter writer = new BinaryWriter( m_PropDataStream );
            writer.Write( qwData );
        }

        public void AddProperty( ushort wPropTag, string strData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_STRING != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-string property type to a string value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            // New UTF8 encoding, no byte order mark, throw on bad encoding
            UTF8Encoding utf8 = new UTF8Encoding( false, true );

            MessageStringProperty str = new MessageStringProperty();
            str.cbString = (ushort) utf8.GetByteCount( strData );
            str.szString = strData;
            str.WriteStream( m_PropDataStream );
        }

        public void AddProperty( ushort wPropTag, DateTime ftData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_FILETIME != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-time property type to a time value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            BinaryWriter writer = new BinaryWriter( m_PropDataStream );
            writer.Write( ftData.ToFileTimeUtc() );
        }

        public void AddProperty( ushort wPropTag, byte[] rgbData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_BINARY != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-binary property type to a binary value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            MessageBinaryProperty bin = new MessageBinaryProperty();
            bin.cbData = (ushort) rgbData.Length;
            bin.rgbData = rgbData;
            bin.WriteStream( m_PropDataStream );
        }

        public void AddAttachment( ushort wPropTag, string strStoragePath, uint cbAttachment, uint dwAttachFlags )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_ATTACHMENT != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-attachment property type to an attachment value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = (ushort) m_PropDataStream.Length;
            m_alPropDescriptors.Add( prop );

            // New UTF8 encoding, no byte order mark, throw on bad encoding
            UTF8Encoding utf8 = new UTF8Encoding( false, true );

            MessageAttachmentProperty attach = new MessageAttachmentProperty();
            attach.cbAttach = cbAttachment;
            attach.dwAttachFlags = dwAttachFlags;
            attach.cbAttachUrl = (uint) utf8.GetByteCount( strStoragePath );
            attach.szAttachUrl = strStoragePath;
            attach.WriteStream( m_PropDataStream );
        }

        public void AddProperty( ushort wPropTag, bool fData )
        {
            if( MsgDefs.XONLINE_MSG_PROP_TYPE_BOOL != MsgDefs.XOnlineMessageGetPropType( wPropTag ) )
            {
                throw new ApplicationException( "Setting a non-bool property type to a bool value" );
            }

            MessageProperty prop = new MessageProperty();
            prop.wPropTag = wPropTag;
            prop.wPropOffset = fData ? (ushort) 1 : (ushort) 0; // For BOOL types the data is held right in the offset
            m_alPropDescriptors.Add( prop );
        }

        public ushort SetDetails( ref MessageDetails details )
        {
            details.wPropCount = (ushort) m_alPropDescriptors.Count;

            if( 0 != m_alPropDescriptors.Count )
            {
                details.rgProperties = new MessageProperty[ m_alPropDescriptors.Count ];
                for( int iProp = 0; iProp < m_alPropDescriptors.Count; iProp++ )
                {
                    details.rgProperties[ iProp ] = (MessageProperty) m_alPropDescriptors[ iProp ];
                }

                details.rgbData = m_PropDataStream.ToArray();
                details.cbData = (ushort) m_PropDataStream.Length;

                return (ushort) details.Size();
            }
            else
            {
                details.cbData = 0;
                return 0;
            }
        }

        public void SetAuthData( string authdata )
        {
            m_AuthData = authdata;
        }

        public string GetAuthData()
        {
            return m_AuthData;
        }

        private ArrayList m_alPropDescriptors = new ArrayList();
        private MemoryStream m_PropDataStream = new MemoryStream();
        private string m_AuthData;

    } // class CMessage
 
    // Utility class for sending user messages
    public class CUserMessage : CMessage
    {
        public CUserMessage( ulong qwSenderPUID, ulong qwSenderContext, uint dwMessageFlags, uint dwSenderTitleID,
                            ushort wExpireMinutes, byte bMessageType, string strSenderName )
        {
            m_request = new SendMessageMsg();

            m_request.header.sgaddr.inaSg = 0;
            m_request.header.sgaddr.dwSpiSg = 0;
            m_request.header.sgaddr.qwXboxId = 0;
            m_request.header.sgaddr.abReserved = 0;
            m_request.header.dwSeqNum = 0;            

            m_request.qwSenderID = qwSenderPUID;
            m_request.qwSenderContext = qwSenderContext;
            m_request.dwMessageFlags = dwMessageFlags;
            m_request.dwSenderTitleID = dwSenderTitleID;
            m_request.wExpireMinutes = wExpireMinutes;
            m_request.cRecipients = 0;
            m_request.cbDetails = 0;
            m_request.bMessageType = bMessageType;
            m_request.szSenderName = strSenderName;
        
            m_request.details = new MessageDetails();
            m_request.details.wPropCount = 0;
            m_request.details.cbData = 0;
        }

        static public HResult SendUserMessageForGeneratedAccount( ulong userPuid )
        {
            HResult hr = HResult.E_UNEXPECTED;
            uint messageId = Config.GetUIntSetting(Setting.xuacs_WelcomeToXboxLiveMessageForGeneratedAccount);

            if ( 0 != messageId )
            {
                CUserMessage msg = new CUserMessage(
                      0                                     // qwSenderPUID
                    , 0                                     // qwSenderContext
                    , MsgDefs.XONLINE_MSG_FLAG_RECOMMENDED  // dwMessageFlags
                    , XOn.DASH_TITLE_ID                     // dwSenderTitleID
                    , 0                                     // wExpireMinutes = default
                    , MsgDefs.XONLINE_MSG_TYPE_LIVE_MESSAGE // bMessageType
                    , "LIVE System"                         // strSenderName 
                    );

                msg.AddRecipient( userPuid );
                msg.AddProperty( MsgDefs.XONLINE_MSG_PROP_SYSTEM_TEXT, messageId );

                hr = msg.Send();
            }

            return hr;
        }
        
        public void AddRecipient( ulong qwPUID )
        {
            m_alRecipients.Add( qwPUID );
        }

        public void AddRecipients( ulong[] rgqwPUIDs )
        {
            m_alRecipients.AddRange( rgqwPUIDs );
        }

        public SendMessageReply GetResponse()
        {
            return m_response;
        }

        public byte GetMessageType()
        {
            return m_request.bMessageType;
        }

        public ushort GetExpireMinutes()
        {
            return m_request.wExpireMinutes;
        }

        public uint GetSenderTitleId()
        {
            return m_request.dwSenderTitleID;
        }

        public ulong GetSenderId()
        {
            return m_request.qwSenderID;
        }

        public HResult Send()
        {
            ArrayList recipientList = (ArrayList)(m_alRecipients.Clone());

            // If there are no recipients, then there is nothing to send
            if( 0 == m_alRecipients.Count )
            {
                // Nothing to do
                m_response = new SendMessageReply();
                return 0;
            }

            return SendToList( recipientList );
        }


        /// <summary>
        /// Send message to given list of recipients, in batches of 100.
        /// </summary>
        /// 
        /// <param name="recipients">new list of recipients</param>
        /// <returns>HResult for last batch</returns>
        public HResult SendToList(ArrayList recipients)
        {
            return SendToList(recipients, 100);
        }

        /// <summary>
        /// Send message to given list of recipients, in batches with a size determined by the caller.
        /// </summary>
        /// 
        /// <param name="recipients">new list of recipients</param>
        /// <returns>HResult for last batch</returns>
        public HResult SendToList( ArrayList recipients, int batchLength )
        {
            int sent = 0; // messages sent
            
            // If there are no recipients, then there is nothing to send
            if( 0 == recipients.Count )
            {
                // Nothing to do
                m_response = new SendMessageReply();
                return HResult.S_OK;
            }

            HResult hr = HResult.S_OK;

            while( sent < recipients.Count )
            {
                // add the next batch of recipients
                m_request.cRecipients = (ushort)Math.Min(recipients.Count - sent, batchLength);
                m_request.qwRecipientIDs = new ulong[ m_request.cRecipients ]; 
                for( int iRecip = 0; iRecip < m_request.cRecipients; iRecip++ )
                {
                    m_request.qwRecipientIDs[ iRecip ] = (ulong) recipients[ sent + iRecip ];
                }

                hr = SendInternal();

                if (hr.IsFailure())
                {
                    return hr;
                }
                sent += m_request.cRecipients;
            }

            return hr;
        }
        

        private HResult SendInternal()
        {
            // Add any properties
            m_request.cbDetails = SetDetails( ref m_request.details );

            m_response = new SendMessageReply();
            XRLObject2 xrlo = (XRLObject2) m_response;

            HResult hr = XRLUtil.PostXrlRequest( VirtualInterface.xpnfd_messaging_int, "/xpnfront/xmessaging.srf", GetAuthData(), m_request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }                                    

            return m_response.hr;
        }

        private SendMessageMsg m_request;
        private SendMessageReply m_response;
        private ArrayList m_alRecipients = new ArrayList();

    }; // class CUserMessage

    // Utility class for sending system messages
    public class CSystemMessage : CMessage
    {
        public CSystemMessage( uint dwTitleID, ulong qwSenderContext, uint dwRegion, uint dwMessageFlags, 
                               ushort wExpireMinutes, byte bMessageType, string strSenderName, DateTime dtSentTime,
                               string strDescription )
        {
            m_request = new SendSystemMessageMsg();

            m_request.header.sgaddr.inaSg = 0;
            m_request.header.sgaddr.dwSpiSg = 0;
            m_request.header.sgaddr.qwXboxId = 0;
            m_request.header.sgaddr.abReserved = 0;
            m_request.header.dwSeqNum = 0;            

            m_request.dwTitleID = dwTitleID;
            m_request.qwSenderContext = qwSenderContext;
            m_request.dtSentTime = dtSentTime;
            m_request.dwRegion = dwRegion;
            m_request.dwMessageFlags = dwMessageFlags;
            m_request.wExpireMinutes = wExpireMinutes;
            m_request.cbDetails = 0;
            m_request.bMessageType = bMessageType;
            m_request.szSenderName = strSenderName;
            m_request.szDescription = strDescription;
        
            m_request.details = new MessageDetails();
            m_request.details.wPropCount = 0;
            m_request.details.cbData = 0;
        }

        public SendSystemMessageReply GetResponse()
        {
            return m_response;
        }

        public HResult Send()
        {
            // Add any properties
            m_request.cbDetails = SetDetails( ref m_request.details );

            m_response = new SendSystemMessageReply();
            XRLObject2 xrlo = (XRLObject2) m_response;

            HResult hr = XRLUtil.PostXrlRequest( VirtualInterface.xpnfd_messaging_int, "/xpnfront/xmessaging.srf", GetAuthData(), m_request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }                                    

            return m_response.hr;
        }

        private SendSystemMessageMsg m_request;
        private SendSystemMessageReply m_response;

    }; // class CSystemMessage

    //
    // Utility wrappers for making Messaging requests and replies as easy as a simple function call
    //
    public class MsgReq
    {
        // These two functions are used internally for all sending of requests.  They allow for overriding this class and
        // using some other sending mechanism besides PostXrlRequest.
        protected virtual HResult SendRequest( string strWho, XOService service, string path, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            return XRLUtil.PostXrlRequest( service, path, postOb, ref respOb );
        }

        protected virtual HResult SendRequest( string strWho, XOService service, string path, XRLObject2 postOb )
        {
            return XRLUtil.PostXrlRequest( service, path, postOb );
        }

        public HResult EnumMessages( ulong qwUserId, out ushort cMessages, out MessageSummary[] rgMessages )
        {
            EnumerateMessagesMsg request = new EnumerateMessagesMsg();
            EnumerateMessagesReply response = new EnumerateMessagesReply();

            // Build the request
            request.qwUserID = qwUserId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "EnumMessages, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );
            if (hr.IsFailure())
            {
                cMessages = 0;
                rgMessages = null;
                return hr;
            }

            cMessages = response.cMessages;
            rgMessages = response.rgMessages;

            return response.hr;
        }

        public HResult GetMessageSummary( ulong qwUserId, uint dwMessageId, out MessageSummary summary )
        {
            MessageSummaryMsg request = new MessageSummaryMsg();
            MessageSummaryReply response = new MessageSummaryReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwMessageID = dwMessageId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "GetMessageSummary, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if(hr.IsFailure())
            {
                summary = null;
                return hr;
            }

            summary = response.summary;

            return response.hr;
        }

        public HResult GetMessageDetails( ulong qwUserId, uint dwMessageId, uint dwSetFlags, uint dwUnsetFlags, out MessageSummary summary, out MessageDetails details )
        {
            MessageDetailsMsg request = new MessageDetailsMsg();
            MessageDetailsReply response = new MessageDetailsReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwMessageID = dwMessageId;
            request.dwSetFlags = dwSetFlags;
            request.dwUnsetFlags = dwUnsetFlags;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "GetMessageDetails, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if(hr.IsFailure())
            {
                summary = null;
                details = null;
                return hr;
            }

            summary = response.summary;
            details = response.details;

            return response.hr;
        }

        public HResult DeleteMessage( ulong qwUserId, uint dwMessageId, uint dwFlags )
        {
            DeleteMessageMsg request = new DeleteMessageMsg();
            DeleteMessageReply response = new DeleteMessageReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwMessageID = dwMessageId;
            request.dwFlags = dwFlags;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "DeleteMessage, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult SetMessageFlags( ulong qwUserId, uint dwMessageId, uint dwSetFlags, uint dwUnsetFlags )
        {
            MessageFlagsMsg request = new MessageFlagsMsg();
            MessageFlagsReply response = new MessageFlagsReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwMessageID = dwMessageId;
            request.dwSetFlags = dwSetFlags;
            request.dwUnsetFlags = dwUnsetFlags;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "SetMessageFlags, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult SendMessage( 
            ulong qwSenderId, 
            string szSenderName,
            uint dwSenderTitleId,
            ulong qwSenderContext, 
            uint dwMessageFlags,
            ushort wExpireMinutes,
            byte bMessageType,
            ulong[] rgqwRecipients,
            MessageDetails details,
            out RecipientResult[] rgResults )
        {
            SendMessageMsg request = new SendMessageMsg();
            SendMessageReply response = new SendMessageReply();

            // Build the request
            request.qwSenderID = qwSenderId;
            request.qwSenderContext = qwSenderContext;
            request.dwMessageFlags = dwMessageFlags;
            request.dwSenderTitleID = dwSenderTitleId;
            request.wExpireMinutes = wExpireMinutes;
            if( null != details )
            {
                request.cbDetails = (ushort) details.Size();
            }
            request.cRecipients = (ushort) rgqwRecipients.Length;
            request.bMessageType = bMessageType;
            request.szSenderName = szSenderName;
            request.qwRecipientIDs = rgqwRecipients;
            request.details = details;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "SendMessage, sender=" + qwSenderId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                rgResults = null;
                return hr;
            }

            rgResults = response.recipients;

            return response.hr;
        }

        public HResult RevokeMessage( ulong qwSenderId, ulong qwSenderContext, byte bMessageType, RecipientResult[] rgRecipients )
        {
            RevokeMessageMsg request = new RevokeMessageMsg();
            RevokeMessageReply response = new RevokeMessageReply();

            // Build the request
            request.qwSenderID = qwSenderId;
            request.qwSenderContext = qwSenderContext;
            request.cRecipients = (ushort) rgRecipients.Length;
            request.bMessageType = bMessageType;
            request.rgRecipients = rgRecipients;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "RevokeMessage, sender=" + qwSenderId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult RevokeMessageEx(ulong qwSenderId, ulong qwSenderContext, byte bMessageType, uint flags, RecipientResult[] rgRecipients, ushort wPropTag, byte[] rgbProp)
        {
            RevokeMessageExMsg request = new RevokeMessageExMsg();
            RevokeMessageReply response = new RevokeMessageReply();

            // Build the request
            request.qwSenderID = qwSenderId;
            request.qwSenderContext = qwSenderContext;
            request.cRecipients = (ushort)rgRecipients.Length;
            request.bMessageType = bMessageType;
            request.rgRecipients = rgRecipients;
            request.dwFlags = flags;
            request.wPropTag = wPropTag;
            if (rgbProp != null)
            {
                request.cbProp = (ushort)rgbProp.Length;
                request.rgbProp = rgbProp;
            }
            //TODO: fill in other parameters and expand the API in the future.
            
            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest("RevokeMessageEx, sender=" + qwSenderId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo);

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult DeleteUserTitle( ulong qwUserId, uint dwTitleId )
        {
            DeleteTitleMsg request = new DeleteTitleMsg();
            DeleteTitleReply response = new DeleteTitleReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwTitleID = dwTitleId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "DeleteUserTitle, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult EnumUserTitles( ulong qwUserId, out ushort cTitles, out UserTitleData[] rgTitles )
        {
            EnumerateTitlesMsg request = new EnumerateTitlesMsg();
            EnumerateTitlesReply response = new EnumerateTitlesReply();

            // Build the request
            request.qwUserID = qwUserId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "EnumUserTitles, user=" + qwUserId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );
            
            if (hr.IsFailure())
            {
                cTitles = 0;
                rgTitles = null;
                return hr;
            }

            cTitles = response.cTitles;
            rgTitles = response.rgTitles;

            return response.hr;
        }

        public HResult EnumSystemMessages( uint dwTitleId, out ushort cMessages, out SystemMessageSummary[] rgMessages )
        {
            EnumerateSystemMessagesMsg request = new EnumerateSystemMessagesMsg();
            EnumerateSystemMessagesReply response = new EnumerateSystemMessagesReply();

            // Build the request
            request.dwTitleID = dwTitleId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "EnumSystemMessages, title=" + dwTitleId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                cMessages = 0;
                rgMessages = null;
                return hr;
            }

            cMessages = response.cMessages;
            rgMessages = response.rgMessages;

            return response.hr;
        }

        public HResult GetSystemMessageDetails( uint dwTitleId, uint dwMessageId, out SystemMessageSummary summary, out MessageDetails details )
        {
            SystemMessageDetailsMsg request = new SystemMessageDetailsMsg();
            SystemMessageDetailsReply response = new SystemMessageDetailsReply();

            // Build the request
            request.dwTitleID = dwTitleId;
            request.dwMessageID = dwMessageId;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "GetSystemMessageDetails, title=" + dwTitleId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                summary = null;
                details = null;
                return hr;
            }

            summary = response.summary;
            details = response.details;

            return response.hr;
        }

        public HResult DeleteSystemMessage( uint dwTitleId, uint dwMessageId, uint dwFlags )
        {
            DeleteSystemMessageMsg request = new DeleteSystemMessageMsg();
            DeleteSystemMessageReply response = new DeleteSystemMessageReply();

            // Build the request
            request.dwTitleID = dwTitleId;
            request.dwMessageID = dwMessageId;
            request.dwFlags = dwFlags;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "DeleteSystemMessage, title=" + dwTitleId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                return hr;
            }

            return response.hr;
        }

        public HResult SendSystemMessage( 
            uint dwTitleId, 
            string szSenderName,
            ulong qwSenderContext, 
            uint dwRegion,
            uint dwMessageFlags,
            ushort wExpireMinutes,
            byte bMessageType,
            DateTime dtSentTime,
            string szDescription,
            MessageDetails details,
            out uint dwMessageID )
        {
            SendSystemMessageMsg request = new SendSystemMessageMsg();
            SendSystemMessageReply response = new SendSystemMessageReply();

            // Build the request
            request.dwTitleID = dwTitleId;
            request.qwSenderContext = qwSenderContext;
            request.dtSentTime = dtSentTime;
            request.dwRegion = dwRegion;
            request.dwMessageFlags = dwMessageFlags;
            request.wExpireMinutes = wExpireMinutes;
            if( null != details )
            {
                request.cbDetails = (ushort) details.Size();
            }
            request.bMessageType = bMessageType;
            request.szSenderName = szSenderName;
            request.szDescription = szDescription;
            request.details = details;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the Messaging front door to hand the request
            HResult hr = SendRequest( "SendSystemMessage, title=" + dwTitleId.ToString(), XOService.MessagingService, "/xpnfront/xmessaging.srf", request, ref xrlo );

            if (hr.IsFailure())
            {
                dwMessageID = 0;
                return hr;
            }

            dwMessageID = response.dwMessageID;

            return response.hr;
        }

    } // class MsgReq

} // namespace
