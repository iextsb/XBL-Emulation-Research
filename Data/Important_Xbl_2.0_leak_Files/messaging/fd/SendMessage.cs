// Author: mayankd
//
using System;
using System.IO;
using System.Web;
using System.Text;
using System.Collections;
using System.Net;

using xonline.common.config;
using xonline.common.community;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;
using System.Collections.Generic;
using Microsoft.Webstore.WstClient;
using Microsoft.Xbox.Privacy.Interfaces;
using Microsoft.Xbox.Privacy.Client;

namespace xonline.server.messaging.fd
{

	internal class SendMessageHandler : MessagingHandlerBase
	{
        private readonly SendMessageMsg _request;
        private readonly SendMessageReply _response;
        private readonly List<RecipientResult> _results;
        //This second level cache is null for userid 0
        //private PrivilegeCache _cache;

        //These can be NULL and if so we check...
        private string _senderGamertag;
        private string[] _userGamertags;

        //These will NOT be null except for a live message
        private NeverList _sendingNeverList;
        private NeverList[] _receiverNeverList;
        private UserPrivileges _sendingPrivileges;
        private FriendsList _friends;

        #region BoilerPlateCode(Similar to Other Handlers)
        
        public SendMessageHandler(BaseHeader header)
            : base(header)
        {
            _request = new SendMessageMsg();
            _response = new SendMessageReply();
            _results = new List<RecipientResult>();

            //Set the default to success...
            _response.hr = HResult.S_OK;
        }

        //-----------------------------------------------------------------------------------
        // Handle errors during processing
        //-----------------------------------------------------------------------------------
        public override HResult ProcessError(HResult hr)
        {
            // Put the hresult in the response
            _response.hr = hr;
            return HResult.S_OK;
        }

        //-----------------------------------------------------------------------------------
        // Log the activity
        //-----------------------------------------------------------------------------------
        public override void LogResults()
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < _response.cRecipients; i++)
            {
                builder.AppendFormat("{0:X};", _response.recipients[i].qwUserID);
            }
            //Remove last semi colon
            if (builder.Length > 0)
                builder.Remove(builder.Length - 1,1);

