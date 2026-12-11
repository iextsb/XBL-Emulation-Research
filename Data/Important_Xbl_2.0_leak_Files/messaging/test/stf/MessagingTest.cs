using System;
using System.IO;
using System.Threading;
using System.Xml;
using ServerTestFramework;
using xonline.common.config;
using xonline.common.diagnostics;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

[assembly: RootNode(typeof(MessagingTest.MessageTest))]

namespace MessagingTest
{
    /// <summary>
    /// <TestSuite>Messaging Test Plan</TestSuite>
    ///    <Tester>Jacob Repp</Tester>
    ///    <Developer>Matt Childerston</Developer>
    ///    <Developer>Peter Hansen</Developer>
    ///    <PM>James Jen</PM>
    ///    <Status>Draft</Status>
    /// </summary>
    ///    <remarks>
    ///    <Goal>Functional positive and negative test cases covering V1, V2 and V3 messaging features.</Goal>
    ///    <Goal>Test code validation of Profile-UODB partitioning.</Goal>
    ///    <Goal>Test code validation of Profile-UODB table data.</Goal>
    ///    <NonGoal>Test of container environment (.NET, ASP.NET, IIS, Windows).</NonGoal>
    ///    <NonGoal>Test of NT service startup/shutdown</NonGoal>
    ///    <NonGoal>Test of internal INH only messages that are not exposed on the front-door</NonGoal>
    ///    <Description>
    ///        <p>
    ///            Presence server previously was the one of two servers used for maintaining
    ///        user state in Xbox Live. The current service has been combined into
    ///        a single server which handles presence records, messaging, notification and
    ///        teams. The test suites for each portion of presence however will continue
    ///        be maintained as three seperate suites.
    ///        </p>
    ///
    ///        <p>
    ///            Messaging functional tests cover all of the 'Q' messages that are exposed
    ///        on the presence front door. These are as follows:
    ///        </p>
    ///
    ///        <p>
    ///        <table class="test_data">
    ///            <tr><td>EnumMessages           </td><td>V1,V2 enumerate user message folder</td></tr>
    ///            <tr><td>MessageSummary         </td><td>V1,V2 retrieve message summary</td></tr>
    ///            <tr><td>MessageDetails         </td><td>Retrieve the message details for a message</td></tr>
    ///            <tr><td>DeleteMessage          </td><td>Delete a message in a user message folder</td></tr>
    ///            <tr><td>SendMessage            </td><td>Send a user message</td></tr>
    ///            <tr><td>RevokeMessage          </td><td>Revoke a message from another user</td></tr>
    ///            <tr><td>DeleteTitle            </td><td>Delete a title from an internal title tracking</td></tr>
    ///            <tr><td>EnumTitles             </td><td>Enumerate all titles that a user has used</td></tr>
    ///            <tr><td>MessageFlags           </td><td>Modify flags on a message</td></tr>
    ///            <tr><td>EnumSystemMessages     </td><td>Enumerate all system message</td></tr>
    ///            <tr><td>SystemMessageDetails   </td><td>Retrieve message details for a system message</td></tr>
    ///            <tr><td>DeleteSystemMessage    </td><td>Delete a system message</td></tr>
    ///            <tr><td>SendSystemMessage      </td><td>Send a system message for all users</td></tr>
    ///            <tr><td>RevokeMessageEx        </td><td>Revoke messages matched by a set of properties</td></tr>
    ///            <tr><td>EnumMessages2          </td><td>V3 enumerate user message folder</td></tr>
    ///            <tr><td>MessageSummary2        </td><td>V3 retrieve message summary</td></tr>
    ///        </table>
    ///        </p>
    /// </Description>
    /// </remarks>
    [Owner("rsnyder"), TestFrequency("Regression"), TestCasePriority(3)]
    public class MessageTest : TestNode
    {
        private ulong maxDailySends = 2500000;
        private SettingState dailyRecipientsOld = null;
        private SettingState dailySendsOld = null;

        private XmlDocument LoadTestConfig()
        {
            const string c_ConfigFilename = "MessagingTestConfig.xml";
            string basePath = Path.GetDirectoryName(GetActualType().Assembly.Location);
            string configPath = Path.Combine(basePath, c_ConfigFilename);

            Global.RO.Info("Loading test config: {0}", configPath);

            XmlDocument testConfig = new XmlDocument();
            testConfig.Load(configPath);

            return testConfig;
        }

