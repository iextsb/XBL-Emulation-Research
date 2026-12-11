
using System;
using System.Threading;
using System.Collections;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace MessagingTest
{
    [TestGroup]
    [TestTag("Unreviewed")]
    class FuncCheckTitleMessages : MessagingTestGroup
    {
        uint _TitleId = 0x11223300;

        [TestGroupTearDown]
        public void TearDown()
        {
            SystemMsgFolder.DeleteAll(_TitleId, SystemMessage.RevokeAlso.Yes );
        }

        uint ClearAndSendNewTitleMessage(PNUser user, Message.Priority priority, string subject)
        {
            // Clear old messages
            SystemMsgFolder.DeleteAll(_TitleId, SystemMessage.RevokeAlso.Yes );

            // Build and send message
            SystemMessage msg =
                SystemMessage.CreateLiveMsg(
                priority,
                "FCTMTest",
                _TitleId,
                0,
                subject,
                1, // string Id
                0, // delay minutes
                10 // expire minutes
                );

            uint msgId = msg.Send();

            return msgId;
        }

        PNUser CreateUser()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();
            MsgTestUtils.Fc.LogoffUser(u);
            u.Xbox.ChangeTitle(_TitleId, 0, 0);
            MsgTestUtils.Fc.LogonUser(u);

            return u;
        }

        [TestCase]
        public void P_Check_None()
        {
            PNUser u = CreateUser();
            uint hr = u.CheckTitleMessages();
            ValueCheck.TestHR("HResult none", HResult.S_OK, hr);
        }

        [TestCase]
        public void P_Check_Normal_System_Messages()
        {
            PNUser user = CreateUser();
            uint msgId = ClearAndSendNewTitleMessage(user, Message.Priority.Normal, "normal pri");
            uint hr = user.CheckTitleMessages();
            ValueCheck.TestHR("Hresult", HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED, hr);
        }
        [TestCase]
        public void P_Check_Recommended_System_Messages()
        {
            PNUser user = CreateUser();
            uint msgId = ClearAndSendNewTitleMessage(user, Message.Priority.Recomended, "recommended pri");
            uint hr = user.CheckTitleMessages();
            ValueCheck.TestHR("Hresult", HResult.XONLINE_S_LOGON_USER_HAS_MESSAGE, hr);
        }
        [TestCase]
        public void P_Check_Required_System_Messages()
        {
            PNUser user = CreateUser();
            uint msgId = ClearAndSendNewTitleMessage(user, Message.Priority.Required, "required pri");
            uint hr = user.CheckTitleMessages();
            ValueCheck.TestHR("Hresult", HResult.XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT, hr);
        }
    }
}
