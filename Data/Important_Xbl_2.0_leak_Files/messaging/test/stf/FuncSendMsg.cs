using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.UserAccount;
using xonline.common.protocol;
using xonline.common.user;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for SendMessage
    /// </summary>
    /// <remarks>
    /// <Description>
    ///     <p>
    ///     SendMessage provides a flexible server API for sending message to one or many recipients. The message
    ///     is delivered by fanning out delivery from the sender's server to all recipient's servers. When the message
    ///     arrives on the recipient server it is stored immediately to SQL. If the user is online a QVal is is sent
    ///     to the user via the periodic heartbeat.
    ///     </p>
    ///
    ///
    ///        <div class="test_data_label">
    ///            Supported External Message Flags:
    ///        </div>
    ///        <table class="test_data">
    ///         <tr><td>XONLINE_MSG_FLAG_REQUIRED               </td><td>0x00000001  </td><td>The user is required to read this message</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_RECOMMENDED            </td><td>0x00000002  </td><td>The user has a system recommended message</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_HAS_VOICE              </td><td>0x00000004  </td><td>This message contains a voice attachment</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_HAS_TEXT               </td><td>0x00000008  </td><td>This message contains a text body</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_READ                   </td><td>0x00000010  </td><td>This message has been read</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_NON_EXPORTABLE         </td><td>0x00000020  </td><td>This message should only be displayed on Xbox consoles, not the web</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_TEAM_CONTEXT           </td><td>0x00000040  </td><td>This message's sender context refers to a team ID</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_COMP_CONTEXT           </td><td>0x00000080  </td><td>This message's sender context refers to a competition event or entity ID</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_ALTERNATE_TITLE        </td><td>0x00000100  </td><td>This message is from an alternate Title of the currently logged on title (only available on Xbox consoles)</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_MARKETING              </td><td>0x00000200  </td><td>Used on title-sent messages to indicate the message is marketing-related and opt-in settings should be checked</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAGS_TITLE_RESERVED        </td><td>0xFF000000  </td><td>Flags reserved for title custom messages</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///            Supported Internal Message Flags:
    ///        </div>
    ///        <table class="test_data">
    ///            <tr><td>XONLINE_MSG_FLAG_SENDER_IS_FRIEND       </td><td>0x00800000  </td><td>Used by Notification to detect invites that should go to V1 clients, also used by clients to allow cross-title invites</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_RECV_DETAILS_NEEDED    </td><td>0x00200000  </td><td>Used by the client on received summaries to indicate that the title has requested downloading details</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAG_SEND_MSG_OWNED         </td><td>0x00200000  </td><td>Used by the client on message sends to indicate that the message handle is owned by the Send operation</td></tr>
    ///            <tr><td>XONLINE_MSG_FLAGS_RESERVED              </td><td>0x005FFC00  </td><td>Flags reserved for future use</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///        XONLINE_MSG_FLAGS_VALID_SEND_MASK (Valid flags for Send) combines:
    ///        </div>
    ///        <ul>
    ///            <li>XONLINE_MSG_FLAGS_TITLE_RESERVED</li>
    ///            <li>XONLINE_MSG_FLAG_NON_EXPORTABL</li>
    ///            <li>XONLINE_MSG_FLAG_REQUIRED</li>
    ///            <li>XONLINE_MSG_FLAG_RECOMMENDED</li>
    ///            <li>XONLINE_MSG_FLAG_HAS_VOICE</li>
    ///            <li>XONLINE_MSG_FLAG_HAS_TEXT</li>
    ///            <li>XONLINE_MSG_FLAG_TEAM_CONTEXT</li>
    ///            <li>XONLINE_MSG_FLAG_COMP_CONTEXT</li>
    ///            <li>XONLINE_MSG_FLAG_MARKETING</li>
    ///        </ul>
    ///
    ///        <div class="test_data_label">
    ///            XONLINE_MSG_FLAGS_TITLE_SETABLE These flags are valid for a message that
    ///            has already been sent (valid flags for SetFlags)
    ///        </div>
    ///        <ul>
    ///            <li>XONLINE_MSG_FLAG_READ</li>
    ///            <li>XONLINE_MSG_FLAGS_TITLE_RESERVED</li>
    ///        </ul>
    ///
    ///        <div class="test_data_label">
    ///            XONLINE_MSG_FLAGS_TITLE_CLEARABLE: These flags are clearable for a message
    ///            that has already been sent (valid for Setflags)
    ///        </div>
    ///        <ul>
    ///            <li>XONLINE_MSG_FLAGS_TITLE_RESERVED</li>
    ///        </ul>
    ///
    ///        <div class="test_data_label">
    ///            Test Methods
    ///        </div>
    ///
    ///        <p>
    ///     Positive cases check for success HRESULT and valid message IDs in the recipient results
    ///       as well as proper QVals received by logged on users.
    ///       </p>
    ///       <p>
    ///       Message contents are verified with QMSG_MESSAGE_DETAILS, QMSG_MESSAGE_SUMMARY, and QMSG_ENUM_MESSAGES by all recipients.
    ///       </p>
    ///       <p>
    ///       Negative Cases check for failure HRESULT that makes sense and is consistent with previous releases of the service.
    ///       </p>
    /// </Description>
    /// </remarks>
    //------------------------------------------------------------------------------
    // Generic types of messaging operation tests
    //------------------------------------------------------------------------------
    [TestGroup]
    public class FuncSendMsg_GenericCases : MessagingTestGroup
    {
        private void General_Send_MessageType(byte msgType)
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], msgType);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Send a custom title message")]
        public void P_Send_MessageType_TitleCustom()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Send a friend request message")]
        public void P_Send_MessageType_FriendRequest()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Send a game invitation")]
        public void P_Send_MessageType_GameInvite()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.SendGameInvite(u[0], u[1]);
        }

        [TestCase, Description("Send a recommended system message")]
        public void P_Send_MessageType_LiveMessageRecommended()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
        }

        [TestCase, Description("Send a required system message")]
        public void P_Send_MessageType_LiveMessageRequired()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_FLAG_REQUIRED | XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                null
                );
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Send a personal message")]
        public void P_Send_MessageType_Personal()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Send a quick chat invitation message")]
        public void P_Send_MessageType_QuickChat()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Send a video chat invitation message")]
        public void P_Send_MessageType_VideoChat()
        {
            General_Send_MessageType(XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Send a personal message to many users")]
        public void P_Send_Recipients_Many()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(3, true);
            MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1], u[2] }, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, null, 0, null);
        }

        [TestCase, Description("Send a personal message to the maximum number of recipients, all of whom are online")]
        public void P_Send_Recipients_Max_Online()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(XonPresNoti.MAX_MESSAGE_RECIPIENTS, true);

            MsgTestUtils.CreateAndSendMessage(sender, u, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, null, 0, null);
        }

        [TestCase, Description("Send a personal message to the maximum number of recipients, all of whom are offline")]
        public void P_Send_Recipients_Max_Offline()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(XonPresNoti.MAX_MESSAGE_RECIPIENTS, false);

            UserMessage msg = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msg.Send(sender, u);

            Thread.Sleep(10000);

            foreach(PNUser recipient in u)
                ValidateOfflineMessageReceived(recipient, sender, msg);
        }

        [TestCase, Description("Send a personal message to the maximum number of recipients, a mix of offline and online")]
        public void P_Send_Recipients_MixOnAndOffline()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(16, false);

            for(uint i = 0; i < u.Length; i += 2)
                MsgTestUtils.Fc.LogonUser(u[i]);

            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, u, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, null, 0, null);

            for (uint i = 1; i < u.Length; i += 2)
                ValidateOfflineMessageReceived(u[i], sender, msg);
        }

        [TestCase, Description("Send a personal message to many users, one of which doesn't exist")]
        public void P_Send_Recipients_OneDoesNotExist()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(3, true);

            u[1].UserId += 0x100000;

            UserMessage msg = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msg.Send(sender, u);

            PNConditionalWaitState wait = new PNConditionalWaitState();
            wait.AddRequiredMessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, sender, u[0]);
            wait.AddRequiredMessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, sender, u[2]);
            wait.WaitOnQValConditions();
        }

        [TestCase, Description("Send a personal message to many users, one of which is PUID 0"), Ignore("User ID zero causes assert in the INH")]
        public void P_Send_Recipients_OneInvalid()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(3, true);

            u[1].UserId = 0;

            UserMessage msg = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msg.Send(sender, u);

            PNConditionalWaitState wait = new PNConditionalWaitState();
            wait.AddRequiredMessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, sender, u[0]);
            wait.AddRequiredMessageType(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, sender, u[2]);
            wait.WaitOnQValConditions();
        }

        [TestCase, Description("Send a message and ensure the recipient gets an enumeration logon HRESULT")]
        public void P_Send_Recipient_AliveHR_OffThenOnline()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, false);
            MsgTestUtils.Fc.LogonUser(u[0]);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Corner case, the recipient is not online, we wait a max of
            // 60 seconds
            DateTime timeout = DateTime.Now.AddSeconds(60);
            uint hr = HResult.E_FAIL;
            while(DateTime.Now < timeout)
            {
                MsgTestUtils.Fc.LogoffUser(u[1]);
                hr = MsgTestUtils.Fc.LogonUser(u[1]);
                if(HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED == hr)
                {
                    break;
                }
                Thread.Sleep(250);
            }
            ValueCheck.TestHR("Logon HR existing message", HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED, hr);
        }

        [TestCase(58228), Description("Test Bug: This test expects a wrong value in the new presence code, there is no longer an alive cache hence " +
            "the error message is expected, tests need to be fixed for either reading the welcome message or expecting HAS_MESSAGE as an expected value")]
        public void P_Send_Recipient_AliveHR_OnThenOffline()
        {
            //PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            PNUser[] u = MsgTestUtils.CreateCleanUsers(2);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            MsgTestUtils.Fc.LogoffUser(u[1]);
            uint hr = MsgTestUtils.Fc.LogonUser(u[1]);
            ValueCheck.TestHR("Logon HR existing message", HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED, hr);
        }

        [TestCase, Description("Send persistent messages to a full inbox")]
        public void P_Send_MaxPersistent()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser user = MsgTestUtils.CreateCleanUser();
            UserMsgFolder inbox = new UserMsgFolder(user);

            // Fill the user's inbox with the maximum number of persistent messages
            MsgTestUtils.SendManyMessages(user, false, XonPresNoti.MAX_PERSISTENT_MESSAGES);
            inbox.LoadEx();
            ValueCheck.Test("Max persistent message Count", (ushort)XonPresNoti.MAX_PERSISTENT_MESSAGES, inbox.Count);

            // Send one more persistent message
            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, user, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            inbox.LoadEx();
            ValueCheck.Test("Max persistent message Count", (ushort)XonPresNoti.MAX_PERSISTENT_MESSAGES, inbox.Count);
            ValueCheck.IsTrue(inbox.ContainsMessage(msg.Recipients[0].msgId), "Extra message sent after hitting max persistent");

            // One transient message should not affect the messages
            msg = MsgTestUtils.SendGameInvite(sender, user);
            inbox.LoadEx();
            ValueCheck.Test("Inbox count max persist one transient", (ushort)(XonPresNoti.MAX_PERSISTENT_MESSAGES + 1), inbox.Count);
            ValueCheck.IsTrue(inbox.ContainsMessage(msg.ID), "Inbox contains new transient message");

            uint numPersistMsgs = 0;
            foreach (UserMessage inboxMsg in inbox.Inbox)
            {
                if (inboxMsg.Type != XonPresNoti.MSG_TYPE_GAME_INVITE)
                    numPersistMsgs++;
            }
            ValueCheck.Test("Number of persistent messages after one transient", numPersistMsgs, XonPresNoti.MAX_PERSISTENT_MESSAGES);

            // Max number of transient messages also should not affect the persistent messages
            MsgTestUtils.SendManyMessages(user, true, XonPresNoti.MAX_TRANSIENT_MESSAGES);
            inbox.LoadEx();
            ValueCheck.Test("Inbox count max persist max transient", XonPresNoti.MAX_NUM_MESSAGES, inbox.Count);

            numPersistMsgs = 0;
            foreach (UserMessage inboxMsg in inbox.Inbox)
            {
                if (inboxMsg.Type != XonPresNoti.MSG_TYPE_GAME_INVITE)
                    numPersistMsgs++;
            }
            ValueCheck.Test("Number of persistent messages after max transient", numPersistMsgs, XonPresNoti.MAX_PERSISTENT_MESSAGES);
        }

        private UserMessage FindMessageDeleteCandidate(UserMsgFolder msgFolder, uint titleId, PNUser sender)
        {
            UserMessage[] candidates = new UserMessage[4];
            uint numTitleMessages = 0, numSenderMessages = 0;

            // 0 - Title and Sender match
            // 1 - Title only
            // 2 - Sender only
            // 3 - Neither (oldest overall)

            foreach (UserMessage msg in msgFolder.Inbox)
            {
                // The counts determine which message we return at the end
                if (msg.SenderID == sender.UserId)
                    numSenderMessages++;

                if (msg.TitleID == titleId)
                    numTitleMessages++;

                if (msg.SenderID == sender.UserId)
                {
                    if (candidates[0] == null || candidates[0].SentTime > msg.SentTime)
                        candidates[0] = msg;

                    if (candidates[2] == null || candidates[2].SentTime > msg.SentTime)
                        candidates[2] = msg;
                }
                else if (msg.TitleID == titleId)
                {
                    if (candidates[0] == null || candidates[0].SentTime > msg.SentTime)
                        candidates[0] = msg;

                    if (candidates[1] == null || candidates[1].SentTime > msg.SentTime)
                        candidates[1] = msg;
                }

                // Always update the oldest message
                if (candidates[3] == null || candidates[3].SentTime > msg.SentTime)
                {
                    candidates[3] = msg;
                }
            }

            if (numTitleMessages > 10)
            {
                if (numSenderMessages > 10)
                    return candidates[0];
                else
                    return candidates[1];
            }
            else if (numSenderMessages > 10)
                return candidates[2];
            else
                return candidates[3];
        }

        private void PersistentPushRule(UserMsgFolder msgFolder, uint titleId, PNUser sender)
        {
            UserMessage msgToDelete = FindMessageDeleteCandidate(msgFolder, titleId, sender);
            ValueCheck.TestNotNull("Oldest Message", msgToDelete);

            UserMessage msgToSend = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msgToSend.TitleID = titleId;
            msgToSend.Send(msgFolder.Owner);
            MsgTestUtils.EnsureDelivery(msgToSend);

            msgFolder.LoadEx();

            ValueCheck.Test("Inbox Count", (ushort)XonPresNoti.MAX_PERSISTENT_MESSAGES, msgFolder.Count);
            ValueCheck.IsTrue(msgFolder.ContainsMessage(msgToSend.Recipients[0].msgId), "Inbox Contains New Message");
            MsgTestUtils.VerifyMessageIsGone(msgFolder.Owner, msgToDelete.ID);
        }

        // Test the logic that determines which message to evoke when the user has
        // the maximum number of persistent messages.
        [TestCase, Description("Validate eviction rules when a new message is received for a full inbox")]
        public void P_Send_MaxPersistent_PushRules()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(3, true);
            UserMsgFolder msgFolder = new UserMsgFolder(u[0]);

            u[1].Xbox.ChangeTitle(u[1].Xbox.TitleId + 1);
            u[2].Xbox.ChangeTitle(u[1].Xbox.TitleId + 2);

            // Fill the user's inbox with 5 messages from senderA/titleA and
            // the rest from senderB/titleB
            for (int i = 0; i < 5; ++i)
            {
                UserMessage msg = MsgTestUtils.CreateMessage(u[1], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                msg.Send(u[0]);
                MsgTestUtils.EnsureDelivery(msg);
                Thread.Sleep(2000);
            }

            for (int i = 0; i < XonPresNoti.MAX_PERSISTENT_MESSAGES - 5; ++i)
            {
                UserMessage msg = MsgTestUtils.CreateMessage(u[2], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                msg.Send(u[0]);
                MsgTestUtils.EnsureDelivery(msg);

                // Ensure the first few messages have distinct sent times
                if (i < 5)
                    Thread.Sleep(2000);
            }

            msgFolder.LoadEx();
            ValueCheck.Test("Initial count", (ushort)XonPresNoti.MAX_PERSISTENT_MESSAGES, msgFolder.Count);

            // RULE 1 - Title > 10, Sender > 10
            PersistentPushRule(msgFolder, u[2].Xbox.TitleId, u[2]);

            // RULE 2 - Title > 10, Sender <= 10
            PersistentPushRule(msgFolder, u[2].Xbox.TitleId, u[1]);

            // RULE 3 - Title <= 10, Sender > 10
            PersistentPushRule(msgFolder, u[1].Xbox.TitleId, u[2]);

            // RULE 4 - Title <= 10, Sender <= 10
            PersistentPushRule(msgFolder, u[1].Xbox.TitleId, u[1]);
        }

        [TestCase(58228), Description("Test Bug: This test expects a wrong value in the new presence code, the extra message received is the " +
            "welcome message, tests need to be fixed for either reading the welcome message or expecting one more as an expected value")]
        public void P_Send_MaxTransient()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser(); // MsgTestUtils.Fc.CreateUser(true);
            PNUser user = MsgTestUtils.CreateCleanUser(); // MsgTestUtils.Fc.CreateUser(true);
            UserMsgFolder inbox = new UserMsgFolder(user);

            // Send the maximum number of transient messages
            MsgTestUtils.SendManyMessages(user, true, XonPresNoti.MAX_TRANSIENT_MESSAGES);
            inbox.Load2();
            ValueCheck.Test("Inbox count with max invites", (ushort)XonPresNoti.MAX_TRANSIENT_MESSAGES, inbox.Count);

            // One more transient
            UserMessage msg = MsgTestUtils.SendGameInvite(sender, user);
            inbox.Load2();
            ValueCheck.Test("Transient count after one more", (ushort)XonPresNoti.MAX_TRANSIENT_MESSAGES, inbox.Count);
            ValueCheck.IsTrue(inbox.ContainsMessage(msg.ID), "New message still there");

            // Send a single persistent message
            msg = MsgTestUtils.CreateAndSendMessage(sender, user, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            inbox.Load2();
            ValueCheck.Test("Max transient plus one persistent", (ushort)(XonPresNoti.MAX_TRANSIENT_MESSAGES + 1), inbox.Count);

            // Send the maximum number of persistent messages
            MsgTestUtils.SendManyMessages(user, false, XonPresNoti.MAX_PERSISTENT_MESSAGES);
            inbox.Load2();
            ValueCheck.Test("Max invites and persistent messages", (ushort)XonPresNoti.MAX_NUM_MESSAGES, inbox.Count);

            uint numTransientMsgs = 0;
            foreach (UserMessage inboxMsg in inbox.Inbox)
            {
                if (inboxMsg.Type == XonPresNoti.MSG_TYPE_GAME_INVITE)
                    numTransientMsgs++;
            }
            ValueCheck.Test("Number of transient messages after max persistent", numTransientMsgs, XonPresNoti.MAX_TRANSIENT_MESSAGES);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Send a message while specifying a bogus gamertag in the parameters")]
        public void P_Send_Gamertag_Spoof()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msg.SenderName = "LOLLERSKATESONE";

            msg.Send(recipient);

            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            UserMessage msgReceive = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, msg.SenderID, msg.Context, 60);

            ValueCheck.Test("Sender Gamertag", sender.Name, msgReceive.SenderName);
        }

        [TestCase, Description("Send a message via the datacenter port while specifying a bogus gamertag in the parameters")]
        public void P_Send_Gamertag_Spoof_DCPort()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser recipient = MsgTestUtils.Fc.CreateUser(true);

            UserMessage msg = MsgTestUtils.CreateMessage(sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            msg.SenderName = "LOLLERSKATESONE";

            msg.Send(recipient, PNRequestMsg.FDPort.Messaging_DC);

            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            UserMessage msgReceive = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, msg.SenderID, msg.Context, 60);

            ValueCheck.Test("Sender Gamertag", sender.Name, msgReceive.SenderName);
        }

        [TestCase, Description("Send messages with an expiration greater than allowed, ensure it is reset to the allowed max")]
        public void P_Send_Expiration_Cap()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

            byte[] msgTypes = new byte[] {
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE,
                XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE
            };

            foreach (byte msgType in msgTypes)
            {
                UserMessage msg = MsgTestUtils.CreateMessage(u[0], msgType, null, ushort.MaxValue - 6, null);
                msg.Send(u[1]);
                MsgTestUtils.WaitForMessageDelivery(msg);

                UserMsgFolder msgFolder = new UserMsgFolder(u[1]);
                msgFolder.LoadEx();

                ValueCheck.TestNotNull("Message Exists", msgFolder[msg.Recipients[0].msgId]);

                // Expiration value should reset to the default
                ValueCheck.Test(
                    "Received Expiration",
                    XonPresNoti.GetDefaultExpirationForMsgType(msgType),
                    msgFolder[msg.Recipients[0].msgId].ExpireMinutes
                    );
            }
        }

        [TestCase, Description("Send a message to yourself")]
        public void P_Send_Recipient_One_Self()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(true);

            MsgTestUtils.CreateAndSendMessage(user, user, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, Description("Send a message to yourself and someone else")]
        public void P_Send_Recipient_Two_SelfAndOther()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

            MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[0], u[1] }, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, Description("Send a message to yourself and a few other people")]
        public void P_Send_Recipients_Many_OneSelf()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(5, true);
            u[2] = sender;

            MsgTestUtils.CreateAndSendMessage(sender, u, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }

        [TestCase, Description("Send a message to many people, some of which are duplicate in the recipient list")]
        public void P_Send_Recipients_Many_SomeDuplicates()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser(); //MsgTestUtils.Fc.CreateUser(true);
            PNUser[] u = MsgTestUtils.CreateCleanUsers(5);

            u[1] = u[2];

            MsgTestUtils.CreateAndSendMessage(sender, u, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
        }
    }

    //------------------------------------------------------------------------------
    // Message property tests
    //------------------------------------------------------------------------------
    [TestGroup]
    public class FuncSendMsg_Properties : MessagingTestGroup
    {
        PNUser []_u;

        protected override void OnSetup()
        {
            _u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
        }

        protected override void OnTearDown()
        {
            foreach(PNUser u in _u)
            {
                MsgTestUtils.Fc.LogoffUser(u);
            }
            _u = null;
        }

        [TestCase, Description("Send a message with a null property")]
        public void P_Send_Property_Null()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_NULL << 8 | 1);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a byte property" )]
        public void P_Send_Property_Byte()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I1 << 8 | 1, (byte)0xab);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a word property")]
        public void P_Send_Property_Word()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I2 << 8 | 1, (ushort)0xabcd);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a DWORD property")]
        public void P_Send_Property_Dword()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I4 << 8 | 1, (uint)0xabcdef6);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a QWORD property")]
        public void P_Send_Property_Qword()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I8 << 8 | 1, (ulong)0xaaaabbbbccccdddd);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a string property")]
        public void P_Send_Property_String()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_STRING << 8 | 1, (string)"This is a test of the string property");
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a filetime property")]
        public void P_Send_Property_Filetime()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_FILETIME << 8 | 1, DateTime.Now);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a binary property")]
        public void P_Send_Property_Binary()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BINARY << 8 | 1, new byte[] { 0x00, 0x01, 0x02, 0x04, 0xa0, 0xb0, 0xc0, 0xd0 });
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with an attachment")]
        public void P_Send_Property_Attachment()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_ATTACHMENT << 8 | 1, 1024, 0, "http://attach/url/property_test");
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a boolean property")]
        public void P_Send_Property_Bool()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BOOL << 8 | 1, true);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with a string ID property")]
        public void P_Send_Property_StringID()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_STRING_ID << 8 | 1, (uint)123);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with one of each type of property")]
        public void P_Send_Properties_All()
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_NULL << 8 | 1);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I1 << 8 | 2, (byte)0xab);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I2 << 8 | 3, (ushort)0xabcd);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I4 << 8 | 4, (uint)0xabcdef6);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_I8 << 8 | 5, (ulong)0xaaaabbbbccccdddd);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_STRING << 8 | 6, (string)"This is a test of the string property");
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_FILETIME << 8 | 7, DateTime.Now);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BINARY << 8 | 8, new byte[] { 0x00, 0x01, 0x02, 0x04, 0xa0, 0xb0, 0xc0, 0xd0 });
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_ATTACHMENT << 8 | 9, 1024, 0, "http://attach/url/property_test");
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BOOL << 8 | 10, true);
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_STRING_ID << 8 | 11, (uint)123);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }

        [TestCase, Description("Send a message with the maximum size of details")]
        public void P_Send_Details_MaxSize()
        {
            byte []data = RandomEx.GlobalRandGen.GenerateRandomBlob(
                (int)(XonPresNoti.MAX_MESSAGE_DETAILS - MsgProperty.size - 4 - 2) // 4 bytes for schema version, 2 bytes for data blob length
                );

            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BINARY << 8 | 1, data);
            MsgTestUtils.CreateAndSendMessage(_u[0], new PNUser[] { _u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
        }
    }

    //------------------------------------------------------------------------------
    // Title custom message tests
    //------------------------------------------------------------------------------
    [TestGroup]
    public class FuncSendMsg_TitleCustom : MessagingTestGroup
    {
        [TestCase, Description("Send a custom message with voice")]
        public void P_Send_CustomMessage_Voice()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgDetails details = MsgTestUtils.CreateDetails(MessageDetailTypes.XenonVoice);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_HAS_VOICE,
                0,
                details
                );
        }

        [TestCase, Description("Send a title custom message to a user of an alternate title ID")]
        public void P_Send_CustomMessage_AltTitle()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, false);
            u[1].Xbox.ChangeTitle(u[1].Xbox.TitleId + 1);
            GlobalFakeSG.FakeSG.SetAltTitles(
                u[1].Xbox.XboxId,
                new uint[] { u[1].Xbox.TitleId - 1, u[1].Xbox.TitleId + 10, 0, 0 }
                );
            MsgTestUtils.Fc.LogonUser(u[0]);
            MsgTestUtils.Fc.LogonUser(u[1]);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Send a custom message to a user playing a title of the same publisher")]
        public void P_Send_CustomMessage_SamePublisher()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, false);
            u[0].Xbox.ChangeTitle(0xaaaa0000 | (0x0000ffff & (u[1].Xbox.TitleId + 1)));
            MsgTestUtils.Fc.LogonUser(u[0]);
            u[1].Xbox.ChangeTitle(0xaaaa0000 | (0x0000ffff & (u[1].Xbox.TitleId + 4)));
            MsgTestUtils.Fc.LogonUser(u[1]);
            MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
        }

        [TestCase, Description("Send a custom message with text")]
        public void P_Send_CustomMessage_Text()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.Text)
                );
        }

        [TestCase, Description("Send a custom message marked as non-exportable")]
        public void P_Send_CustomMessage_NonExportable()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_NON_EXPORTABLE | XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.Text)
                );
        }

        [TestCase, Description("Send a custom message with all title reserved flags set")]
        public void P_Send_CustomMessage_AllTitleReservedBits()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAGS_TITLE_RESERVED | XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.Text)
                );
        }

        [TestCase, Description("Send a custom message with a custom expiration time")]
        public void P_Send_CustomMessage_CustomExpiration()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, null, 13, null);
        }
    }

    [TestGroup]
    public class FuncSendMsg_FriendRequest : MessagingTestGroup
    {
        [TestCase, Description("Send a friend request with just text")]
        public void P_Send_FriendRequest_Text()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.Text)
                );
        }

        [TestCase, Description("Send a friend request with Xbox 1 voice data")]
        public void P_Send_FriendRequest_XboxVoice()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_FLAG_HAS_VOICE,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.XboxVoice)
                );
        }

        [TestCase, Description("Send a friend request with Xbox 360 voice data")]
        public void P_Send_FriendRequest_XenonVoice()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_FLAG_HAS_VOICE,
                0,
                MsgTestUtils.CreateDetails(MessageDetailTypes.XenonVoice)
                );
        }
    }

    [TestGroup]
    public class FuncSendMsg_GameInvite : MessagingTestGroup
    {
        [TestCase, Description("Send a game invite with only context data")]
        public void P_Send_GameInvite_ContextOnly()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            SendGameInvite(u[0], u[1], 0xaaaabbbbccccdddd, 0x1111222233334444, 0, MsgDetails.CreateBlank());
        }

        [TestCase, Description("Send a game invite with text data")]
        public void P_Send_GameInvite_Text()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            SendGameInvite(u[0], u[1], 0xaaaabbbbccccdddd, 0x1111222233334444, XonPresNoti.MSG_FLAG_HAS_TEXT, MsgTestUtils.CreateDetails(MessageDetailTypes.Text));
        }

        [TestCase, Description("Send a game invite with Xbox 1 voice data")]
        public void P_Send_GameInvite_XenonVoice()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            SendGameInvite(u[0], u[1], 0xaaaabbbbccccdddd, 0x1111222233334444, XonPresNoti.MSG_FLAG_HAS_VOICE, MsgTestUtils.CreateDetails(MessageDetailTypes.XenonVoice));
        }
    }

    //------------------------------------------------------------------------------
    // Tool generated live messaging (marketing or otherwise)
    //------------------------------------------------------------------------------
    [TestGroup]
    public class FuncSendMsg_LiveMessage : MessagingTestGroup
    {
        [TestCase, Description("Send a required system message with text data")]
        public void P_Send_Live_Required()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_REQUIRED,
                0,
                null
                );
        }

        [TestCase, Description("Send a system message marked as both required and recommended")]
        public void P_Send_Live_RecomendedAndRequired()
        {
            PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
            MsgTestUtils.CreateAndSendMessage(
                u[0],
                new PNUser[] { u[1] },
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_FLAG_REQUIRED | XonPresNoti.MSG_FLAG_RECOMMENDED | XonPresNoti.MSG_FLAG_HAS_TEXT,
                0,
                null
                );
        }
    }

    [TestGroup]
    public class FuncSendMsg_PartyInvite : MessagingTestGroup
    {
        [TestCase, Description("Send a party invite to a user of a PC build that can accept party invites")]
        public void P_Send_PartyInvite_Mainline_PC()
        {
            PNUser sender = MsgTestUtils.Fc.CreateUser(true, FriendsCommon.DefaultXenonTitleId, ClientVersions.LatestXenonClientVersion, true);
            PNUser receiver = MsgTestUtils.Fc.CreateUser(true, FriendsCommon.DefaultXenonTitleId, ClientVersions.LatestPCClientVersion, CSGInfo.ClientType.PC);
            MsgTestUtils.CreateAndSendMessage(sender, receiver, XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
        }

        [TestCase(58228), Description("Test Bug: This test expects a wrong value in the new presence code, there is no longer an alive cache hence " +
            "the error message is expected, tests need to be fixed for either reading the welcome message or expecting HAS_MESSAGE as an expected value")]
        public void P_Send_PartyInvite_TargetOnlineTransitions()
        {
            //PNUser sender = MsgTestUtils.Fc.CreateUser(true, FriendsCommon.DefaultXenonTitleId, ClientVersions.LatestXenonClientVersion, true);
            PNUser sender = MsgTestUtils.CreateCleanUser();
            //SystemMsgFolder.DeleteAll(sender.Xbox.TitleId, SystemMessage.RevokeAlso.Yes);
            PNUser receiver = MsgTestUtils.CreateCleanUser(); //MsgTestUtils.Fc.CreateUser(true, FriendsCommon.DefaultXenonTitleId, ClientVersions.LatestXenonClientVersion, true);
            //SystemMsgFolder.DeleteAll(receiver.Xbox.TitleId, SystemMessage.RevokeAlso.Yes);
            MsgTestUtils.Fc.LogoffUser(receiver);
            UserMessage msg = MsgTestUtils.CreateAndSendMessage(sender, receiver, XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
            ValidateOfflineMessageReceived(receiver, sender, msg);
        }
    }

        [TestGroup]
        public class FuncSendMsg_NegativeCases : MessagingTestGroup
        {
            [TestCase, Description("Send a non-custom message flagged as non-exportable")]
            public void N_Send_Flagged_NonExportable_NotTitleCustom()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                byte[] msgTypes = new byte[] {
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE,
                XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE
            };

                foreach (byte msgType in msgTypes)
                {
                    try
                    {
                        MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, msgType, XonPresNoti.MSG_FLAG_NON_EXPORTABLE, 0, MsgDetails.CreateBlank());
                        throw new UnexpectedTestResultException("Send should not have succeeded");
                    }
                    catch (HResultException hrEx)
                    {
                        ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                    }
                }
            }

            [TestCase, Description("Send to a user that does not exist")]
            public void N_Send_User_DoesNotExist()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].UserId += 0x10000;

                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_NO_SUCH_USER, hrEx.HR);
                }
            }

            [TestCase, Ignore("Causes assert in Presence INH"), Description("Send to PUID 0")]
            public void N_Send_User_Zero()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].UserId = 0;

                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send to a user with an invalid PUID")]
            public void N_Send_User_Invalid()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].UserId = ulong.MaxValue;

                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_NO_SUCH_USER, hrEx.HR);
                }
            }

            [TestCase, Description("Send to a user with an nonexistant user")]
            public void N_Send_User_NonexistantUser()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].UserId = ulong.MaxValue-1; // I don't want an invalid user, I want a nonexistant user

                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_NO_SUCH_USER, hrEx.HR);
                }
            }

            [TestCase, Description("Send a non-system message with both recommended and required flags")]
            public void N_Send_Flagged_RecomendedAndRequired_NonLive()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].Xbox = null;

                UserMessage msg = MsgTestUtils.CreateMessage(
                    u[0],
                    XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                    XonPresNoti.MSG_FLAG_REQUIRED | XonPresNoti.MSG_FLAG_RECOMMENDED,
                    0,
                    MsgDetails.CreateBlank()
                    );

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a non-system messaged flagged as required")]
            public void N_Send_Flagged_Required_NonLive()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].Xbox = null;

                UserMessage msg = MsgTestUtils.CreateMessage(
                    u[0],
                    XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                    XonPresNoti.MSG_FLAG_REQUIRED,
                    0,
                    MsgDetails.CreateBlank()
                    );

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a non-system message flagged as recommended")]
            public void N_Send_Flagged_Recomended_NonLive()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                u[1].Xbox = null;

                UserMessage msg = MsgTestUtils.CreateMessage(
                    u[0],
                    XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                    XonPresNoti.MSG_FLAG_RECOMMENDED,
                    0,
                    MsgDetails.CreateBlank()
                    );

                try
                {
                    msg.Send(u[1]);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase(47471), Ignore, Description("Send a message with the voice flag but without voice data")]
            public void N_Send_Flagged_Voice_DataMissing()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, XonPresNoti.PROP_VOICE_DATA_CODEC_WMAVOICE_V90);
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (uint)10);

                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_HAS_VOICE, 0, details);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (InvalidMsgPropertyException)
                {
                    // Expected
                }
            }

            [TestCase(47471), Ignore, Description("Send a message with the voice flag but missing the voice codec data")]
            public void N_Send_Flagged_Voice_CodecMissing()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA, 1024, 0, "http://fakeattach/xenon_voice_data");
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (uint)10);

                MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_HAS_VOICE, 0, details);
            }

            [TestCase(47471), Ignore, Description("Send a message with the voice flag but missing the voice duration data")]
            public void N_Send_Flagged_Voice_DurationMissing()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA, 1024, 0, "http://fakeattach/xenon_voice_data");
                details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, XonPresNoti.PROP_VOICE_DATA_CODEC_WMAVOICE_V90);

                MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_HAS_VOICE, 0, details);
            }

            [TestCase(47471), Ignore, Description("Send a message with the text flag but missing the text data")]
            public void N_Send_Flagged_Text_TextMissing()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_TEXT_LANGUAGE, (uint)1);

                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_HAS_TEXT, 0, details);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (InvalidMsgPropertyException)
                {
                    // Expected
                }
            }

            [TestCase(47471), Ignore, Description("Send a message with the text flag but missing the language data")]
            public void N_Send_Flagged_Text_LanguageMissing()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_TEXT, RandomEx.GlobalRandGen.GenerateRandomString((int)XonPresNoti.MAX_SUBJECT_SIZE));
                MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_HAS_TEXT, 0, details);
            }

            [TestCase, Description("Send a message with the read flag")]
            public void N_Send_Flagged_Read()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, XonPresNoti.MSG_FLAG_READ, 0, MsgDetails.CreateBlank());
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a message with a flag that isn't in MSG_FLAGS_VALID_SEND_MASK")]
            public void N_Send_Flagged_RandomInvalid()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                for (int i = 1; i < 32; ++i)
                {
                    uint? flag = (uint)(1 << i);

                    if ((flag & XonPresNoti.MSG_FLAGS_VALID_SEND_MASK) != 0)
                        continue;

                    Global.RO.Info("Sending with invalid flag {0:X08}", flag);

                    try
                    {
                        MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, flag, 0, MsgDetails.CreateBlank());
                        throw new UnexpectedTestResultException("Send should not have succeeded");
                    }
                    catch (HResultException hrEx)
                    {
                        ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                    }
                }
            }

            [TestCase, Description("Send a message with a title ID of 0")]
            public void N_Send_TitleId_Zero()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                msg.TitleID = 0;

                QMsgSendMsg msgSend = new QMsgSendMsg(msg, new ulong[] { u[1].UserId });
                PNMsg reply;
                msgSend.TransactFD(out reply);

                ValueCheck.Test("Reply Data Type", typeof(QSendMsgReplyMsgData).Name, reply.Data.GetType().Name);
                QSendMsgReplyMsgData replyData = (QSendMsgReplyMsgData)(reply.Data);
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, replyData.hr);
            }

            [TestCase, Description("Send a message with too many bytes of detail data")]
            public void N_Send_Details_TooLarge()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                byte[] data = RandomEx.GlobalRandGen.GenerateRandomBlob((int)(XonPresNoti.MAX_MESSAGE_DETAILS));

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BINARY << 8 | 1, data);

                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a message with too many properties set")]
            public void N_Send_Properties_TooMany()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                MsgDetails details = MsgDetails.CreateBlank();

                for (int i = 0; i < 256; ++i)
                    details.AddProperty((ushort)(XonPresNoti.MSG_PROP_TYPE_NULL << 8 | i));

                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a message with multiple properties sharing the same property index")]
            public void N_Send_Properties_DuplicateIndex()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);

                MsgDetails details = MsgDetails.CreateBlank();
                details.AddProperty(XonPresNoti.MSG_PROP_TYPE_NULL << 8 | 1);
                details.AddProperty(XonPresNoti.MSG_PROP_TYPE_BOOL << 8 | 1, false);

                try
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, details);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase, Description("Send a message with no recipients")]
            public void N_Send_Reipients_None()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                UserMessage msg = MsgTestUtils.CreateMessage(u[0], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                QMsgSendMsg msgSend = new QMsgSendMsg(msg, new ulong[] { });
                PNMsg reply;
                msgSend.TransactFD(out reply);

                ValueCheck.Test("Reply Data Type", typeof(QSendMsgReplyMsgData).Name, reply.Data.GetType().Name);
                QSendMsgReplyMsgData replyData = (QSendMsgReplyMsgData)(reply.Data);
                ValueCheck.TestHR("Reply HRESULT", HResult.E_INVALIDARG, replyData.hr);
            }

            [TestCase, Description("Send a message to more recipients than allowed")]
            public void N_Send_Recipients_TooMany()
            {
                PNUser sender = MsgTestUtils.Fc.CreateUser(true);
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(XonPresNoti.MAX_MESSAGE_RECIPIENTS + 1, false);

                try
                {
                    MsgTestUtils.CreateAndSendMessage(sender, u, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                    throw new UnexpectedTestResultException("Send should not have succeeded");
                }
                catch (HResultException hrEx)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.E_INVALIDARG, hrEx.HR);
                }
            }

            [TestCase(47471), Ignore, Description("Send a game invitation with no properties")]
            public void N_Send_GameInvite_NoProperties()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                MsgDetails msgDetails = MsgDetails.CreateBlank();
                u[0].Invite2(new PNUser[] { u[1] }, RandomEx.GlobalRandGen.NextUlong(), RandomEx.GlobalRandGen.NextUlong(), 0, msgDetails);
            }

            [TestCase(47471), Ignore, Description("Send a system message with no properties")]
            public void N_Send_LiveMessage_NoProperties()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                MsgTestUtils.CreateAndSendMessage(u[0], new PNUser[] { u[1] }, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, null, 0, MsgDetails.CreateBlank());
            }

            [TestCase, Description("Send a message with an unknown message type")]
            public void N_Send_UnknownMessageType()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                byte type = 0xFF; // This should not exist as a message type

                try
                {
                    // Create some stuff to put in the message
                    MsgDetails msgDetails = MsgDetails.CreateBlank();
                    ulong context = RandomEx.GlobalRandGen.NextUlong();
                    uint msgFlags = 0;

                    // Create the message
                    UserMessage msg = UserMessage.Create(u[0], type, context, msgFlags, 0, msgDetails);

                    // Send it out into the ether
                    msg.Send(u[0], u[1]);

                    // Did this work?  Oh no!
                    throw new UnexpectedTestResultException("An unknown message type successfully sent!  Doh!");
                }
                catch (HResultException ex)
                {
                    if (ex.HR != HResult.E_INVALIDARG)
                    {
                        ValueCheck.IsTrue(false, "UnknownMessageType didn't return the correct HR!  Actual: " + ex.HR);
                    }
                }
            }
        }

        //------------------------------------------------------------------------------
        // Generic types of messaging operation tests
        //------------------------------------------------------------------------------
        [TestGroup]
        public class FuncSendMsg_ThrottleCases : MessagingTestGroup
        {
            [TestCase, Description("Send to more than 2500 recipients in a 24 hour period")]
            public void P_Send_Throttled_Recipients()
            {
                PNUser sender = MsgTestUtils.Fc.CreateUser(true);
                PNUser[] dst = MsgTestUtils.Fc.CreateXenonUsers(100, false);

                MsgTestUtils.LogonRandomUsers(dst, 40);

                // 2500 recipients
                for (int i = 0; i < 25; ++i)
                    MsgTestUtils.CreateAndSendMessage(sender, dst, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    // this will put us over the limit
                    MsgTestUtils.CreateAndSendMessage(sender, dst, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                    throw new UnexpectedTestResultException("This send should have been throttled");
                }
                catch (HResultException e)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.XONLINE_E_MESSAGE_THROTTLED, e.HR);
                }
            }

            [TestCase, Description("Send to just under 2500 recipients and then try to send a batch that will bring the total over 2500")]
            public void P_Send_Throttled_Recipients_MiddleSend()
            {
                PNUser sender = MsgTestUtils.Fc.CreateUser(true);
                PNUser[] dst = MsgTestUtils.Fc.CreateXenonUsers(100, false);
                PNUser[] dst2 = MsgTestUtils.Fc.CreateXenonUsers(50, false);

                MsgTestUtils.LogonRandomUsers(dst, 40);
                MsgTestUtils.LogonRandomUsers(dst2, 20);

                // 2450 recipients (limit is 2500)
                for (int i = 0; i < 24; ++i)
                    MsgTestUtils.CreateAndSendMessage(sender, dst, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                MsgTestUtils.CreateAndSendMessage(sender, dst2, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    // this will put us over the limit
                    MsgTestUtils.CreateAndSendMessage(sender, dst, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                    throw new UnexpectedTestResultException("This send should have been throttled");
                }
                catch (HResultException e)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.XONLINE_E_MESSAGE_THROTTLED, e.HR);
                }

                // this should succeed because its below the limit of recips remaining
                MsgTestUtils.CreateAndSendMessage(sender, dst2, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);

                try
                {
                    // this will put us over the limit
                    MsgTestUtils.CreateAndSendMessage(sender, dst2, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                    throw new UnexpectedTestResultException("This send should have been throttled");
                }
                catch (HResultException e)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.XONLINE_E_MESSAGE_THROTTLED, e.HR);
                }

            }

            [TestCase, Description("Send more than the maximum allowed messages for a 24 hour period")]
            public void P_Send_Throttled_MessageSent()
            {
                PNUser[] u = MsgTestUtils.Fc.CreateXenonUsers(2, true);
                for (uint iMessage = 0; iMessage < MsgTestUtils.MessagingDailySends; iMessage++)
                {
                    MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                }
                try
                {
                    // try and send one more
                    MsgTestUtils.CreateAndSendMessage(u[0], u[1], XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
                    throw new UnexpectedTestResultException("This send should have been throttled");
                }
                catch (HResultException e)
                {
                    ValueCheck.TestHR("Send HRESULT", HResult.XONLINE_E_MESSAGE_THROTTLED, e.HR);
                }
            }
        }

        [TestGroup]
        public class FuncSendMsg_Privacy : MessagingTestGroup
        {
            [TestCase, Description("Send a message to a friend that only accepts messages from friends")]
            public void P_Send_FriendOnlyAcceptsFriends()
            {
                PNUser sender = MsgTestUtils.Fc.CreateUser(true);
                PNUser friend = MsgTestUtils.Fc.CreateUser(true);

                sender.AddBuddy(friend);
                friend.AcceptBuddy(sender);

                // Make friend only accept messages from friends
                SetPrivileges(
                    friend,
                    new uint[] { XOn.XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY },
                    new uint[] { XOn.XPRIVILEGE_COMMUNICATIONS }
                    );

                MsgTestUtils.CreateAndSendMessage(sender, friend, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            }

            /// <summary>
            /// Actually sets the privileges for the user
            /// </summary>
            private static void SetPrivileges(PNUser user, uint[] grantPrivileges, uint[] restrictPrivileges)
            {
                // Create a grant request
                XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();
                request.UserPuid = user.UserId;
                request.Source = "STF-PRES-FPC";

                ServerTestFramework.LiveService.UserAccount.UserPrivileges grants = new ServerTestFramework.LiveService.UserAccount.UserPrivileges();
                ServerTestFramework.LiveService.UserAccount.UserPrivileges restrictions = new ServerTestFramework.LiveService.UserAccount.UserPrivileges();

                // Populate the new requested privileges
                foreach (uint priv in grantPrivileges)
                {
                    grants[(int)priv] = true;
                }

                foreach (uint priv in restrictPrivileges)
                {
                    restrictions[(int)priv] = true;
                }

                request.UserGrantPrivileges = grants.ToArray();
                request.UserRestrictPrivileges = restrictions.ToArray();
                request.ExecuteSafe();
            }

            [TestCase, Description("Send a message to a nonfriend that only accepts messages from friends")]
            public void P_Send_NonFriendOnlyAcceptsFriends()
            {
                PNUser sender = MsgTestUtils.Fc.CreateUser(true);
                PNUser nonFriend = MsgTestUtils.Fc.CreateUser(true);

                // Make nonFriend only accept messages from friends
                SetPrivileges(
                    nonFriend,
                    new uint[] { XOn.XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY },
                    new uint[] { XOn.XPRIVILEGE_COMMUNICATIONS }
                    );

                try
                {
                    MsgTestUtils.CreateAndSendMessage(sender, nonFriend, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
                    throw new UnexpectedTestResultException("Sending to a nonfriend succeeded and wasn't supposed to!");
                }
                catch (HResultException ex)
                {
                    ValueCheck.TestHR("SendResult", HResult.XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES, ex.HR);
                }
            }
        }

    }
