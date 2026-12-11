using System;
using System.IO;
using System.Collections;
using System.Text;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    public class MessagingTestGroup : TestNode
    {
        // Byte ordering allows for debugging swap issues
        public const ulong DEFAULT_CONTEXT = 0xaaaabbbbccccdddd;
        public const ulong DEFAULT_SESSION = 0x1111222233334444;
        public const ulong DEFAULT_COMPID  = 0x5555666677778888;

        // Flags used for specifying revoked user types
        public const uint NeverRejectBuddy      = 1<<0;
        public const uint NeverRevokeMsg        = 1<<1;
        public const uint NeverRevokeMsgEx      = 1<<2;
        public const uint NeverDeleteMsg        = 1<<3;
        public const uint NeverRejectRecruit    = 1<<4;
        public const uint NeverBlock            = 1<<5;
        public const uint NeverBlockAll         = 0x1f;

        protected virtual void OnSetup() {}
        protected virtual void OnTearDown() {}


        [TestGroupSetup]
        public void Setup()
        {
            OnSetup();
        }

        [TestGroupTearDown]
        public void TearDown()
        {
            OnTearDown();
        }

        //
        // Check blocks in as many ways as possible
        //
        protected void EnsureBlocked(PNUser badguy, PNUser blocked)
        {
            EnsureBlocked(badguy, new PNUser[] { blocked });
        }

        protected void EnsureBlocked(PNUser badguy, PNUser []blocked)
        {

            // Check persistent messages
            UserMessage msg = UserMessage.Create(
                    badguy,
                    XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                    0,
                    XonPresNoti.MSG_FLAG_HAS_TEXT,
                    0,
                    MsgTestUtils.CreateDetails(MessageDetailTypes.Text));

            try
            {
                msg.Send(badguy, blocked);
                foreach (RecipientResult result in msg.Recipients)
                {
                    PNUser recipient = GetUserByPuid(blocked, result.userId);

                    // We won't get this result if the user was not online when the message was sent
                    if (recipient.LoggedOn)
                    {
                        ValueCheck.TestHR("Blocked message", HResult.XONLINE_E_MESSAGE_SENDER_BLOCKED, result.hr);
                    }
                }
            }
            catch (HResultException ex)
            {
                ValueCheck.TestHR("Blocked message", HResult.XONLINE_E_MESSAGE_SENDER_BLOCKED, ex.HR);
            }

            // Check transient messages
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            MsgTestUtils.SendGameInvite(badguy, blocked, RandomEx.GlobalRandGen.NextUlong(), context, false);
            Thread.Sleep(10 * 1000);
            foreach (PNUser b in blocked)
            {
                // None of these users should have the game invite
                UserMsgFolder msgFolder = new UserMsgFolder(b);
                msgFolder.Load2();
                UserMessage[] messages = msgFolder.Find(XonPresNoti.MSG_TYPE_GAME_INVITE, badguy.UserId, context);
                ValueCheck.Test(
                    String.Format("Found messages for blocker {0}", b.UserId),
                    (int)0,
                    messages.Length
                    );
            }

            // Check buddy requests
            foreach(PNUser b in blocked)
            {
                badguy.AddBuddy(b);
                QValPacket qval = badguy.WaitForQFlags(XonPresNoti.QFLAG_MASK_LIST_CHANGE);

                try
                {
                    badguy.HandleQValPacket(qval);
                    throw new Exception("Should not reach here.");
                }
                catch (HResultException ex)
                {
                    // Handle the dequeue pump with the bad HR on the list change item
                    if (HResult.XONLINE_E_NOTIFICATION_BLOCKED != ex.HR)
                    {
                        throw ex;
                    }
                    else
                    {
                        Global.RO.Debug("Got expected negative HR from list change: {0:x}", ex.HR);
                    }
                }
            }
        }

        protected PNUser GetUserByPuid(PNUser []list, ulong puid)
        {
            foreach(PNUser user in list)
            {
                if(user.UserId == puid)
                {
                    return user;
                }
            }

            throw new UnexpectedTestResultException(String.Format("User {0:x} not found in PNUser list", puid));
        }

        //------------------------------------------------------------------------------
        // Game invite
        //------------------------------------------------------------------------------
        protected UserMessage SendGameInvite(PNUser u, PNUser dst)
        {
            return SendGameInvite(u, new PNUser[]{dst}, DEFAULT_SESSION, 0, 0, null);
        }

        protected UserMessage SendGameInvite(PNUser u, PNUser dst, ulong sessionId, ulong contextId, uint msgFlags, MsgDetails details)
        {
            return SendGameInvite(u, new PNUser[]{dst}, sessionId, contextId, msgFlags, details);
        }

        protected UserMessage SendGameInvite(PNUser u, PNUser []dst, ulong sessionId, ulong contextId, uint msgFlags, MsgDetails details)
        {
            if(null == details)
            {
                if(u.Xbox.IsXenonTitle)
                {
                    details = MsgTestUtils.CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.XenonVoice);
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_DESCRIPTION, "game invite");
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_HOST_XNADDR, u.UserId);
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_HOST_KEY, contextId);
                }
                else
                {
                    details = MsgTestUtils.CreateDetails(MessageDetailTypes.Text | MessageDetailTypes.XboxVoice);
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);
                }
                msgFlags |= XonPresNoti.MSG_FLAG_HAS_TEXT|XonPresNoti.MSG_FLAG_HAS_VOICE;
            }
            else
            {
                // The session ID is required on the server
                try
                {
                    details.GetQwordProperty(XonPresNoti.MSG_PROP_SESSION_ID);
                }
                catch(InvalidMsgPropertyException)
                {
                    details.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);
                }
            }

            u.Invite2(dst, sessionId, contextId, msgFlags, details);

            // Create a fake message for the MsgTestUtils.EnsureDelivery() call
            UserMessage msg = UserMessage.Create(
                    u,
                    XonPresNoti.MSG_TYPE_GAME_INVITE,
                    contextId,
                    msgFlags,
                    0,
                    details);
            msg.CreateRecipients(dst.Length);
            for(int i = 0; i < dst.Length; ++i)
            {
                msg.Recipients[i].userId = dst[i].UserId;
            }
            MsgTestUtils.EnsureDelivery(msg);

            return msg;
        }

        //------------------------------------------------------------------------------
        // Live messages
        //------------------------------------------------------------------------------
        protected UserMessage SendLiveMessage(PNUser dst, string text)
        {
            return SendLiveMessage(PNUser.Service, new PNUser[]{dst}, 0, 0, text);
        }

        protected UserMessage SendLiveMessage(PNUser []dst, uint msgFlags, ushort expireMin, string text)
        {
            return SendLiveMessage(PNUser.Service, dst, msgFlags, expireMin, text);
        }

        protected UserMessage SendLiveMessage(PNUser u, PNUser []dst, uint msgFlags, ushort expireMin, string text)
        {
            // Add our fake string ID lookup
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT, (uint)0);

            UserMessage msg = UserMessage.Create(
                    u,
                    XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                    0,
                    msgFlags,
                    expireMin,
                    details);
            msg.Send(u, dst, PNRequestMsg.FDPort.Messaging_DC);
            MsgTestUtils.EnsureDelivery(msg);

            return msg;
        }

        //------------------------------------------------------------------------------
        // RevokeEx Helpers
        //------------------------------------------------------------------------------
        protected void RevokeExMatchId(PNUser user, PNUser recipient, uint msgId, bool never)
        {
            RevokeExMatchId(user, new PNUser[] { recipient }, new uint[] { msgId }, never);
        }

        protected void RevokeExMatchId(PNUser user, PNUser[] recipients, uint[] msgIds, bool never)
        {
            uint flags = XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID;
            flags |= never ? XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER : 0;

            RecipientResult[] results = new RecipientResult[recipients.Length];
            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
                results[i].msgId = msgIds[i];
            }

            RevokeEx(user, 0, flags, 0, null, results);
        }

        protected void RevokeExMatchSender(PNUser user, PNUser recipient, byte type, bool never)
        {
            RevokeExMatchSender(user, new PNUser[] { recipient }, type, never);
        }

        protected void RevokeExMatchSender(PNUser user, PNUser[] recipients, byte type, bool never)
        {
            uint flags = XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER|XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE;
            flags |= never ? XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER : 0;

            RecipientResult[] results = new RecipientResult[recipients.Length];
            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
            }

            RevokeEx(user, 0, flags, type, null, results);
        }

        protected void RevokeExMatchContext(PNUser user, PNUser recipient, ulong senderContext, byte type, bool never)
        {
            RevokeExMatchContext(user, new PNUser[] { recipient }, senderContext, type, never);
        }

        protected void RevokeExMatchContext(PNUser user, PNUser[] recipients, ulong senderContext, byte type, bool never)
        {
            uint flags = XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT|XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE;
            flags |= never ? XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER : 0;

            RecipientResult[] results = new RecipientResult[recipients.Length];
            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
            }

            RevokeEx(user, senderContext, flags, type, null, results);
        }

        protected void RevokeExMatchProperty(PNUser user, PNUser recipient, MsgPropertyWrapped prop, byte msgType, bool never)
        {
            RevokeExMatchProperty(user, new PNUser[] { recipient }, prop, msgType, never);
        }

        protected void RevokeExMatchProperty(PNUser user, PNUser[] recipients, MsgPropertyWrapped prop, byte msgType, bool never)
        {
            uint flags = XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP|XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE;
            flags |= never ? XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER : 0;

            RecipientResult[] results = new RecipientResult[recipients.Length];
            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
            }

            RevokeEx(user, 0, flags, msgType, prop, results);
        }

        protected void RevokeExMatchType(PNUser user, PNUser recipient, byte type, bool never)
        {
            RevokeExMatchType(user, new PNUser[] { recipient }, type, never);
        }

        protected void RevokeExMatchType(PNUser user, PNUser[] recipients, byte type, bool never)
        {
            uint flags = XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE;
            flags |= never ? XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER : 0;

            RecipientResult[] results = new RecipientResult[recipients.Length];

            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
            }

            RevokeEx(user, 0, flags, type, null, results);
        }

        protected void RevokeEx(PNUser sender,
                                ulong senderContext,
                                uint revokeFlags,
                                byte msgType,
                                MsgPropertyWrapped property,
                                RecipientResult []recipients)
        {
            QMsgRevokeMsgEx req = new QMsgRevokeMsgEx(  sender,
                                                        senderContext,
                                                        revokeFlags,
                                                        msgType,
                                                        property,
                                                        recipients);

            PNMsg rep;
            req.TransactFD(out rep);
            ValueCheck.Test("Reply Data Type", typeof(QRevokeMsgReplyMsgData).Name, rep.Data.GetType().Name);
            QRevokeMsgReplyMsgData replyData = (QRevokeMsgReplyMsgData)rep.Data;

            if(HResult.Failed(replyData.hr))
            {
                throw new HResultException(replyData.hr, "Revoke message failed");
            }
        }

        //------------------------------------------------------------------------------
        // Delete message helpers
        //------------------------------------------------------------------------------
        protected void DeleteMessage(PNUser u, UserMessage msg)
        {
            DeleteMessage(u, msg, false, false);
        }

        protected void DeleteMessage(PNUser u, UserMessage msg, bool block)
        {
            DeleteMessage(u, msg, block, false);
        }

        protected void DeleteMessage(PNUser u, UserMessage msg, bool block, bool useDatacenterPort)
        {
            msg.Delete(u, block, useDatacenterPort);
            MsgTestUtils.WaitForDeletedMessage(u, msg.ID);
        }

        protected void WaitForDeletedMessage(PNUser sender, RecipientResult[] recipients)
        {
            // Add a condition that each recipient should receive the deleted
            // message qval before we return a success
            if(null != recipients && recipients.Length > 0)
            {
                PNConditionalWaitState waitState = new PNConditionalWaitState();
                foreach(RecipientResult recipient in recipients)
                {
                    PNUser recipientUser = PNUser.Find(recipient.userId);

                    // Ignore missing or offline users or message IDs that are invalid
                    if(null != recipientUser && recipientUser.LoggedOn && (0 == (recipient.msgId & 0xff000000)))
                    {
                        waitState.AddRequiredDeletedMessageId(
                                recipient.msgId,
                                sender,
                                recipientUser);
                    }
                }

                waitState.WaitOnQValConditions();
            }
        }


        //------------------------------------------------------------------------------
        // Custom validation routines
        //------------------------------------------------------------------------------
        protected void ValidateMessages(PNUser []users, uint []msgIds)
        {
            uint count = 0;
            foreach(PNUser u in users)
            {
                UserMsgFolder folder = new UserMsgFolder(u);
                uint msgCount = folder.Load();
                if(msgCount == 0)
                {
                    throw new UnexpectedTestResultException(String.Format("User {0:x} did not have any messages", u.UserId));
                }

                if(null == folder[msgIds[count]])
                {
                    throw new UnexpectedTestResultException(String.Format("User {0:x} did not have message ID: {1:x}",
                            u.UserId, msgIds[count]));
                }

                count++;
            }
        }

        protected void ValidateOfflineMessageReceived(PNUser user, PNUser sender, UserMessage msg)
        {
            uint hr = MsgTestUtils.Fc.LogonUser(user);

            ValueCheck.TestHR("Logon HRESULT with pending message for user: " + user.UserId.ToString("x"), HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED, hr);
            UserMessage firstMsg = GetFirstMessageFrom(user, sender);
            if(msg.ID != Message.MANY_RECIPIENTS)
            {
                ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.ID", msg.ID, firstMsg.ID);
            }
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.Type", msg.Type, firstMsg.Type);
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.Context", msg.Context, firstMsg.Context);
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.TitleId", msg.TitleID, firstMsg.TitleID);
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.Flags", msg.Flags, firstMsg.Flags);
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.SenderName", msg.SenderName, firstMsg.SenderName);
            ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.SentTime", msg.SentTime, firstMsg.SentTime, new TimeSpan(0, 1, 0));

            if(msg.ExpireMinutes > 0)
            {
                ValueCheck.Test("User[" + user.UserId.ToString("x") + "] UserMessage.ExpireMinutes", msg.ExpireMinutes, firstMsg.ExpireMinutes);
            }
            else
            {
                ValueCheck.TestNonZero("User[" + user.UserId.ToString("x") + "] UserMessage.ExpireMinutes", firstMsg.ExpireMinutes);
            }
        }

        //------------------------------------------------------------------------------
        // Message query helpers
        //------------------------------------------------------------------------------
        public UserMessage GetFirstMessageFrom(PNUser user, PNUser sender)
        {
            UserMsgFolder folder = new UserMsgFolder(user);
            folder.LoadEx();
            UserMessage []msgs = folder.FindBySender(0, sender.UserId);
            ValueCheck.TestNonZero("Messages from sender: " + sender.UserId.ToString("x"), msgs.Length);
            return msgs[0];
        }

        public void WaitAndValidateMessage(PNUser user, UserMessage msg)
        {
            QValPacket qval = user.WaitForNewMessageType(msg.Type);
            user.HandleQValPacket(qval);

            UserMsgFolder inbox = new UserMsgFolder(user);
            inbox.LoadEx();

            inbox.ValidateContainsMessage(msg.ID, msg);
        }

        public void ValidateContains(UserTitle[] titles, uint titleId)
        {
            bool found = false;
            StringBuilder strTitleList = new StringBuilder();

            foreach(UserTitle title in titles)
            {
                strTitleList.Append(title.TitleID.ToString("x"));
                strTitleList.Append(" ");
                if(titleId == title.TitleID)
                {
                    found = true;
                    break;
                }
            }
            ValueCheck.IsTrue(found, "Title: '" + titleId.ToString("x") + "' in list: '" + strTitleList.ToString() + "'");
        }
    }
}
