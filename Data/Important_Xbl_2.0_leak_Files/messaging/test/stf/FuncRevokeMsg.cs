using System;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for Revoke Message
    /// </summary>
    /// Positive cases check for success hr, and that recipients get the QVAL and message is removed
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncRevokeMsg : TestNode
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Revoke a transient message")]
        public void Recipients_One()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revoke a transient message with the maximum number of recipients")]
        public void Recipients_Max()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] recipients = MsgTestUtils.Fc.CreateXenonUsers(XonPresNoti.MAX_MESSAGE_RECIPIENTS, true);

            List<UserMessage> msgList = MsgTestUtils.SendGameInvite(a, recipients);

            RecipientResult[] results = new RecipientResult[XonPresNoti.MAX_MESSAGE_RECIPIENTS];
            for (int i = 0; i < results.Length; ++i)
            {
                results[i] = new RecipientResult();
                results[i].userId = recipients[i].UserId;
                results[i].msgId = msgList[i].ID;
            }

            MsgTestUtils.RevokeMessage(a, msgList[0].Context, msgList[0].Type, results);

            for (int i = 0; i < recipients.Length; ++i)
            {
                MsgTestUtils.WaitForDeletedMessage(recipients[i], msgList[i].ID);
                MsgTestUtils.VerifyMessageIsGone(recipients[i], msgList[i].ID);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revoke from one of many recipients")]
        public void Recipients_Subset()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] recipients = MsgTestUtils.Fc.CreateXenonUsers(3, true);

            List<UserMessage> msgList = MsgTestUtils.SendGameInvite(a, recipients);

            RecipientResult result = new RecipientResult();
            result.userId = recipients[1].UserId;
            result.msgId = msgList[1].ID;

            MsgTestUtils.RevokeMessage(a, msgList[0].Context, msgList[0].Type, new RecipientResult[] { result });

            MsgTestUtils.WaitForDeletedMessage(recipients[1], msgList[1].ID);
            MsgTestUtils.VerifyMessageIsGone(recipients[1], msgList[1].ID);

            try
            {
                // We expect to not receive a delete notification for this one user, but
                // we can assume that this wait is long enough for the second user as well
                // for the message existence check below
                MsgTestUtils.WaitForDeletedMessage(recipients[0], msgList[0].ID);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            MsgTestUtils.VerifyMessageExists(recipients[0], msgList[0].ID, a.UserId, msgList[0].Type);
            MsgTestUtils.VerifyMessageExists(recipients[2], msgList[2].ID, a.UserId, msgList[2].Type);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Context should be ignored")]
        public void ContextIsIgnored()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context + 0x100, msg.Type, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message type should be ignored")]
        public void TypeIsIgnored()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message type should be ignored")]
        public void SenderIsIgnored()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            a.UserId += 0x1000;

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        [TestCase, Description("Revoke persistent messages")]
        [CompoundCase("FriendRequest", XonPresNoti.MSG_TYPE_FRIEND_REQUEST)]
        [CompoundCase("LiveMessage", XonPresNoti.MSG_TYPE_LIVE_MESSAGE)]
        [CompoundCase("PartyChatInvite", XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE)]
        [CompoundCase("PersonalMessage", XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE)]
        [CompoundCase("QuickChatInvite", XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE)]
        [CompoundCase("TitleCustom", XonPresNoti.MSG_TYPE_TITLE_CUSTOM)]
        [CompoundCase("VideoChatInvite", XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE)]
        public void PersistentMessage(TestNode self)
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            byte msgType = (byte)self.MyValues[0];

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, msgType);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message ID Zero")]
        public void MessageIdZero()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = 0;

            try
            {
                MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            MsgTestUtils.VerifyMessageExists(b, msg.ID, a.UserId, msg.Type);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User ID Zero"), Ignore("Causes assert in the Presence INH")]
        public void UserIdZero()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = 0;
            result.msgId = msg.ID;

            try
            {
                MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User ID Does Not Exist")]
        public void UserIdDoesNotExist()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId + 0x1000;
            result.msgId = msg.ID;

            try
            {
                MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User ID Invalid")]
        public void UserIdInvalid()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = ulong.MaxValue;
            result.msgId = msg.ID;

            try
            {
                MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revokes a message as PUID 0 via the public port")]
        public void SenderPuidZero()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            a.UserId = 0;

            try
            {
                MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
                throw new UnexpectedTestResultException("Revoke should not have succeeded");
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revokes a message as PUID 0 via the internal port")]
        public void SenderPuidZero_DC()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            a.UserId = 0;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result }, true);
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Sender Not Logged On")]
        public void SenderNotLoggedOn()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.Fc.LogoffUser(a);
            //TODO: Find the replacement of the following line.
            //PNServers.SetCacheState(a, CacheState.NotInMemory);

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revoke via the datacenter port")]
        public void DatacenterPort()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result }, true);
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revoke a message flagged as non-exportable")]
        public void FlaggedNonExportable()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateMessage(a, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            msg.Flags |= XonPresNoti.MSG_FLAG_NON_EXPORTABLE;
            msg.Send(b);
            MsgTestUtils.WaitForMessageDelivery(msg);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result });
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Revoke a message flagged as non-exportable via the datacenter port")]
        public void FlaggedNonExportableDCPort()
        {

            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateMessage(a, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            msg.Flags |= XonPresNoti.MSG_FLAG_NON_EXPORTABLE;
            msg.Send(b);
            MsgTestUtils.WaitForMessageDelivery(msg);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;
            result.msgId = msg.ID;

            MsgTestUtils.RevokeMessage(a, msg.Context, msg.Type, new RecipientResult[] { result }, true);
            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }
    }
}
