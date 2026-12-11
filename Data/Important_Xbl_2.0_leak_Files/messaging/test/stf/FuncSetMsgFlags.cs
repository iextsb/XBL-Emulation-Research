using System;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for SetMessageFlags
    /// </summary>
    /// Positive casescheck for success hr.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncSetMsgFlags : MessagingTestGroup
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

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Flagged Non Exportable")]
        public void Flagged_NonExportable()
        {

            UserMessage msg = CreateTitleCustomMessage(XonPresNoti.MSG_FLAG_NON_EXPORTABLE, null);
            uint msgId = msg.Send(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_NON_EXPORTABLE | XonPresNoti.MSG_FLAG_READ, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Flagged Non Exportable via the Datacenter Port")]
        public void Flagged_NonExportable_DCPort()
        {

            UserMessage msg = CreateTitleCustomMessage(XonPresNoti.MSG_FLAG_NON_EXPORTABLE, null);
            uint msgId = msg.Send(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0, true);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_NON_EXPORTABLE | XonPresNoti.MSG_FLAG_READ, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("DataCenter Port (no SPI Data)")]
        public void NoSpiData_DCPort()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0, true);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Set Flag, Read")]
        public void Flags_Set_Read()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Set Flags, All Title Reserved ")]
        public void Flags_Set_AllTitleReserved()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set and Unset Flags, Some Title Reserved ")]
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
            uint titleFlag;

            for (int i = 0; i < titleFlags.Length; ++i)
            {
                titleFlag = (uint)(titleFlags[i] << 24);
                Global.RO.Info("Testing Title Flag {0:X08}", titleFlag);

                _Receiver.SetMsgFlags(msgId, titleFlag, XonPresNoti.MSG_FLAGS_TITLE_RESERVED & ~titleFlag);

                UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags | titleFlag, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flags, Read and Invalid")]
        public void Flags_Set_Read_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            try
            {
                _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flags, Title and Invalid")]
        public void Flags_Set_Title_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            try
            {
                _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED | XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Clear Flags, Title and Invalid")]
        public void Flags_Clear_Title_And_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);

            try
            {
                _Receiver.SetMsgFlags(msgId, 0, XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flag Valid, Clear Flag Invalid")]
        public void Flags_Set_Valid_Clear_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);

            try
            {
                _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, XonPresNoti.MSG_FLAG_RECOMMENDED);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flag Invalid, Clear Flag Valid")]
        public void Flags_Set_Invalid_Clear_Valid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);

            try
            {
                _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_RECOMMENDED, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Clear Flags, All Title Reserved")]
        public void Flags_Clear_AllTitleReserved()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);

            _Receiver.SetMsgFlags(msgId, 0, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);

            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set read flag on transient message")]
        public void Flags_Set_Read_Transient_Message()
        {

            UserMessage invite = MsgTestUtils.SendGameInviteWithText(_Sender, _Receiver);
            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAG_HAS_TEXT, invite.Flags);

            _Receiver.SetMsgFlags(invite.ID, XonPresNoti.MSG_FLAG_READ, 0);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            invite = msgFolder[invite.ID];

            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_READ, invite.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User Not Logged On")]
        public void User_NotAlive()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            MsgTestUtils.Fc.LogoffUser(_Receiver);
            _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0);
            MsgTestUtils.Fc.LogonUser(_Receiver);

            UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
            msgFolder.Load2();
            msg = msgFolder[msgId];

            ValueCheck.Test("Message Flags", c_TitleCustomFlags | XonPresNoti.MSG_FLAG_READ, msg.Flags);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User Doesn't Exist")]
        public void User_DoesNotExist()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            PNUser userPuidInvalid = MsgTestUtils.Fc.CreateUser();
            userPuidInvalid.UserId += 0x50000000;

            try
            {
                userPuidInvalid.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0);
            }
            catch (HResultException hrEx)
            {
                // The sproc for setting message flags simply returns a boolean as to
                // whether the message was found or not.  For a message to be found, both
                // the user PUID and message ID must match; if either is invalid, we'll
                // get the basic not found code, which is XONLINE_E_MESSAGE_INVALID_MESSAGE_ID
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("User PUID zero")]
        public void User_Zero()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            PNUser userPuidInvalid = MsgTestUtils.Fc.CreateUser();
            userPuidInvalid.UserId = 0;

            try
            {
                userPuidInvalid.SetMsgFlags(msgId, XonPresNoti.MSG_FLAG_READ, 0);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message ID zero")]
        public void MessageId_Zero()
        {

            try
            {
                _Receiver.SetMsgFlags(0, XonPresNoti.MSG_FLAG_READ, 0);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Message ID invalid")]
        public void MessageId_Invalid()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            try
            {
                _Receiver.SetMsgFlags(msgId + 5000, XonPresNoti.MSG_FLAG_READ, 0);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID, hrEx.HR);
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Clear Flags, Invalid")]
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

            for (int i = 0; i < unclearableFlags.Length; ++i)
            {
                Global.RO.Info("Testing unclearable flag {0:X08}", unclearableFlags[i]);

                try
                {
                    _Receiver.SetMsgFlags(msgId, 0, unclearableFlags[i]);
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set Flags, Invalid")]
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

            for (int i = 0; i < unsettableFlags.Length; ++i)
            {
                Global.RO.Info("Testing unclearable flag {0:X08}", unsettableFlags[i]);

                try
                {
                    _Receiver.SetMsgFlags(msgId, unsettableFlags[i], 0);
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description("Set and clear the same flag")]
        public void Flags_Set_And_Clear_Same()
        {

            UserMessage msg = CreateTitleCustomMessage();
            uint msgId = msg.Send(_Receiver);

            try
            {
                _Receiver.SetMsgFlags(msgId, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, XonPresNoti.MSG_FLAGS_TITLE_RESERVED);
            }
            catch (HResultException hrEx)
            {
                ValueCheck.TestHR("SetMsgFlags HRESULT", HResult.E_INVALIDARG, hrEx.HR);

                UserMsgFolder msgFolder = new UserMsgFolder(_Receiver);
                msgFolder.Load2();
                msg = msgFolder[msgId];

                ValueCheck.Test("Message Flags", c_TitleCustomFlags, msg.Flags);
            }
        }
    }
}
