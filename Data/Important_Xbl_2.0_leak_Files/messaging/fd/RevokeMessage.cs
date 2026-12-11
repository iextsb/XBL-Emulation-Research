//
// RevokeMessage.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Author: dberke
//
using System;
using System.IO;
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
    // Process RevokeMessage requests
    //-----------------------------------------------------------------------------------
    public class RevokeMessage : MessagingHandlerBase
    {
        //-----------------------------------------------------------------------------------
        // Private data
        //-----------------------------------------------------------------------------------
        private readonly RevokeMessageExMsg m_request;
        private readonly RevokeMessageReply m_response;
        
        //-----------------------------------------------------------------------------------
        // Constructor
        //-----------------------------------------------------------------------------------
        public RevokeMessage(BaseHeader header) : base(header)
        {
            m_request  = new RevokeMessageExMsg();
            m_response = new RevokeMessageReply();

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

        private bool MessageMatch(TransientMessage tmsg)
        {
            if (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER))
            {
                return (m_request.qwSenderID == tmsg.Summary.qwSenderID);
            }
            if (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT))
            {
                return (m_request.qwSenderContext == tmsg.Summary.qwSenderContext);
            }
            if (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP))
            {
                byte proptype = MsgDefs.XOnlineMessageGetPropType(m_request.wPropTag);
                foreach (MessageProperty prop in tmsg.Details.rgProperties)
                {
                    if (prop.wPropTag != m_request.wPropTag)
                        continue;
                    if ((proptype == MsgDefs.XONLINE_MSG_PROP_TYPE_NULL) ||
                        (proptype == MsgDefs.XONLINE_MSG_PROP_TYPE_BOOL) ||
                        (proptype == MsgDefs.XONLINE_MSG_PROP_TYPE_I1) || ((proptype == MsgDefs.XONLINE_MSG_PROP_TYPE_I2))
                        )
                    {
                        return MessagingUtil.MemCmpImpl(prop.wPropOffset, m_request.rgbProp);
                    }
                    else
                    {
                        return MessagingUtil.MemCmpImpl(tmsg.Details.rgbData, m_request.rgbProp, m_request.cbProp, prop.wPropOffset);
                    }
                }
                return false;
            }

            return true;
        }

        //-----------------------------------------------------------------------------------
        // Process the incoming request and generate the response
        //-----------------------------------------------------------------------------------
        public override void ProcessRequest()
        {
            // If a revoke message was sent, deserialze the incoming stream and convert it to RevokeEx
            if(m_header.dwMsgType == (uint)Q_MSG_TYPES.QMSG_REVOKE_MESSAGE) {
                ReadRevokeAsRevokeEx(HttpContext.Current);
            } else {
                // Deserialize the incoming stream
                m_request.ReadFromRequest(HttpContext.Current.Request);
            }

            // Validate recipient count
            if(m_request.cRecipients > MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Too many recipients ({2} > {3})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, 
                                           m_request.cRecipients, MsgDefs.XONLINE_MAX_MESSAGE_RECIPIENTS);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_TOO_MANY_RECIPIENTS, err); 
            }

            // Validate prop size
            if(MsgDefs.XONLINE_MAX_MESSAGE_DETAILS < m_request.cbProp) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Prop size is too large ({2} > {3})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, 
                                           m_request.cbProp, MsgDefs.XONLINE_MAX_MESSAGE_DETAILS);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_PROP_SIZE_TOO_LARGE, err); 
            }

            // Validate each allowed flag

            // Block sender has some special restrictions
            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER)) {
                // Can't block sender if we don't have one
                if(0 == (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER)) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Can't block sender if not specified (0x{2:X8})",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwFlags);
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_BLOCK_SENDER_NOT_SPECIFIED, err); 
                }

                // This should only be used when there is exactly one recipient
                if(1 != m_request.cRecipients) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Can't block sender for more than one recipient (0x{2:X4})",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.cRecipients);
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_CANT_BLOCK_MORE_THAN_ONE, err); 
                }
            }

            // If revoking by ID, the IDs must be non-zero
            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID)) {
                // Validate recipient count
                if(0 == m_request.cRecipients) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} No recipients (0)",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort);
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_NO_RECIPIENTS, err); 
                }

                for(int iRecip = 0; iRecip < m_request.cRecipients; iRecip++) {
                    if(0 == m_request.rgRecipients[iRecip].dwMessageID) {
                        string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Can't revoke by ID when ID is zero {2}",
                                                   SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, iRecip);
                        throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_RECIPIENT_ID_ZERO, err); 
                    }
                }
            }

            // SenderID of 0 not allowed if revoking by sender
            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER) && 0 == m_request.qwSenderID) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Bad sender id (0)",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_SENDER_ID_ZERO, err); 
            }

            // Can't have a zero context if revoking by context
            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT) && 0 == m_request.qwSenderContext) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Bad sender context (0)",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_BAD_SENDER_CONTEXT, err); 
            }

            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP)) {
                // USE_PROP implies USE_TYPE
                if(0 == (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE)) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} USE_PROP implies USE_TYPE",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort );
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_MISSING_USE_TYPE, err); 
                }

                // We don't support revoking persistent messages by prop at this time
                if(MsgDefs.XONLINE_MSG_TYPE_GAME_INVITE != m_request.bMessageType) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Can't revoke persistent message by prop, type (0x{2:X2})",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.bMessageType);
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_CANT_REVOKE_PERSISTENT_BY_PROP, err); 
                }

                // Can't have no prop if revoking by prop
                // NOTE: It is okay if cbProp is zero because we may have a NULL prop type which has no data
                if(0 == m_request.wPropTag) {
                    string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Bad prop tag (0)",
                                               SGInfo.Current.ClientIP, SGInfo.Current.ClientPort);
                    throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_BAD_PROP_TAG, err); 
                }
            }

            // Can't have a zero type if revoking by type
            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE) && 0 == m_request.bMessageType) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Bad message type (0)",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_BAD_MESSAGE_TYPE, err); 
            }

            // One of USE_TYPE or USE_ID must be specified, otherwise we can't know whether the message
            // is persistent or transient.
            if(0 == (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID) &&
               0 == (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE)) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} One of USE_TYPE or USE_ID must be set (0x{2:X8})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwFlags);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_USE_TYPE_OR_USE_ID_MUST_BE_SET, err); 
            }

            if(0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAGS_RESERVED)) {
                string err = string.Format("RevokeMessage: Call from client @ {0}:{1} Using reserved flags (0x{2:X8})",
                                           SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, m_request.dwFlags);
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MESSAGING_REVOKEMESSAGE_USING_RESERVED_FLAGS, err); 
            }

            //Calculate the size of the recipient array, note that we trust the minimum of what the user
            //gives us and what was deserialized, not necessary and they SHOULD be equal.
            //We will use the length calculated here for all the following code
            ulong[] recipients = new ulong[m_request.rgRecipients.Length];
            for(int i = 0; i< recipients.Length; i++ )
            {
                recipients[i] = m_request.rgRecipients[i].qwUserID;
            }
            
            string[] recipientGamertags = XCache.LookupGamerTags(recipients);
            HResult[] userResult = new HResult[recipients.Length];
            if ((0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE) && MsgDefs.IsNotifyMsgType(m_request.bMessageType)) ||
                (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID) && MsgDefs.IsMsgTransient(m_request.rgRecipients[0].dwMessageID)))
            {
                //We use this instance for Matching below in RevokeMessage
                MessagingUtil.MatchRule rl = new MessagingUtil.MatchRule(this.MessageMatch);
                for (int i = 0; i < recipients.Length; i++ )
                {
                    if (recipientGamertags[i] == XCache.InvalidGamertag)
                    {
                        userResult[i] = Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER);
                        continue;
                    }
                    //Then Let's first delete by Id if asked for...
                    try
                    {
                        if (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID))
                        {
                            if (0 != (m_request.rgRecipients[i].dwMessageID & MsgDefs.XONLINE_MSG_ID_SEND_FAILED))
                            {
                                userResult[i] = HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID;
                                continue;
                            }
                            MessagingUtil.DeleteTransientMessage(m_request.rgRecipients[i].qwUserID, m_request.rgRecipients[i].dwMessageID);
                        }
                        else 
                        {
                            TransientMessage[] msg = MessagingUtil.RevokeTransientMessage(m_request.rgRecipients[i].qwUserID, rl);
                            if (msg == null || msg.Length == 0)
                            {
                                //We have not found at least one match in the recipient array
                                //Raise a user specific error code here :XONLINE_E_MESSAGE_NO_VALID_SENDS_TO_REVOKE
                                userResult[i] = HResult.XONLINE_E_MESSAGE_NO_VALID_SENDS_TO_REVOKE;
                            }
                            else if (null != msg[0])
                            {
                                m_request.rgRecipients[i].dwMessageID = msg[0].Summary.dwMessageID;
                            }
                            else
                            {
                                userResult[i] = HResult.XONLINE_E_MESSAGE_NO_VALID_SENDS_TO_REVOKE;
                            }
                        }
                    }
                    catch (Exception e)
                    { 
                        ExceptionWithHResult hre = e as ExceptionWithHResult;
                        userResult[i] = (hre != null) ? hre.HResult : (HResult)(HResult.E_FAIL);
                    }
                }
            }
            else
            {
                //These are all persistent messages, we send if off onto SQL
                for (int i = 0; i < recipients.Length; i++)
                {
                    try
                    {
                        userResult[i] = SProcRevokeMessage(m_request.rgRecipients[i]);
                        if (userResult[i].IsSuccess())
                        {
                            m_request.rgRecipients[i].dwMessageID = userResult[i];
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionWithHResult hre = e as ExceptionWithHResult;
                        userResult[i] = (hre != null) ? hre.HResult : (HResult)(HResult.E_FAIL);
                    }
                }
            }
            //Block anyone who needs blocking...
            if (0 != (m_request.dwFlags & MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER) && 0 != m_request.qwSenderID)
            {
                //Only block for the first, since only one user can be blocked at a time in revoke.
                //Blocking is best effort, so we wrap with a try catch.
                try
                {
                    PresenceUtil.AddUsersToNeverList(m_request.rgRecipients[0].qwUserID, new ulong[] { m_request.qwSenderID });
                }
                catch (Exception)
                {
                    // best effort.
                }
            }
            //Send notifications for all successful revokes.
            for (int i=0; i < recipients.Length; i++)
            {
                //dwMessageId is appropriately set above with the message id used.
                if (userResult[i].IsSuccess() && 0 != m_request.rgRecipients[i].dwMessageID)
                {
                    try
                    {
                        MessagingUtil.SendDeleteMessageNotification(recipients[i], m_request.rgRecipients[i].dwMessageID);
                    }
                    catch (Exception)
                    {
                        // best effort.
                    }
                }
            }

            m_response.hr = HResult.S_OK;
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
            Xom.Log(XomAreaName.messagingfdLog, "RVK|{0:X}:{1:X}|{2}|{3}|{4:X}|{5:X}|{6:X}|{7:X}|{8:X}|{9}",
                    SGInfo.Current.ClientIP, SGInfo.Current.ClientPort, (Puid)m_request.qwSenderID,
                    (Puid)m_request.qwSenderContext, m_request.cRecipients, m_request.dwFlags,
                    m_request.wPropTag, m_request.cbProp, m_request.bMessageType, m_response.hr);
        }


        // -------------------------------------------------------------------------------
        // ConvertRevokeToRevokeEx - converts a Revoke message to a RevokeEx type
        // -------------------------------------------------------------------------------
        private void ReadRevokeAsRevokeEx(HttpContext httpCtx)
        {
            // Read message as a Revoke message
            RevokeMessageMsg origmsg = new RevokeMessageMsg();
            origmsg.ReadFromRequest(httpCtx.Request);

            // Set the BASE_MSG_HEADER fields
            m_request.header.dwSeqNum = origmsg.header.dwSeqNum;
            m_request.header.sgaddr   = origmsg.header.sgaddr;

            // Fill in common properties
            m_request.qwSenderID   = origmsg.qwSenderID;
            m_request.cRecipients  = origmsg.cRecipients;
            m_request.rgRecipients = new RecipientResult[origmsg.cRecipients];
            for(int iUser = 0; iUser < origmsg.cRecipients; iUser++) {
                m_request.rgRecipients[iUser]             = new RecipientResult();
                m_request.rgRecipients[iUser].qwUserID    = origmsg.rgRecipients[iUser].qwUserID;
                m_request.rgRecipients[iUser].dwMessageID = origmsg.rgRecipients[iUser].dwMessageID;
            }

            // Fill in properties that only exist on the new type
            m_request.qwSenderContext = 0; // Even though this is on the old type, it is always zero
            m_request.bMessageType    = 0; // Even though this is on the old type, it is always zero
            m_request.dwFlags         = MsgDefs.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID;
            m_request.wPropTag        = 0;
            m_request.cbProp          = 0;
        }

        private HResult SProcRevokeMessage(RecipientResult result)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_user_message_revoke";
                ws.Partition = ws.CalcPartition(result.qwUserID);
                ws.AddParameter("@bi_sender_puid", m_request.qwSenderID);
                ws.AddParameter("@bi_recipient_puid", result.qwUserID);
                ws.AddParameter("@bi_sender_context", m_request.qwSenderContext);
                ws.AddParameter("@i_message_id", result.dwMessageID);
                ws.AddParameter("@i_message_flags", m_request.dwFlags);
                ws.AddParameter("@si_message_type", m_request.bMessageType);
                ws.AddParameter(ParamType.OUTPUT, "@i_ret_message_id", (uint)0);
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.ExecuteNonQuery();

                // Check the results
                HResult ret = (uint)ws.GetIntParameter("@RETVAL");
                if (ret.IsFailure())
                {
                    Xom.NtEvent(XEvent.Id.MESSAGING_REVOKEMESSAGE_INVALID_MESSAGE_ID, "StoreRevokeMessage failed hr={0}, user={1}", ret, (Puid)result.qwUserID);
                }
                else if (ret == HResult.S_FALSE)
                {
                    string err = string.Format("RevokeMessage: p_xmsg_user_message_revoke found no message to revoke, returning XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, user={0}", (Puid)result.qwUserID);
                    Xom.Trace(XomAreaName.messagingfdLog, LogLevel.L_WARNING, err);

                    ret = HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID;
                    // Revoke succeeded
                }
                else
                {
                    //Return the message id;
                    ret = (uint)ws.GetIntParameter("@i_ret_message_id");
                }
                return ret;
            }
        }
    }
}
