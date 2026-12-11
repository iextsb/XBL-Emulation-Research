using System;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for DeleteMessage
    /// </summary>
    /// Positive cases check for success hr, and that QVal is received.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncDeleteMsg_PositiveCases : MessagingTestGroup
    {
        private void General_Delete_Type_Case(byte msgType)
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.CreateCleanUser();

            UserMessage msg = MsgTestUtils.CreateMessage(sender, msgType);
            msg.Send(recipient);

            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            msgFolder.WaitForMsgByContext(msgType, msg.Context, 60);
            ValueCheck.Test("Message Count", (ushort)1, msgFolder.Count);

            DeleteMessage(recipient, msgFolder.FirstMessage);
            msgFolder.Load2();
            ValueCheck.Test("Message Count After Delete", (ushort)0, msgFolder.Count);
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Delete a personal message")]
        public void P_Delete_Type_Personal()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Delete a party invitation")]
        public void P_Delete_Type_PartyChatInvite()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Delete a quick chat invitation")]
        public void P_Delete_Type_QuickChatInvite()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
        }

        [TestCase, Description("Delete a title custom message")]
        public void P_Delete_Type_TitleCustom()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Delete a video chat invitation")]
        public void P_Delete_Type_VideoChatInvite()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Delete a friend request")]
        public void P_Delete_Type_FriendRequest()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Delete a system message")]
        public void P_Delete_Type_SystemMessage()
        {
            General_Delete_Type_Case(XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
        }

        [TestCase(42308), TestFrequency("Daily"), TestCasePriority(2), Description("Delete a game invitation")]
        public void P_Delete_Type_GameInvite()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.CreateCleanUser();

            MsgTestUtils.SendGameInvite(sender, recipient);
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            msgFolder.Load2();
            ValueCheck.Test("Message Folder Counter", (ushort)1, msgFolder.Count);
            ValueCheck.Test("First Message Type", XonPresNoti.MSG_TYPE_GAME_INVITE, msgFolder.FirstMessage.Type);

            DeleteMessage(recipient, msgFolder.FirstMessage);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Delete a message that has been read")]
        public void P_Delete_Read()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Mark the message as read
            msg.GetDetails(recipient, msg.ID, XonPresNoti.MSG_FLAG_READ, 0);
            ValueCheck.Test(
                "Message Flags",
                XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE | XonPresNoti.MSG_FLAG_READ,
                msg.Flags
                );

            DeleteMessage(recipient, msg);
        }

        [TestCase, Description("Delete a message that has custom title flags set")]
        public void P_Delete_TitleCustomFlags()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.CreateCleanUser();

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Mark the message as read
            msg.GetDetails(recipient, msg.ID, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            ValueCheck.Test(
                "Message Flags",
                XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE | XonPresNoti.MSG_FLAGS_TITLE_RESERVED,
                msg.Flags
                );

            DeleteMessage(recipient, msg);
        }

        [TestCase, Description("Delete a message flagged as non-exportable")]
        public void P_Delete_NonExportable()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(
                sender,
                new PNUser[] { recipient },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE | XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE,
                0,
                null
                );

            ValueCheck.Test(
                "Message Flags",
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE | XonPresNoti.MSG_FLAG_HAS_PHOTO | XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE,
                msg.Flags
                );

            DeleteMessage(recipient, msg);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Delete a message and block the sender")]
        public void P_Delete_Block()
        {
            // Create the users
            PNUser user1 = MsgTestUtils.Fc.CreateUser(true);
            PNUser user2 = MsgTestUtils.CreateCleanUser();

            // Send Message
            UserMessage msg = MsgTestUtils.CreateAndSendMessage(user1, user2, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Delete and block
            DeleteMessage(user2, msg, true);
            EnsureBlocked(user1, user2);
        }

        [TestCase, Description("Delete a game invitation and block the sender")]
        public void P_Delete_Block_Transient()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.CreateCleanUser();

            MsgTestUtils.SendGameInvite(sender, recipient);
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            msgFolder.Load2();
            ValueCheck.Test("Message Folder Counter", (ushort)1, msgFolder.Count);
            ValueCheck.Test("First Message Type", XonPresNoti.MSG_TYPE_GAME_INVITE, msgFolder.FirstMessage.Type);

            DeleteMessage(recipient, msgFolder.FirstMessage, true);
            EnsureBlocked(sender, recipient);
        }

        [TestCase, Description("Block Sender, Unblock them, Block again")]
        public void P_Delete_BlockUnblockBlock()
        {
            // Create the users
            PNUser user1 = MsgTestUtils.Fc.CreateUser(true);
            PNUser user2 = MsgTestUtils.CreateCleanUser();

            // Send Message
            UserMessage msg = MsgTestUtils.CreateAndSendMessage(user1, user2, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Delete and block
            DeleteMessage(user2, msg, true);
            EnsureBlocked(user1, user2);

            // Unblock by sending a message back to user 1
            MsgTestUtils.CreateAndSendMessage(user2, user1, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Ensure we're unblocked
            UserMessage msgUnblockVerify = MsgTestUtils.CreateAndSendMessage(user1, user2, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Block again
            DeleteMessage(user2, msgUnblockVerify, true);
            EnsureBlocked(user1, user2);
        }

        [TestCase(36434), Description("Block Sender who's PUID is 0" ), Ignore("Blocking PUID 0 causes an assert in xpserver")]
        public void P_Block_BlockSender_PuidZero()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = SendLiveMessage(user, "P_Block_BlockSender_PuidZero");

            // Have User 2 wait for message
            UserMsgFolder inbox = new UserMsgFolder( user.UserId );
            UserMessage inMsg =  inbox.WaitForMsg( XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 0, 0xcccccccc, 10 );

            // Have 2 delete message and block sender
            inMsg.Delete( user, true );

            // Make sure message is gone
            inbox.Load();
            ValueCheck.Test( "Messsage Count", (ushort)0, inbox.Count );

            // Make sure 1 can't send to 2 anymore
            try
            {
                msg = SendLiveMessage(user, "P_Block_BlockSender_PuidZero 2");
            }
            catch( HResultException ex)
            {
                ValueCheck.TestHR("Blocked send HR", HResult.XONLINE_E_MESSAGE_SENDER_BLOCKED, ex.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Block Sender that already blocked user")]
        public void P_Delete_BlockSender_Twice()
        {
            // Create the users
            PNUser user1 = MsgTestUtils.Fc.CreateUser(true);
            PNUser user2 = MsgTestUtils.CreateCleanUser();

            // Send two messages from user1 -> user2
            UserMessage msg1 = MsgTestUtils.CreateAndSendMessage(user1, user2, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            UserMessage msg2 = MsgTestUtils.CreateAndSendMessage(user1, user2, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Delete both messages, blocking user1 in both calls
            DeleteMessage(user2, msg1, true);
            DeleteMessage(user2, msg2, true);

            // Make sure messages are gone
            UserMsgFolder msgFolder = new UserMsgFolder(user2);
            msgFolder.Load2();
            ValueCheck.Test("Messsage Count", (ushort)0, msgFolder.Count);

            // Make sure 1 can't send to 2 anymore
            EnsureBlocked(user1, user2);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Datacenter Port")]
        public void P_Delete_DCPort()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(
                sender,
                new PNUser[] { recipient },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM
                );
            DeleteMessage(recipient, msg, false, true);
        }

        [TestCase, Description("Flagged Non Exportable, Datacenter Port")]
        public void P_Delete_Flagged_NonExportable_DCPort()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(
                sender,
                new PNUser[] { recipient },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
                0,
                MsgDetails.CreateBlank()
                );
            DeleteMessage(recipient, msg, false, true);
        }

        [TestCase, Description("User Not Logged On")]
        public void P_Delete_User_NotAlive()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            MsgTestUtils.Fc.LogoffUser(recipient);

            msg.Delete(recipient);
        }
    }

    [TestGroup]
    public class FuncDeleteMsg_NegativeCases : MessagingTestGroup
    {
        [TestCase, Description("User Doesn't Exist")]
        public void N_Delete_User_DoesNotExist()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            recipient.UserId += 0x1000000;

            QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(recipient, msg.ID, 0);
            PNMsg reply;
            qMsgDeleteMsg.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.E_NO_SUCH_USER, replyData.HR);
        }

        [TestCase, Description("User PUID zero")]
        public void N_Delete_Zero_Puid()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            recipient.UserId = 0;

            // Delete for PUID zero
            QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(recipient, msg.ID, 0);
            PNMsg reply;
            qMsgDeleteMsg.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.E_INVALIDARG, replyData.HR);
        }

        [TestCase, Description("Message ID zero")]
        public void N_Delete_Zero_MessageId()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(true);

            // Try to delete message ID zero
            QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(user, 0, 0);
            PNMsg reply;
            qMsgDeleteMsg.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        [TestCase, Description("Message ID invalid")]
        public void N_Delete_Invalid_MessageId()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Increment the valid message ID to something invalid
            QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(recipient, msg.ID + 1000, 0);
            PNMsg reply;
            qMsgDeleteMsg.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        [TestCase, Description("Same message twice")]
        public void N_Delete_Twice()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            DeleteMessage(recipient, msg);

            // Delete a second time
            QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(recipient, msg.ID, 0);
            PNMsg reply;
            qMsgDeleteMsg.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        [TestCase, Description("Set invalid flags")]
        public void N_Delete_Set_Invalid_Flags()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, recipient, XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Set each bit of a DWORD (32 bits)
            for (int i = 1; i < 32; ++i)
            {
                uint setFlag = (uint)(1 << i);

                // Don't test valid flags
                if (setFlag == XonPresNoti.DELETE_MESSAGE_FLAG_BLOCK_SENDER)
                    continue;

                Global.RO.Info("Setting flag {0:X08}", setFlag);

                QMsgDeleteMsg qMsgDeleteMsg = new QMsgDeleteMsg(recipient, msg.ID, setFlag);
                PNMsg reply;
                qMsgDeleteMsg.TransactFD( out reply);

                ValueCheck.Test("Reply Data Type", typeof(QDeleteMsgReplyMsgData).Name, reply.Data.GetType().Name);
                QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(reply.Data);
                ValueCheck.TestHR("Reply HR", HResult.E_INVALIDARG, replyData.HR);
            }
        }
    }
}
