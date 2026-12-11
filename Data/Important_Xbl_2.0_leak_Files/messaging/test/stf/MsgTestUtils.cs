using System;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;
using xonline.common.config;

namespace MessagingTest
{
    // Flags used for specifying messaging details
    public class MessageDetailTypes
    {
        public const ushort PartySession = 0x0001;
        public const ushort Photo = 0x0002;
        public const ushort Session = 0x0004;
        public const ushort SessionDescription = 0x0008;
        public const ushort Text = 0x0010;
        public const ushort TitleCustomData = 0x0020;
        public const ushort Video = 0x0040;
        public const ushort VoiceChatPort = 0x0080;
        public const ushort XboxVoice = 0x0100;
        public const ushort XenonVoice = 0x0200;
    }

    public class MsgTestUtils
    {
        // Single FriendsCommon object
        public static FriendsCommon Fc = new FriendsCommon();

        // Default system message testing Title ID
        public const uint DefaultSystemTitleID = 10;

        // Messaging config settings
        public static readonly bool IsWelcomeMessageEnabled = (int.Parse(Config.GetSetting("presence_WelcomeToXboxLiveMessage")) != 0);
        public static readonly uint MessagingDailyRecipients = uint.Parse(Config.GetSetting("presence_MessagingDailyRecipients"));
        public static readonly uint MessagingDailySends = uint.Parse(Config.GetSetting("presence_MessagingDailySends"));

        static public SystemMessage InitValidLiveMsg(
                string testCaseName,
                Message.Priority priority,
                uint region,
                uint titleId,
                ushort delayMinutes,
                ushort expireMinutes
                )
        {
            // Clean out system messages for this title everywhere
            SystemMsgFolder.DeleteAll( titleId, SystemMessage.RevokeAlso.Yes );

            // Build and send message
            SystemMessage msg =
                SystemMessage.CreateLiveMsg(
                priority,
                "MessagingTest",
                titleId,
                region,
                testCaseName,
                1, // string Id
                delayMinutes,
                expireMinutes );
            uint msgId = msg.Send();

            // Fetch copy and validate message
            SystemMessage msgFetched = new SystemMessage( titleId, msgId );
            msg.CheckSystemMessage( msgFetched );

            return msg;
        }

        public static MsgDetails CreateDetails(ushort detailTypes)
        {
            return CreateDetails(detailTypes, null);
        }

        public static MsgDetails CreateDetails(ushort detailTypes, Dictionary<ushort, uint> attachmentFlags)
        {
            MsgDetails details = MsgDetails.CreateBlank();

            if (0 != (detailTypes & MessageDetailTypes.PartySession))
            {
                details.AddProperty(XonPresNoti.MSG_PROP_PARTY_SESSION_ID, RandomEx.GlobalRandGen.NextUlong());
                details.AddProperty(XonPresNoti.MSG_PROP_PARTY_SESSION_HOST_KEY, RandomEx.GlobalRandGen.GenerateRandomBlob(16)); // sizeof(XNKEY)
                details.AddProperty(XonPresNoti.MSG_PROP_PARTY_SESSION_HOST_XNADDR, RandomEx.GlobalRandGen.GenerateRandomBlob(36)); // sizeof(XNADDR)
            }

            if (0 != (detailTypes & MessageDetailTypes.Photo))
            {
                details.AddProperty(
                    XonPresNoti.MSG_PROP_PHOTO_DATA,
                    1024,
                   GetAttachmentFlag(XonPresNoti.MSG_PROP_PHOTO_DATA, attachmentFlags),
                   "http://fakeattach/picture_data"
                   );
                details.AddProperty(XonPresNoti.MSG_PROP_PHOTO_DATA_CODEC, XonPresNoti.PROP_PHOTO_DATA_CODEC_PNG);
            }

            if (0 != (detailTypes & MessageDetailTypes.Session))
            {
                details.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, RandomEx.GlobalRandGen.NextUlong());
                details.AddProperty(XonPresNoti.MSG_PROP_SESSION_HOST_KEY, RandomEx.GlobalRandGen.GenerateRandomBlob(16)); // sizeof(XNKEY)
                details.AddProperty(XonPresNoti.MSG_PROP_SESSION_HOST_XNADDR, RandomEx.GlobalRandGen.GenerateRandomBlob(36)); // sizeof(XNADDR)
            }

            if (0 != (detailTypes & MessageDetailTypes.SessionDescription))
            {
                details.AddProperty(XonPresNoti.MSG_PROP_SESSION_DESCRIPTION, RandomEx.GlobalRandGen.GenerateTotallyRandomString(8)); // TODO: Max length
            }

