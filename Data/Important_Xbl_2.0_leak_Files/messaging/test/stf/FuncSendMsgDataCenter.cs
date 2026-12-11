
using System;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;


//
// A class of tests for testing messaging against the datacenter port
// this invokes different parts of the code path as it shouldn't
// require login.
//
namespace MessagingTest
{
    /// <summary>
    /// Integration Tests for DataCenter based SendMessage
    /// </summary>
    [TestGroup]
    [TestTag("Unreviewed")]
        public void FuncSendMsgDataCenter()
    {
        public void SendMsgDataCenterBase()
        {
            protected PNUser user1, user2;
            protected PNXbox xbox1, xbox2;
            protected ulong context;
            protected ushort expireMinutes;


            //
            // Templatized test
            //
            protected virtual void DoPreInit()
            {
                context = 0;
                expireMinutes = 10;
            }

            protected virtual void DoInit()
            {
                user1 = MsgTestUtils.CreateCleanUser();
                user2 = MsgTestUtils.CreateCleanUser();
                MsgTestUtils.Fc.LogoffUser(user1);
                MsgTestUtils.Fc.LogoffUser(user2);

                xbox1 = new PNXbox();
                xbox2 = new PNXbox();

                user1.Connect(xbox1);
                user2.Connect(xbox2);
            }

            protected virtual void DoTest()
            {
            }

            protected virtual void DoCleanup()
            {
            }


            DoPreInit();
            DoInit();
            DoTest();
            DoCleanup();


            //
            // Helpers
            //
            protected UserMessage SendTitleMessage(PNUser from, PNUser to)
            {
                UserMessage userMsg = UserMessage.Create(from, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, context, 0, expireMinutes);
                userMsg.Send(to, PNRequestMsg.FDPort.Messaging_DC);
                return userMsg;
            }

            protected void CheckMessageCount(PNUser user, uint expectCount)
            {
                UserMsgFolder folder = new UserMsgFolder(user);
                uint actualCount = folder.Load();
                ValueCheck.Test("Number of sent messages", expectCount, actualCount);
            }
        }

        //
        // Begin test cases
        //
        [TestCase]
            class P_Title_Custom_Send : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    UserMessage msg = SendTitleMessage(user1, user2);
                    CheckMessageCount(user2, 1);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

        [TestCase]
            class P_Title_Custom_GetDetails : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    UserMessage msg = SendTitleMessage(user1, user2);
                    CheckMessageCount(user2, 1);
                    msg.GetDetails(user2);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

        [TestCase]
            class P_Title_Custom_Delete_Block : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    UserMessage msg = SendTitleMessage(user1, user2);
                    CheckMessageCount(user2, 1);
                    msg.Delete(user2, true);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

        [TestCase]
            class P_Title_Custom_Delete_No_Block : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    UserMessage msg = SendTitleMessage(user1, user2);
                    CheckMessageCount(user2, 1);
                    msg.Delete(user2, false);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

        [TestCase(36434), Ignore("Blocking PUID 0 causes an assert in xpserver")]
            class N_Title_Custom_Delete_Block_UserZero : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    PNUser system = new PNUser("System", 0);
                    PNXbox systemBox = new PNXbox();
                    system.Connect(systemBox);
                    UserMessage msg = SendTitleMessage(system, user2);
                    CheckMessageCount(user2, 1);
                    msg.Delete(user2, true);
                }
            }

        [TestCase(36434)]
            class N_Title_Custom_Delete_No_Block_UserZero : SendMsgDataCenterBase
            {
                protected override void DoTest()
                {
                    PNUser system = new PNUser("System", 0);
                    PNXbox systemBox = new PNXbox();
                    system.Connect(systemBox);
                    UserMessage msg = SendTitleMessage(system, user2);
                    CheckMessageCount(user2, 1);
                    msg.Delete(user2, false);
                }
            }


        // TODO-jacobr: TitleCustom: Summary, Delete, Revoke
    }
}
