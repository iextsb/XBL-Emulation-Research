//
// GetMessageSummary.cs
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
    // Process GetMessageSummary requests
    //-----------------------------------------------------------------------------------
    public class GetMessageSummary : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly MessageSummary2Msg   m_request;
        private readonly MessageSummary2Reply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public GetMessageSummary(BaseHeader header) : base(header)
        {
            m_request  = new MessageSummary2Msg();
            m_response = new MessageSummary2Reply();

            m_response.summary = new MessageSummary2();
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
            if(m_request.qwUserID == 0) {
                string err = string.Format("GetMessageSummary: Invalid user ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGESUMMARY_INVALID_USERID, err);
            }

            // Message ID from failed send not allowed
            if(0 != (m_request.dwMessageID & MsgDefs.XONLINE_MSG_ID_SEND_FAILED)) {
                string err = string.Format("GetMessageSummary: Call from client @ {0}:{1} Bad message ID 0x{2:X8}",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwMessageID);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_GETMESSAGESUMMARY_MESSAGEID_FROM_FAILED_SEND, err); 
            }

            if (XCache.LookupGamerTag(m_request.qwUserID) == XCache.InvalidGamertag)
            {
                throw new XRLException(Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER), XEvent.Id.MESSAGING_GETMESSAGESUMMARY_INVALID_USERID,
                     "GetMessageSummary (user {0}, msg {1:X8}) failed hr=ERROR_NO_SUCH_USER", (Puid)m_request.qwUserID, m_request.dwMessageID);
            }

            if (MsgDefs.IsMsgTransient(m_request.dwMessageID))
            {
                TransientMessage xmsg = MessagingUtil.GetTransientMessage(m_request.qwUserID, m_request.dwMessageID);
                if (xmsg == null)
                {
                    string err = string.Format("GetMessageDetails: MessagingUtil.GetTransientMessage returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                    throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_GETMESSAGEDETAILS_INVALID_MESSAGEID, err);
                }

                m_response.summary = xmsg.Summary2;
                m_response.hr = HResult.S_OK;
            }
            else
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
                {
                    // Call the sproc
                    ws.StoredProc = "dbo.p_xmsg_user_message_summary";
                    ws.Partition = ws.CalcPartition(m_request.qwUserID);
                    ws.AddParameter("@bi_user_puid", m_request.qwUserID);
                    ws.AddParameter("@i_message_id", m_request.dwMessageID);

                    using (WstDataReader wsReader = ws.Execute())
                    {
                        // No results
                        if (wsReader.HasRows == false)
                        {
                            string err = string.Format("GetMessageSummary: p_xmsg_user_message_summary returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                            throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_GETMESSAGESUMMARY_INVALID_MESSAGEID, err);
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
                        m_response.summary.szSubject = (string)wsReader["vc_subject"];
                        m_response.summary.mtSentTime = MsgDefs.DateTimeToMsgTime((DateTime)wsReader["dt_sent_time"]);
                        m_response.summary.wExpireMinutes = (ushort)(short)wsReader["si_expire_minutes"];
                        m_response.summary.cbDetails = (ushort)(short)wsReader["si_properties_size"];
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
            Xom.Log(XomAreaName.messagingfdLog, "SUM|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID,
                    m_request.dwMessageID, m_request.header.dwMsgType, m_response.hr);
        }
    }
}
