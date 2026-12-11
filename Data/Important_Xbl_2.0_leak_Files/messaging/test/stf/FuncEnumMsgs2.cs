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
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for EnumMessages2
    /// </summary>
    /// <remarks>
    /// <Description>
    ///     <p>
    ///     EnumMessages2 is a new XRL added for Xenon which supplies a new message summary
    ///     object which contains the subject property of the message which was previously
    ///     only available with a MessageDetails call.
    ///     </p>
    ///
    ///     <div class="test_data_label">
    ///     EnumMessages2 Request Format:
    ///     </div>
    ///     <table class="test_data">
    ///         <tr><td>ULONGLONG qwUserID</td><td>UserID for enumeration</td></tr>
    ///     </table>
    ///
    ///     <div class="test_data_label">
    ///     EnumMessages2 Reply Format:
    ///     </div>
    ///     <table class="test_data">
    ///         <tr><td>HRESULT hr                      </td><td>Result of the enumeration call</td></tr>
    ///         <tr><td>WORD cMessages                  </td><td>Count of message summaries in payload</td></tr>
    ///         <tr><td>Q_MESSAGE_SUMMARY_2 rgMessages[]</td><td>Message summary payload</td></tr>
    ///     </table>
    ///
    ///     <div class="test_data_label">
    ///     EnumMessages2 Reply Item Format:
    ///     </div>
    ///     <table class="test_data">
    ///         <tr><td>ULONGLONG qwSenderID                      </td><td>Unique user ID of the sender</td></tr>
    ///         <tr><td>ULONGLONG qwSenderContext                 </td><td>Configurable 64bit context of the sender</td></tr>
    ///         <tr><td>MSGTIME mtSentTime                        </td><td>Server message time message was sent</td></tr>
    ///         <tr><td>DWORD dwMessageID                         </td><td>Message ID in the user message folder</td></tr>
    ///         <tr><td>DWORD dwMessageFlags                      </td><td>See SendMessage for flag definitions</td></tr>
    ///         <tr><td>DWORD dwSenderTitleID                     </td><td>TitleID message was sent from</td></tr>
    ///         <tr><td>WORD wExpireMinutes                       </td><td>An offset in minutes from the sent time</td></tr>
    ///         <tr><td>WORD cbDetails                            </td><td>Number of bytes available</td></tr>
    ///         <tr><td>BYTE bMessageType                         </td><td>Message types, see SendMessage for definitions</td></tr>
    ///         <tr><td>CHAR szSenderName[XONLINE_GAMERTAG_SIZE-1]</td><td>Sender gamertag - ASCII</td></tr>
    ///         <tr><td>WCHAR szSubject[XONLINE_MAX_SUBJECT_SIZE] </td><td>Subject line - UTF-16</td></tr>
    ///     </table>
    ///
    ///     <div class="test_data_label">
    ///     EnumMessages2 Constants:
    ///     </div>
    ///     <table class="test_data">
    ///         <tr><td>XONLINE_GAMERTAG_SIZE</td><td>16</td></tr>
    ///         <tr><td>XONLINE_MAX_SUBJECT_SIZE</td><td>20</td></tr>
    ///     </table>
    ///
    ///     <div class="test_data_label">
    ///     EnumMessages2 HRESULTs:
    ///     </div>
    ///     <table class="test_data">
    ///         <tr><td>S_OK                                   </td><td>Operation successful</td></tr>
    ///         <tr><td>ERROR_NO_SUCH_USER                     </td><td>User ID was not found online</td></tr>
    ///         <tr><td>E_OUTOFMEMORY                          </td><td>Server ran out of memory buffering response</td></tr>
    ///         <tr><td>XONLINE_E_MESSAGE_INVALID_MESSAGE_ID   </td><td>The requested message ID was invalid</td></tr>
    ///     </table>
    ///
    ///
    ///     <p>
    ///     Positive cases check for success HRESULT. This message is used to validate the
    ///     send so the positive enumeration cases are actually pretty short..
    ///     Summary contents are checked against sent data stored locally per-field.
    ///     </p>
    /// </Description>
    /// </remarks>
    [TestGroup]
    public class FuncEnumMsgs2 : MessagingTestGroup
    {
        static Report ro = new Report("FuncEnumMsgs2");

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Enumerates a single message")]
        public void P_Mainline()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser user   = MsgTestUtils.CreateCleanUser();

            UserMessage msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 10 );
            msg.Send( sender, user );

            WaitAndValidateMessage(user, msg);
        }

        [TestCase, Description("Enumerates a folder after the only message has expired")]
        public void P_NoMessages_Expired()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser user = MsgTestUtils.CreateCleanUser();

            UserMessage msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 1 );

            msg.Send( sender, user );

            ro.Debug( "Waiting for message to be delivered" );
            user.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            UserMsgFolder inbox = new UserMsgFolder( user );
            inbox.Load2();
            ValueCheck.Test( "Message Count", (ushort)1, inbox.Count );

            ro.Debug( "Waiting for message to expire" );
            Thread.Sleep( new TimeSpan( 0, 2, 0 ) ); // 2 Minutes
            inbox.Load2();
            ValueCheck.Test( "Message Count", (ushort)0, inbox.Count );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Enumerates a folder with no messages")]
        public void P_NoMessages()
        {
            PNUser user = MsgTestUtils.CreateCleanUser();

            // Enumerate the messages
            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            PNMsg reply;
            qEnumMsgs2.TransactFD( out reply);

            // Validate the reply
            ValueCheck.TestNotNull("Reply Data", reply.Data);
            ValueCheck.Test("Reply Data Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData replyData = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.S_OK, replyData.HR);
            ValueCheck.Test("Reply Item Count", (ushort)0, replyData.MessagesLen);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Enumerates a folder with the maximum number of persistent messages")]
        public void P_MaxPersistentMessages()
        {
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            msgFolder.Load2();
            ValueCheck.Test("Initial Message Count", (ushort)0, msgFolder.InboxCount);

            List<UserMessage> msgList = MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES + 5);
            msgList.RemoveRange(0, 5);

            // Enumerate
            ushort numMsgs = msgFolder.Load2();
            ValueCheck.Test("Number of Messages", XonPresNoti.MAX_PERSISTENT_MESSAGES, numMsgs);

            for (int i = 0; i < msgFolder.InboxCount; ++i)
            {
                UserMessage msg = msgFolder.Inbox[i];

                ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 1, 0));
                ValueCheck.Test("Message Flags", 0, msg.Flags);
                ValueCheck.Test("Message Title ID", recipient.Xbox.TitleId, msg.TitleID);
                ValueCheck.Test("Message Message Type", XonPresNoti.MSG_TYPE_TITLE_CUSTOM, msg.Type);

                UserMessage foundMsg = MsgTestUtils.FindMessageByIdAndContext(msgList, msg.ID, msg.Context);
                ValueCheck.TestNotNull(
                    String.Format("Message ID {0} Context {1}", msg.ID, msg.Context),
                    foundMsg
                    );
                msgList.Remove(foundMsg);
            }

            ValueCheck.Test("Remaining Messages", 0, msgList.Count);
        }

        [TestCase, Description("Enumerates a folder with the maximum number of transient messages (game invites)")]
        public void P_MaxTransientMessages()
        {
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            msgFolder.Load2();
            ValueCheck.Test("Initial Message Count", (ushort)0, msgFolder.InboxCount);

            List<UserMessage> msgList = MsgTestUtils.SendManyMessages(recipient, true, XonPresNoti.MAX_TRANSIENT_MESSAGES + 5);
            msgList.RemoveRange(0, 5);

            // Enumerate
            ushort numMsgs = msgFolder.Load2();
            ValueCheck.Test("Number of Messages", XonPresNoti.MAX_TRANSIENT_MESSAGES, numMsgs);

            for (int i = 0; i < msgFolder.InboxCount; ++i)
            {
                UserMessage msg = msgFolder.Inbox[i];

                ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 5, 0)); // 5min tolerance (XBlobs can be s.l.o.w)
                ValueCheck.Test("Message Flags", 0, msg.Flags);
                ValueCheck.Test("Message Title ID", recipient.Xbox.TitleId, msg.TitleID);
                ValueCheck.Test("Message Message Type", XonPresNoti.MSG_TYPE_GAME_INVITE, msg.Type);

                UserMessage foundMsg = MsgTestUtils.FindMessageByIdAndContext(msgList, msg.ID, msg.Context);
                ValueCheck.TestNotNull(
                    String.Format("Message ID {0} Context {1}", msg.ID, msg.Context),
                    foundMsg
                    );
                msgList.Remove(foundMsg);
            }

            ValueCheck.Test("Remaining Messages", 0, msgList.Count);
        }

        [TestCase, Description("Enumerates a folder with both the maximum number of persistent and transient messages")]
        public void P_MaxPersistentAndTransientMessages()
        {
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            msgFolder.Load2();
            ValueCheck.Test("Initial Message Count", (ushort)0, msgFolder.InboxCount);

            List<UserMessage> msgListPersist = MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES + 5);
            List<UserMessage> msgListTransient = MsgTestUtils.SendManyMessages(recipient, true, XonPresNoti.MAX_TRANSIENT_MESSAGES + 5);
            msgListPersist.RemoveRange(0, 5);
            msgListTransient.RemoveRange(0, 5);

            // Enumerate
            ushort numMsgs = msgFolder.Load2();
            ValueCheck.Test("Number of Messages", XonPresNoti.MAX_PERSISTENT_MESSAGES + XonPresNoti.MAX_TRANSIENT_MESSAGES, numMsgs);

            for (int i = 0; i < msgFolder.InboxCount; ++i)
            {
                UserMessage msg = msgFolder.Inbox[i];
                UserMessage foundMsg = null;

                ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 2, 0));
                ValueCheck.Test("Message Flags", 0, msg.Flags);
                ValueCheck.Test("Message Title ID", recipient.Xbox.TitleId, msg.TitleID);

                switch (msg.Type)
                {
                    case XonPresNoti.MSG_TYPE_GAME_INVITE:
                        foundMsg = MsgTestUtils.FindMessageByIdAndContext(msgListTransient, msg.ID, msg.Context);
                        ValueCheck.TestNotNull(
                            String.Format("Message ID {0} Context {1}", msg.ID, msg.Context),
                            foundMsg
                            );
                        msgListTransient.Remove(foundMsg);
                        break;
                    case XonPresNoti.MSG_TYPE_TITLE_CUSTOM:
                        foundMsg = MsgTestUtils.FindMessageByIdAndContext(msgListPersist, msg.ID, msg.Context);
                        ValueCheck.TestNotNull(
                            String.Format("Message ID {0} Context {1}", msg.ID, msg.Context),
                            foundMsg
                            );
                        msgListPersist.Remove(foundMsg);
                        break;
                    default:
                        throw new UnexpectedTestResultException(String.Format("Unknown message type {0}", msg.Type));
                }
            }

            ValueCheck.Test("Remaining Messages (Persistent)", 0, msgListPersist.Count);
            ValueCheck.Test("Remaining Messages (Transient)", 0, msgListTransient.Count);
        }

        [TestCase, Description("Ensures that a required system message persists in a full inbox when new messages arrive")]
        public void P_RequiredMessage_NotPushedOut()
        {
            PNUser reqsender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            // Deliver required message to user
            UserMessage reqMsg = UserMessage.Create(reqsender, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 0, XonPresNoti.MSG_FLAG_REQUIRED, 0);
            reqMsg.Send(reqsender, recipient);

            UserMessage inMsg = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0, 30);
            ulong reqMsgId = inMsg.ID;

            // Send a lot of normal and transient messages
            MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES + 5);
            MsgTestUtils.SendManyMessages(recipient, true, XonPresNoti.MAX_TRANSIENT_MESSAGES + 5);

            // Make sure required message is still there
            msgFolder.Load2();
            UserMessage[] msgs = msgFolder.Find(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0);
            ValueCheck.Test("Required Message Count", 1, msgs.Length);
            ValueCheck.Test("Required Message ID", reqMsgId, msgs[0].ID);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Ensures that a recommended system message persists in a full inbox when new messages arrive")]
        public void P_RecommendedMessage_NotPushedOut()
        {
            PNUser reqsender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            // Deliver recommended message to the recipient
            UserMessage recMsg = UserMessage.Create(reqsender, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 0, XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            recMsg.Send(reqsender, recipient);

            UserMessage inMsg = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0, 30);
            ulong recMsgId = inMsg.ID;

            // Send a lot of normal and transient messages
            MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES + 5);
            MsgTestUtils.SendManyMessages(recipient, true, XonPresNoti.MAX_TRANSIENT_MESSAGES + 5);

            // Make sure required message is still there
            msgFolder.Load2();
            UserMessage[] msgs = msgFolder.Find(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0);
            ValueCheck.Test("Recommanded Message Count", 1, msgs.Length);
            ValueCheck.Test("Recommanded Message ID", recMsgId, msgs[0].ID);
        }

        [TestCase, Description("Ensures that both recommended and required system messages persist in a full inbox when new messages arrive")]
        public void P_RecommendedAndRequiredMessages_NotPushedOut()
        {
            PNUser reqsender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            // Deliver required and recommended messages to the recipient
            UserMessage reqMsg = UserMessage.Create(reqsender, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 100, XonPresNoti.MSG_FLAG_REQUIRED, 0);
            reqMsg.Send(recipient);

            UserMessage inMsg = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 100, 30);
            ulong reqMsgId = inMsg.ID;

            UserMessage recMsg = UserMessage.Create(reqsender, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 200, XonPresNoti.MSG_FLAG_RECOMMENDED, 0);
            recMsg.Send(recipient);

            inMsg = msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 200, 30);
            ulong recMsgId = inMsg.ID;

            // Send a lot of normal and transient messages
            MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES + 5);
            MsgTestUtils.SendManyMessages(recipient, true, XonPresNoti.MAX_TRANSIENT_MESSAGES + 5);

            // Make sure required and recommended messages are still there
            msgFolder.Load2();
            UserMessage[] msgs = msgFolder.Find(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 100);
            ValueCheck.Test("Required Message Count", 1, msgs.Length);
            ValueCheck.Test("Required Message ID", reqMsgId, msgs[0].ID);

            msgs = msgFolder.Find(XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 200);
            ValueCheck.Test("Recommended Message Count", 1, msgs.Length);
            ValueCheck.Test("Recommended Message ID", recMsgId, msgs[0].ID);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Ensures the oldest message is pushed out when a new message arrives in a full inbox")]
        public void P_OldestPushedOut()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            // Save the message ID of the first message
            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1000, 0, 0);
            uint firstMsgID = msg.Send(recipient);
            msgFolder.WaitForMsgByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1000, 30 );

            // Send enough messages to just hit the limit of persistent messages
            MsgTestUtils.SendManyMessages(recipient, false, XonPresNoti.MAX_PERSISTENT_MESSAGES - 1);

            // Now send one more message, which should push out the first one
            msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1001, 0, 0);
            uint lastMsgId = msg.Send(recipient);
            msgFolder.WaitForMsgByContext(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1001, 30);

            // Make sure the last message is still there
            msgFolder.Load2();
            ValueCheck.Test( "Message Count (Total)", (ushort)XonPresNoti.MAX_PERSISTENT_MESSAGES, msgFolder.Count );

            UserMessage[] msgs = msgFolder.FindByContext(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1000);
            ValueCheck.Test( "Message Count (First)", 0, msgs.Length );

            msgs = msgFolder.FindByContext(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 1001);
            ValueCheck.Test( "Message Count (Last)", 1, msgs.Length );
            ValueCheck.Test( "Last Message ID", lastMsgId, msgs[0].ID );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Enumerate a collection of random messages")]
        public void P_RandomMessageTypes()
        {
            byte[] typeList = new byte[] {
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_TYPE_GAME_INVITE,
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE,
                XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE
            };

            int randSeed = (int)DateTime.Now.Ticks;
            Random rand = new Random(randSeed);

            ro.Info("Using random seed 0x{0:X08}", randSeed);

            List<UserMessage> msgList = new List<UserMessage>();
            PNUser[] senders = MsgTestUtils.Fc.CreateXenonUsers(10, true);
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);
            int numTransMsgs = 0, numPersistMsgs = 0;

            // Send the random message types
            do
            {
                byte msgType = typeList[rand.Next() % typeList.Length];

                if (msgType == XonPresNoti.MSG_TYPE_GAME_INVITE)
                {
                    PNUser inviteSender = MsgTestUtils.CreateCleanUser();
                    ulong sessionId = RandomEx.GlobalRandGen.NextUlong();
                    ulong context = RandomEx.GlobalRandGen.NextUlong();
                    MsgDetails msgDetails = MsgDetails.CreateBlank();

                    msgDetails.AddProperty(XonPresNoti.MSG_PROP_SESSION_ID, sessionId);
                    inviteSender.Invite2(new PNUser[] { recipient }, sessionId, context, 0, msgDetails);
                    UserMessage msg = msgFolder.WaitForMsgByContext(XonPresNoti.MSG_TYPE_GAME_INVITE, context, 30);
                    msgList.Add(msg);
                    numTransMsgs++;
                }
                else
                {
                    PNUser sender = senders[rand.Next() % senders.Length];
                    UserMessage msg = MsgTestUtils.CreateMessage(sender, msgType);
                    msg.Send(recipient);
                    msg = msgFolder.WaitForMsg(msgType, sender.UserId, msg.Context, 30);
                    msgList.Add(msg);
                    numPersistMsgs++;
                }

            } while (numTransMsgs < XonPresNoti.MAX_TRANSIENT_MESSAGES && numPersistMsgs < XonPresNoti.MAX_PERSISTENT_MESSAGES);

            ro.Info("Created {0} persistent messages, {1} transient messages", numPersistMsgs, numTransMsgs);

            // Enumerate and do a basic comparison to the list we sent
            msgFolder.Load2();
            ValueCheck.Test("Message Count", numTransMsgs + numPersistMsgs, msgFolder.InboxCount);

            for (int i = 0; i < msgFolder.InboxCount; ++i)
            {
                UserMessage msg = msgFolder.Inbox[i];

                for (int j = 0; j < msgList.Count; ++j)
                {
                    if (msgList[j].Type == msg.Type && msgList[j].Context == msg.Context)
                    {
                        msgList.RemoveAt(j);
                        break;
                    }
                }
            }

            ValueCheck.Test("Unaccounted Messages", 0, msgList.Count);
        }

        [TestCase, Description("Enumerate a folder with a message flagged as non-exportable")]
        public void P_Flagged_NonExportable()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, XonPresNoti.MSG_FLAG_NON_EXPORTABLE, 0);
            msg.Send(recipient);

            msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, sender.UserId, 0, 30);
            msgFolder.Load2();

            ValueCheck.Test("Message Count", (ushort)1, msgFolder.InboxCount);

            msg = msgFolder.FirstMessage;
            ValueCheck.Test("Message Context", 0, msg.Context);
            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAG_NON_EXPORTABLE, msg.Flags);
            ValueCheck.Test("Message Sender", sender.UserId, msg.SenderID);
            ValueCheck.Test("Message Sender Name", sender.Name, msg.SenderName);
            ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 1, 0));
            ValueCheck.Test("Message Subject", String.Empty, msg.Subject);
            ValueCheck.Test("Message Title ID", sender.Xbox.TitleId, msg.TitleID);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Enumerates a folder with a read message")]
        public void P_Flagged_Read()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 0);
            msg.Send(recipient);

            msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, sender.UserId, 0, 30);
            msgFolder.Load2();

            ValueCheck.Test("Message Count", (ushort)1, msgFolder.InboxCount);

            // Mark the message as read
            QMsgDetails qMsgDetails = new QMsgDetails(recipient, msgFolder.FirstMessage.ID, XonPresNoti.MSG_FLAG_READ, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            // Verify the last call
            ValueCheck.TestNotNull("Msg Details Data", reply.Data);
            ValueCheck.Test("Msg Details Type", typeof(QDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QDetailsReplyMsgData qDetailsReply = (QDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Msg Details HResult", HResult.S_OK, qDetailsReply.HR);

            // Enumerate the messages again
            msgFolder.Load2();

            // Verify
            msg = msgFolder.FirstMessage;
            ValueCheck.Test("Message Context", 0, msg.Context);
            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAG_READ, msg.Flags);
            ValueCheck.Test("Message Sender", sender.UserId, msg.SenderID);
            ValueCheck.Test("Message Sender Name", sender.Name, msg.SenderName);
            ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 1, 0));
            ValueCheck.Test("Message Subject", String.Empty, msg.Subject);
            ValueCheck.Test("Message Title ID", sender.Xbox.TitleId, msg.TitleID);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Enumerate a folder with a title custom flagged message")]
        public void P_Flagged_TitleReserved()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser recipient = MsgTestUtils.CreateCleanUser();
            UserMsgFolder msgFolder = new UserMsgFolder(recipient);

            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 0);
            msg.Send(recipient);

            msgFolder.WaitForMsg(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, sender.UserId, 0, 30);
            msgFolder.Load2();

            ValueCheck.Test("Message Count", (ushort)1, msgFolder.InboxCount);

            // Set all of the title reserved flags
            QMsgDetails qMsgDetails = new QMsgDetails(recipient, msgFolder.FirstMessage.ID, XonPresNoti.MSG_FLAGS_TITLE_RESERVED, 0);
            PNMsg reply;
            qMsgDetails.TransactFD(out reply);

            // Verify the last call
            ValueCheck.TestNotNull("Msg Details Data", reply.Data);
            ValueCheck.Test("Msg Details Type", typeof(QDetailsReplyMsgData).Name, reply.Data.GetType().Name);
            QDetailsReplyMsgData qDetailsReply = (QDetailsReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Msg Details HResult", HResult.S_OK, qDetailsReply.HR);

            // Enumerate the messages again
            msgFolder.Load2();

            // Verify
            msg = msgFolder.FirstMessage;
            ValueCheck.Test("Message Context", 0, msg.Context);
            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAGS_TITLE_RESERVED, msg.Flags);
            ValueCheck.Test("Message Sender", sender.UserId, msg.SenderID);
            ValueCheck.Test("Message Sender Name", sender.Name, msg.SenderName);
            ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msg.SentTime, new TimeSpan(0, 1, 0));
            ValueCheck.Test("Message Subject", String.Empty, msg.Subject);
            ValueCheck.Test("Message Title ID", sender.Xbox.TitleId, msg.TitleID);
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Enumerate via the datacenter port")]
        public void P_NoSpiData_DCPort()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser user = MsgTestUtils.CreateCleanUser();

            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 0);
            msg.Send(user);

            user.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Enumerate the message on the datacenter port
            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            qEnumMsgs2.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qEnumMsgs2.TransactFD(out reply);

            // Validate the reply
            ValueCheck.TestNotNull("Reply Data", reply.Data);
            ValueCheck.Test("Reply Data Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData replyData = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.S_OK, replyData.HR);
            ValueCheck.Test("Reply Item Count", (ushort)1, replyData.MessagesLen);

            UserMsgSummary2 msgSummary = replyData.Messages[0];
            ValueCheck.Test("Message Flags", 0, msgSummary.MessageFlags);
            ValueCheck.Test("Message Type", XonPresNoti.MSG_TYPE_TITLE_CUSTOM, msgSummary.MessageType);
            ValueCheck.Test("Message Context", (ulong)0, msgSummary.SenderContext);
            ValueCheck.Test("Message Sender ID", sender.UserId, msgSummary.SenderID);
            ValueCheck.Test("Message Sender Name", sender.Name, msgSummary.SenderName);
            ValueCheck.Test("Message Title ID", sender.Xbox.TitleId, msgSummary.SenderTitleID);
            ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msgSummary.SentTime.dt, new TimeSpan(0, 1, 0));
        }

        [TestCase, Description("Enumerate a message flagged as non-exportable via the datacenter port")]
        public void P_Flagged_NonExportable_DCPort()
        {
            PNUser sender = MsgTestUtils.CreateCleanUser();
            PNUser user = MsgTestUtils.CreateCleanUser();

            UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, XonPresNoti.MSG_FLAG_NON_EXPORTABLE, 0);
            msg.Send(user);

            user.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);

            // Enumerate the message on the datacenter port
            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            qEnumMsgs2.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qEnumMsgs2.TransactFD(out reply);

            // Validate the reply
            ValueCheck.TestNotNull("Reply Data", reply.Data);
            ValueCheck.Test("Reply Data Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData replyData = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("Reply HR", HResult.S_OK, replyData.HR);
            ValueCheck.Test("Reply Item Count", (ushort)1, replyData.MessagesLen);

            UserMsgSummary2 msgSummary = replyData.Messages[0];
            ValueCheck.Test("Message Flags", XonPresNoti.MSG_FLAG_NON_EXPORTABLE, msgSummary.MessageFlags);
            ValueCheck.Test("Message Type", XonPresNoti.MSG_TYPE_TITLE_CUSTOM, msgSummary.MessageType);
            ValueCheck.Test("Message Context", (ulong)0, msgSummary.SenderContext);
            ValueCheck.Test("Message Sender ID", sender.UserId, msgSummary.SenderID);
            ValueCheck.Test("Message Sender Name", sender.Name, msgSummary.SenderName);
            ValueCheck.Test("Message Title ID", sender.Xbox.TitleId, msgSummary.SenderTitleID);
            ValueCheck.Test("Message Sent Time", DateTime.UtcNow, msgSummary.SentTime.dt, new TimeSpan(0, 1, 0));
        }

        [TestCase, Description("Enumerate messages for a PUID that is offline")]
        public void N_UserIdOffline()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(false);

            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            PNMsg reply;
            qEnumMsgs2.TransactFD(out reply);

            ValueCheck.TestNotNull("Enum Reply Data", reply.Data);
            ValueCheck.Test("Enum Reply Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData qEnumMsgs2Reply = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("HResult", HResult.S_OK, qEnumMsgs2Reply.HR);
        }

        [TestCase, Description("Enumerate messages for PUID 0")]
        public void N_UserIdZero()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(false);
            user.UserId = 0;

            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            PNMsg reply;
            qEnumMsgs2.TransactFD(out reply);

            ValueCheck.TestNotNull("Enum Reply Data", reply.Data);
            ValueCheck.Test("Enum Reply Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData qEnumMsgs2Reply = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("HResult", HResult.E_INVALIDARG, qEnumMsgs2Reply.HR);
        }

        [TestCase, Description("Enumerate messages for a PUID that doesn't exist")]
        public void N_UserIdInvalid()
        {
            PNUser user = MsgTestUtils.Fc.CreateUser(false);
            user.UserId += 0x5000000;

            QMsgEnumMsgs2 qEnumMsgs2 = new QMsgEnumMsgs2(user);
            PNMsg reply;
            qEnumMsgs2.TransactFD(out reply);

            ValueCheck.TestNotNull("Enum Reply Data", reply.Data);
            ValueCheck.Test("Enum Reply Type", typeof(QEnumMsgs2ReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumMsgs2ReplyMsgData qEnumMsgs2Reply = (QEnumMsgs2ReplyMsgData)(reply.Data);
            ValueCheck.TestHR("HResult", HResult.E_NO_SUCH_USER, qEnumMsgs2Reply.HR);
        }
    }
}
