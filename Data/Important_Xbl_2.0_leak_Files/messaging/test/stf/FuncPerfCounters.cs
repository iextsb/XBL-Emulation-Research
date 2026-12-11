using System.Diagnostics;
using System.Threading;

using xonline.common.diagnostics;

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for Messaging FD Performance Counters.
    /// </summary>
    [TestGroup, EnvRequirement("Manual")]
    public class FuncPerfCounters_PositiveCases : TestNode
    {
        // Each complete message takes more than 1 perf counter increment, so this tracks how many it actually takes
        const int REQUESTS_PER_MESSAGE = 7;
        const int REQUESTS_PER_SYSTEM_MESSAGE = 2;
        /*
         * The perf counters, to date
         *
         * XBL Messaging FD - API (these have a variety of counters, check perfmon)
         *   Average Response Time
         *   Failure Rate
         *   Requests Per Second
         *   Success Rate
         *
         * XBL Messaging FD - XRL (these all just have _total_)
         *   Failures, Per Sec
         *   Failures, Total
         *   Requests, Avg. Execution Time (in ms)
         *   Requests, In Progress
         *   Requests, Per Sec
         *   Requests, Total
         *
         * */

        // Non system message from 1 user to another
        //
        private static void General_Send_MessageType(byte msgType)
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], msgType);
        }

        // A set system message, no randomness
        //
        static uint SendSystemMessage()
        {
            uint titleId = 0;

            // Build and send message
            SystemMessage msg =
                SystemMessage.CreateLiveMsg(
                Message.Priority.Normal,
                "MsgPerfTest",
                titleId,
                0, //region,
                "Messaging Perf Test", //description,
                1, // string Id
                2,
                3);
            msg.Flags |= XonPresNoti.MSG_FLAG_HAS_TEXT;
            uint msgId = msg.Send();

            // Fetch copy and validate message
            SystemMessage msgFetched = new SystemMessage(titleId, msgId);
            msg.CheckSystemMessage(msgFetched);

            return msgId;
        }

        // Wrappers around getting perf counters
        //
        static long GetRequestsTotalXRL()
        {
            int MessagingFDCount = Global.XEnv.GetServerListByComponent("xpnfd_messaging").Length;

            long messagesSent = 0;
            for (int i = 0; i < MessagingFDCount; i++)
            {
                PerformanceCounter clientMessageCounter = new PerformanceCounter();
                clientMessageCounter.MachineName = Global.XEnv.GetServerListByComponent("xpnfd_messaging")[i];
                clientMessageCounter.CategoryName = "XBL Messaging FD - XRL";
                clientMessageCounter.CounterName = "Requests, Total";
                clientMessageCounter.InstanceName = "_total_";
                messagesSent += clientMessageCounter.RawValue;
            }

            return messagesSent;
        }

        static long GetFailuresTotalXRL()
        {
            int MessagingFDCount = Global.XEnv.GetServerListByComponent("xpnfd_messaging").Length;

            long failuresTotal = 0;
            for (int i = 0; i < MessagingFDCount; i++)
            {
                PerformanceCounter clientMessageCounter = new PerformanceCounter();
                clientMessageCounter.MachineName = Global.XEnv.GetServerListByComponent("xpnfd_messaging")[i];
                clientMessageCounter.CategoryName = "XBL Messaging FD - XRL";
                clientMessageCounter.CounterName = "Failures, Total";
                clientMessageCounter.InstanceName = "_total_";
                failuresTotal += clientMessageCounter.RawValue;
            }

            return failuresTotal;
        }

        static long GetSuccessRateAPI()
        {
            int MessagingFDCount = Global.XEnv.GetServerListByComponent("xpnfd_messaging").Length;

            long successRate = 0;
            for (int i = 0; i < MessagingFDCount; i++)
            {
                PerformanceCounter clientMessageCounter = new PerformanceCounter();
                clientMessageCounter.MachineName = Global.XEnv.GetServerListByComponent("xpnfd_messaging")[i];
                clientMessageCounter.CategoryName = "XBL Messaging FD - API";
                clientMessageCounter.CounterName = "Success Rate";
                clientMessageCounter.InstanceName = "_total_";
                successRate += clientMessageCounter.RawValue;
            }

            return successRate;
        }

        /// <summary>
        /// Sends 1 of each type of message and confirms that the totals are correct
        /// </summary>
        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public void SendEachMessageTypeXRL()
        {

            // Get the before perf counter numbers
            //
            long sumMessagesSentBefore = GetRequestsTotalXRL();
            long sumMessageFailuresBefore = GetFailuresTotalXRL();

            // Send a set number of messages
            //
            int totalMessagesSent = 0;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
            totalMessagesSent++;

            // Get the actual number of requests per message
            //
            totalMessagesSent *= REQUESTS_PER_MESSAGE;

            // Safety conscious!
            //
            Thread.Sleep(5000);

            // Get the after perf counter numbers
            //
            long sumMessagesSentAfter = GetRequestsTotalXRL();
            long sumMessageFailuresAfter = GetFailuresTotalXRL();

            Assert.IsTrue(sumMessagesSentAfter - sumMessagesSentBefore == totalMessagesSent, "Sent message totals wrong. Before: " + sumMessagesSentBefore + " After: " + sumMessagesSentAfter);
            Assert.IsTrue(sumMessageFailuresAfter - sumMessageFailuresBefore == 0, "There were message send failure! Before: " + sumMessageFailuresBefore + " After: " + sumMessageFailuresAfter);
        }

        /// <summary>
        /// Sends 1 system and confirms that the totals are correct
        /// </summary>
        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public void SendSystemMessageXRL()
        {

            // Get the before perf counter numbers
            //
            long sumMessagesSentBefore = GetRequestsTotalXRL();
            long sumMessageFailuresBefore = GetFailuresTotalXRL();

            // Send a set number of messages
            //
            int totalMessagesSent = 0;
            SendSystemMessage();
            totalMessagesSent++;

            totalMessagesSent *= REQUESTS_PER_SYSTEM_MESSAGE;

            Thread.Sleep(5000);

            // Get the after perf counter numbers
            //
            long sumMessagesSentAfter = GetRequestsTotalXRL();
            long sumMessageFailuresAfter = GetFailuresTotalXRL();

            Assert.IsTrue(sumMessagesSentAfter - sumMessagesSentBefore == totalMessagesSent, "Sent message totals wrong. Before: " + sumMessagesSentBefore + " After: " + sumMessagesSentAfter);
            Assert.IsTrue(sumMessageFailuresAfter - sumMessageFailuresBefore == 0, "There were message send failure! Before: " + sumMessageFailuresBefore + " After: " + sumMessageFailuresAfter);
        }

        /// <summary>
        /// Sends 1 of each type of message and confirms that the totals are correct
        /// </summary>
        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public void SendEachMessageTypeAPI()
        {

            // Get the before per counter numbers
            //
            long sumMessagesSentBefore = GetSuccessRateAPI();

            // Send a set number of messages
            //
            int totalMessagesSent = 0;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            totalMessagesSent++;
            General_Send_MessageType(XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
            totalMessagesSent++;

            totalMessagesSent *= REQUESTS_PER_MESSAGE;

            Thread.Sleep(5000);

            // Get the after perf counter numbers
            //
            long sumMessagesSentAfter = GetSuccessRateAPI();

            Assert.IsTrue(sumMessagesSentAfter - sumMessagesSentBefore == totalMessagesSent, "Sent message totals wrong. Before: " + sumMessagesSentBefore + " After: " + sumMessagesSentAfter);
        }

        /// <summary>
        /// Sends 1 system message and confirms that the totals are correct
        /// </summary>
        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public void SendSystemMessageAPI()
        {

            // Get the before per counter numbers
            //
            long sumMessagesSentBefore = GetSuccessRateAPI();

            // Send a set number of messages
            //
            int totalMessagesSent = 0;
            SendSystemMessage();
            totalMessagesSent++;

            totalMessagesSent *= REQUESTS_PER_SYSTEM_MESSAGE;

            Thread.Sleep(5000);

            // Get the after perf counter numbers
            //
            long sumMessagesSentAfter = GetSuccessRateAPI();

            Assert.IsTrue(sumMessagesSentAfter - sumMessagesSentBefore == totalMessagesSent, "Sent message totals wrong. Before: " + sumMessagesSentBefore + " After: " + sumMessagesSentAfter);
        }
    }
}