            Xom.Log(XomAreaName.messagingfdLog, "SND|{0:X}:{1:X}|{2:X}|{3:X}|{4:X}|{5:X}|{6:X}|{7:X}|{8:X}|{9}|{10:X}",
                    (uint)IPAddress.NetworkToHostOrder(BitConverter.ToInt32(SGInfo.Current.ClientIP.GetAddressBytes(), 0)), 
                    (ushort)IPAddress.NetworkToHostOrder((short)SGInfo.Current.ClientPort), _request.qwSenderID,
                    _request.qwSenderContext, _request.dwSenderTitleID, _request.dwMessageFlags,
                    _request.wExpireMinutes, _request.cbDetails, _request.bMessageType, builder.ToString(), (uint)_response.hr);
            Xom.Log(XomAreaName.Reporting, "SND|{0:X}:{1:X}|{2:X}|{3:X}|{4:X}|{5:X}|{6:X}|{7:X}|{8:X}|{9}|{10:X}",
                    (uint)IPAddress.NetworkToHostOrder(BitConverter.ToInt32(SGInfo.Current.ClientIP.GetAddressBytes(), 0)), 
                    (ushort)IPAddress.NetworkToHostOrder((short)SGInfo.Current.ClientPort), _request.qwSenderID,
                    _request.qwSenderContext, _request.dwSenderTitleID, _request.dwMessageFlags,
                    _request.wExpireMinutes, _request.cbDetails, _request.bMessageType, builder.ToString(), (uint)_response.hr);
        }

        //-----------------------------------------------------------------------------------
        // Give the superclass access to the response
        //-----------------------------------------------------------------------------------
        protected override XRLObject2 GetResponse()
        {
            _response.cRecipients = (ushort)_results.Count;
            _response.recipients = _results.ToArray();

            _response.header.dwSeqNum = m_header.dwSeqNum;
            _response.header.sgaddr = m_header.sgaddr;

            return (_response);
        }

        #endregion

        //-----------------------------------------------------------------------------------
        // Process the incoming request and generate the response
        //-----------------------------------------------------------------------------------
        public override void ProcessRequest()
        {
            //Check the extended size of the message, we need to make sure
            //that the message is deserialized properly. This is taken care of by the 
            //protocol deserialization in ...
            _request.ReadFromRequest(HttpContext.Current.Request);

            //Run through the validation grid
            SendMessageValidation.ValidateWithException(_request);

            //Actually send the message
            SendMessage();
                    
        }

        /// <summary>
        /// </summary>
        /// <param name="message"></param>
        private void SendMessage()
        {
            ulong[] recipients = (ulong[])_request.qwRecipientIDs.Clone();

            //LIVE messages come in with 0 PUID
            //_cache is NULL for those since user is 0
            #region Extra checks for user to user messages

            if (0 != _request.qwSenderID)
            {
                _senderGamertag = XCache.LookupGamerTag(_request.qwSenderID);
                if (_senderGamertag == XCache.InvalidGamertag)
                {
                    HResult hr = Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER);
                    throw new XRLException(hr, 
                        XEvent.Id.MESSAGING_SENDMESSAGE_INVALID_USERID, 
                        "SendMessage (sender: {0}, type {1:X}) failed hr={2}",
                        (Puid)_request.qwSenderID, _request.bMessageType, hr);
                }

                //Overwrite the sender name
                _request.szSenderName = _senderGamertag;

                if (!MsgDefs.IsNotifyMsgType(_request.bMessageType) && !PresenceUtil.IsXOnWatchIP(SGInfo.Current.ClientIP))
                {
                    if (MessagingUtil.ApplyThrottling(_request.qwSenderID, _request.cRecipients))
                    {
                        throw new XRLException(HResult.XONLINE_E_MESSAGE_THROTTLED, XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT,"");
                    }
                }

                //Prep our cached items for the first round
                _sendingNeverList = PresenceUtil.GetNeverList(_request.qwSenderID);
                _sendingPrivileges = PresenceUtil.GetUserPrivileges(_request.qwSenderID);
                _userGamertags = XCache.LookupGamerTags(recipients);
                _receiverNeverList = PresenceUtil.GetNeverList(recipients);
                _friends = FriendsListUtil.GetFriendsListForXuid(_request.qwSenderID);

                //This call will change the recipients array, to list of privileged users
                recipients = GetPrivilegedUsersList(recipients);
            }

            #endregion


            foreach (ulong recipient in recipients)
            {
                HResult hr = new HResult();

                try
                {
                    if (!MsgDefs.IsNotifyMsgType(_request.bMessageType))
                    {
                        hr = SProcUserMessageSend(recipient);
                    }
                    else
                    {
                        //Remember that the cache does not exist for userid 0
                        hr = TransientUserMessageSend(recipient);
                    }
                }
                catch (Exception /*ex*/)
                {
                    //Message is undeliverable.
                    hr = HResult.XONLINE_E_MESSAGE_UNDELIVERABLE;
                }

                //CHECK: If the DB returns an error then we don't call the notification?
                if (!(hr.IsFailure()))
                {
                    //On success hr is NOT an hresult but contains a message id
                    try
                    {
                        MessagingUtil.SendAddMessageNotification(recipient, _request, (uint)hr);
                    }
                    catch (Exception)
                    {
                        // best effort.
                    }
                }

                //We have succeeded or potentially failed so need to set the response
                _results.Add(GetResult(recipient, hr));
            }
            //We add the results array over in the GetResponse
        }

        /// <summary>
        /// The method that applies privacy settings and also unblocks users
        /// if needed.
        /// This is ONLY called if the sender is NOT Live
        /// This method is called if all the objects are properly created
        /// </summary>
        /// <param name="record"></param>
        /// <param name="recipients"></param>
        /// <param name="results"></param>
        /// <returns></returns>
        private ulong[] GetPrivilegedUsersList(ulong[] recipients)
        {
            List<ulong> authorizedRecipients = new List<ulong>();
            List<ulong> unlistRecipients = new List<ulong>();

            bool fSenderCommEveryone = _sendingPrivileges.HasPrivilege(XOn.XPRIVILEGE_COMMUNICATIONS);
            bool fSenderCommFriends = _sendingPrivileges.HasPrivilege(XOn.XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY);

            uint cAuthorizedRecipients = 0;
            for (int i = 0; i < recipients.Length; i++)
            {
                if (_userGamertags[i] == XCache.InvalidGamertag)
                {
                    _results.Add(GetResult(recipients[i], Win32ErrorCode.GetHResult(Win32ErrorCode.Codes.ERROR_NO_SUCH_USER)));
                    recipients[i] = 0;
                    continue;
                }

                // Check to see if the sender is permitted to send messages (Always permitted to send friend requests)
                if ((_request.bMessageType != MsgDefs.XONLINE_MSG_TYPE_FRIEND_REQUEST) &&
                    !PresenceUtil.IsSharingAllowed(_friends, recipients[i], fSenderCommEveryone, fSenderCommFriends))
                {
                    _results.Add(GetResult(recipients[i], HResult.XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES));
                    recipients[i] = 0;
                    continue;
                }
                //Check never list, this should never be null actually...
                if (null != _sendingNeverList)
                {
                    if (_sendingNeverList.ContainsUser(recipients[i]))
                    {
                        unlistRecipients.Add(recipients[i]);
                    }
                }

                cAuthorizedRecipients++;
            }

            if (cAuthorizedRecipients == 0)
            {
                throw new XRLException(HResult.XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES, XEvent.Id.MESSAGING_DO_NOT_LOG_EVENT,"");
            }

            // Now check to see if the recipient wants to recieve the message.

            // First, make privacy checks for all valid users
            PrivacyCheckRequest[] checksToMake = new PrivacyCheckRequest[recipients.Length];

            for (int i = 0; i < recipients.Length; i++)
            {
                if (recipients[i] != 0)
                {
                    checksToMake[i] = new PrivacyCheckRequest { TargetSetting = (ushort) PrivacySetting.MessagingandVoice, TargetXuid = recipients[i], ViewerXuid=_request.qwSenderID };
                }
            }

            var vInfo = Config.GetVirtualInterface("privacy_int");

            bool[] privacyResults = new PrivacyClientInternal(new IPEndPoint(vInfo.IPAddress, vInfo.Port)).CheckPrivacy(checksToMake);

            // Now analyze the privacy check results
            for (int i = 0; i < recipients.Length; i++)
            {
                if (recipients[i] == 0)
                {
                    continue;
                }

                if (!privacyResults[i])
                {
                    _results.Add(GetResult(recipients[i], HResult.XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES));
                    continue;
                }

                if (null != _receiverNeverList[i])
                {
                    //We will not authenticate this user to be sent to
                    //but we may still need to unblock if the above is true
                    if (_receiverNeverList[i].ContainsUser(_request.qwSenderID))
                    {
                        _results.Add(GetResult(recipients[i], HResult.XONLINE_E_MESSAGE_SENDER_BLOCKED));
                        continue;
                    }
                }

                //These are the ones that we will actually send to...
                authorizedRecipients.Add(recipients[i]);
            }

            //Unblock the users...
            PresenceUtil.RemoveUsersFromNeverList(_request.qwSenderID, unlistRecipients.ToArray());

            return authorizedRecipients.ToArray();
        }

        /// <summary>
        /// Gets a recipient result, also sets the uber hresult as appropriate
        /// </summary>
        /// <param name="recipient"></param>
        /// <param name="errorOrMessage"></param>
        /// <returns></returns>
        private RecipientResult GetResult(ulong recipient, HResult errorOrMessage)
        {
            RecipientResult result = new RecipientResult();
            //Mark the message as undeliverable
            result.dwMessageID = errorOrMessage;
            result.qwUserID = recipient;
            if (errorOrMessage.IsFailure())
                _response.hr = HResult.S_FALSE;
            return result;
        }

        private HResult TransientUserMessageSend(ulong user)
        {
            HResult hr = HResult.E_FAIL;
            bool fIsFriend = _friends.IsAcceptedBuddy(user);
            TransientMessage xmsg = new TransientMessage();
            xmsg.Summary.qwSenderID = _request.qwSenderID;
            xmsg.Summary.qwSenderContext = _request.qwSenderContext;
            xmsg.Summary.dwSenderTitleID = _request.dwSenderTitleID;
            xmsg.Summary.dwMessageFlags = _request.dwMessageFlags;
            xmsg.Summary.dwMessageFlags |= (fIsFriend) ? MsgDefs.XONLINE_MSG_FLAG_SENDER_IS_FRIEND : 0;
            xmsg.Summary.wExpireMinutes = _request.wExpireMinutes;
            xmsg.Summary.bMessageType = _request.bMessageType;
            xmsg.Summary.szSenderName = _request.szSenderName;
            xmsg.Summary.cbDetails = _request.cbDetails;
            xmsg.Summary.mtSentTime = MsgDefs.DateTimeToMsgTime(DateTime.UtcNow);
            xmsg.Details = _request.details;
            uint dwNewMsgID = MessagingUtil.AddTransientMessage(user, xmsg);
            // After the transient message has been sent, Add an item to PQUEUE_INVITE only for friend recipients
            if (fIsFriend)
            {
                // Back-compat on CXLiveFriendsLegacy: XONLINE_FRIENDSTATE_FLAG_RECEIVEDINVITE is set on each 
                // friend record when PQUEUE_INVITE items are received.
                PresenceRecord recipient = PresenceUtil.GetPresenceRecord(user);
                if (recipient != null && recipient.IsOnline())
                {
                    recipient.QueueInviteQVals(_request.qwSenderID, xmsg.MatchSessionID, _request.dwSenderTitleID);
                }
            }
            return (HResult)dwNewMsgID;
        }

        /// <summary>
        /// Stored proc call
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        private uint SProcUserMessageSend(ulong user)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                // Call the sproc
                ws.StoredProc = "dbo.p_xmsg_user_message_send";
                ws.Partition = ws.CalcPartition(user);
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter("@bi_puid_from", _request.qwSenderID);
                ws.AddParameter("@bi_puid_to", user);
                ws.AddParameter("@i_title_id_from", _request.dwSenderTitleID);
                ws.AddParameter("@bi_sender_context", _request.qwSenderContext);
                ws.AddParameter("@si_message_type", _request.bMessageType);
                ws.AddParameter("@i_message_flags", _request.dwMessageFlags);
                ws.AddParameter("@vc_sender_name", _request.szSenderName);
                ws.AddParameter("@si_expire_minutes", _request.wExpireMinutes);
                ws.AddParameter("@si_properties_size", _request.cbDetails);
                ws.AddParameter("@vc_subject", "");
                ws.AddParameter("@vb_properties", (byte[])null);
                ws.AddParameter(ParamType.OUTPUT, "@i_message_id", 0);

                if (null != _request.details && 0 != _request.cbDetails)
                {
                    ws.Parameters["@vb_properties"].Value = _request.details.ToArray();
                    ws.Parameters["@vb_properties"].Size = ((byte[])ws.Parameters["@vb_properties"].Value).Length;

                    if (_request.details.wPropCount > 0)
                    {
                        byte[] buffer = MessagingUtil.GetMessageProperty(MsgDefs.XONLINE_MSG_PROP_TEXT, _request.details);
                        if (null != buffer)
                        {
                            MemoryStream propStream = new MemoryStream(buffer);
                            MessageStringProperty strProperty = new MessageStringProperty();
                            propStream.Seek(0, SeekOrigin.Begin);
                            strProperty.ReadStream(propStream);
                            ws.Parameters["@vc_subject"].Value = strProperty.szString;
                            ws.Parameters["@vc_subject"].Size = strProperty.szString.Length;
                        }
                    }
                }

                ws.ExecuteNonQuery();

                HResult hr = (uint)ws.GetIntParameter("@RETVAL");
                if (hr.IsSuccess())
                {
                    return (uint)ws.GetIntParameter("@i_message_id");
                }
                return (uint)hr;
            }
        }
    }
}
