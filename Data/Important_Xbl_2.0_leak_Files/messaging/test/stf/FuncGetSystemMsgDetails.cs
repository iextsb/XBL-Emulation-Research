using System;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for GetSystemMessageDetails
    /// </summary>
    /// Positive cases check for success hr.  Because this Because this message is used to
    ///   validate the exhaustive set of Send cases this list is short.  Contents will be checked
    ///   against expected.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncGetSystemMsgDetails : TestNode
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Basic GetDetails Test")]
        public void Basic()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();
            uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
            ValueCheck.Test("System Text ID", 1, sysTextId);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message with normal priority")]
        public void PriorityNormal()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();
            uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
            ValueCheck.Test("System Text ID", 1, sysTextId);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message with Required priority")]
        public void PriorityRequired()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();
            uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
            ValueCheck.Test("System Text ID", 1, sysTextId);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Many Details")]
        public void ManyDetails()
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

            // Add more detail data
            MsgDetails details = MsgTestUtils.CreateDetails(
                MessageDetailTypes.Photo |
                MessageDetailTypes.Text |
                MessageDetailTypes.XenonVoice
                );
            details.AddProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT, (uint)1);
            sysMsg.Details = details;

            // Send the message
            uint msgId = sysMsg.Send();

            SystemMsgFolder sysFolder = new SystemMsgFolder(MsgTestUtils.DefaultSystemTitleID);
            sysFolder.Load();
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();

            // Perform the verification
            MsgTestUtils.VerifyMessageDetails(details, msgReceived.Details);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Title ID zero" )]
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();
            uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
            ValueCheck.Test("System Text ID", 1, sysTextId);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Title ID Dash" )]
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];
            msgReceived.GetDetails();
            uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
            ValueCheck.Test("System Text ID", 1, sysTextId);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Via the normal frontdoor path" )]
        public void NonDatacenterPort()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            QMsgSystemDetails msgDetails = new QMsgSystemDetails(MsgTestUtils.DefaultSystemTitleID, msgId);

            // Fill in the normal frontdoor request information
            msgDetails.AuthMethod = PNRequestMsg.FDAuth.SGMsg;
            msgDetails.PortOnFD = PNRequestMsg.FDPort.Messaging;

            PNUser user = MsgTestUtils.Fc.CreateUser(true);
            SGADDR sgAddr = new SGADDR();
            sgAddr.inaSg = user.Xbox.IpSg;
            sgAddr.SpiSg = user.Xbox.SpiSg;
            sgAddr.XboxID = user.Xbox.XboxId;
            msgDetails.Msg.Hdr.Sgaddr = sgAddr;

            // Send and get the reply
            PNMsg reply;
            msgDetails.TransactFD(out reply);
            ValueCheck.Test("Reply Data Type", typeof(QSystemDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HRESULT", HResult.XONLINE_E_NOTIFICATION_INVALID_MESSAGE_TYPE, replyData.HR);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Message ID zero" )]
        public void MessageId_Zero()
        {

            QMsgSystemDetails msgDetails = new QMsgSystemDetails(MsgTestUtils.DefaultSystemTitleID, 0);
            PNMsg reply;
            msgDetails.TransactFD(out reply);

            ValueCheck.Test("Reply Data Type", typeof(QSystemDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Get Details Twice for the same message")]
        public void GetTwice()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            SystemMessage msgReceived = sysFolder[msgId];

            for (int i = 0; i < 2; ++i)
            {
                msgReceived.GetDetails();
                uint sysTextId = msgReceived.Details.GetStringIdProperty(XonPresNoti.MSG_PROP_SYSTEM_TEXT);
                ValueCheck.Test("System Text ID", 1, sysTextId);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message ID doesn't exist")]
        public void MessageId_NotExist()
        {

            QMsgSystemDetails msgDetails = new QMsgSystemDetails(MsgTestUtils.DefaultSystemTitleID, 500);
            PNMsg reply;
            msgDetails.TransactFD(out reply);

            ValueCheck.Test("Reply Data Type", typeof(QSystemDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message ID with the high bit set")]
        public void MessageId_SendFailed()
        {

            QMsgSystemDetails msgDetails = new QMsgSystemDetails(MsgTestUtils.DefaultSystemTitleID, 1 | XonPresNoti.MSG_ID_SEND_FAILED);
            PNMsg reply;
            msgDetails.TransactFD(out reply);

            ValueCheck.Test("Reply Data Type", typeof(QSystemDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Get Details of a deleted message")]
        public void MessageId_DeletedMessage()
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
            ValueCheck.TestNotNull("Message Exists", sysFolder[msgId]);

            sysFolder[msgId].Delete(SystemMessage.RevokeAlso.No);
            sysFolder.Load();
            ValueCheck.TestNull("Message Exists After Delete", sysFolder[msgId]);

            QMsgSystemDetails msgDetails = new QMsgSystemDetails(MsgTestUtils.DefaultSystemTitleID, msgId);
            PNMsg reply;
            msgDetails.TransactFD(out reply);

            ValueCheck.Test("Reply Data Type", typeof(QSystemDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, replyData.HR);
        }
    }
}
