//
// EnumerateSystemMessages.cs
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
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process EnumerateSystemMessages requests
    //-----------------------------------------------------------------------------------
    public class EnumerateSystemMessages : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly EnumerateSystemMessagesMsg   m_request;
        private readonly EnumerateSystemMessagesReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public EnumerateSystemMessages(BaseHeader header) : base(header)
        {
            m_request  = new EnumerateSystemMessagesMsg();
            m_response = new EnumerateSystemMessagesReply();

            m_response.cMessages = 0;
            m_response.hr        = HResult.E_FAIL;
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

            using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE)) { 
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_system_message_enumerate";
                ws.Partition = WSClient.ANY_PARTITION;
                ws.AddParameter("@i_title_id", m_request.dwTitleID);

                // Read each message and populate summary objects (up to the maximum number allowed)
                using(WstDataReader wsReader = ws.Execute()) {
                    List<SystemMessageSummary> summaries = new List<SystemMessageSummary>((int)MsgDefs.XONLINE_MAX_SYSTEM_MSGS);
                    for(int i = 0; i < MsgDefs.XONLINE_MAX_SYSTEM_MSGS; i++) {
                        // No more rows
                        if(wsReader.Read() == false) {
                            break;
                        }

                        SystemMessageSummary summary = new SystemMessageSummary();
                        summary.dwRegion        = (uint)(int)wsReader["i_region"];
                        summary.dwMessageID     = (uint)(int)wsReader["i_message_id"];
                        summary.bMessageType    = (byte)(short)wsReader["si_message_type"];
                        summary.dwMessageFlags  = (uint)(int)wsReader["i_message_flags"];
                        summary.dwTitleID       = (uint)(int)wsReader["i_sender_title_id"];
                        summary.qwSenderContext = (ulong)(long)wsReader["bi_sender_context"];
                        summary.szSenderName    = (string)wsReader["vc_sender_name"];
                        summary.dtSentTime      = (DateTime)wsReader["dt_sent_time"];
                        summary.wExpireMinutes  = (ushort)(short)wsReader["si_expire_minutes"];
                        summary.cbDetails       = (ushort)(short)wsReader["si_properties_size"];
                        summary.szDescription   = (string)wsReader["vc_description"];
                        summaries.Add(summary);
                    }
                    wsReader.Close();

                    m_response.cMessages = (ushort)summaries.Count;
                    m_response.rgMessages = summaries.ToArray();

                    m_response.hr = HResult.S_OK;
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
            Xom.Log(XomAreaName.messagingfdLog, "ENS|{0:X}:{1:X}|{2}|{3:X}|{4}",
                    SGInfo.Current.ClientIP,  SGInfo.Current.ClientPort, 
                    (TitleId)m_request.dwTitleID, 
                    m_response.cMessages,
                    m_response.hr);
        }
    }
}