            if (0 != (detailTypes & MessageDetailTypes.Text))
            {
                details.AddProperty(XonPresNoti.MSG_PROP_TEXT, RandomEx.GlobalRandGen.GenerateRandomString((int)XonPresNoti.MAX_SUBJECT_SIZE));
                details.AddProperty(XonPresNoti.MSG_PROP_TEXT_LANGUAGE, (uint)1);
            }

            if (0 != (detailTypes & MessageDetailTypes.TitleCustomData))
            {
                details.AddProperty(XonPresNoti.MSG_PROP_GAME_MESSAGE, RandomEx.GlobalRandGen.GenerateTotallyRandomString(16)); // TODO: Max length
                details.AddProperty(XonPresNoti.MSG_PROP_PLAYER_MESSAGE, RandomEx.GlobalRandGen.GenerateTotallyRandomString(16)); // TODO: Max length
                details.AddProperty(XonPresNoti.MSG_PROP_CUSTOM_ACTIONS, RandomEx.GlobalRandGen.GenerateRandomBlob(628)); // sizeof(XMSG_CUSTOMACTION)
                details.AddProperty(XonPresNoti.MSG_PROP_CUSTOM_PAYLOAD, RandomEx.GlobalRandGen.GenerateRandomBlob(4)); // Simple DWORD payload
            }

            if (0 != (detailTypes & MessageDetailTypes.Video))
            {
                details.AddProperty(
                    XonPresNoti.MSG_PROP_VIDEO_FRAME_DATA,
                    1024,
                   GetAttachmentFlag(XonPresNoti.MSG_PROP_VIDEO_FRAME_DATA, attachmentFlags),
                   "http://fakeattach/video_frame_data"
                   );
                details.AddProperty(XonPresNoti.MSG_PROP_VIDEO_FRAME_CODEC, 1);

                details.AddProperty(
                    XonPresNoti.MSG_PROP_VIDEO_DATA,
                    1024,
                   GetAttachmentFlag(XonPresNoti.MSG_PROP_VIDEO_DATA, attachmentFlags),
                   "http://fakeattach/video_data"
                   );
                details.AddProperty(XonPresNoti.MSG_PROP_VIDEO_DATA_CODEC, 1); // no consts yet for video codec
                details.AddProperty(XonPresNoti.MSG_PROP_VIDEO_DATA_DURATION, (uint)100);
            }

            if (0 != (detailTypes & MessageDetailTypes.VoiceChatPort))
            {
                details.AddProperty(XonPresNoti.HUD_MSG_PROP_VOICECHAT_PORT, (ushort)(RandomEx.GlobalRandGen.Next()));
            }

