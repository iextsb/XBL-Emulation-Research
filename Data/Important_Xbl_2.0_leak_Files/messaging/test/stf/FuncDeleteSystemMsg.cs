using System;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace MessagingTest
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Functional Tests for DeleteSystemMessage
    /// </summary>
    /// Positive cases check for success hr. Because this message is used to validate the
    ///   exhaustive set of Send cases this list is short.  Summary contents will be checked
    ///   against expected.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncDeleteSystemMsg : TestNode
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Delete a system message" )]
        public void Normal()
        {
            SystemMsgFolder folder = new SystemMsgFolder( MsgTestUtils.DefaultSystemTitleID );
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test( "Count", startingCount+1, folder.Count );

            msgSent.Delete( SystemMessage.RevokeAlso.No );

            folder.Load();
            ValueCheck.Test( "Count", startingCount, folder.Count );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete a system message for each region")]
        public void AllRegions()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            for (uint region = 1; region < 13; ++region)
            {
                SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                    Message.Priority.Normal,
                    "MessagingTest",
                    MsgTestUtils.DefaultSystemTitleID,
                    region,
                    Name,
                    1,
                    0,
                    5
                    );
                msgSent.Send();

                folder.Load();
                ValueCheck.Test("Count", startingCount + 1, folder.Count);

                msgSent.Delete(SystemMessage.RevokeAlso.No);

                folder.Load();
                ValueCheck.Test("Count", startingCount, folder.Count);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete a recommended system message")]
        public void RecommendedMessage()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Recomended,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete a required system message")]
        public void RequiredMessage()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Required,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete a system message that will send in the future")]
        public void SendInFuture()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                60,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Delete a system message and also revoke it" )]
        public void RevokeAlso()
        {

            // Create a new unique user, not logged in yet
            PNUser user = MsgTestUtils.CreateCleanUser();
            MsgTestUtils.Fc.LogoffUser(user);
            //Todo:shailesh fix this.
            //PNServers.SetCacheState(user, CacheState.NotInMemory);

            // Set up system message folder with initial contents for this title
            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();
            ushort startingCount = sysFolder.Count;

            // When run on the server, the user's last read time above can be a fraction of a
            // second ahead of the sent message time below
            Thread.Sleep(2000);

            // Create and send a new system message
            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            // Reload system message folder to make sure new message is there
            sysFolder.Load();
            ValueCheck.Test( "SystemMsgFolder.Count", startingCount+1, sysFolder.Count );

            // Logon the user to cause system messgaes to be delivered
            MsgTestUtils.Fc.LogonUser(user, MsgTestUtils.DefaultSystemTitleID);

            // Check user message folder it should contain all the system message to it's title
            UserMsgFolder userFolder = new UserMsgFolder(user);
            userFolder.Load2();
            ValueCheck.Test( "UserMsgFolder.Count", sysFolder.Count, userFolder.Count );

            // Delete the system message from user and system queues
            msgSent.Delete( SystemMessage.RevokeAlso.Yes );

            // Make sure message was deleted from system
            sysFolder.Load();
            ValueCheck.Test( "SystemMsgFolder.Count", startingCount, sysFolder.Count );

            // Make sure message was deleted from user
            userFolder.Load2();
            ValueCheck.Test( "UserMsgFolder.Count", startingCount, userFolder.Count );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete and revoke a system message that will send in the future")]
        public void RevokeInFuture()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                60,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.Yes);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Sends two messages, deletes the first one")]
        public void DeleteOlder()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgFirst = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name + "1",
                1,
                0,
                5
                );
            msgFirst.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            SystemMessage msgSecond = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name + "2",
                1,
                0,
                5
                );
            uint msgId = msgSecond.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 2, folder.Count);

            msgFirst.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            // Ensure the second message still exists
            ValueCheck.TestNotNull("Second System Message", folder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Title ID zero" )]
        public void TitleId_Zero()
        {

            SystemMsgFolder folder = new SystemMsgFolder(0);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                0,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Title ID Dash " )]
        public void TitleId_XenonDash()
        {

            SystemMsgFolder folder = new SystemMsgFolder(XOn.XENON_DASH_TITLE_ID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                XOn.XENON_DASH_TITLE_ID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "DataCenter Port (no SPI Data)" )]
        public void NoSpiData_DCPort()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            SystemMessage.Delete(MsgTestUtils.DefaultSystemTitleID, msgId, SystemMessage.RevokeAlso.No, true);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete message ID 0")]
        public void MessageIdZero()
        {

            try
            {
                SystemMessage.Delete(MsgTestUtils.DefaultSystemTitleID, 0, SystemMessage.RevokeAlso.No);
            }
            catch (HResultException ex)
            {
                ValueCheck.TestHR("Delete HR", HResult.E_INVALIDARG, ex.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete a system message twice")]
        public void DeleteTwice()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);

            msgSent.Delete(SystemMessage.RevokeAlso.No);

            folder.Load();
            ValueCheck.Test("Count", startingCount, folder.Count);

            try
            {
                msgSent.Delete(SystemMessage.RevokeAlso.No);
            }
            catch (HResultException ex)
            {
                ValueCheck.TestHR("Second Delete HR", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, ex.HR);
            }
        }

        // The following test cases were based on the following PICT model:
        //
        //        TitleID: Zero, Default, Dash
        //          MsgId: Zero, Invalid, Valid
        //       Priority: Normal, Recommended, Required
        //         Revoke: Yes, No
        //      SendDelay: 0, 60
        //
        [TestCase, Description("PICT Parameter Test")]
        [CompoundCase("TitleZeroMsgInvalidNormalRevokeNoFutureNo", (uint)0, "Invalid", Message.Priority.Normal, SystemMessage.RevokeAlso.No, 0)]
        [CompoundCase("TitleZeroMsgZeroRequiredRevokeYesFutureYes", (uint)0, "Zero", Message.Priority.Required, SystemMessage.RevokeAlso.Yes, 60)]
        [CompoundCase("TitleDashMsgZeroRecommendedRevokeNoFutureNo", XOn.XENON_DASH_TITLE_ID, "Zero", Message.Priority.Recomended, SystemMessage.RevokeAlso.No, 0)]
        [CompoundCase("TitleDefaultMsgZeroNormalRevokeYesFutureYes", MsgTestUtils.DefaultSystemTitleID, "Zero", Message.Priority.Normal, SystemMessage.RevokeAlso.Yes, 60)]
        [CompoundCase("TitleDashMsgInvalidRecommendedRevokeYesFutureYes", XOn.XENON_DASH_TITLE_ID, "Invalid", Message.Priority.Recomended, SystemMessage.RevokeAlso.Yes, 60)]
        [CompoundCase("TitleZeroMsgValidRecommendedRevokeYesFutureNo", (uint)0, "Valid", Message.Priority.Recomended, SystemMessage.RevokeAlso.Yes, 0)]
        [CompoundCase("TitleDefaultMsgValidRecommendedRevokeNoFutureNo", MsgTestUtils.DefaultSystemTitleID, "Valid", Message.Priority.Recomended, SystemMessage.RevokeAlso.No, 0)]
        [CompoundCase("TitleDefaultMsgInvalidRequiredRevokeNoFutureNo", MsgTestUtils.DefaultSystemTitleID, "Invalid", Message.Priority.Required, SystemMessage.RevokeAlso.No, 0)]
        [CompoundCase("TitleDashMsgValidNormalRevokeNoFutureYes", XOn.XENON_DASH_TITLE_ID, "Valid", Message.Priority.Normal, SystemMessage.RevokeAlso.No, 60)]
        [CompoundCase("TitleDashMsgValidRequiredRevokeNoFutureNo", XOn.XENON_DASH_TITLE_ID, "Valid", Message.Priority.Required, SystemMessage.RevokeAlso.No, 0)]
        public void PictParameterTest(TestNode self)
        {
            // Data values
            uint titleId = (uint)self.MyValues[0];
            string msgIdType = (string)self.MyValues[1];
            Message.Priority priority = (Message.Priority)self.MyValues[2];
            SystemMessage.RevokeAlso revoke = (SystemMessage.RevokeAlso)self.MyValues[3];
            int delayTime = (int)self.MyValues[4];

            // Test variables
            SystemMessage sysMsg = null;
            uint msgId = 0;
            SystemMsgFolder sysFolder = new SystemMsgFolder(titleId);
            sysFolder.Load();
            ushort startingCount = sysFolder.Count;

            // Determine the actual message ID to use
            switch (msgIdType)
            {
                case "Valid":
                    sysMsg = SystemMessage.CreateLiveMsg(priority, "MessagingTest", titleId, 1, Name, 1, (ushort)delayTime, 5);
                    msgId = sysMsg.Send();
                    sysFolder.Load();
                    ValueCheck.Test("Count After Send", startingCount + 1, sysFolder.Count);
                    break;
                case "Invalid":
                    msgId = 500;
                    break;
                case "Zero":
                    msgId = 0;
                    break;
                default:
                    throw new UnexpectedTestResultException(
                        String.Format("Unknown msg ID type \"{0}\"", msgIdType));
            }

            // Perform the delete
            try
            {
                SystemMessage.Delete(titleId, msgId, revoke);
                sysFolder.Load();
                ValueCheck.Test("Count After Delete", startingCount, sysFolder.Count);
            }
            catch (HResultException hrEx)
            {
                uint expectedHr = HResult.S_OK;  // should never be true

                if (msgIdType == "Invalid")
                    expectedHr = HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID;
                else if (msgIdType == "Zero")
                    expectedHr = HResult.E_INVALIDARG;

                ValueCheck.TestHR("Delete HR", expectedHr, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set invalid flags")]
        public void SetInvalidFlags()
        {

            SystemMsgFolder folder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            folder.Load();
            ushort startingCount = folder.Count;

            SystemMessage msgSent = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = msgSent.Send();

            folder.Load();
            ValueCheck.Test("Count", startingCount + 1, folder.Count);
            ValueCheck.TestNotNull("Message Exists", folder[msgId]);

            // Delete the message with invalid flags
            for (int i = 0; i < 32; ++i)
            {
                uint flag = (uint)(1 << i);

                if (flag == XonPresNoti.DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL)
                    continue;

                Global.RO.Info("Setting invalid flag {0:X08}", flag);

                QMsgDeleteSystemMsg delMsg = new QMsgDeleteSystemMsg(MsgTestUtils.DefaultSystemTitleID, msgId, false);
                ((QDeleteSystemMsgMsgData)(delMsg.Msg.Data)).Flags = flag;
                PNMsg reply;

                delMsg.TransactFD(out reply);

                QDeleteSystemMsgReplyMsgData replyData = (QDeleteSystemMsgReplyMsgData)(reply.Data);
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, replyData.HR);
            }
        }
    }
}
