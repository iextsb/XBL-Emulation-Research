using System;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;
using xonline.common.diagnostics;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for GetMessageDetails
    /// </summary>
    /// Positive cases check for success hr.  Because this message is used to validate the
    ///   exhaustive set of Send cases this list is short.  Summary and details contents will
    ///   be checked against expected, and then validated separately.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncGetMsgDetails : MessagingTestGroup
    {
        protected const uint c_TitleCustomFlags = XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE | XonPresNoti.MSG_FLAG_HAS_PHOTO;

        protected static PNUser _Sender;
        protected static PNUser _Receiver;

        protected override void OnSetup()
        {
            _Sender = MsgTestUtils.CreateCleanUser();
            _Receiver = MsgTestUtils.CreateCleanUser();
        }

        protected override void OnTearDown()
        {
            MsgTestUtils.Fc.LogoffUser(_Sender);
            MsgTestUtils.Fc.LogoffUser(_Receiver);
        }

        protected static UserMessage CreateTitleCustomMessage()
        {
            return CreateTitleCustomMessage(0, null);
        }

        /// <summary>
        /// Creates a Title Custom message with text, photo, voice, and typical
        /// custom title properties.  All of the data is random.
        /// </summary>
        /// <returns>Custom title message with details</returns>
        protected static UserMessage CreateTitleCustomMessage(uint customFlags, Dictionary<ushort, uint> attachmentFlags)
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();

            MsgDetails msgDetails = MsgTestUtils.CreateDetails(
                MessageDetailTypes.Text | MessageDetailTypes.Photo | MessageDetailTypes.XenonVoice | MessageDetailTypes.TitleCustomData,
                attachmentFlags
                );

            UserMessage msg = UserMessage.Create(
                _Sender,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                context,
                c_TitleCustomFlags | customFlags,
                0,
                msgDetails
                );

            return msg;
        }

        protected static void VerifyMessageDetails(MsgDetails sentDetails, PNMsg detailsReply, uint hr)
        {
            VerifyMessageDetails(sentDetails, detailsReply, hr, c_TitleCustomFlags);
        }

        protected static void VerifyMessageDetails(MsgDetails sentDetails, PNMsg detailsReply, uint hr, uint detailsFlags)
        {
            ValueCheck.TestNotNull("Details Data", detailsReply.Data);
            ValueCheck.Test("Details Data Type", typeof(QDetailsReplyMsgData).Name, detailsReply.Data.GetType().Name);

            QDetailsReplyMsgData qDetailsData = (QDetailsReplyMsgData)detailsReply.Data;
            ValueCheck.Test("Details HR", hr, qDetailsData.HR);

            // Do not validate properties if the HResult failed
            if (HResult.Failed(hr))
                return;

            ValueCheck.Test("Details Message Flags", detailsFlags, qDetailsData.Summary.MessageFlags);

            MsgTestUtils.VerifyMessageDetails(sentDetails, qDetailsData.Details);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Get details for a custom message")]
        public void Mainline()
        {
            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Flagged Non Exportable" )]
        public void Flagged_NonExportable()
        {

            UserMessage msg = CreateTitleCustomMessage(XonPresNoti.MSG_FLAG_NON_EXPORTABLE, null);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAG_NON_EXPORTABLE);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("One Attachment Flagged Non Exportable")]
        public void One_Attachment_Flagged_NonExportable()
        {

            Dictionary<ushort, uint> attachmentFlags = new Dictionary<ushort,uint>();
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);

            UserMessage msg = CreateTitleCustomMessage(0, attachmentFlags);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("All Attachments Flagged Non Exportable")]
        public void All_Attachments_Flagged_NonExportable()
        {

            Dictionary<ushort, uint> attachmentFlags = new Dictionary<ushort, uint>();
            attachmentFlags.Add(XonPresNoti.MSG_PROP_PHOTO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_FRAME_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VOICE_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);

            UserMessage msg = CreateTitleCustomMessage(0, attachmentFlags);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description( "DataCenter Port (no SPI Data)" )]
        public void NoSpiData_DCPort()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            qMsgDetails.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Set Flag, Read")]
        public void Flags_Set_Read()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAG_READ, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Set Flags, All Title Reserved ")]
        public void Flags_Set_AllTitleReserved()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Set and Unset Flags, Some Title Reserved " )]
        public void Flags_SetAndUnset_SomeTitleReserved()
        {

            byte[] titleFlags = new byte[] {
                0x01,   // 00000001
                0x55,   // 01010101
                0x7E,   // 01111110
                0x7F,   // 01111111
                0x80,   // 10000000
                0x81,   // 10000001
                0xAA,   // 10101010
                0xFE    // 11111110
            };

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails;
            PNMsg reply;
            uint titleFlag;

            for (int i = 0; i < titleFlags.Length; ++i)
            {
                titleFlag = (uint)(titleFlags[i] << 24);
                Global.RO.Info("Testing Title Flag {0:X08}", titleFlag);
                qMsgDetails = new QMsgDetails(_Receiver, msgId, titleFlag, XonPresNoti.MSG_FLAGS_TITLE_RESERVED & ~titleFlag);
                qMsgDetails.TransactFD(out reply);

                VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | titleFlag);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flags, Read and Invalid")]
        public void Flags_Set_Read_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];
            ValueCheck.Test("Original Message Flags", c_TitleCustomFlags, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flags, Title and Invalid")]
        public void Flags_Set_Title_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED | XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];
            ValueCheck.Test("Original Message Flags", c_TitleCustomFlags, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Clear Flags, Title and Invalid")]
        public void Flags_Clear_Title_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);

            qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];
            ValueCheck.Test("Original Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flag Valid, Clear Flag Invalid")]
        public void Flags_Set_Valid_Clear_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, XonPresNoti.MSG_FLAG_RECOMMENDED);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];
            ValueCheck.Test("Original Message Flags", c_TitleCustomFlags, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flag Invalid, Clear Flag Valid")]
        public void Flags_Set_Invalid_Clear_Valid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            // Set the title reserved flags as a baseline
            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);

            // Perform the test
            qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAG_RECOMMENDED, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];
            ValueCheck.Test("Original Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set and clear the same flag")]
        public void Flags_Set_And_Clear_Same()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Clear Flags, All Title Reserved" )]
        public void Flags_Clear_AllTitleReserved()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);

            qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User Not Logged On" )]
        public void User_NotAlive()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            MsgTestUtils.Fc.LogoffUser(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            MsgTestUtils.Fc.LogonUser(_Receiver);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong UA version" )]
        public void UserAgent_WrongVersion()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User Doesn't Exist" )]
        public void User_DoesNotExist()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            PNUser userPuid0 = MsgTestUtils.Fc.CreateUser();
            userPuid0.UserId += 0x50000000;

            QMsgDetails qMsgDetails = new QMsgDetails(userPuid0, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_NO_SUCH_USER);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User PUID zero" )]
        public void User_Zero()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            PNUser userPuid0 = MsgTestUtils.Fc.CreateUser();
            userPuid0.UserId = 0;

            QMsgDetails qMsgDetails = new QMsgDetails(userPuid0, msgId, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Message ID zero" )]
        public void MessageId_Zero()
        {

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, 0, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(null, reply, HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Message ID invalid" )]
        public void MessageId_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId + 5000, 0, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Clear Flags, Invalid" )]
        public void Flags_Clear_Invalid()
        {

            uint[] unclearableFlags = new uint[] {
                XonPresNoti.MSG_FLAG_REQUIRED,
                XonPresNoti.MSG_FLAG_RECOMMENDED,
                XonPresNoti.MSG_FLAG_HAS_VOICE,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                XonPresNoti.MSG_FLAG_READ,
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
                XonPresNoti.MSG_FLAG_TEAM_CONTEXT,
                XonPresNoti.MSG_FLAG_COMP_CONTEXT,
                XonPresNoti.MSG_FLAG_ALTERNATE_TITLE,
                XonPresNoti.MSG_FLAG_MARKETING,
                XonPresNoti.MSG_FLAG_MS_MARKETING,
                XonPresNoti.MSG_FLAG_HAS_PHOTO,
                XonPresNoti.MSG_FLAG_SENDER_IS_FRIEND,
                XonPresNoti.MSG_FLAG_RECV_DETAILS_NEEDED,
                XonPresNoti.MSG_FLAG_SEND_MSG_OWNED
            };

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails;
            PNMsg reply;

            for (int i = 0; i < unclearableFlags.Length; ++i)
            {
                Global.RO.Info("Testing unclearable flag {0}", unclearableFlags[i]);
                qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, unclearableFlags[i]);
                qMsgDetails.TransactFD(out reply);

                VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Set Flags, Invalid" )]
        public void Flags_Set_Invalid()
        {

            uint[] unsettableFlags = new uint[] {
                XonPresNoti.MSG_FLAG_REQUIRED,
                XonPresNoti.MSG_FLAG_RECOMMENDED,
                XonPresNoti.MSG_FLAG_HAS_VOICE,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
                XonPresNoti.MSG_FLAG_TEAM_CONTEXT,
                XonPresNoti.MSG_FLAG_COMP_CONTEXT,
                XonPresNoti.MSG_FLAG_ALTERNATE_TITLE,
                XonPresNoti.MSG_FLAG_MARKETING,
                XonPresNoti.MSG_FLAG_MS_MARKETING,
                XonPresNoti.MSG_FLAG_HAS_PHOTO,
                XonPresNoti.MSG_FLAG_SENDER_IS_FRIEND,
                XonPresNoti.MSG_FLAG_RECV_DETAILS_NEEDED,
                XonPresNoti.MSG_FLAG_SEND_MSG_OWNED
            };

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails;
            PNMsg reply;

            for (int i = 0; i < unsettableFlags.Length; ++i)
            {
                Global.RO.Info("Testing unsettable flag {0}", unsettableFlags[i]);
                qMsgDetails = new QMsgDetails(_Receiver, msgId, unsettableFlags[i], 0);
                qMsgDetails.TransactFD(out reply);

                VerifyMessageDetails(msg.Details, reply, HResult.E_INVALIDARG);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Flagged Non Exportable, Datacenter Port" )]
        public void Flagged_NonExportable_DCPort()
        {

            UserMessage msg = CreateTitleCustomMessage(XonPresNoti.MSG_FLAG_NON_EXPORTABLE, null);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            qMsgDetails.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags | XonPresNoti.MSG_FLAG_NON_EXPORTABLE);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("One Attachment Flagged Non Exportable, Datacenter Port")]
        public void One_Attatchment_Flagged_NonExportable_DCPort()
        {

            Dictionary<ushort, uint> attachmentFlags = new Dictionary<ushort, uint>();
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);

            UserMessage msg = CreateTitleCustomMessage(0, attachmentFlags);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            qMsgDetails.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("All Attachments Flagged Non Exportable, Datacenter Port")]
        public void All_Attachments_Flagged_NonExportable_DCPort()
        {

            Dictionary<ushort, uint> attachmentFlags = new Dictionary<ushort, uint>();
            attachmentFlags.Add(XonPresNoti.MSG_PROP_PHOTO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VIDEO_FRAME_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);
            attachmentFlags.Add(XonPresNoti.MSG_PROP_VOICE_DATA, XonPresNoti.MSG_ATTACHMENT_FLAG_NON_EXPORTABLE);

            UserMessage msg = CreateTitleCustomMessage(0, attachmentFlags);
            uint msgId = msg.Send(_Receiver);

            QMsgDetails qMsgDetails = new QMsgDetails(_Receiver, msgId, 0, 0);
            qMsgDetails.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            VerifyMessageDetails(msg.Details, reply, HResult.S_OK, c_TitleCustomFlags);
        }
    }
}
