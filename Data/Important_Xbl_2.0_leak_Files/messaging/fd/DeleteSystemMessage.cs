//
// DeleteSystemMessage.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System.Web;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process DeleteSystemMessage requests
    //-----------------------------------------------------------------------------------
    public class DeleteSystemMessage : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly DeleteSystemMessageMsg   m_request;
        private readonly DeleteSystemMessageReply m_response;

        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public DeleteSystemMessage(BaseHeader header) : base(header)
        {
            m_request  = new DeleteSystemMessageMsg();
            m_response = new DeleteSystemMessageReply();

            m_response.hr = HResult.E_FAIL;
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

            // MessageID of 0 not allowed
            if(m_request.dwMessageID == 0) {
                string err = string.Format("DeleteSystemMessage: Invalid message ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_DELETESYSTEMMESSAGE_INVALID_MESSAGEID, err);
            }

            // Don't allow any flags to be set except the revoke all flag
            if(0 != (m_request.dwFlags & ~MsgDefs.XMSG_DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL)) {
                string err = string.Format("DeleteSystemMessage: Call @ {0}:{1} TitleID {2} message 0x{3:X8} Invalid flags 0x{4:X8}",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort,
                                           (TitleId)m_request.dwTitleID, m_request.dwMessageID, m_request.dwFlags);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_FLAGS, err);
            }

            // Because the managed webstore interface doesn't support the ALL_PARTITIONS flag, we must iterate over all
            // deployed partitions and call the sproc on each one.
            foreach (int physicalParititon in WSClient.GetPhysicalPartitions(ConfigUtil.UodbWebstoreApp))
            {
                using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PhysicalPartition = physicalParititon;

                    // Call the sproc
                    ws.StoredProc = "dbo.p_xmsg_system_message_delete";
                    ws.AddParameter("@i_title_id",   m_request.dwTitleID);
                    ws.AddParameter("@i_message_id", m_request.dwMessageID);
                    ws.AddParameter("@i_flags",      m_request.dwFlags);
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", (uint)0);
                    ws.ExecuteNonQuery();

                    // Check the results
                    HResult ret = (uint)ws.GetIntParameter("@RETVAL");
                    if(HResult.Failed(ret)) {
                        m_response.hr = ret;

                    // No results
                    } else if(ret == HResult.S_FALSE) {
                        m_response.hr = HResult.E_FAIL;
                        string err = string.Format("DeleteSystemMessage: p_xmsg_system_message_delete returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                        throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_DELETESYSTEMMESSAGE_MESSAGE_NOT_FOUND, err);

                    // Delete succeeded
                    } else {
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
            Xom.Log(XomAreaName.messagingfdLog, "DES|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (TitleId)m_request.dwTitleID,
                    m_request.dwMessageID, m_request.dwFlags, m_response.hr);
        }
    }
}
