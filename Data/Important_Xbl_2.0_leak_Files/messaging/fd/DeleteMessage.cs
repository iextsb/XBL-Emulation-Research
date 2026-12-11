//
// DeleteMessage.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.Web;
using System.Net;

using xonline.common.community;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process DeleteMessage requests
    //-----------------------------------------------------------------------------------
    public class DeleteMessage : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly DeleteMessageMsg   m_request;
        private readonly DeleteMessageReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public DeleteMessage(BaseHeader header) : base(header)
        {
            m_request  = new DeleteMessageMsg();
            m_response = new DeleteMessageReply();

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

            // UserID of 0 not allowed
            if(m_request.qwUserID == 0) {
                string err = string.Format("DeleteMessage: Invalid user ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_USERID, err);
            }

            // Don't allow any flags to be set except the block sender flag
            if(0 != (m_request.dwFlags & ~MsgDefs.XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER)) {
                string err = string.Format("DeleteMessage: Call from client @ {0}:{1} User {2} message 0x{3:X8} Invalid flags 0x{4:X8}",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort,
                                           (Puid)m_request.qwUserID, m_request.dwMessageID, m_request.dwFlags);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_FLAGS, err); 
            }

            // Message ID from failed send not allowed
            if(0 != (m_request.dwMessageID & MsgDefs.XONLINE_MSG_ID_SEND_FAILED)) {
                string err = string.Format("DeleteMessage: Call from client @ {0}:{1} Bad message ID 0x{2:X8}",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwMessageID);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_DELETEMESSAGE_MESSAGEID_FROM_FAILED_SEND, err); 
            }

            if (XCache.LookupGamerTag(m_request.qwUserID) == XCache.InvalidGamertag)
            {
                throw new XRLException(Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER), XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_USERID, ""); 
            }

            if (MsgDefs.IsMsgTransient(m_request.dwMessageID))
            {
                TransientMessage xmsg = MessagingUtil.DeleteTransientMessage(m_request.qwUserID, m_request.dwMessageID);
                if (xmsg == null)
                {
                    string err = string.Format("DeleteMessage: MessagingUtil.DeleteTransientMessage returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                    throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_MESSAGEID, err);
                }
                else
                {
                    m_response.hr = HResult.S_OK;
                    if ((m_request.dwFlags & MsgDefs.XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER) != 0)
                    {
                        PresenceUtil.AddUsersToNeverList(m_request.qwUserID, new ulong[] { xmsg.Summary.qwSenderID });
                    }
                }
            }
            else
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    // Call the sproc
                    ws.StoredProc = "dbo.p_xmsg_user_message_delete";
                    ws.Partition = ws.CalcPartition(m_request.qwUserID);
                    ws.AddParameter("@bi_user_puid", m_request.qwUserID);
                    ws.AddParameter("@i_message_id", m_request.dwMessageID);
                    ws.AddParameter("@f_block_sender", (m_request.dwFlags & MsgDefs.XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER) != 0 ? 1 : 0);
                    ws.AddParameter(ParamType.OUTPUT, "@bi_sender_puid", (ulong)0);
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                    ws.ExecuteNonQuery();

                    HResult ret = (uint)ws.GetIntParameter("@RETVAL");
                    // Check the results
                    if (HResult.Failed(ret))
                    {
                        m_response.hr = ret;

                        // No results
                    }
                    else if (ret == HResult.S_FALSE)
                    {
                        string err = string.Format("DeleteMessage: p_xmsg_user_message_delete returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                        throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_DELETEMESSAGE_INVALID_MESSAGEID, err);

                    }
                    else
                    {
                        // Delete succeeded
                        m_response.hr = HResult.S_OK;

                        if ((m_request.dwFlags & MsgDefs.XMSG_DELETE_MESSAGE_FLAG_BLOCK_SENDER) != 0)
                        {
                            // The code above will block the sender in the Database, we should purge the cache.
                            PresenceUtil.PurgeNeverListFromCache(m_request.qwUserID);
                        }
                    }
                }
            }
            // If block sender flag was set, add sender to neverlist!
            if ((m_response.hr == HResult.S_OK))
            {
                // send the notification
                MessagingUtil.SendDeleteMessageNotification(m_request.qwUserID, m_request.dwMessageID);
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
            Xom.Log(XomAreaName.messagingfdLog, "DEL|{0:X}:{1:X}|{2:X}|{3:X}|{4:X}|{5:X}",
                    (uint)IPAddress.NetworkToHostOrder(BitConverter.ToInt32(SGInfo.Current.ClientIP.GetAddressBytes(), 0)), 
                    (ushort)IPAddress.NetworkToHostOrder((short)SGInfo.Current.ClientPort), m_request.qwUserID,
                    m_request.dwMessageID, m_request.dwFlags, (uint)m_response.hr);
            Xom.Log(XomAreaName.Reporting_v2, "DEL|{0:X}:{1:X}|{2:X}|{3:X}|{4:X}|{5:X}",
                    (uint)IPAddress.NetworkToHostOrder(BitConverter.ToInt32(SGInfo.Current.ClientIP.GetAddressBytes(), 0)), 
                    (ushort)IPAddress.NetworkToHostOrder((short)SGInfo.Current.ClientPort), m_request.qwUserID,
                    m_request.dwMessageID, m_request.dwFlags, (uint)m_response.hr);
        }
    }
}
