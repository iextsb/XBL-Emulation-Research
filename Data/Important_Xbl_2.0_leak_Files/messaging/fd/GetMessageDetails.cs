//
// GetMessageDetails.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.Web;
using xonline.common.community;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process GetMessageDetails requests
    //-----------------------------------------------------------------------------------
    public class GetMessageDetails : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly MessageDetailsMsg   m_request;
        private readonly MessageDetailsReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public GetMessageDetails(BaseHeader header) : base(header)
        {
            m_request  = new MessageDetailsMsg();
            m_response = new MessageDetailsReply();

            m_response.summary = new MessageSummary();
            m_response.hr      = HResult.E_FAIL;
        }

        //-----------------------------------------------------------------------------------
        // Give the superclass access to the response
        //-----------------------------------------------------------------------------------
        protected override XRLObject2 GetResponse()
        {
            m_response.header.dwSeqNum = m_header.dwSeqNum;
            m_response.header.sgaddr = m_header.sgaddr;

            return(m_response);
        }

        //-----------------------------------------------------------------------------------
        // Process the incoming request and generate the response
        //-----------------------------------------------------------------------------------
        public override void ProcessRequest()
        {
            // Deserialize the incoming stream
            m_request.ReadFromRequest(HttpContext.Current.Request);

            // UserID of 0 not allowed
            if(m_request.qwUserID == 0)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGEDETAILS_INVALID_USERID, "GetMessageDetails: Invalid user ID 0, seq num {0:X8}", 
                    m_request.header.dwSeqNum);
            }

            // They can't be setting and unsetting the same bits
            if(0 != (m_request.dwSetFlags & m_request.dwUnsetFlags))
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGEDETAILS_SETUNSET_SAME_FLAGS, 
                    "GetMessageDetails: Call from client @ {0}:{1} user {2} msg {3:X} Attempting to set/unset the same flags (0x{4:X8}, 0x{5:X8})",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID, m_request.dwMessageID, m_request.dwSetFlags, m_request.dwUnsetFlags);
            }

            // They can only set certain flags
            if(0 != (m_request.dwSetFlags & ~MsgDefs.XONLINE_MSG_FLAGS_TITLE_SETABLE))
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGEDETAILS_SET_INVALID_FLAGS, 
                    "GetMessageDetails: Call from client @ {0}:{1} user {2} msg {3:X} Attempting to set invalid flags (0x{4:X8} not in {5:X8})",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID, m_request.dwMessageID, m_request.dwSetFlags, MsgDefs.XONLINE_MSG_FLAGS_TITLE_SETABLE);
            }

            // They can only unset certain flags
            if(0 != (m_request.dwUnsetFlags & ~MsgDefs.XONLINE_MSG_FLAGS_TITLE_CLEARABLE))
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGEDETAILS_UNSET_INVALID_FLAGS, 
                    "GetMessageDetails: Call from client @ {0}:{1} user {2} msg {3:X} Attempting to unset invalid flags (0x{4:X8} not in {5:X8})",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID, m_request.dwMessageID, m_request.dwSetFlags, MsgDefs.XONLINE_MSG_FLAGS_TITLE_CLEARABLE);
            }

            if (XCache.LookupGamerTag(m_request.qwUserID) == XCache.InvalidGamertag)
            {
                throw new XRLException(Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER), XEvent.Id.MESSAGING_GETMESSAGEDETAILS_INVALID_USERID,
                     "GetMessageDetails (user {0}, msg {1:X8}) failed hr=ERROR_NO_SUCH_USER", (Puid)m_request.qwUserID, m_request.dwMessageID);
            }

            if (MsgDefs.IsMsgTransient(m_request.dwMessageID))
            {
                m_response.hr = MessagingUtil.ModifyTransientMessageFlags(
                    m_request.qwUserID,
                    m_request.dwMessageID,
                    m_request.dwSetFlags,
                    m_request.dwUnsetFlags);
                    
                if (m_response.hr != HResult.S_OK)
                {
                    throw new XRLException(m_response.hr, XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT, 
                        "GetMessageDetails: MessagingUtil.ModifyTransientMessageFlags returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                }
                
                TransientMessage xmsg = MessagingUtil.GetTransientMessage(m_request.qwUserID, m_request.dwMessageID);
                if (xmsg == null)
                {
                    throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT, 
                        "GetMessageDetails: MessagingUtil.GetTransientMessage returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                }

                m_response.summary = xmsg.Summary;
                m_response.details = xmsg.Details;
                m_response.hr = HResult.S_OK;
            }
            else
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
                {
                    // Call the sproc
                    ws.StoredProc = "dbo.p_xmsg_user_message_details";
                    ws.Partition = ws.CalcPartition(m_request.qwUserID);
                    ws.AddParameter("@bi_user_puid", m_request.qwUserID);
                    ws.AddParameter("@i_message_id", m_request.dwMessageID);
                    ws.AddParameter("@i_set_flags", m_request.dwSetFlags);
                    ws.AddParameter("@i_unset_flags", m_request.dwUnsetFlags);

                    using (WstDataReader wsReader = ws.Execute())
                    {
                        // No results
                        if (wsReader.HasRows == false)
                        {
                            throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT, 
                                "GetMessageDetails: p_xmsg_user_message_details returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                        }

                        // Read a single row and populate summary object
                        wsReader.Read();
                        m_response.summary.dwMessageID = (uint)(int)wsReader["i_message_id"];
                        m_response.summary.bMessageType = (byte)(short)wsReader["si_message_type"];
                        m_response.summary.dwMessageFlags = (uint)(int)wsReader["i_message_flags"];
                        m_response.summary.qwSenderID = (ulong)(long)wsReader["bi_sender_puid"];
                        m_response.summary.dwSenderTitleID = (uint)(int)wsReader["i_sender_title_id"];
                        m_response.summary.qwSenderContext = (ulong)(long)wsReader["bi_sender_context"];
                        m_response.summary.szSenderName = (string)wsReader["vc_sender_name"];
                        m_response.summary.mtSentTime = MsgDefs.DateTimeToMsgTime((DateTime)wsReader["dt_sent_time"]);
                        m_response.summary.wExpireMinutes = (ushort)(short)wsReader["si_expire_minutes"];
                        m_response.summary.cbDetails = (ushort)(short)wsReader["si_properties_size"];

                        // If there are details present, get the blob and deserialize it into the details object
                        if (m_response.summary.cbDetails > 0)
                        {
                            byte[] propBinary = (byte[])wsReader["vb_properties"];
                            m_response.details = new MessageDetails();
                            m_response.details.ReadBytes(propBinary);
                        }

                        wsReader.Close();

                        m_response.hr = HResult.S_OK;
                    }
                }
            }

        }

        //-----------------------------------------------------------------------------------
        // Handle errors during processing
        //-----------------------------------------------------------------------------------
        public override HResult ProcessError(HResult hr)
        {
            // Put the hresult in the response
            m_response.hr = hr;
            return HResult.S_OK;
        }

        //-----------------------------------------------------------------------------------
        // Log the activity
        //-----------------------------------------------------------------------------------
        public override void LogResults()
        {
            Xom.Log(XomAreaName.messagingfdLog, "DET|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5:X}|{6:X}|{7}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID, m_request.dwMessageID,
                    m_request.dwSetFlags, m_request.dwUnsetFlags, m_request.header.dwMsgType, m_response.hr);
        }
    }
}
