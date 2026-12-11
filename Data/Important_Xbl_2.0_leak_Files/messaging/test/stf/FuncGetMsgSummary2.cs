using System;
using System.Collections;
using System.IO;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for MessageSummary2
    /// </summary>
    /// <remarks>
    /// <Description>
    ///
    ///     <p>
    ///     MessageSummary2 is a new server API instroduced with Xenon to allow retrieving a single
    ///     message summary from the server for a given user and message ID.  It is different from
    ///     MessageSummary (v1) because it also has the message subject in the reply data.
    ///     </p>
    ///
    ///        <div class="test_data_label">
    ///        MessageSummary2 Request Format:
    ///        </div>
    ///        <table class="test_data">
    ///            <tr><td>ULONGLONG qwUserID</td><td>UserID to query</td></tr>
    ///            <tr><td>DWORD dwMessageID</td><td>MessageID to query</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///        MessageSummary2 Reply Format:
    ///        </div>
    ///        <table class="test_data">
    ///            <tr><td>HRESULT hr                      </td><td>Result of the summary call</td></tr>
    ///            <tr><td>Q_MESSAGE_SUMMARY_2 summary     </td><td>Message summary payload</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///        MessageSummary2 Reply Item Format:
    ///        </div>
    ///        <table class="test_data">
    ///         <tr><td>ULONGLONG qwSenderID                      </td><td>Unique user ID of the sender</td></tr>
    ///            <tr><td>ULONGLONG qwSenderContext                 </td><td>Configurable 64bit context of the sender</td></tr>
    ///            <tr><td>MSGTIME mtSentTime                        </td><td>Server message time message was sent</td></tr>
    ///            <tr><td>DWORD dwMessageID                         </td><td>Message ID in the user message folder</td></tr>
    ///            <tr><td>DWORD dwMessageFlags                      </td><td>See SendMessage for flag definitions</td></tr>
    ///            <tr><td>DWORD dwSenderTitleID                     </td><td>TitleID message was sent from</td></tr>
    ///            <tr><td>WORD wExpireMinutes                       </td><td>An offset in minutes from the sent time</td></tr>
    ///            <tr><td>WORD cbDetails                            </td><td>Number of bytes available</td></tr>
    ///            <tr><td>BYTE bMessageType                         </td><td>Message types, see SendMessage for definitions</td></tr>
    ///            <tr><td>CHAR szSenderName[XONLINE_GAMERTAG_SIZE-1]</td><td>Sender gamertag - ASCII</td></tr>
    ///            <tr><td>WCHAR szSubject[XONLINE_MAX_SUBJECT_SIZE] </td><td>Subject line - UTF-16</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///        MessageSummary2 Constants:
    ///        </div>
    ///        <table class="test_data">
    ///            <tr><td>XONLINE_GAMERTAG_SIZE</td><td>16</td></tr>
    ///            <tr><td>XONLINE_MAX_SUBJECT_SIZE</td><td>20</td></tr>
    ///        </table>
    ///
    ///        <div class="test_data_label">
    ///        MessageSummary2 HRESULTs:
    ///        </div>
    ///        <table class="test_data">
    ///            <tr><td>S_OK                                   </td><td>Operation successful</td></tr>
    ///            <tr><td>ERROR_NO_SUCH_USER                     </td><td>User ID was not found online</td></tr>
    ///            <tr><td>E_OUTOFMEMORY                          </td><td>Server ran out of memory buffering response</td></tr>
    ///            <tr><td>ERROR_INSUFFICIENT_BUFFER              </td><td>Server ran out of memory buffering response in Queue::ListItems()</td></tr>
    ///            <tr><td>E_INVALIDARG                           </td><td>Internal server error (queue type specified to Presence::ListItems() incorrect)</td></tr>
    ///        </table>
    ///
    ///     <p>
    ///     Positive cases check for success HRESULT. Because this message is used to validate the
    ///     exhaustive set of Send cases this list is short.  Summary contents will be checked
    ///     against data stored locally from a send.
    ///     </p>
    ///
    ///     <p>
    ///     Negative Casescheck for failure hr that makes sense and is consistent.
    ///     </p>
    /// </Description>
    /// </remarks>
    ///
    [TestGroup]
    public class FuncGetMsgSummary2 : MessagingTestGroup
    {
        PNUser _Sender;
        PNUser _Receiver;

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

        protected void VerifySummary(
            PNMsg reply,
            uint hr
            )
        {
            VerifySummary(reply, hr, 0, 0, 0, 0, 0, 0, 0, 0, String.Empty, String.Empty);
        }

        protected void VerifySummary(
            PNMsg reply,
            uint hr,
            ulong senderId,
            ulong context,
            uint msgId,
            uint msgFlags,
            uint titleId,
            ushort expireMins,
            uint cbDetails,
            byte msgType,
            string senderName,
            string subject
            )
        {
            // Validate HR
            if (reply.Data.GetType() == typeof(QSummaryReplyMsgData))
            {
                QSummaryReplyMsgData msgSummary = (QSummaryReplyMsgData)(reply.Data);
                ValueCheck.Test("Summary HR", hr, msgSummary.HR);
            }
            else if (reply.Data.GetType() == typeof(QSummary2ReplyMsgData))
            {
                QSummary2ReplyMsgData msgSummary = (QSummary2ReplyMsgData)(reply.Data);
                ValueCheck.Test("Summary HR", hr, msgSummary.HR);
            }
            else
                throw new UnexpectedTestResultException(String.Format("Unknown reply message type: {0}", reply.Data.GetType().Name));

            // From here on, we assume that we always get QSummary2ReplyMsgData
            ValueCheck.Test("Summary Data Type", typeof(QSummary2ReplyMsgData).Name, reply.Data.GetType().Name);
            ValueCheck.TestNotNull("Summary Data", reply.Data);
            UserMsgSummary2 summary = ((QSummary2ReplyMsgData)(reply.Data)).Summary;

            // If the call failed, we do not check the summary contents
            if (HResult.Failed(hr))
                return;

            // Validate the rest of the parameters
            ValueCheck.Test("Summary SenderID", senderId, summary.SenderID);
            ValueCheck.Test("Summary Context", context, summary.SenderContext);
            ValueCheck.Test("Summary Sent Time", DateTime.UtcNow, summary.SentTime.dt, new TimeSpan(0, 1, 0));
            ValueCheck.Test("Summary Message ID", msgId, summary.MessageID);
            ValueCheck.Test("Summary Message Flags", msgFlags, summary.MessageFlags);
            ValueCheck.Test("Summary Title ID", titleId, summary.SenderTitleID);
            ValueCheck.Test("Summary Expire Minutes", expireMins, summary.ExpireMinutes);
            ValueCheck.Test("Summary Details Size", cbDetails, summary.cbDetails);
            ValueCheck.Test("Summary Message Type", msgType, summary.MessageType);
            ValueCheck.Test("Summary Sender Name", senderName, summary.SenderName);
            ValueCheck.Test("Summary Subject", subject, summary.Subject);
        }

        /// <summary>
        ///        Summary2 single user xenon dash message types
        /// </summary>
        /// <remarks>
        /// <Description>
        ///     <p>
        ///     Send a single user message iterating new xenon message types.
        ///     Populate all of the fields and check them in the message summary.
        ///     </p>
        ///
        ///        <div class="test_data_label">
        ///     Message types test iterations:
        ///     </div>
        ///     <table class="test_data">
        ///            <tr><th>Message Type Define                 </th><th>Numeric</th><th>Context           </th><th>Requred properties</th></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_TITLE_CUSTOM       </td><td>1      </td><td>Title defined     </td><td>Title defined</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_FRIEND_REQUEST     </td><td>2      </td><td>0                 </td><td>None</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_GAME_INVITE        </td><td>3      </td><td>See msg flags     </td><td>XONLINE_MSG_PROP_SESSION_ID for Xbox, XONLINE_MSG_PROP_SESSION_DESCRIPTION, XONLINE_MSG_PROP_SESSION_HOST_XNADDR, XONLINE_MSG_PROP_SESSION_HOST_KEY in addition for Xenon.</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_TEAM_RECRUIT       </td><td>4      </td><td>Inviting team ID  </td><td>None</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_COMP_REMINDER      </td><td>5      </td><td>Comp event ID     </td><td>XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_EVENT_START</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_COMP_REQUEST       </td><td>6      </td><td>Comp entity ID    </td><td>XONLINE_MSG_PROP_COMP_NAME, XONLINE_MSG_PROP_COMP_START, XONLINE_MSG_PROP_COMP_REG_CLOSE</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_LIVE_MESSAGE       </td><td>7      </td><td>0                 </td><td>XONLINE_MSG_PROP_SYSTEM_TEXT</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_PERSONAL_MESSAGE   </td><td>8      </td><td>0                 </td><td>XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VOICE_DATA.</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_VIDEO_MESSAGE      </td><td>9      </td><td>0                 </td><td>XONLINE_MSG_PROP_TEXT, XONLINE_MSG_PROP_VIDEO_DATA</td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_QUICK_CHAT_INVITE  </td><td>10     </td><td>0                 </td><td></td></tr>
        ///            <tr><td>XONLINE_MSG_TYPE_PUBLISHER_MESSAGE  </td><td>11     </td><td>0                 </td><td>XONLINE_MSG_PROP_TEXT</td></tr>
        ///     </table>
        /// </Description>
        /// <Verify>
        ///    <ul>
        ///        <li>Validate field qwSenderID equal to sender</li>
        ///        <li>Validate field qwSenderContext equal to 0xabcdabcdabcdabcd (original value)</li>
        ///        <li>Validate field mtSentTime within 1 minute tolerance</li>
        ///        <li>Validate field dwMessageID equal to sent message ID</li>
        ///        <li>Validate field dwMessageFlags equal to required flags according to message type</li>
        ///        <li>Validate field dwSenderTitleID equal to sender xbox title ID</li>
        ///        <li>Validate field wExpireMinutes equal to default sent expire minutes</li>
        ///        <li>Validate field cbDetails 0</li>
        ///        <li>Validate field bMessageType equal to sent type</li>
        ///        <li>Validate field szSenderName equal to sender gamertag</li>
        ///        <li>Validate field szSubject equal to sent message subject data</li>
        ///    </ul>
        /// </Verify>
        /// </remarks>
        private void GeneralMessageTypeTest(byte msgType, uint msgFlags, ushort detailTypes)
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(detailTypes);
            UserMessage userMsg = UserMessage.Create(_Sender, msgType, context, msgFlags, cExpireMins, msgDetails);

            // Send the message.  Game invites must go through the Invite API; sending
            // directly will not complete successfully.
            if (msgType == XonPresNoti.MSG_TYPE_GAME_INVITE)
            {
                // Hack - The "properties" data members of msgDetails are not filled in until
                // the stream is written.  Because we want access to the random values that were
                // created with MsgTestUtils.CreateDetails() without actually sending the message, we write
                // the details to a dummy stream so that GetQwordProperty() will work.
                MemoryStream memStream = new MemoryStream();
                msgDetails.WriteStream(memStream);

                _Sender.Invite2(
                    new PNUser[] { _Receiver },
                    msgDetails.GetQwordProperty(XonPresNoti.MSG_PROP_SESSION_ID),
                    context,
                    msgFlags,
                    msgDetails);
            }
            else
            {
                userMsg.Send(_Sender, _Receiver);
            }

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(msgType);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            // Subject is derived from the text property, if it exists and isn't a game invite
            string msgSubject = (((msgFlags & XonPresNoti.MSG_FLAG_HAS_TEXT) == 0) || msgType == XonPresNoti.MSG_TYPE_GAME_INVITE) ?
                String.Empty :
                msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                msgFlags,
                _Sender.Xbox.TitleId,
                (msgType == XonPresNoti.MSG_TYPE_GAME_INVITE) ? (ushort)1440 : cExpireMins,
                msgDetails.size,
                msgType,
                _Sender.Name,
                msgSubject
                );
        }

        [TestCase, TestFrequency("BVT"), TestCasePriority(1), Description("Get summary of a personal message")]
        public void P_MessageType_Personal()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE | XonPresNoti.MSG_FLAG_HAS_PHOTO,
                MessageDetailTypes.Text | MessageDetailTypes.XenonVoice | MessageDetailTypes.Photo
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Get summary of a friend request")]
        public void P_MessageType_FriendRequest()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_FRIEND_REQUEST,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE,
                MessageDetailTypes.Text | MessageDetailTypes.XenonVoice
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Get summary of a game invitation")]
        public void P_MessageType_GameInvite()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_GAME_INVITE,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE,
                MessageDetailTypes.Text | MessageDetailTypes.XenonVoice | MessageDetailTypes.Session
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Get summary of a party invitation")]
        public void P_MessageType_PartyChat()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE,
                0,
                MessageDetailTypes.Session | MessageDetailTypes.PartySession
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Get summary of a quick chat invitation")]
        public void P_MessageType_QuickChatInvite()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE,
                0,
                MessageDetailTypes.Session | MessageDetailTypes.SessionDescription | MessageDetailTypes.VoiceChatPort
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Get summary of a custom title message")]
        public void P_MessageType_TitleCustom()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_HAS_VOICE | XonPresNoti.MSG_FLAG_HAS_PHOTO,
                MessageDetailTypes.Text | MessageDetailTypes.XenonVoice | MessageDetailTypes.Photo | MessageDetailTypes.TitleCustomData
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Get summary of a video chat invite")]
        public void P_MessageType_VideoChatInvite()
        {
            GeneralMessageTypeTest(
                XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE,
                0,
                MessageDetailTypes.Session
                );
        }

        /// <summary>
        ///        Summary2 system message after login
        /// </summary>
        /// <remarks>
        /// <Description>
        ///     Send a system wide message. Login with user on title (message should be copied
        ///     to the user message folder). Request the message with Summary2.
        /// </Description>
        /// <Verify>
        ///    <ul>
        ///        <li>Validate field qwSenderID equal to 0</li>
        ///        <li>Validate field qwSenderContext equal to 0</li>
        ///        <li>Validate field mtSentTime within 1 minute tolerance</li>
        ///        <li>Validate field dwMessageID</li>
        ///        <li>Validate field dwMessageFlags</li>
        ///        <li>Validate field dwSenderTitleID equal to system message title ID</li>
        ///        <li>Validate field wExpireMinutes equal to original message</li>
        ///        <li>Validate field cbDetails equal to 0</li>
        ///        <li>Validate field bMessageType equal to XONLINE_MSG_TYPE_LIVE_MESSAGE</li>
        ///        <li>Validate field szSenderName equal to ""</li>
        ///        <li>Validate field szSubject equal to ""</li>
        ///    </ul>
        /// </Verify>
        /// </remarks>
        [TestCase, TestFrequency("Daily"), TestCasePriority(1), Description("Get summary of a recommended system message")]
        public void P_System_Message()
        {
            PNUser user = MsgTestUtils.CreateCleanUser();
            Thread.Sleep(2000);
            MsgTestUtils.InitValidLiveMsg("P_System_Message", Message.Priority.Recomended, 0, user.Xbox.TitleId, 0, 2);

            try
            {
                // Clear the presence cache to force a database alive
                MsgTestUtils.Fc.LogoffUser(user);
                MsgTestUtils.Fc.LogonUser(user);

                // Wait for the system message
                UserMsgFolder msgFolder = new UserMsgFolder(user);
                msgFolder.Load2();
                ValueCheck.Test("Message Count", (ushort)1, msgFolder.InboxCount);

                UserMessage userMessage = msgFolder.FirstMessage;
                Global.RO.Info("System message ID is {0}", userMessage.ID);

                // Send the Summary2 request
                QMsgSummary2 qMsgSummary2 = new QMsgSummary2(user, userMessage.ID);
                PNMsg reply;
                qMsgSummary2.TransactFD( out reply);

                VerifySummary(
                    reply,
                    HResult.S_OK,
                    0,
                    0,
                    userMessage.ID,
                    XonPresNoti.MSG_FLAG_RECOMMENDED,
                    user.Xbox.TitleId,
                    2,
                    12,
                    XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                    "MessagingTest",
                    "P_System_Message"
                    );
            }
            finally
            {
                SystemMsgFolder.DeleteAll(user.Xbox.TitleId, SystemMessage.RevokeAlso.Yes);
            }
        }

        [TestCase, Description("Get summary of a message flagged as non-exportable")]
        public void P_Flagged_NonExportable()
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(MessageDetailTypes.Text);
            UserMessage userMsg = UserMessage.Create(
                _Sender,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
               context,
               XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
               cExpireMins,
               msgDetails
               );

            // Send the message
            userMsg.Send(_Sender, _Receiver);

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            string msgSubject = msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
                _Sender.Xbox.TitleId,
                cExpireMins,
                msgDetails.size,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                _Sender.Name,
                msgSubject
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Get summary of a message via the datacenter port")]
        public void P_NoSpiData_DCPort()
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(MessageDetailTypes.Text);
            UserMessage userMsg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, context, XonPresNoti.MSG_FLAG_HAS_TEXT, cExpireMins, msgDetails);

            // Send the message
            userMsg.Send(_Sender, _Receiver);

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            qMsgSummary2.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            string msgSubject = msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                _Sender.Xbox.TitleId,
                cExpireMins,
                msgDetails.size,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                _Sender.Name,
                msgSubject
                );
        }

        [TestCase, Description("Get summary of a message with empty text content")]
        public void P_Message_Empty_Text()
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgDetails.CreateBlank();
            msgDetails.AddProperty(XonPresNoti.MSG_PROP_TEXT, String.Empty);
            msgDetails.AddProperty(XonPresNoti.MSG_PROP_TEXT_LANGUAGE, (uint)1);
            UserMessage userMsg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, context, XonPresNoti.MSG_FLAG_HAS_TEXT, cExpireMins, msgDetails);

            // Send the message
            userMsg.Send(_Sender, _Receiver);

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                _Sender.Xbox.TitleId,
                cExpireMins,
                msgDetails.size,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                _Sender.Name,
                String.Empty
                );
        }

        [TestCase, Description("Get summary of a message for a user that is not signed in")]
        public void P_User_NotAlive()
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(MessageDetailTypes.Text);
            UserMessage userMsg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, context, XonPresNoti.MSG_FLAG_HAS_TEXT, cExpireMins, msgDetails);

            // Send the message
            userMsg.Send(_Sender, _Receiver);

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            MsgTestUtils.Fc.LogoffUser(_Receiver);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            MsgTestUtils.Fc.LogonUser(_Receiver);

            string msgSubject = msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                _Sender.Xbox.TitleId,
                cExpireMins,
                msgDetails.size,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                _Sender.Name,
                msgSubject
                );
        }

        [TestCase, TestFrequency("Daily"), TestCasePriority(2), Description("Get summary for a message twice, ensuring equal results")]
        public void P_GetSummaryTwice()
        {
            _Receiver.ProcessQVals();

            // Send the message
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(MessageDetailTypes.Text);
            UserMessage msg = UserMessage.Create(
                _Sender,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                0,
                XonPresNoti.MSG_FLAG_HAS_TEXT,
                10,
                msgDetails
                );
            msg.Send(_Sender, _Receiver);

            QValPacket qval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint messageId = qval.NewMessageId(0);
            ValueCheck.TestNonZero("QVal new messageID", messageId);

            string msgSubject = msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            // Get the summary for this message twice
            for (int i = 0; i < 2; ++i)
            {
                QMsgSummary2 summary = new QMsgSummary2(_Receiver, messageId);
                PNMsg reply;
                summary.TransactFD(out reply);

                VerifySummary(
                    reply,
                    HResult.S_OK,
                    _Sender.UserId,
                    0,
                    messageId,
                    XonPresNoti.MSG_FLAG_HAS_TEXT,
                    _Sender.Xbox.TitleId,
                    10,
                    msgDetails.size,
                    XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                    _Sender.Name,
                    msgSubject
                    );
            }
        }

        [TestCase,
         Ignore("Need to research if anybody actually cares about the UA string and how.  Currently, this passes, even with nonsense as the UA."),
         Description("Get a message summary while sending an incorrect UA string")]
        public void N_UserAgent_WrongVersion()
        {
            UserMessage msg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 5);
            msg.Send(_Sender, _Receiver);

            QValPacket lastQval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            ValueCheck.TestNonZero("Last QVal Message ID", lastQval.NewMessageId(0));

            QMsgSummary2 summary = new QMsgSummary2(_Receiver, lastQval.NewMessageId(0));

            // UA string is format "XX/Y.ZZ", where XX = service ID in hex, Y = major
            // version and ZZ = minor verion.  For this test, we simply increase the
            // minor version
            string verPrefix = summary.ServiceUA.Substring(0, summary.ServiceUA.LastIndexOf('.'));
            int minorVersion = int.Parse(summary.ServiceUA.Substring(summary.ServiceUA.LastIndexOf('.') + 1));
            //string newVersion = String.Format("{0}.{1}", verPrefix, minorVersion + 9000);
            string newVersion = "ohnoes";

            Global.RO.Info("Original UA is \"{0}\", changing to \"{1}\"", summary.ServiceUA, newVersion);
            summary.ServiceUA = newVersion;

            PNMsg reply;
            summary.TransactFD(out reply);

            VerifySummary(reply, HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID);
        }

        [TestCase, Description("Get a summary for a PUID that does not exist")]
        public void N_User_DoesNotExist()
        {
            UserMessage msg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 5);
            msg.Send(_Sender, _Receiver);

            QValPacket lastQval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            ValueCheck.TestNonZero("Last QVal Message ID", lastQval.NewMessageId(0));

            QMsgSummary2 summary = new QMsgSummary2(_Receiver, lastQval.NewMessageId(0));
            ((QSummary2MsgData)(summary.Msg.Data)).UserID += 0x1000000;
            PNMsg reply;
            summary.TransactFD(out reply);

            VerifySummary(reply, HResult.E_NO_SUCH_USER);
        }

        [TestCase, Description("Get a summary for PUID 0")]
        public void N_User_Zero()
        {
            UserMessage msg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 5);
            msg.Send(_Sender, _Receiver);

            QValPacket lastQval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            ValueCheck.TestNonZero("Last QVal Message ID", lastQval.NewMessageId(0));

            QMsgSummary2 summary = new QMsgSummary2(_Receiver, lastQval.NewMessageId(0));
            ((QSummary2MsgData)(summary.Msg.Data)).UserID = 0;
            PNMsg reply;
            summary.TransactFD(out reply);

            VerifySummary(reply, HResult.E_INVALIDARG);
        }

        [TestCase, Description("Get a summary for message ID 0")]
        public void N_MessageID_Zero()
        {
            QMsgSummary2 summary = new QMsgSummary2(_Receiver, 0);
            PNMsg reply;
            summary.TransactFD(out reply);

            VerifySummary(reply, HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID);
        }

        [TestCase, Description("Get a summary for a message ID that doesn't exist")]
        public void  N_MessageId_Invalid()
        {
            UserMessage msg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 5);
            msg.Send(_Sender, _Receiver);

            QValPacket lastQval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            ValueCheck.TestNonZero("Last QVal Message ID", lastQval.NewMessageId(0));

            QMsgSummary2 summary = new QMsgSummary2(_Receiver, lastQval.NewMessageId(0) + 25);
            PNMsg reply;
            summary.TransactFD(out reply);

            VerifySummary(reply, HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID);
        }

        [TestCase, Ignore("Currently passes, need to research proper behavior"), Description("Get a summary of a message flagged as non-exportable via the datacenter port")]
        public void N_Flagged_NonExportable_DCPort()
        {
            ulong context = RandomEx.GlobalRandGen.NextUlong();
            const ushort cExpireMins = 5;

            // Create a message of the requested type
            MsgDetails msgDetails = MsgTestUtils.CreateDetails(MessageDetailTypes.Text);
            UserMessage userMsg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, context, XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_NON_EXPORTABLE, cExpireMins, msgDetails);

            // Send the message
            userMsg.Send(_Sender, _Receiver);

            // Get the most recent message ID
            QValPacket lastQVal = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQVal.NewMessageId(0);
            ValueCheck.TestNonZero("Last QVal Message ID", msgId);

            // Retrieve the message summary with QMSG_MESSAGE_SUMMARY_2
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            qMsgSummary2.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            string msgSubject = msgDetails.GetStringProperty(XonPresNoti.MSG_PROP_TEXT).Substring(0, (int)XonPresNoti.MAX_SUBJECT_SIZE - 1);

            VerifySummary(
                reply,
                HResult.S_OK,
                _Sender.UserId,
                context,
                msgId,
                XonPresNoti.MSG_FLAG_HAS_TEXT | XonPresNoti.MSG_FLAG_NON_EXPORTABLE,
                _Sender.Xbox.TitleId,
                cExpireMins,
                msgDetails.size,
                XonPresNoti.MSG_TYPE_TITLE_CUSTOM,
                _Sender.Name,
                msgSubject
                );
        }

        [TestCase, Description("Get a summary for a message ID with the high bit set (i.e. a failed HRESULT)")]
        public void N_MessageIdSendFailed()
        {
            UserMessage userMsg = UserMessage.Create(_Sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 0);
            userMsg.Send(_Receiver);

            // Get the most recent message ID
            QValPacket lastQval = _Receiver.WaitForNewMessageType(XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            uint msgId = lastQval.NewMessageId(0);
            ValueCheck.TestNonZero("Last Qval Mesasge ID", msgId);

            // Set the "send failed" flag on the msg ID
            msgId |= XonPresNoti.MSG_ID_SEND_FAILED;

            // Attempt to get the summary
            QMsgSummary2 qMsgSummary2 = new QMsgSummary2(_Receiver, msgId);
            PNMsg reply;
            qMsgSummary2.TransactFD(out reply);

            VerifySummary(reply, HResult.E_INVALIDARG);
        }
    }
}
