//
// GetSystemMessageDetails.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.Web;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process GetSystemMessageDetails requests
    //-----------------------------------------------------------------------------------
    public class GetSystemMessageDetails : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly SystemMessageDetailsMsg   m_request;
        private readonly SystemMessageDetailsReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public GetSystemMessageDetails(BaseHeader header) : base(header)
        {
            m_request  = new SystemMessageDetailsMsg();
            m_response = new SystemMessageDetailsReply();

            m_response.summary = new SystemMessageSummary();
            m_response.summary.dtSentTime = DateTime.UtcNow;        // Must set this because default is not a valid FileTime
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

            if(m_request.dwMessageID == 0) {
                string err = string.Format("GetSystemMessageDetails: Invalid message ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_GETSYSTEMMESSAGEDETAILS_INVALID_MESSAGEID, err);
            }

            using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE)) {
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_system_message_details";
                ws.Partition = WSClient.ANY_PARTITION;
                ws.AddParameter("@i_title_id",   m_request.dwTitleID);
                ws.AddParameter("@i_message_id", m_request.dwMessageID);

                using(WstDataReader wsReader = ws.Execute()) {
                    // No results
                    if(wsReader.HasRows == false) {
                        string err = string.Format("GetSystemMessageDetails: p_xmsg_system_message_details returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                        throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_GETSYSTEMMESSAGEDETAILS_MESSAGE_NOT_FOUND, err);
                    }

                    // Read a single row and populate summary object
                    wsReader.Read();
                    m_response.summary.dwRegion        = (uint)(int)wsReader["i_region"];
                    m_response.summary.dwMessageID     = (uint)(int)wsReader["i_message_id"];
                    m_response.summary.bMessageType    = (byte)(short)wsReader["si_message_type"];
                    m_response.summary.dwMessageFlags  = (uint)(int)wsReader["i_message_flags"];
                    m_response.summary.dwTitleID       = (uint)(int)wsReader["i_sender_title_id"];
                    m_response.summary.qwSenderContext = (ulong)(long)wsReader["bi_sender_context"];
                    m_response.summary.szSenderName    = (string)wsReader["vc_sender_name"];
                    m_response.summary.dtSentTime      = (DateTime)wsReader["dt_sent_time"];
                    m_response.summary.wExpireMinutes  = (ushort)(short)wsReader["si_expire_minutes"];
                    m_response.summary.cbDetails       = (ushort)(short)wsReader["si_properties_size"];
                    m_response.summary.szDescription   = (string)wsReader["vc_description"];

                    // If there are details present, get the blob and deserialize it into the details object
                    if(m_response.summary.cbDetails > 0) {
                        byte[] propBinary = (byte[])wsReader["vb_properties"];
                        m_response.details = new MessageDetails();
                        m_response.details.ReadBytes(propBinary);
                    }

                    wsReader.Close();
                }

                m_response.hr = HResult.S_OK;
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
            Xom.Log(XomAreaName.messagingfdLog, "DTS|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, 
                    (TitleId)m_request.dwTitleID, m_request.dwMessageID,
                    m_request.header.dwMsgType, m_response.hr);
        }
    }
}
