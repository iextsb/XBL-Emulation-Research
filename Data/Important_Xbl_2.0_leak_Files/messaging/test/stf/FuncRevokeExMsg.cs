using System;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for RevokeMessageEx
    /// </summary>
    [TestGroup]
    public class FuncRevokeExMsg_PositiveCases : MessagingTestGroup
    {
        static Report ro = new Report(typeof(FuncRevokeExMsg_PositiveCases).Name);

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Revoke a persistent message by ID")]
        public void P_RevokeEx_ByMsgId()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchId(a, b, msg.Recipients[0].msgId, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Revoke a transient message by ID")]
        public void P_RevokeEx_ByMsgId_Transient()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchId(a, b, msg.ID, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        [TestCase, Description("Revoke a message from multiple users")]
        public void P_RevokeEx_ByMsgId_MultipleAll()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            RevokeExMatchId(
                a,
                new PNUser[] { b, c },
                new uint[] { msg.Recipients[0].msgId, msg.Recipients[1].msgId },
                false
                );

            // Verify that the message is deleted for both users
            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);
        }

        [TestCase, Description("Revoke a message from a single user of a group")]
        public void P_RevokeEx_ByMsgId_MultipleSome()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            RevokeExMatchId(a, c, msg.Recipients[1].msgId, false);

            // Verify that message is gone for C
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);

            // Verify that the message still exists for B
            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a persistent message by sender PUID")]
        public void P_RevokeEx_BySender()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchSender(a, b, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Revoke a transient message by sender PUID")]
        public void P_RevokeEx_BySender_Transient()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchSender(a, b, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        [TestCase, Description("Revoke a message by sender PUID from multiple users")]
        public void P_RevokeEx_BySender_MultipleAll()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchSender(a, new PNUser[] { b, c }, msg.Type, false);

            // Verify that the message is deleted for both users
            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);
        }

        [TestCase, Description("Revoke a message by sender PUID from a subset of a user group")]
        public void P_RevokeEx_BySender_MultipleSome()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchSender(a, c, msg.Type, false);

            // Verify that message is gone for C
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);

            // Verify that the message still exists for B
            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase(58256), Description("Triage needed: blocks seem to only work for transient messages")]
        public void P_RevokeEx_BySender_Block()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchSender(a, b, msg.Type, true);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);

            EnsureBlocked(a, b);

            // Unblock user A by sending a message to him
            MsgTestUtils.CreateAndSendMessage(b, a, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Verify that user A is unblocked
            MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a transient message by sender PUID and block them")]
        public void P_RevokeEx_BySender_Block_Transient()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchSender(a, b, msg.Type, true);

            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);

            EnsureBlocked(a, b);

            // Unblock user A by sending a message to him
            MsgTestUtils.CreateAndSendMessage(b, a, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Verify that user A is unblocked
            MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a persistent message by context")]
        public void P_RevokeEx_ByContext()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchContext(a, b, msg.Context, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Revoke a transient message by context")]
        public void P_RevokeEx_ByContext_Transient()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchContext(a, b, msg.Context, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        [TestCase, Description("Revoke a message by context from multiple users")]
        public void P_RevokeEx_ByContext_MultipleAll()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchContext(a, new PNUser[] { b, c }, msg.Context, msg.Type, false);

            // Verify that the message is deleted for both users
            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);
        }

        [TestCase, Description("Revoke a message by context from a subset of users")]
        public void P_RevokeEx_ByContext_MultipleSome()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchContext(a, c, msg.Context, msg.Type, false);

            // Verify that message is gone for C
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);

            // Verify that the message still exists for B
            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a persistent message by type")]
        public void P_RevokeEx_ByType()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchType(a, b, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Revoke a transient message by type")]
        public void P_RevokeEx_ByType_Transient()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchType(a, b, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            MsgTestUtils.VerifyMessageIsGone(b, msg.ID);
        }

        [TestCase, Description("Revoke a message by type from multiple users")]
        public void P_RevokeEx_ByType_MultipleAll()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchType(a, new PNUser[] { b, c }, msg.Type, false);

            // Verify that the message is deleted for both users
            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);
        }

        [TestCase, Description("Revoke a message by type from a subset of users")]
        public void P_RevokeEx_ByType_MultipleSome()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            RevokeExMatchType(a, c, msg.Type, false);

            // Verify that message is gone for C
            MsgTestUtils.WaitForDeletedMessage(c, msg.Recipients[1].msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msg.Recipients[1].msgId);

            // Verify that the message still exists for B
            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        protected void DoPropRevoke(MsgPropertyWrapped prop)
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(prop);

            ro.Debug("Doing standard one property revoke for user {0:x} -> user: {1:x}, property tag: {2:x}",
                    a.UserId,
                    b.UserId,
                    prop.tag);

            SendGameInvite(a, b, DEFAULT_SESSION, 0, 0, details);
            uint msgId = GetFirstMessageFrom(b, a).ID;
            RevokeExMatchProperty(a, b, prop, XonPresNoti.MSG_TYPE_GAME_INVITE, false);

            MsgTestUtils.WaitForDeletedMessage(b, msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msgId);
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_NULL()
        {
            DoPropRevoke(MsgProperty.NULLProperty());
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I1()
        {
            DoPropRevoke(MsgProperty.I1Property(0x12));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I1_Zero()
        {
            DoPropRevoke(MsgProperty.I1Property(0));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I1_Max()
        {
            DoPropRevoke(MsgProperty.I1Property(byte.MaxValue));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I2()
        {
            DoPropRevoke(MsgProperty.I2Property(0x1234));
        }

        [TestCase(58228), Description("All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I2_Zero()
        {
            DoPropRevoke(MsgProperty.I2Property(0));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_I2_Max()
        {
            DoPropRevoke(MsgProperty.I2Property(ushort.MaxValue));
        }

        [TestCase, Description("Revoke a message by an integer property")]
        public void P_RevokeEx_ByProp_I4()
        {
            DoPropRevoke(MsgProperty.I4Property(0x12345678));
        }

        [TestCase, Description("Revoke a message by an integer property, value 0")]
        public void P_RevokeEx_ByProp_I4_Zero()
        {
            DoPropRevoke(MsgProperty.I4Property(0));
        }

        [TestCase, Description("Revoke a message by an integer property, value max")]
        public void P_RevokeEx_ByProp_I4_Max()
        {
            DoPropRevoke(MsgProperty.I4Property(uint.MaxValue));
        }

        [TestCase, Description("Revoke a message by an int64 property")]
        public void P_RevokeEx_ByProp_I8()
        {
            DoPropRevoke(MsgProperty.I8Property(DEFAULT_CONTEXT));
        }

        [TestCase, Description("Revoke a message by an int64 property, value 0")]
        public void P_RevokeEx_ByProp_I8_Zero()
        {
            DoPropRevoke(MsgProperty.I8Property(0));
        }

        [TestCase, Description("Revoke a message by an int64 property, value max")]
        public void P_RevokeEx_ByProp_I8_Max()
        {
            DoPropRevoke(MsgProperty.I8Property(ulong.MaxValue));
        }

        [TestCase, Description("Revoke a message by string property")]
        public void P_RevokeEx_ByProp_String()
        {
            DoPropRevoke(MsgProperty.StringProperty(RandomEx.GlobalRandGen.GenerateRandomString(64)));
        }

        [TestCase, Description("Revoke a message by string property, empty")]
        public void P_RevokeEx_ByProp_String_Zero()
        {
            DoPropRevoke(MsgProperty.StringProperty(""));
        }

        [TestCase, Description("Revoke a message by filetime property, value now")]
        public void P_RevokeEx_ByProp_FileTime_Now()
        {
            DoPropRevoke(MsgProperty.FileTimeProperty(DateTime.Now));
        }

        [TestCase, Description("Revoke a message by filetime property, value future")]
        public void P_RevokeEx_ByProp_FileTime_Future()
        {
            DoPropRevoke(MsgProperty.FileTimeProperty(DateTime.Now.AddMinutes(10000)));
        }

        [TestCase, Description("Revoke a message by a binary property")]
        public void P_RevokeEx_ByProp_Binary()
        {
            DoPropRevoke(MsgProperty.BinaryProperty(RandomEx.GlobalRandGen.GenerateRandomBlob(256)));
        }

        [TestCase, Description("Revoke a message by a binary property, size 0")]
        public void P_RevokeEx_ByProp_Binary_ZeroSize()
        {
            DoPropRevoke(MsgProperty.BinaryProperty(new byte[0]));
        }

        [TestCase, Description("Revoke a message by an attachment property")]
        public void P_RevokeEx_ByProp_Attachment()
        {
            DoPropRevoke(MsgProperty.AttachmentProperty(1024, 0, "http://MessagingTest/P_RevokeEx_ByProp_Attachment/"));
        }

        [TestCase, Description("Revoke a message by an attachment property, size 0")]
        public void P_RevokeEx_ByProp_Attachment_ZeroSize()
        {
            DoPropRevoke(MsgProperty.AttachmentProperty(0, 0, ""));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_Bool_True()
        {
            DoPropRevoke(MsgProperty.BoolProperty(true));
        }

        [TestCase(58228), Description("Test Bug: All tests that deal with property < sizeof(I4) are broken as the property value is never sent on the wire.")]
        public void P_RevokeEx_ByProp_Bool_False()
        {
            DoPropRevoke(MsgProperty.BoolProperty(false));
        }

        [TestCase, Description("Revoke a message by a string ID property")]
        public void P_RevokeEx_ByProp_StringId()
        {
            DoPropRevoke(MsgProperty.StringIdProperty(1024));
        }

        [TestCase, Description("Revoke a message by a string ID property, value 0")]
        public void P_RevokeEx_ByProp_StringId_Zero()
        {
            DoPropRevoke(MsgProperty.StringIdProperty(0));
        }

        [TestCase, Description("Revoke a message by a string ID property, value max")]
        public void P_RevokeEx_ByProp_StringId_Max()
        {
            DoPropRevoke(MsgProperty.StringIdProperty(UInt32.MaxValue));
        }

        [TestCase, Description("Revoke a message by property from multiple users")]
        public void P_RevokeEx_ByProp_MultipleAll()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            MsgPropertyWrapped prop = MsgProperty.I8Property(RandomEx.GlobalRandGen.NextUlong());

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(prop);

            SendGameInvite(a, new PNUser[] { b, c }, DEFAULT_SESSION, 0, 0, details);
            uint msgIdB = GetFirstMessageFrom(b, a).ID;
            uint msgIdC = GetFirstMessageFrom(c, a).ID;
            RevokeExMatchProperty(a, new PNUser[] { b, c }, prop, XonPresNoti.MSG_TYPE_GAME_INVITE, false);

            MsgTestUtils.WaitForDeletedMessage(b, msgIdB);
            MsgTestUtils.WaitForDeletedMessage(c, msgIdC);
            MsgTestUtils.VerifyMessageIsGone(b, msgIdB);
            MsgTestUtils.VerifyMessageIsGone(c, msgIdC);
        }

        [TestCase, Description("Revoke a message by property from a subset of users")]
        public void P_RevokeEx_ByProp_MultipleSome()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            MsgPropertyWrapped prop = MsgProperty.I8Property(RandomEx.GlobalRandGen.NextUlong());

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(prop);

            SendGameInvite(a, new PNUser[] { b, c }, DEFAULT_SESSION, 0, 0, details);
            uint msgId = GetFirstMessageFrom(c, a).ID;
            RevokeExMatchProperty(a, c, prop, XonPresNoti.MSG_TYPE_GAME_INVITE, false);

            MsgTestUtils.WaitForDeletedMessage(c, msgId);
            MsgTestUtils.VerifyMessageIsGone(c, msgId);

            // Verify that the message still exists for B
            GetFirstMessageFrom(b, a);
        }

        private void General_RevokeEx_TypeBySender(byte msgType)
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, msgType);

            RevokeExMatchSender(a, b, msg.Type, false);

            MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            MsgTestUtils.VerifyMessageIsGone(b, msg.Recipients[0].msgId);
        }

        [TestCase, Description("Revoke a friend request by sender")]
        public void P_RevokeEx_TypeFriendRequest()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
        }

        [TestCase, Description("Revoke a system message by sender")]
        public void P_RevokeEx_TypeLiveMessage()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
        }

        [TestCase, Description("Revoke a party invitation by sender")]
        public void P_RevokeEx_TypePartyChatInvite()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
        }

        [TestCase, Description("Revoke a personal message by sender")]
        public void P_RevokeEx_TypePersonal()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, Description("Revoke a quick chat invitation by sender")]
        public void P_RevokeEx_TypeQuickChatInvite()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
        }

        [TestCase, Description("Revoke a video chat invitation by sender")]
        public void P_RevokeEx_TypeVideoChatInvite()
        {
            General_RevokeEx_TypeBySender(XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
        }
    }

    [TestGroup]
    public class FuncRevokeExMsg_NegativeCases : MessagingTestGroup
    {
        [TestCase, Description("Revoke a message and block the sender for multiple recipients")]
        public void N_BlockSender_MultipleRecipients()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchSender(a, new PNUser[] { b, c }, msg.Type, true);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                RecipientResult resultB = new RecipientResult();
                resultB.userId = b.UserId;

                RecipientResult resultC = new RecipientResult();
                resultC.userId = c.UserId;

                WaitForDeletedMessage(a, new RecipientResult[] { resultB, resultC });
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b, c }, new uint[] { msg.Recipients[0].msgId, msg.Recipients[1].msgId });

            // Ensure neither user is blocked
            MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a message and block the sender for null recipients")]
        public void N_BlockSender_NullRecipients()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchSender(a, new PNUser[] {}, msg.Type, true);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        [TestCase, Description("Revoke a message and block the sender without setting the sender flag in the request")]
        public void N_BlockSender_NoSenderFlag()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.CreateCleanUser();

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchContext(a, b, msg.Context, msg.Type, true);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });

            // Ensure user is not blocked
            MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a message and block the sender for a sender PUID that doesn't exist")]
        public void N_BlockSender_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            ulong userid = a.UserId;
            a.UserId += 0x1000;
            RevokeExMatchSender(a, b, msg.Type, true);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });

            // A should still be able to send
            a.UserId -= 0x1000;
            MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a message by sender without specifying the type and message ID")]
        public void N_BlockSender_MissingTypeAndId()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.CreateCleanUser();

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeEx(
                    a,
                    msg.Context,
                    XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER | XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER,
                    msg.Type,
                    null,
                    new RecipientResult[] { result }
                    );
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });

            // Ensure User A is unblocked
            MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Revoke a message and block the sender for a sender PUID that doesn't exist")]
        public void N_BySender_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            a.UserId += 0x1000;
            RevokeExMatchSender(a, b, msg.Type, false);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message with message ID 0")]
        public void N_ByID_SingleZero()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            try
            {
                RevokeExMatchId(a, b, 0, false);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        [TestCase, Description("Revoke multiple messages with one having message ID 0")]
        public void N_ByID_OneZeroInMiddle()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            PNUser c = MsgTestUtils.Fc.CreateUser(true);
            PNUser d = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b, c, d }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchId(
                    a,
                   new PNUser[] { b, c, d },
                   new uint[] { msg.Recipients[0].msgId, 0, msg.Recipients[2].msgId },
                   false
                   );
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                RecipientResult resultB = new RecipientResult();
                resultB.userId = b.UserId;

                RecipientResult resultD = new RecipientResult();
                resultD.userId = d.UserId;

                WaitForDeletedMessage(a, new RecipientResult[] { resultB, resultD });
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b, d }, new uint[] { msg.Recipients[0].msgId, msg.Recipients[2].msgId });
        }

        [TestCase, Description("Revoke a message with a message ID that doesn't exist")]
        public void N_ByID_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            RevokeExMatchId(a, b, msg.Recipients[0].msgId + 0x20, false);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message with the revoker user ID being 0")]
        public void N_BySender_UserZero()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                a.UserId = 0;
                RevokeExMatchSender(a, b, msg.Type, false);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message with a context value of 0")]
        public void N_ByContext_Zero()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchContext(a, b, 0, msg.Type, false);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message by context without specifying the type and message ID")]
        public void N_ByContext_MissingTypeAndId()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeEx(a, msg.Context, XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT, msg.Type, null, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message by a context value that doesn't exist")]
        public void N_ByContext_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            RevokeExMatchContext(a, b, msg.Context + 1, msg.Type, false);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message by a property without specifying the type")]
        public void N_ByProp_WithoutType()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            MsgPropertyWrapped prop = MsgProperty.I4Property(0x1234);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(prop);

            SendGameInvite(a, b, DEFAULT_SESSION, 0, 0, details);
            uint msgId = GetFirstMessageFrom(b, a).ID;

            try
            {
                RevokeEx(
                    a,
                    0,
                    XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP,
                    XonPresNoti.MSG_TYPE_GAME_INVITE,
                    prop,
                    new RecipientResult[] { result }
                    );
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msgId });
        }

        [TestCase, Description("Revoke a persistent message by property")]
        public void N_ByProp_Persistent()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            MsgPropertyWrapped prop = MsgProperty.I4Property(0x1234);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(prop);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, new PNUser[] { b }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);

            try
            {
                RevokeExMatchProperty(a, b, prop, msg.Type, false);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase(58228)]
        public void N_ByProp_ZeroTag()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            MsgPropertyWrapped prop = new MsgPropertyWrapped(16);
            prop.tag = 0;

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            try
            {
                RevokeExMatchProperty(a, b, prop, msg.Type, false);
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

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.ID });
        }

        [TestCase, Description("Revoke a message by a property value that doesn't exist")]
        public void N_ByProp_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);
            MsgPropertyWrapped prop = MsgProperty.I4Property(0x8723);

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);
            RevokeExMatchProperty(a, b, prop, msg.Type, false);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.ID });
        }

        [TestCase, Description("Revoke a message with type 0")]
        public void N_ByType_ZeroType()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeExMatchType(a, b, 0, false);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message with a type that doesn't exist")]
        public void N_ByType_DoesNotExist()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            RevokeExMatchType(a, b, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, false);

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase, Description("Revoke a message by sender without specifying the type and message ID")]
        public void N_BySender_MissingTypeAndId()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(a, b, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            try
            {
                RevokeEx(a, msg.Context, XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER, msg.Type, null, new RecipientResult[] { result });
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.Recipients[0].msgId);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }

            ValidateMessages(new PNUser[] { b }, new uint[] { msg.Recipients[0].msgId });
        }

        [TestCase(58228)]
        public void N_ReservedFlags()
        {
            PNUser a = MsgTestUtils.Fc.CreateUser(true);
            PNUser b = MsgTestUtils.Fc.CreateUser(true);

            RecipientResult result = new RecipientResult();
            result.userId = b.UserId;

            UserMessage msg = MsgTestUtils.SendGameInvite(a, b);

            // Try to revoke the message with every flag that isn't a known value
            for (int i = 1; i < 32; ++i)
            {
                uint flags = (uint)(1 << i);

                // Skip valid flags
                switch (flags)
                {
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_BLOCK_SENDER:
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_CONTEXT:
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_ID:
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_PROP:
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_SENDER:
                    case XonPresNoti.XMSG_REVOKE_MESSAGE_EX_FLAG_USE_TYPE:
                        continue;
                    default:
                        break;
                }

                Global.RO.Info("Revoking with invalid flag {0:X08}", flags);

                try
                {
                    RevokeEx(a, msg.Context, flags, msg.Type, null, new RecipientResult[] { result });
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }

                // Ensure message hasn't been revoked
                ValidateMessages(new PNUser[] { b }, new uint[] { msg.ID });
            }

            try
            {
                MsgTestUtils.WaitForDeletedMessage(b, msg.ID);
            }
            catch (ServerTestFramework.TimeOutException)
            {
                // Expected
            }
        }
    }
}
