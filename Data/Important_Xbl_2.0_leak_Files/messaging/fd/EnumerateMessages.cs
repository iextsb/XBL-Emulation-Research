//
// EnumerateMessages.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.Web;
using System.Collections.Generic;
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
    // Process EnumerateMessages requests
    //-----------------------------------------------------------------------------------
    public class EnumerateMessages : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly EnumerateMessages2Msg   m_request;
        private readonly EnumerateMessages2Reply m_response;

        private ushort m_cPersistentMessages;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public EnumerateMessages(BaseHeader header) : base(header)
        {
            m_request  = new EnumerateMessages2Msg();
            m_response = new EnumerateMessages2Reply();

            m_response.cMessages = 0;
            m_response.hr        = HResult.E_FAIL;
        }

        //-----------------------------------------------------------------------------------
        // Give the superclass access to the response
        //-----------------------------------------------------------------------------------
        protected override XRLObject2 GetResponse()
        {
            if (m_header.dwMsgType == (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES)
            {
                var v1Reply = new EnumerateMessagesReply();
                v1Reply.hr = m_response.hr;
                v1Reply.cMessages = m_response.cMessages;
                v1Reply.header.dwSeqNum = m_header.dwSeqNum;
                v1Reply.header.sgaddr = m_header.sgaddr;

                if (m_response.rgMessages == null)
                {
                    v1Reply.rgMessages = null;
                }
                else
                {
                    v1Reply.rgMessages = new MessageSummary[m_response.rgMessages.Length];
                    for (int i = 0; i < m_response.rgMessages.Length; ++i)
                    {
                        v1Reply.rgMessages[i] = new MessageSummary();
                        v1Reply.rgMessages[i].dwMessageID     = m_response.rgMessages[i].dwMessageID;
                        v1Reply.rgMessages[i].bMessageType    = m_response.rgMessages[i].bMessageType;
                        v1Reply.rgMessages[i].dwMessageFlags  = m_response.rgMessages[i].dwMessageFlags;
                        v1Reply.rgMessages[i].qwSenderID      = m_response.rgMessages[i].qwSenderID;
                        v1Reply.rgMessages[i].dwSenderTitleID = m_response.rgMessages[i].dwSenderTitleID;
                        v1Reply.rgMessages[i].qwSenderContext = m_response.rgMessages[i].qwSenderContext;
                        v1Reply.rgMessages[i].szSenderName    = m_response.rgMessages[i].szSenderName;
                        v1Reply.rgMessages[i].mtSentTime      = m_response.rgMessages[i].mtSentTime;
                        v1Reply.rgMessages[i].wExpireMinutes  = m_response.rgMessages[i].wExpireMinutes;
                        v1Reply.rgMessages[i].cbDetails       = m_response.rgMessages[i].cbDetails;
                        
                    }
                }
                return v1Reply;
            }
            else
            {
                m_response.header.dwSeqNum = m_header.dwSeqNum;
                m_response.header.sgaddr = m_header.sgaddr;

                return (m_response);
            }
        }

        //-----------------------------------------------------------------------------------
        // Process the incoming request and generate the response
        //-----------------------------------------------------------------------------------
        public override void ProcessRequest()
        {
            if (m_header.dwMsgType == (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES)
            {
                var v1Msg = new EnumerateMessagesMsg();
                v1Msg.ReadFromRequest(HttpContext.Current.Request);
                m_request.qwUserID = v1Msg.qwUserID;
            }
            else
            {
                // Deserialize the incoming stream
                m_request.ReadFromRequest(HttpContext.Current.Request);
            }

            // UserID of 0 not allowed
            if(m_request.qwUserID == 0) {
                string err = string.Format("EnumerateMessages: Invalid user ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_ENUMERATEMESSAGES_INVALID_USERID, err);
            }

            if (XCache.LookupGamerTag(m_request.qwUserID) == XCache.InvalidGamertag)
            {
                throw new XRLException(Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER), XEvent.Id.MESSAGING_ENUMERATEMESSAGES_INVALID_USERID,
                     "EnumerateMessages{0} (user {1}) failed hr=ERROR_NO_SUCH_USER",
                     (m_header.dwMsgType == (uint)Q_MSG_TYPES.QMSG_ENUM_MESSAGES_2 ? 2 : 1), (Puid)m_request.qwUserID);
            }

            List<MessageSummary2> summaries = new List<MessageSummary2>((int)MsgDefs.XONLINE_MAX_PERSISTENT_MESSAGES + (int)MsgDefs.XONLINE_MAX_TRANSIENT_MESSAGES);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            { 
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_user_message_enumerate";
                ws.Partition = ws.CalcPartition(m_request.qwUserID);
                ws.AddParameter("@bi_user_puid", m_request.qwUserID);

                // Read each message and populate summary objects (up to the maximum number allowed)
                using (WstDataReader wsReader = ws.Execute())
                {
                    for(int i = 0; i < MsgDefs.XONLINE_MAX_PERSISTENT_MESSAGES; i++) {
                        // No more rows
                        if(wsReader.Read() == false) {
                            break;
                        }

                        MessageSummary2 summary = new MessageSummary2();
                        summary.dwMessageID     = (uint)(int)wsReader["i_message_id"];
                        summary.bMessageType    = (byte)(short)wsReader["si_message_type"];
                        summary.dwMessageFlags  = (uint)(int)wsReader["i_message_flags"];
                        summary.qwSenderID      = (ulong)(long)wsReader["bi_sender_puid"];
                        summary.dwSenderTitleID = (uint)(int)wsReader["i_sender_title_id"];
                        summary.qwSenderContext = (ulong)(long)wsReader["bi_sender_context"];
                        summary.szSenderName    = (string)wsReader["vc_sender_name"];
                        summary.mtSentTime      = MsgDefs.DateTimeToMsgTime((DateTime)wsReader["dt_sent_time"]);
                        summary.wExpireMinutes  = (ushort)(short)wsReader["si_expire_minutes"];
                        summary.cbDetails       = (ushort)(short)wsReader["si_properties_size"];
                        summary.szSubject       = (string)wsReader["vc_subject"];
                        summaries.Add(summary);
                    }
                    wsReader.Close();
                }
            }

            m_cPersistentMessages = (ushort)summaries.Count;

            // Retrieve transient messages as well
            TransientMessage[] xmsgs = MessagingUtil.GetTransientMessages(m_request.qwUserID);
            if (xmsgs != null)
            {
                foreach (var xmsg in xmsgs)
                {
                    summaries.Add(xmsg.Summary2);
                }
            }

            // Sort messages by sent time
            summaries.Sort(new SentTimeComparer());

            m_response.cMessages = (ushort)summaries.Count;
            m_response.rgMessages = summaries.ToArray();

            m_response.hr = HResult.S_OK;
        }

        //-----------------------------------------------------------------------------------
        // Comparer for sorting messages by sent time
        //-----------------------------------------------------------------------------------
        private class SentTimeComparer : IComparer<MessageSummary2>
        {
            public int Compare(MessageSummary2 left, MessageSummary2 right)
            {
                if(left.mtSentTime > right.mtSentTime) {
                    return(-1);
                } 
                if(left.mtSentTime < right.mtSentTime) {
                    return(1);
                } 

                return(0);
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
            Xom.Log(XomAreaName.messagingfdLog, "ENM|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID, 
                    m_cPersistentMessages,
                    m_response.cMessages - m_cPersistentMessages,
                    m_response.hr);
        }
    }
}