            if (0 != (detailTypes & MessageDetailTypes.XboxVoice))
            {
                details.AddProperty(
                    XonPresNoti.MSG_PROP_VOICE_DATA,
                    1024,
                   GetAttachmentFlag(XonPresNoti.MSG_PROP_VOICE_DATA, attachmentFlags),
                   "http://fakeattach/xbox1_voice_data"
                   );
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, XonPresNoti.PROP_VOICE_DATA_CODEC_SASE3200);
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (uint)10);
            }

            if (0 != (detailTypes & MessageDetailTypes.XenonVoice))
            {
                details.AddProperty(
                    XonPresNoti.MSG_PROP_VOICE_DATA,
                    1024,
                   GetAttachmentFlag(XonPresNoti.MSG_PROP_VOICE_DATA, attachmentFlags),
                   "http://fakeattach/xenon_voice_data"
                   );
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, XonPresNoti.PROP_VOICE_DATA_CODEC_WMAVOICE_V90);
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (uint)10);
            }

            return details;
        }

        private static uint GetAttachmentFlag(ushort msgProp, Dictionary<ushort, uint> attachmentFlags)
        {
            return (attachmentFlags != null) && attachmentFlags.ContainsKey(msgProp) ? attachmentFlags[msgProp] : 0;
        }

        public static UserMessage CreateMessage(PNUser sender, byte msgType)
        {
            return CreateMessage(sender, msgType, null, 0, null);
        }

        public static UserMessage CreateMessage(PNUser sender, byte msgType, uint? flags, ushort expireMinutes, MsgDetails details)
        {
            MsgDetails msgDetails = MsgDetails.CreateBlank();
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            uint msgFlags = 0;

            // Assign default values
            switch (msgType)
            {
                case XonPresNoti.MSG_TYPE_FRIEND_REQUEST:
                    msgDetails = CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.XenonVoice);
                    msgFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE;
                    break;
                case XonPresNoti.MSG_TYPE_LIVE_MESSAGE:
                    msgDetails = CreateDetails(MessageDetailTypes.Text);
                    msgFlags = XonPresNoti.MSG_FLAG_RECOMMENDED | XonPresNoti.MSG_FLAG_HAS_TEXT;
                    break;
                case XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE:
                    msgDetails = CreateDetails(MessageDetailTypes.PartySession | MessageDetailTypes.Session);
                    msgFlags = 0;
                    break;
                case XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE:
                    msgDetails = CreateDetails(MessageDetailTypes.Photo | MessageDetailTypes.Text | MessageDetailTypes.XenonVoice);
                    msgFlags = XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE;
                    break;
                case XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE:
                    msgDetails = CreateDetails(MessageDetailTypes.Session | MessageDetailTypes.SessionDescription | MessageDetailTypes.VoiceChatPort);
                    msgFlags = 0;
                    break;
                case XonPresNoti.MSG_TYPE_TITLE_CUSTOM:
                    msgDetails = CreateDetails(
                        MessageDetailTypes.Photo | MessageDetailTypes.Text | MessageDetailTypes.XenonVoice | MessageDetailTypes.TitleCustomData);
                    msgFlags = XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE;
                    break;
                case XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE:
                    msgDetails = CreateDetails(MessageDetailTypes.Session);
                    msgFlags = 0;
                    break;
                default:
                    throw new UnexpectedTestResultException(String.Format("Unknown message type {0}", msgType));
            }

            // Override the defaults, if applicable
            if (details != null)
                msgDetails = details;

            if (flags != null)
                msgFlags = (uint)flags;

            // Create the message
            UserMessage msg = UserMessage.Create(sender, msgType, context, msgFlags, expireMinutes, msgDetails);

            return msg;
        }

        public static UserMessage CreateAndSendMessage(PNUser sender, PNUser recipient, byte msgType)
        {
            return CreateAndSendMessage(sender, new PNUser[] { recipient }, msgType, null, 0, null);
        }

        public static UserMessage CreateAndSendMessage(PNUser sender, PNUser[] recipients, byte msgType)
        {
            return CreateAndSendMessage(sender, recipients, msgType, null, 0, null);
        }

        public static UserMessage CreateAndSendMessage(PNUser sender, PNUser[] recipients, byte msgType, uint? flags, ushort expireMinutes, MsgDetails details)
        {
            UserMessage msg = CreateMessage(sender, msgType, flags, expireMinutes, details);
            msg.Send(sender, recipients);
            EnsureDelivery(msg);
            return msg;
        }

        public static void EnsureDelivery(UserMessage msg)
        {
            PNUser sender = PNUser.Find(msg.SenderID);
            ValueCheck.TestNotNull("Sending User", sender);

            WaitForMessageDelivery(msg);

            // Validate the message arrival and data for each recipient
            foreach (RecipientResult result in msg.Recipients)
            {
                PNUser recipient = PNUser.Find(result.userId);
                recipient.ProcessQVals();

                // Skip offline users
                if (!recipient.LoggedOn)
                    continue;

                UserMsgFolder folder = new UserMsgFolder(recipient);
                folder.LoadEx();

                if (folder.InboxCount == 0)
                {
                    throw new UnexpectedTestResultException("Recipient: " + recipient.UserId.ToString("x") + " did not have any messages in their inbox");
                }

                // Validate enumeration, retrieve the message summaries then retrieve the message details
                UserMessage recvMsg;

                // Find the message directly by ID, in the case when the message ID is not
                // known we will find it by type, sender and context.
                if (0 != result.msgId)
                {
                    recvMsg = folder[result.msgId];
                }
                else
                {
                    UserMessage[] matches = folder.Find(msg.Type, msg.SenderID, msg.Context);
                    ValueCheck.Test("Only know how to deal with a single received message", 1, matches.Length);

                    recvMsg = matches[0];
                }

                // Create a message copy to retrieve the details
                UserMessage detailsMsg = UserMessage.CreateBlank();
                uint hr = detailsMsg.GetDetails(recipient, recvMsg.ID, 0, 0);
                ValueCheck.TestHR("GetDetails for message ID: " + result.msgId, HResult.S_OK, hr);

                //
                // Validate the basic meta-data
                //
                ValueCheck.Test("Summary MsgType", msg.Type, recvMsg.Type);
                ValueCheck.Test("Summary SenderID", msg.SenderID, recvMsg.SenderID);
                ValueCheck.Test("Summary Context", msg.Context, recvMsg.Context);

                //
                // Validate that expiration is obeyed
                //
                ValueCheck.Test(
                    "Summary ExpireMinutes",
                    msg.ExpireMinutes > 0 ? msg.ExpireMinutes : XonPresNoti.GetDefaultExpirationForMsgType(msg.Type),
                    recvMsg.ExpireMinutes
                    );

                //
                // Only validate that sender name is valid for non system messages
                //
                if (0 != msg.SenderID)
                {
                    ValueCheck.Test("Summary SenderName", msg.SenderName, recvMsg.SenderName);
                }

                //
                // Get the message flags in the qflag and validate the details aspect of the flags
                //
                PNUser.MessageInfo msgInfo = recipient.GetMessageInfo(recvMsg.ID);
                ValueCheck.TestNotNull("MessageInfo (QVAL data) for msgID " + recvMsg.ID, msgInfo);

                ValueCheck.Test("QVal Message Type", (byte)recvMsg.Type, (byte)(msgInfo.Data >> 24));


                // Compare the 3rd byte in message qval data with the message flags in the received message
                ValueCheck.IsTrue(
                        (msgInfo.Data & 0x00FF0000) == (msgInfo.Data & ((recvMsg.Flags & XonPresNoti.MSG_FLAGS_TITLE_RESERVED) >> 8)),
                        "Title reserved qval flags test");

                // Compare the title reserved flags directly with the sent message
                ValueCheck.TestBits(
                        "Title reserved sent to recv flags test",
                        msg.Flags & XonPresNoti.MSG_FLAGS_TITLE_RESERVED,
                        recvMsg.Flags & XonPresNoti.MSG_FLAGS_TITLE_RESERVED);

                //
                // Validate the notification flags in the context of the actual message data
                // Only test on messages from non-system users. Friend requests always
                // come from title 0 or the dash.
                //
                if (null != sender.Xbox && msg.Type != XonPresNoti.MSG_TYPE_FRIEND_REQUEST)
                {
                    if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_SAME_TITLE))
                    {
                        ValueCheck.Test("Same title flag test", sender.Xbox.TitleId, recipient.Xbox.TitleId);
                    }
                    else
                    {
                        if (sender.Xbox.TitleId == recipient.Xbox.TitleId)
                        {
                            throw new UnexpectedTestResultException(String.Format("Recipient and sender had matching titlId ({0:x}) but no flag was sent indicating", sender.Xbox.TitleId));
                        }
                    }
                }

                if (null != sender.Xbox && msg.Type != XonPresNoti.MSG_TYPE_FRIEND_REQUEST)
                {
                    if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_SAME_PUBLISHER))
                    {
                        ValueCheck.Test("Same title flag test", sender.Xbox.TitleId & 0xffff0000, recipient.Xbox.TitleId & 0xffff0000);
                    }
                    else
                    {
                        if ((sender.Xbox.TitleId & 0xffff0000) == (recipient.Xbox.TitleId & 0xffff0000))
                        {
                            throw new UnexpectedTestResultException(String.Format("Recipient and sender had matching publisher in titleId ({0:x}) but no flag was sent indicating", sender.Xbox.TitleId));
                        }
                    }
                }

                if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND))
                {
                    ValueCheck.IsTrue(sender.GetBuddyInfo(recipient.UserId) != null, "Friend invite flag test");
                }

                if (0 != (msg.Flags & XonPresNoti.MSG_FLAG_HAS_VOICE))
                {
                    ValueCheck.TestBits("Existence of voice notification bits", XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_VOICE, msgInfo.Data);
                }

                if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_VOICE))
                {
                    MsgPropertyAttachment sentAttachment = msg.Details.GetAttachmentProperty(XonPresNoti.MSG_PROP_VOICE_DATA);
                    MsgPropertyAttachment recvAttachment = detailsMsg.Details.GetAttachmentProperty(XonPresNoti.MSG_PROP_VOICE_DATA);
                    ValueCheck.TestNotNull("Voice attachment", sentAttachment);
                    ValueCheck.TestNotNull("Voice attachment", recvAttachment);

                    ValueCheck.Test("VoiceAttachment.cbAttach", sentAttachment.cbAttach, recvAttachment.cbAttach);
                    ValueCheck.Test("VoiceAttachment.dwFlags", sentAttachment.dwFlags, recvAttachment.dwFlags);
                    ValueCheck.Test("VoiceAttachment.url", sentAttachment.url, recvAttachment.url);
                }

                if (0 != (msg.Flags & XonPresNoti.MSG_FLAG_HAS_TEXT))
                {
                    ValueCheck.TestBits("Existence of text notification bits", XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_TEXT, msgInfo.Data);
                }

                if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_TEXT))
                {
                    string sentText = msg.Details.GetStringProperty(XonPresNoti.MSG_PROP_TEXT);
                    string recvText = detailsMsg.Details.GetStringProperty(XonPresNoti.MSG_PROP_TEXT);

                    // Subject is only filled in for xenon clients when doing the Enum2, however subject is cleared out
                    // for transient messages.
                    if (recipient.Xbox.IsXenonTitle && (0 == (recvMsg.ID & XonPresNoti.MSG_ID_TRANSIENT_MESSAGE)))
                    {
                        // Message subjects are truncated due to UTF-16 conversion on server even though
                        // you might have this UTF-8 encoded text in the properties which you can retrieve
                        // directly. This was done to 'simplify' the prototocol :P
                        // MAX_SUBJECT_SIZE unicode charachers null terminated.
                        ValueCheck.Test("Message subject text", recvText.Substring(0, recvText.Length < XonPresNoti.MAX_SUBJECT_SIZE - 1 ? recvText.Length : (int)(XonPresNoti.MAX_SUBJECT_SIZE - 1)), recvMsg.Subject);
                    }
                    ValueCheck.Test("Text attachment sent to recv", sentText, recvText);
                }

                if (0 != (msgInfo.Data & XonPresNoti.MSG_NOTIFICATION_FLAG_ALT_TITLE))
                {
                    bool foundAltTitle = false;
                    for (uint i = 0; i < 4; ++i)
                    {
                        if (sender.Xbox.TitleId == recipient.Xbox.AltTitles[i])
                        {
                            foundAltTitle = true;
                            break;
                        }
                    }
                    ValueCheck.IsTrue(foundAltTitle, "Message flag alt title test");
                }
                else
                {
                    // Check to make sure that converse is true
                    for (int i = 0; i < 4; ++i)
                    {
                        if (null != sender.Xbox && sender.Xbox.TitleId == recipient.Xbox.AltTitles[i])
                        {
                            throw new UnexpectedTestResultException(
                                    String.Format("Recipient had a matching alt title ID (#{0}: {1:x}) but server did not indicate that in the flags",
                                        i,
                                        recipient.Xbox.AltTitles[i]));
                        }
                    }
                }

                // Do pairwise comparison of every detail property
                VerifyMessageDetails(msg.Details, detailsMsg.Details);
            }
        }

        public static void WaitForMessageDelivery(UserMessage msg)
        {
            PNConditionalWaitState wait = new PNConditionalWaitState(30);
            PNUser sender = PNUser.Find(msg.SenderID);
            ValueCheck.TestNotNull("Sender user object", sender);

            // Create a conditional wait state for each recipient
            foreach (RecipientResult result in msg.Recipients)
            {
                PNUser recipient = PNUser.Find(result.userId);

                // Skip offline users
                if (!recipient.LoggedOn)
                    continue;

                ValueCheck.TestNotNull("Recipient user object: " + result.userId.ToString("x"), recipient);

                // Build the message data that we're going to wait on
                uint msgData = (0x00ffffff & ConvertMsgFlagsToNotificationFlags(msg.Flags)) | (uint)(msg.Type << 24);
                wait.AddRequiredMessageData(msgData, sender, recipient);

                // If the message is a transient message we also need a qflag notification that
                // a transient message was delivered
                if (msg.ID != Message.MANY_RECIPIENTS && 0 != (msg.ID & XonPresNoti.MSG_ID_TRANSIENT_MESSAGE))
                    wait.AddRequiredQFlag(XonPresNoti.QFLAG_MASK_TRANSIENT_MSGS, sender, recipient);
            }

            wait.WaitOnQValConditions();
        }

        public static List<UserMessage> SendManyMessages(PNUser targetUser, bool fTransient, uint cMessages)
        {
            return SendManyMessages(targetUser, fTransient, cMessages, 25);
        }

        public static List<UserMessage> SendManyMessages(PNUser targetUser, bool fTransient, uint cMessages, uint cMessagesPerUser)
        {
            // Transient messages (i.e. Game Invites) can only have one outstanding per sender
            // This means that to send N invites, we need N unique users
            uint cUsers = fTransient ? cMessages : (cMessages / cMessagesPerUser) + 1;

            List<UserMessage> msgList = new List<UserMessage>((int)cMessages);

            Global.RO.Info(
                "Sending {0} {1} messages to \"{2}\" with {3} users",
                cMessages,
                fTransient ? "transient" : "persistent",
                targetUser.Name,
                cUsers
                );

            PNUser[] senders = MsgTestUtils.Fc.CreateXenonUsers(cUsers, true);
            UserMessage msg = null;
            PNConditionalWaitState wait = new PNConditionalWaitState();

            for (uint i = 0; i < cMessages; ++i)
            {
                uint index = i % cUsers;

                if (fTransient)
                {
                    List<UserMessage> inviteList = SendGameInvite(senders[index], new PNUser[] { targetUser }, (ulong)(i + 1), (ulong)i, true);
                    msgList.Add(inviteList[0]);
                }
                else
                {
                    msg = UserMessage.Create(senders[index], XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)i, 0, 0);
                    msg.Send(targetUser);
                    wait.AddRequiredMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, senders[index], targetUser);
                    msgList.Add(msg);
                }
            }

            if (!fTransient)
                wait.WaitOnQValConditions();

            return msgList;
        }

        public static UserMessage SendGameInvite(PNUser sender, PNUser recipient)
        {
            List<UserMessage> msgList = SendGameInvite(
                sender,
                new PNUser[] { recipient },
                RandomEx.GlobalRandGen.NextUlong(),
                RandomEx.GlobalRandGen.NextUlong(),
                true
                );

            return msgList[0];
        }

        public static List<UserMessage> SendGameInvite(PNUser sender, PNUser[] recipients)
        {
            return SendGameInvite(sender, recipients, RandomEx.GlobalRandGen.NextUlong(), RandomEx.GlobalRandGen.NextUlong(), true);
        }

        public static List<UserMessage> SendGameInvite(PNUser sender, PNUser[] recipients, ulong sessionId, ulong context, bool fEnsureArrival)
        {
            MsgDetails msgDetails = MsgDetails.CreateBlank();
            return SendGameInvite(sender, recipients, sessionId, context, fEnsureArrival, 0, msgDetails);
        }

        public static List<UserMessage> SendGameInvite(PNUser sender, PNUser[] recipients, ulong sessionId, ulong context, bool fEnsureArrival, uint msgFlags, MsgDetails msgDetails)
        {
            List<UserMessage> msgList = null;
            List<UserMsgFolder> folderList = null;

            if (fEnsureArrival)
            {
                msgList = new List<UserMessage>();
                folderList = new List<UserMsgFolder>(recipients.Length);

                foreach (PNUser recipient in recipients)
                    folderList.Add(new UserMsgFolder(recipient));
            }

            msgDetails.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);
            sender.Invite2(recipients, sessionId, context, msgFlags, msgDetails);

            if (fEnsureArrival)
            {
                foreach (UserMsgFolder folder in folderList)
                {
                    UserMessage msg = folder.WaitForMsgByContext(XonPresNoti.MSG_TYPE_GAME_INVITE, context, 60);
                    msgList.Add(msg);
                }
            }

            return msgList;
        }

        private static void StressInvite2(PNUser sender, PNUser[] recipients, ulong sessionId, ulong context)
        {
            uint state = sender.State;
            state |= XonPresNoti.P_STATE_MASK_PLAYING;

            state |= XonPresNoti.P_STATE_MASK_JOINABLE;

            GlobalFakeSG.FakeSG.SetUserState(sender.Xbox.XboxId, sender.UserId, sessionId, state, sender.TitleStuff, (ushort)sender.TitleStuff.Length);

            // Send the invite
            MsgDetails msgDetails = MsgDetails.CreateBlank();
            msgDetails.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);

            PMsgInvite2 inviteMsg = new PMsgInvite2(sender, recipients, context, 0, msgDetails);
            inviteMsg.TransactFD();
        }

        public static UserMessage SendGameInviteWithText(PNUser sender, PNUser recipient)
        {

            MsgDetails msgDetails = MsgDetails.CreateBlank();
            msgDetails.AddProperty(XonPresNoti.MSG_PROP_TEXT, RandomEx.GlobalRandGen.GenerateRandomString((int)XonPresNoti.MAX_SUBJECT_SIZE));
            msgDetails.AddProperty(XonPresNoti.MSG_PROP_TEXT_LANGUAGE, (uint)1);

            List<UserMessage> msgList = SendGameInvite(
                sender,
                new PNUser[] { recipient },
                RandomEx.GlobalRandGen.NextUlong(),
                RandomEx.GlobalRandGen.NextUlong(),
                true,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                msgDetails
                );

            return msgList[0];
        }

        public static UserMessage FindMessageByIdAndContext(List<UserMessage> msgList, uint id, ulong context)
        {
            foreach (UserMessage msg in msgList)
            {
                if (msg.ID == id && msg.Context == context)
                    return msg;
            }

            return null;
        }

        public static PNUser[] CreateCleanUsers(int count)
        {
            PNUser[] result = new PNUser[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = CreateCleanUser();
            }
            return result;
        }

        public static PNUser CreateCleanUser()
        {
            PNUser user = Fc.CreateUser(true);

            UserMsgFolder msgFolder = new UserMsgFolder(user);

            if (IsWelcomeMessageEnabled)
            {
                msgFolder.WaitForMsgBySender(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 0, 5);
            }

            msgFolder.Load2();
            msgFolder.DeleteInbox();

            ValueCheck.Test("Message Inbox Count", (ushort)0, msgFolder.Count);

            return user;
        }

        public static void VerifyMessageDetails(MsgDetails detailsExpected, MsgDetails detailsGot)
        {
            for (int i = 0; i < detailsExpected.properties.Length; ++i)
            {
                MsgProperty msgProp = detailsExpected.properties[i];
                string testText = String.Format("Details Property {0}, type {1}", msgProp.tag, msgProp.type);

                switch (msgProp.type)
                {
                    case (XonPresNoti.MSG_PROP_TYPE_ATTACHMENT):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetAttachmentProperty(msgProp.tag).url,
                            detailsGot.GetAttachmentProperty(msgProp.tag).url
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_BINARY):
                        ValueCheck.TestAll(
                            testText,
                            detailsExpected.GetBinaryProperty(msgProp.tag),
                            detailsGot.GetBinaryProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_BOOL):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetBoolProperty(msgProp.tag),
                            detailsGot.GetBoolProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_FILETIME):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetDateTimeProperty(msgProp.tag),
                            detailsGot.GetDateTimeProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_I1):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetByteProperty(msgProp.tag),
                            detailsGot.GetByteProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_I2):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetWordProperty(msgProp.tag),
                            detailsGot.GetWordProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_I4):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetDwordProperty(msgProp.tag),
                            detailsGot.GetDwordProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_I8):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetQwordProperty(msgProp.tag),
                            detailsGot.GetQwordProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_NULL):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.HasNullProperty(msgProp.tag),
                            detailsGot.HasNullProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_STRING):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetStringProperty(msgProp.tag),
                            detailsGot.GetStringProperty(msgProp.tag)
                            );
                        break;
                    case (XonPresNoti.MSG_PROP_TYPE_STRING_ID):
                        ValueCheck.Test(
                            testText,
                            detailsExpected.GetStringIdProperty(msgProp.tag),
                            detailsGot.GetStringIdProperty(msgProp.tag)
                            );
                        break;
                    default:
                        throw new UnexpectedTestResultException("Unknown message property type");
                }
            }
        }

        public static uint ConvertMsgFlagsToNotificationFlags(uint msgFlags)
        {
            uint notiFlags = 0;

            if (0 != (msgFlags & XonPresNoti.MSG_FLAG_HAS_VOICE))
            {
                notiFlags |= XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_VOICE;
            }
            if (0 != (msgFlags & XonPresNoti.MSG_FLAG_HAS_TEXT))
            {
                notiFlags |= XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_TEXT;
            }
            if (0 != (msgFlags & XonPresNoti.MSG_FLAGS_TITLE_RESERVED))
            {
                notiFlags |= ((msgFlags & XonPresNoti.MSG_NOTIFICATION_FLAG_TITLE_RESERVED) >> 8);
            }

            return notiFlags;
        }

        public static void RevokeMessage(PNUser sender, ulong context, byte msgType, RecipientResult[] results)
        {
            RevokeMessage(sender, context, msgType, results, false);
        }

        public static void RevokeMessage(PNUser sender, ulong context, byte msgType, RecipientResult[] results, bool useDatacenterPort)
        {
            QMsgRevokeMsg msgRevoke = new QMsgRevokeMsg(sender, context, msgType, results);
            PNMsg reply;

            if (useDatacenterPort)
                msgRevoke.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;

            msgRevoke.TransactFD(out reply);

            QRevokeMsgReplyMsgData replyData = (QRevokeMsgReplyMsgData)(reply.Data);

            if (HResult.Failed(replyData.hr))
                throw new HResultException(replyData.hr, "Revoke Message Failed");
        }

        public static void WaitForDeletedMessage(PNUser user, uint msgId)
        {
            QValPacket qval = user.WaitForDeletedMessage(msgId);
            user.HandleQValPacket(qval);
        }

        public static void VerifyMessageExists(PNUser user, uint msgId, ulong senderId, byte msgType)
        {
            UserMsgFolder msgFolder = new UserMsgFolder(user);
            msgFolder.Load2();

            ValueCheck.TestNotNull("Message Exists", msgFolder[msgId]);
            ValueCheck.Test("Message Sender ID", senderId, msgFolder[msgId].SenderID);
            ValueCheck.Test("Message Type", msgType, msgFolder[msgId].Type);
        }

        public static void VerifyMessageIsGone(PNUser user, uint msgId)
        {
            UserMsgFolder folder = new UserMsgFolder(user);
            folder.LoadEx();
            ValueCheck.IsFalse(folder.ContainsMessage(msgId), "Folder should not contain msgId " + msgId);
        }

        public static void LogonRandomUsers(PNUser[] userList, uint cUsers)
        {
            if (cUsers > userList.Length)
                throw new ArgumentException(
                    String.Format("cUsers ({0}) must be <= userList.Length ({1})", cUsers, userList.Length));

            uint cNumLoggedIn = 0;

            // Count how many are already logged on
            foreach (PNUser user in userList)
            {
                if (user.LoggedOn)
                    cNumLoggedIn++;
            }

            Global.RO.Info("LogonRandomUsers: {0} already logged in, {1} requested", cNumLoggedIn, cUsers);

            // Short circuit if no work to do
            if (cNumLoggedIn >= cUsers)
                return;

            for (uint i = 0; i < cUsers - cNumLoggedIn; ++i)
            {
                while (true)
                {
                    int randIndex = RandomEx.GlobalRandGen.Next(userList.Length);

                    if (!userList[randIndex].LoggedOn)
                    {
                        Fc.LogonUser(userList[randIndex]);
                        break;
                    }
                }
            }
        }

        public static UserMessage SendRandomMessage(PNUser sender, PNUser recipient, bool fWaitForDelivery, bool fValidateMessage)
        {
            return SendRandomMessage(sender, new PNUser[] { recipient }, fWaitForDelivery, fValidateMessage);
        }

        public static UserMessage SendRandomMessage(PNUser sender, PNUser[] recipients, bool fWaitForDelivery, bool fValidateMessage)
        {
            UserMessage msg = null;

            uint? msgFlags = null;
            MsgDetails details = MsgDetails.CreateBlank();

            byte msgType = MessagingTestConfig.GetRandomMessageType();

            // If it is a game invite, we need to check to make sure they don't already have one outstanding or errors will ensue.
            // We also make sure the config file isn't game invites ONLY or the while loop would be infinite
            //if (msgType == XonPresNoti.MSG_TYPE_GAME_INVITE && sender.HasUnAnsweredInvite() && MessagingTestConfig.GetMessageTypeProbability(XonPresNoti.MSG_TYPE_GAME_INVITE) < 100)
            //{
            //    do
            //    {
            //        Global.RO.Error("new message");
            //        msgType = MessagingTestConfig.GetRandomMessageType();
            //    } while (msgType != XonPresNoti.MSG_TYPE_GAME_INVITE);
            //}

            string msgSubType = MessagingTestConfig.GetRandomMessageSubType(msgType);

            switch (msgType)
            {
                case XonPresNoti.MSG_TYPE_GAME_INVITE:
                    StressInvite2(sender, recipients, sender.UserId, sender.UserId);
                    break;
                case XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE:
                    if (msgSubType == "Photo")
                    {
                        msgFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_PHOTO;
                        details = CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.Photo);
                    }
                    else if (msgSubType == "PhotoAndVoice")
                    {
                        msgFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_VOICE;
                        details = CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.Photo | MessageDetailTypes.XenonVoice);
                    }
                    else if (msgSubType == "Voice")
                    {
                        msgFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE;
                        details = CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.XenonVoice);
                    }

                    msg = CreateMessage(sender, msgType, msgFlags, 0, details);
                    break;
                case XonPresNoti.MSG_TYPE_FRIEND_REQUEST:
                    if (msgSubType == "Voice")
                    {
                        msgFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE;
                        details = CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.XenonVoice);
                    }

                    msg = CreateMessage(sender, msgType, msgFlags, 0, details);
                    break;
                default:
                    msg = CreateMessage(sender, msgType);
                    break;
            }

            if (msgType != XonPresNoti.MSG_TYPE_GAME_INVITE)
            {
                msg.Send(sender, recipients);

                if (fWaitForDelivery)
                {
                    if (fValidateMessage)
                        EnsureDelivery(msg);
                    else
                        WaitForMessageDelivery(msg);
                }
            }

            return msg;
        }
    }
}
