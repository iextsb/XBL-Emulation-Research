//
// MessageFlags.cs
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
using xonline.common.community;

namespace xonline.server.messaging.fd
{
    //-----------------------------------------------------------------------------------
    // Process MessageFlags requests
    //-----------------------------------------------------------------------------------
    public class MessageFlags : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly MessageFlagsMsg   m_request;
        private readonly MessageFlagsReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public MessageFlags(BaseHeader header) : base(header)
        {
            m_request  = new MessageFlagsMsg();
            m_response = new MessageFlagsReply();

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
                string err = string.Format("MessageFlags: Invalid user ID 0, seq num {0:X8}", m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_MESSAGEFLAGS_INVALID_USERID, err);
            }

            // They can't set and unset the same flags
            if(0 != (m_request.dwSetFlags & m_request.dwUnsetFlags)) {
                string err = string.Format("MessageFlags: Call from client @ {0}:{1} - Attempting to set/unset the same flags (0x{2:X8}, 0x{3:X8}), seq num {4:X8}", 
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, 
                                           m_request.dwSetFlags, m_request.dwUnsetFlags, m_request.header.dwSeqNum);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_MESSAGEFLAGS_SET_AND_UNSET, err);
            }

            // They can only set certain flags
            if(0 != (m_request.dwSetFlags & ~MsgDefs.XONLINE_MSG_FLAGS_TITLE_SETABLE)) {
                string err = string.Format("MessageFlags: Call from client @ {0}:{1} User {2} message 0x{3:X8} Attempting to set invalid flags (0x{4:X8} not in 0x{5:X8})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort,
                                           (Puid)m_request.qwUserID, m_request.dwMessageID, 
                                           m_request.dwSetFlags, MsgDefs.XONLINE_MSG_FLAGS_TITLE_SETABLE);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_MESSAGEFLAGS_FLAG_NOT_SETABLE, err); 
            }

            // They can only unset certain flags
            if(0 != (m_request.dwUnsetFlags & ~MsgDefs.XONLINE_MSG_FLAGS_TITLE_CLEARABLE)) {
                string err = string.Format("MessageFlags: Call from client @ {0}:{1} User {2} message 0x{3:X8} Attempting to unset invalid flags (0x{4:X8} not in 0x{5:X8})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort,
                                           (Puid)m_request.qwUserID, m_request.dwMessageID, 
                                           m_request.dwUnsetFlags, MsgDefs.XONLINE_MSG_FLAGS_TITLE_CLEARABLE);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_MESSAGEFLAGS_FLAG_NOT_UNSETABLE, err); 
            }
            
            // Message ID from failed send not allowed
            if(0 != (m_request.dwMessageID & MsgDefs.XONLINE_MSG_ID_SEND_FAILED)) {
                string err = string.Format("MessageFlags: Call from client @ {0}:{1} Bad message ID 0x{2:X8}",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwMessageID);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_MESSAGEFLAGS_MESSAGEID_FROM_FAILED_SEND, err); 
            }

            if (MsgDefs.IsMsgTransient(m_request.dwMessageID))
            {
                m_response.hr = MessagingUtil.ModifyTransientMessageFlags(
                    m_request.qwUserID,
                    m_request.dwMessageID, 
                    m_request.dwSetFlags, 
                    m_request.dwUnsetFlags);
            }
            else
            {
                using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE)) 
                {
                    // Call the sproc
                    ws.StoredProc = "dbo.p_xmsg_user_message_modify_flags";
                    ws.Partition = ws.CalcPartition(m_request.qwUserID);
                    ws.AddParameter("@bi_user_puid",   m_request.qwUserID);
                    ws.AddParameter("@i_message_id",   m_request.dwMessageID);
                    ws.AddParameter("@i_set_flags",    m_request.dwSetFlags);
                    ws.AddParameter("@i_unset_flags",  m_request.dwUnsetFlags);
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);  
                    ws.ExecuteNonQuery();

                    // Check the results
                    HResult ret = (uint)ws.GetIntParameter("@RETVAL");
                    if (HResult.Failed(ret)) 
                    {
                        m_response.hr = ret;
                    } 
                    else if (ret == HResult.S_FALSE) 
                    {
                        // No results
                        string err = string.Format("MessageFlags: p_xmsg_user_message_modify_flags returned message not found, seq num {0:X8}", m_request.header.dwSeqNum);
                        throw new XRLException(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, XEvent.Id.MESSAGING_MESSAGEFLAGS_INVALID_MESSAGEID, err);
                    } 
                    else 
                    {
                        // Update flags succeeded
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
            Xom.Log(XomAreaName.messagingfdLog, "FLG|{0:X}:{1:X}|{2}|{3:X}|{4:X}|{5:X}|{6}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwUserID,
                    m_request.dwMessageID, m_request.dwSetFlags, m_request.dwUnsetFlags, m_response.hr);
        }
    }
}
