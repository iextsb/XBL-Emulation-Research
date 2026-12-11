//
// MessagingHandlerBase.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Base class for messaging service handlers
    //-----------------------------------------------------------------------------------
    public abstract class MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Functions to be implemented is the specific subclasses
        //-----------------------------------------------------------------------------------
        public abstract void ProcessRequest();
        public abstract HResult ProcessError(HResult hr);
        public abstract void LogResults();
        protected abstract XRLObject2 GetResponse();

        //-----------------------------------------------------------------------------------
        // Protected data
        //-----------------------------------------------------------------------------------
        public BaseHeader m_header;
        public ulong m_qwUserID;
        public bool        m_bIsDatacenter;
        

        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        protected MessagingHandlerBase(BaseHeader header)
        {
            m_header = header;
        }

        //-----------------------------------------------------------------------------------
        // Get the handler based on message type
        //-----------------------------------------------------------------------------------

        public static void GetHandler(out MessagingHandlerBase handler)
        {
            // Save the starting position of the stream
            HttpContext httpCtx = HttpContext.Current;
            long streamStartPos = HttpContext.Current.Request.InputStream.Position;
            handler = null;

            try
            {
                BaseHeader header = ReadHeader(HttpContext.Current);

                switch(header.dwMsgType) {
                    case (uint)Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_2:
                        handler = new GetMessageSummary(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_MESSAGE_DETAILS:
                        handler = new GetMessageDetails(header);
                        break;
                    case (uint)Q_MSG_TYPES.QMSG_SYSTEM_MESSAGE_DETAILS:
                        handler = new GetSystemMessageDetails(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES:
                    case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2:
                        handler = new EnumerateMessages(header);
                        break;
                    case (uint)Q_MSG_TYPES.QMSG_ENUM_SYSTEM_MESSAGES:
                        handler = new EnumerateSystemMessages(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_DELETE_MESSAGE:
                        handler = new DeleteMessage(header);
                        break;
                    case (uint)Q_MSG_TYPES.QMSG_DELETE_SYSTEM_MESSAGE:
                        handler = new DeleteSystemMessage(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_MESSAGE_FLAGS:   
                        handler = new MessageFlags(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_SEND_MESSAGE:
                        handler = new SendMessageHandler(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE:
                    case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE_EX:
                        handler = new RevokeMessage(header);
                        break;

                    case (uint)Q_MSG_TYPES.QMSG_SEND_SYSTEM_MESSAGE:
                        handler = new SendSystemMessageHandler(header);
                        break;
                }

                if (handler == null)
                {
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_UNKNOWN_MESSAGE_TYPE,
                        "messagingfd: Unknown message type " + header.dwMsgType);
                }

                handler.m_header = header;

                // Perform required validations
                handler.CheckSource();
                handler.ValidateHeader();
            }
            finally
            {
                // Reset the stream to the start so it can be deserialized into the request wiredata object
                HttpContext.Current.Request.InputStream.Position = streamStartPos;
            }
        }

        //-----------------------------------------------------------------------------------
        // Read the header
        //-----------------------------------------------------------------------------------
        private static BaseHeader ReadHeader(HttpContext httpCtx)
        {
            BaseHeader   header = new BaseHeader();
            BinaryReader reader = new BinaryReader(httpCtx.Request.InputStream);
            
            long dwBytesLeft = httpCtx.Request.InputStream.Length - httpCtx.Request.InputStream.Position;
            if(dwBytesLeft < header.Size()) {
                throw new XRLException(HResult.XONLINE_E_NOTIFICATION_MESSAGE_TRUNCATED, XEvent.Id.MESSAGING_HEADER_TRUNCATED,
                                       "messagingfd: Message is too short for header.");
            }

            // Read in the header
            header.ReadStream(reader);

            return header;
        }

        //-----------------------------------------------------------------------------------
        // Properties
        //-----------------------------------------------------------------------------------
        public uint MessageType 
        {
            get { return(m_header.dwMsgType); }
        }

        public ulong UserID 
        {
            get { return(m_qwUserID); }
        }

        //-----------------------------------------------------------------------------------
        // Send the response to the caller
        //-----------------------------------------------------------------------------------
        public void WriteResponse(MemoryStream stream)
        {
            XRLObject2 resp = GetResponse();
            if (resp != null)
            {
                byte[] rgbResp = (byte[])resp; 
                stream.Write(rgbResp, 0, rgbResp.Length);
            }
        }

        //-----------------------------------------------------------------------------------
        // Validate the call source
        //-----------------------------------------------------------------------------------
        private void CheckSource()
        {
            Xom.Trace(XomAreaName.messagingfdLog, LogLevel.L_LOW, "messagingfd.CheckSource thread={0}", Thread.CurrentThread.GetHashCode());

            // Check the port the request came from
            // For some reason, HttpContext.Request.Url is rather slow.
            // To help us out, xrlscan has dropped the request port into an
            // HTTP header, which seems to be quicker than getting the port
            // out of the URL. If the header is there, use it.
            ushort wPortUsed;
            string serverPort = HttpContext.Current.Request.Headers["ServerPort"];
            if(serverPort != null) {
                // Strangely, while the REMOTE_PORT server variable returns the port in network
                // order, so we have to byte swap it, the SERVER_PORT server variable returns
                // the port in host order, so no byte swap is required. Very confusing.
                wPortUsed = Convert.ToUInt16(serverPort);
            } else {
                wPortUsed = (ushort)HttpContext.Current.Request.Url.Port;
            }

            string viface = VirtualInterface.None;
            if(CallSource.IsVirtualInterfacePort(VirtualInterface.xpnfd_messaging, wPortUsed)) {
                viface = VirtualInterface.xpnfd_messaging;
                m_bIsDatacenter = false;
            } else if(CallSource.IsVirtualInterfacePort(VirtualInterface.xpnfd_messaging_int, wPortUsed)) {
                viface = VirtualInterface.xpnfd_messaging_int;
                m_bIsDatacenter = true;
            }

            if(viface == VirtualInterface.None) {
                throw new XRLException(HResult.XONLINE_E_NOTIFICATION_ERROR, XEvent.Id.MESSAGING_NO_VINTERFACE,
                    "messagingfd.CheckSource: Could not determine virtual interface for port " + wPortUsed);
            }

            CallSource.Set(HttpContext.Current, viface);

            Xom.Trace(XomAreaName.messagingfdLog, LogLevel.L_LOW, "messagingfd.CheckSource: vinterface={0}", viface);
        }

        //-----------------------------------------------------------------------------------
        // Validate data in the header - message length, type, etc.
        //-----------------------------------------------------------------------------------
        private void ValidateHeader()
        {
            Xom.Trace(XomAreaName.messagingfdLog, LogLevel.L_LOW, "messagingfd.ValidateHeader thread={0}", Thread.CurrentThread.GetHashCode());

            // Validate service request on XRL post
            if(!XRLUtil.IsValidXOnlineRequest(HttpContext.Current.Request, XOService.MessagingService)) {
                throw new XRLException(HResult.XONLINE_E_BAD_CONTENT_TYPE, XEvent.Id.MESSAGING_BAD_CONTENT_TYPE,
                    "messagingfd.ValidateHeader: Content-Type in request is incorrect " +
                    "User-Agent: " + HttpContext.Current.Request.UserAgent +
                    ", Content-Type: " + HttpContext.Current.Request.ContentType +
                    ", Expected: " + (uint)XOService.MessagingService);
            }

            // We already read the header.  Inputstream should be pointing at the point right after it.
            BinaryReader reader = new BinaryReader(HttpContext.Current.Request.InputStream);
            long dwBytesLeft = HttpContext.Current.Request.InputStream.Length - HttpContext.Current.Request.InputStream.Position;

            // Make sure there is enough room for the request
            if(dwBytesLeft < m_header.dwMsgLen) {
                throw new XRLException(HResult.XONLINE_E_NOTIFICATION_MESSAGE_TRUNCATED, XEvent.Id.MESSAGING_HEADER_TRUNCATED,
                                       "messagingfd: Message is too short for request.");
            }

            if(IsUserMessageType(m_header.dwMsgType)) {
                // Make sure there is enough room to read the user ID
                if(m_header.dwMsgLen < 8) {
                    throw new XRLException(HResult.XONLINE_E_NOTIFICATION_MESSAGE_TRUNCATED, XEvent.Id.MESSAGING_NOTIFICATION_MESSAGE_TRUNCATED,
                                           "messagingfd.ValidateHeader: Message is too short for userId.");
                }

                // Read user ID
                m_qwUserID = reader.ReadUInt64();

                // Can't get a connection without a PUID
                if(m_qwUserID == 0 && m_bIsDatacenter == false) {
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_INVALID_USERID,
                                           string.Format("messagingfd.ValidateHeader: User PUID is zero. type {0}, sg {1:X}, spi {2:X}, xb {3}", 
                                                         m_header.dwMsgType, m_header.sgaddr.inaSg, m_header.sgaddr.dwSpiSg,
                                                         (Puid)m_header.sgaddr.qwXboxId));
                }

                if((0xffffffffffffffff == m_qwUserID)) {
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_INVALID_USERID,  
                                           string.Format("messagingfd.ValidateHeader: User PUID is 0xffffffffffffffff. type {0}, sg {1:X}, spi {2:X}, xb {3}", 
                                                         m_header.dwMsgType, m_header.sgaddr.inaSg, m_header.sgaddr.dwSpiSg,
                                                         (Puid)m_header.sgaddr.qwXboxId));
                }
            }

            // We relax several restrictions for calls on the datacenter port
            if(m_bIsDatacenter) 
            {
                //  Make sure that this message was sent to the right place
                if(IsDatacenterMessageType(m_header.dwMsgType) == false) {
                    throw new XRLException(HResult.XONLINE_E_NOTIFICATION_INVALID_MESSAGE_TYPE, XEvent.Id.MESSAGING_INVALID_DC_MESSAGE_TYPE,
                                           "messagingfd.ValidateHeader: Invalid datacenter message type " + m_header.dwMsgType);                    
                }
            } 
            else 
            {
                //  Make sure that this message was sent to the right place
                if(IsClientMessageType(m_header.dwMsgType) == false) {
                    throw new XRLException(HResult.XONLINE_E_NOTIFICATION_INVALID_MESSAGE_TYPE, XEvent.Id.MESSAGING_INVALID_CLIENT_MESSAGE_TYPE,
                                           "messagingfd.ValidateHeader: Invalid client message type " + m_header.dwMsgType);                    
                }

                // Do we authenticate this type of message?
                if(IsAuthMessageType(m_header.dwMsgType)) 
                {
                    CheckSgInfo();
                }
            }
        }

        private void CheckSgInfo()
        {
            // Get the sgaddr
            SGInfo sginfo = SGInfo.Current;

            // Verify the machine id in the request matches what the SG told us
            sginfo.VerifyMachineId2(m_header.sgaddr.qwXboxId);

            // TODO: SGInfo doesn't allow access to inaSg and dwSpiSg right now

            // DEAD_USER is the only message allowed when the user is not present, and DEAD_USER is
            // only valid in this case. If the user is present, the msgtype must not be DEAD_USER,
            // and if the user is not present, the msgtype must be DEAD_USER.
            if(sginfo.IsUserPresent(m_qwUserID) == ((uint)P_MSG_TYPES.PMSG_DEAD_USER == m_header.dwMsgType)) {
                throw new XRLException(HResult.XONLINE_E_NOTIFICATION_INVALID_PUID, XEvent.Id.MESSAGING_SGINFO_INVALID_PUID,
                                       "messagingfd.CheckSgInfo: Mismatch (DEAD_USER) == (PUID found) in request, user="
                                        + (Puid)m_qwUserID + " msgtype=" + m_header.dwMsgType);
            }
        }

        //-------------------------------------------------------------------------------
        // IsUserMessageType - true if user ID directly follows the header in the request
        //-------------------------------------------------------------------------------
        private static bool IsUserMessageType(uint dwMsgType)
        {
            switch(dwMsgType) {
                case (uint)Q_MSG_TYPES.QMSG_ENUM_SYSTEM_MESSAGES:
                case (uint)Q_MSG_TYPES.QMSG_SYSTEM_MESSAGE_DETAILS:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_SYSTEM_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_SEND_SYSTEM_MESSAGE:
                    return(false);
                default:
                    return(true);
            }
        }

        //-------------------------------------------------------------------------------
        // IsDatacenterMessageType - true if this message is valid on the datacenter port
        //-------------------------------------------------------------------------------
        private static bool IsDatacenterMessageType(uint dwMsgType)
        {
            switch(dwMsgType) {
                case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_DETAILS:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_SEND_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_TITLE:
                case (uint)Q_MSG_TYPES.QMSG_ENUM_TITLES:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_FLAGS:
                case (uint)Q_MSG_TYPES.QMSG_ENUM_SYSTEM_MESSAGES:
                case (uint)Q_MSG_TYPES.QMSG_SYSTEM_MESSAGE_DETAILS:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_SYSTEM_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_SEND_SYSTEM_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE_EX:
                case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_2:
                    return(true);
                default:
                    return(false);
            }
        }

        //-------------------------------------------------------------------------------
        // IsClientMessageType - True if this message is valid on the client port
        //-------------------------------------------------------------------------------
        private static bool IsClientMessageType(uint dwMsgType)
        {
            switch(dwMsgType) {
                case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_DETAILS:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_SEND_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE:
                case (uint)Q_MSG_TYPES.QMSG_DELETE_TITLE:
                case (uint)Q_MSG_TYPES.QMSG_ENUM_TITLES:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_FLAGS:
                case (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE_EX:
                case (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2:
                case (uint)Q_MSG_TYPES.QMSG_MESSAGE_SUMMARY_2:
                    return(true);
                default:
                    return(false);
            }
        }

        //-------------------------------------------------------------------------------
        // IsAuthMessageType - true if auth data should be requested from the Security Gateway
        //-------------------------------------------------------------------------------
        private static bool IsAuthMessageType(uint dwMsgType)
        {
            switch(dwMsgType) {
                case (uint)Q_MSG_TYPES.QMSG_SEND_MESSAGE:
                    return(true);

                default:
                    return(false);
            }
        }

        //-------------------------------------------------------------------------------
        // GetRequestTypeName - Get the name of the message type
        //-------------------------------------------------------------------------------
        public static string GetRequestTypeName(uint dwMsgType)
        {
            if(((dwMsgType >= (uint)P_MSG_TYPES.PMSG_MIN_REQ_TYPE) && (dwMsgType <= (uint)P_MSG_TYPES.PMSG_MAX_REQ_TYPE)) ||
               ((dwMsgType >= (uint)P_MSG_TYPES.PMSG_MIN_REPLY_TYPE) && (dwMsgType <= (uint)P_MSG_TYPES.PMSG_MAX_REPLY_TYPE))) {
                return((P_MSG_TYPES)dwMsgType).ToString();
            }
            
            if(((dwMsgType >= (uint)Q_MSG_TYPES.QMSG_MIN_REQ_TYPE) && (dwMsgType <= (uint)Q_MSG_TYPES.QMSG_MAX_REQ_TYPE)) ||
               ((dwMsgType >= (uint)Q_MSG_TYPES.QMSG_MIN_REPLY_TYPE) && (dwMsgType <= (uint)Q_MSG_TYPES.QMSG_MAX_REPLY_TYPE))) {
                return((Q_MSG_TYPES)dwMsgType).ToString();
            }

            return("Unknown Message Type!");
        }
    }
}