        public override void PreRun(RUN_TYPE runType)
        {
            if (runType == RUN_TYPE.FUNCTIONAL)
            {
                Initialize();
            }
            else if (runType == RUN_TYPE.STRESS)
            {
                InitializeStress();
            }
        }

        ////////////////////////////////////////////////
        /// <summary>
        /// Setup for Functional Suite
        ///    </summary>
        public void Initialize()
        {
            XmlDocument xml = LoadTestConfig();
            MessagingTestConfig.Initialize(xml);
            ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.SetStateEndpoint(Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_presence_int).ToString());
            SystemMsgFolder.DeleteAll(MsgTestUtils.DefaultSystemTitleID, SystemMessage.RevokeAlso.No);
        }

        ////////////////////////////////////////////////
        /// <summary>
        /// Setup for Stress Suite
        ///    </summary>
        public void InitializeStress()
        {
            XmlDocument xml = LoadTestConfig();
            MessagingTestConfig.Initialize(xml);

            ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.SetStateEndpoint(Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_presence_int).ToString());
            ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.ClearXboxes();

            IncreaseDailyLimits();

            StressUserList.Initialize();

            //if (StressUserList.UserList.Count < 2)
            //{
            //    Global.RO.Warn("UserList only contained {0} users, skipping message initialization", StressUserList.UserList.Count);
            //    return;
            //}

            // Give every user an initial set of messages

            //foreach (StressUser user in StressUserList.UserList)
            //{
            //    // TODO - Initial message population should be optional

            //    // Get a random user as the sender
            //    StressUser sender = null;
            //    do
            //    {
            //        int senderIndex = RandomEx.GlobalRandGen.Next(StressUserList.UserList.Count);
            //        sender = StressUserList.UserList[senderIndex];
            //    } while (sender.UserId == user.UserId);


            //    int numMsgs = 1;// MessagingTestConfig.GetRandomInitialCount();
            //    Global.RO.Info("Creating {0} messages for user {1:X}", numMsgs, user.UserId);

            //    for (int i = 0; i < numMsgs; ++i)
            //    {
            //        try
            //        {
            //            // Send a random message to the user.  We only wait for notification
            //            // of the last message
            //            MsgTestUtils.SendRandomMessage(sender, user, i == numMsgs - 1, false);
            //        }
            //        catch (Exception ex)
            //        {
            //            Global.RO.Error("SendRandomMessage threw an exception: {0}", ex.Message);
            //        }
            //    }

            //    // Perform initial enumeration
            //    user.MsgFolder.LoadEx();
            //}
        }

        public override void PostRun(RUN_TYPE runType)
        {
            if (runType == RUN_TYPE.STRESS)
            {
                RestoreDailyLimits();
            }
        }

        private void IncreaseDailyLimits()
        {
            Global.RO.Info("Checking NPDB values to see if they need to be increased for stress.");

            XConfig xConfig = new XConfig();

            ulong dailyRecipients = ulong.Parse(xConfig.GetSetting("presence_MessagingDailyRecipients"));
            ulong dailySends = ulong.Parse(xConfig.GetSetting("presence_MessagingDailySends"));

            Global.RO.Info("Current values:\r\npresence_MessagingDailyRecipients: " + dailyRecipients + "\r\npresence_MessagingDailySends: " + dailySends);

            if (dailyRecipients < maxDailySends)
            {
                Global.RO.Info("Updaing presence_MessagingDailyRecipients to " + maxDailySends);
                dailyRecipientsOld = xConfig.OverrideSetting("messagingfd", "ALL", "presence_MessagingDailyRecipients", maxDailySends.ToString());
            }

            if (dailySends < maxDailySends)
            {
                Global.RO.Info("Updaing presence_MessagingDailySends to " + maxDailySends);
                dailySendsOld = xConfig.OverrideSetting("messagingfd", "ALL", "presence_MessagingDailySends", maxDailySends.ToString());
            }

            Thread.Sleep(2000);

            xConfig.ForceConfigReload("messagingfd");
        }

        private void RestoreDailyLimits()
        {
            Global.RO.Info("Restoring original NPDB values.");

            XConfig xConfig = new XConfig();

            if (dailyRecipientsOld != null)
            {
                Global.RO.Info("Restoring presence_MessagingDailyRecipients");
                xConfig.RestoreOverrideSettingState(dailyRecipientsOld);
            }

            if (dailySendsOld != null)
            {
                Global.RO.Info("Restoring presence_MessagingDailySends");
                xConfig.RestoreOverrideSettingState(dailySendsOld);
            }
        }
    }
}
