using System;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using Microsoft.Webstore.WstClient;
using xonline.common.config;
using xonline.common.sql.webstore;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for EnumSystemMessages
    /// </summary>
    /// Positive cases check for success hr. Changes are verified with QMSG_ENUM_SYSTEM_MESSAGES.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncEnumSystemMsgs : TestNode
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Simple enumeration of system messages" )]
        public void P_Mainline()
        {

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Enumerate required system messages" )]
        public void P_Required()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Required,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Enumerate normal system messages")]
        public void P_Normal()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Enumerate recommended system messages")]
        public void P_Recommended()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Recomended,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message that hasn't been sent yet")]
        public void MessageNotSent()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                60,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Title ID zero")]
        public void TitleId_Zero()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Recomended,
                "MessagingTest",
                0,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(0);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);

            // Best effort to clean up the message
            try
            {
                sysMsg.Delete(SystemMessage.RevokeAlso.Yes);
            }
            catch (Exception ex)
            {
                Global.RO.Warn("Error deleting message: {0}", ex.Message);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Title ID for Xenon dashboard")]
        public void TitleId_Dash()
        {
            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Recomended,
                "MessagingTest",
                XOn.XENON_DASH_TITLE_ID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(XOn.XENON_DASH_TITLE_ID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);

            // Best effort to clean up the message
            try
            {
                sysMsg.Delete(SystemMessage.RevokeAlso.Yes);
            }
            catch (Exception ex)
            {
                Global.RO.Warn("Error deleting message: {0}", ex.Message);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete and revoke a message, verify it doesn't appear in the list")]
        public void DeleteAndRevoke()
        {
            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();
            sysFolder[msgId].Delete(SystemMessage.RevokeAlso.Yes);
            sysFolder.Load();

            ValueCheck.TestNull("Deleted and Revoked Message", sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Delete and revoke a message that hasn't been sent, verify it doesn't appear in the list")]
        public void DeleteAndRevokeNotSent()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                60,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();
            sysFolder[msgId].Delete(SystemMessage.RevokeAlso.Yes);
            sysFolder.Load();

            ValueCheck.TestNull("Deleted and Revoked Message", sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Datacenter port (no SPI data)")]
        public void NoSpiData_DCPort()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load(true);

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Let a message expire, verify it doesn't appear in the list")]
        public void ExpiredMessage()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                1
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();

            // Verify the message
            sysMsg.Check(sysFolder[msgId]);

            // Sleep for 90 seconds to ensure the expiration time is past
            Thread.Sleep(new TimeSpan(0, 1, 30));

            // Force the expiration sproc to execute.  Unlike user message enumeration,
            // system message enumeration does not filter expired messages from the
            // results.  Instead, it relies on a SQL expiration task which fires every
            // 5 minutes.  We are too impatient for that.
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // System messages are stored on all UODB partitions, so we need to ensure that
                // every partition has the delete sproc invoked
                foreach (int physicalParititon in WSClient.GetPhysicalPartitions(ConfigUtil.UodbWebstoreApp))
                {
                    ws.PhysicalPartition = physicalParititon;
                    ws.StoredProc = "dbo.p_xmsg_messages_delete_expired";
                    ws.ExecuteNonQuery();
                }
            }

            // Enumerate again
            sysFolder.Load();
            ValueCheck.TestNull("Expired Message", sysFolder[msgId]);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "No messages, never sent" )]
        public void NoMessages_NoneSent()
        {

            uint titleId = MsgTestUtils.DefaultSystemTitleID + 1;
            SystemMsgFolder.DeleteAll(titleId, SystemMessage.RevokeAlso.No);

            SystemMsgFolder sysFolder = new SystemMsgFolder(titleId);
            sysFolder.Load();
            ValueCheck.Test("Folder Message Count", (ushort)0, sysFolder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Enumerate twice, expecting the same results each time")]
        public void EnumerateTwice()
        {

            SystemMessage sysMsg = SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MessagingTest",
                MsgTestUtils.DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                Name,
                1,
                0,
                5
                );
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder1 = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder1.Load();

            SystemMsgFolder sysFolder2 = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder2.Load();

            ValueCheck.Test("Folder Counts", sysFolder1.Count, sysFolder2.Count);
            ValueCheck.Test("Folder Title IDs", sysFolder1.TitleId, sysFolder2.TitleId);

            foreach (SystemMessage msg in sysFolder1.Messages)
            {
                ValueCheck.TestNotNull("Message in Second Folder", sysFolder2[msg.ID]);
                msg.Check(sysFolder2[msg.ID]);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Enumerates the maximum number of system messages")]
        public void MaxMessages()
        {

            try
            {
                SystemMessage[] msgList = new SystemMessage[XonPresNoti.MAX_RETURNED_SYSTEM_MSGS];
                uint[] idList = new uint[msgList.Length];

                Message.Priority[] priorities = new Message.Priority[] {
                    Message.Priority.Normal,
                    Message.Priority.Recomended,
                    Message.Priority.Required
                };

                SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
                sysFolder.Load();
                sysFolder.DeleteAll(SystemMessage.RevokeAlso.No);

                for (int i = 0; i < msgList.Length; ++i)
                {
                    msgList[i] = SystemMessage.CreateLiveMsg(
                        priorities[RandomEx.GlobalRandGen.Next(priorities.Length)],
                        "MessagingTest",
                        MsgTestUtils.DefaultSystemTitleID,
                        (uint)RandomEx.GlobalRandGen.Next(1, 13),
                        RandomEx.GlobalRandGen.GenerateRandomString(32),
                        1,
                        (ushort)RandomEx.GlobalRandGen.NextLog(),
                        (ushort)RandomEx.GlobalRandGen.Next(5, (int)XonPresNoti.GetDefaultExpirationForMsgType(XonPresNoti.MSG_TYPE_LIVE_MESSAGE) + 1)
                        );
                    idList[i] = msgList[i].Send();
                }

                sysFolder.Load();
                ValueCheck.Test("System Message Count", msgList.Length, sysFolder.Count);

                // Verify the messages
                for (int i = 0; i < msgList.Length; ++i)
                {
                    ValueCheck.TestNotNull(
                        String.Format("Message {0}, ID {1}", i, idList[i]),
                        sysFolder[idList[i]]
                        );
                    msgList[i].Check(sysFolder[idList[i]]);
                }

            }
            finally
            {
                // Best effort to clean up
                try
                {
                    SystemMsgFolder.DeleteAll(MsgTestUtils.DefaultSystemTitleID, SystemMessage.RevokeAlso.No);
                }
                catch(Exception)
                {
                    // Do nothing
                }
            }
        }
    }
}
