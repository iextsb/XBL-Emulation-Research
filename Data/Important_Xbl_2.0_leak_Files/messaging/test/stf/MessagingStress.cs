using System;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    /// <summary>
    /// Deletes a message from the user's inbox.
    ///
    /// Load2 is called at the end.
    /// </summary>
    [StressTest, StressInstantiate]
    public class DeleteMsg : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.NoInvite);

                if (user == null)
                    user = StressUserList.GetUser(StressUserInboxStatus.HasInvite);

                if (user != null)
                {
                    if (user.MsgFolder.Count > 0)
                    {
                        int attempts = 0;
                        UserMessage msg = null;

                        // Try to avoid getting a game invite if we can
                        do
                        {
                            int msgIndex = RandomEx.GlobalRandGen.Next(user.MsgFolder.Count);
                            msg = user.MsgFolder.Inbox[msgIndex];
                        } while (msg.Type == XonPresNoti.MSG_TYPE_GAME_INVITE && attempts++ < 5);

                        int randNum = RandomEx.GlobalRandGen.Next(100);

                        bool block = randNum < MessagingTestConfig.DeleteBlockChance;

                        msg.Delete(user, block);

                        user.MsgFolder.LoadEx();
                    }
                    else
                    {
                        throw new DidNotExecuteException("User did not have any messages");
                    }
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Rejects or Accepts a game invite.
    ///
    /// Load2 is called at the end.
    /// </summary>
    [StressTest, StressInstantiate]
    public class DeleteMsgTransient : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.HasInvite);

                if (user != null)
                {
                    if (user.MsgFolder.Count > 0)
                    {
                        // Find the first game invite
                        UserMessage gameInvite = null;
                        foreach (UserMessage msg in user.MsgFolder.Inbox)
                        {
                            if (msg.Type == XonPresNoti.MSG_TYPE_GAME_INVITE)
                            {
                                gameInvite = msg;
                                break;
                            }
                        }

                        if (gameInvite == null)
                            throw new NullReferenceException("Could not find game invite in MsgFolder for user " + user.UserId.ToString());

                        PNUser sender = PNUser.Find(gameInvite.SenderID);
                        if (sender == null)
                            throw new NullReferenceException("PNUser.Find() failed for user ID " + gameInvite.SenderID.ToString());

                        int randNum = RandomEx.GlobalRandGen.Next(100);

                        // TEMP HAX - set manually since this would only be updated if we waited for qvals, which we aren't because we are speedy like that
                        sender.MatchSessionId = sender.UserId;

                        if (randNum < MessagingTestConfig.InviteBlockChance)
                        {
                            // Delete and block
                            //user.RejectInvite(sender, true);
                            ushort reply = XonPresNoti.PINVITE_REPLY_NEVER;
                            PMsgInviteAnswer answerlMsg = new PMsgInviteAnswer(user, sender, reply);
                            answerlMsg.TransactFD();
                        }
                        else if (randNum < MessagingTestConfig.InviteBlockChance + MessagingTestConfig.InviteDeclineChance)
                        {
                            // Delete normally
                            //user.RejectInvite(sender);
                            ushort reply = XonPresNoti.PINVITE_REPLY_NO;
                            PMsgInviteAnswer answerlMsg = new PMsgInviteAnswer(user, sender, reply);
                            answerlMsg.TransactFD();
                        }
                        else
                        {
                            // Accept
                            //user.AcceptInvite(sender);
                            PMsgInviteAnswer answerMsg = new PMsgInviteAnswer(user, sender, true);
                            answerMsg.TransactFD();
                        }

                        user.MsgFolder.LoadEx();
                    }
                    else
                    {
                        throw new DidNotExecuteException("User did not have any messages");
                    }
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Calls the EnumMessages API
    /// </summary>
    [StressTest, StressInstantiate]
    public class EnumMessages : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.DontCare);

                if (user != null)
                {
                    user.MsgFolder.LoadEx();
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Calls the GetDetails api
    /// </summary>
    [StressTest, StressInstantiate]
    public class GetMsgDetails : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.DontCare);

                if (user != null)
                {
                    if (user.MsgFolder.Count > 0)
                    {
                        int msgIndex = RandomEx.GlobalRandGen.Next(user.MsgFolder.Count);
                        UserMessage msg = user.MsgFolder.Inbox[msgIndex];

                        uint hr = msg.GetDetails(user, msg.ID, XonPresNoti.MSG_FLAG_READ, 0);
                        ValueCheck.TestHR("GetDetails", HResult.S_OK, hr);
                    }
                    else
                    {
                        throw new DidNotExecuteException("User did not have any messages");
                    }
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Calls the GetSummary2 api
    /// </summary>
    [StressTest, StressInstantiate]
    public class GetMsgSummary2 : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.DontCare);

                if (user != null)
                {
                    if (user.MsgFolder.Count > 0)
                    {
                        int msgIndex = RandomEx.GlobalRandGen.Next(user.MsgFolder.Count);
                        UserMessage msg = user.MsgFolder.Inbox[msgIndex];

                        // TODO - This method is oddly designed.  It should either be a static
                        //        method somewhere or take zero parameters.
                        //
                        uint hr = msg.GetSummary2(user, msg.ID);
                        ValueCheck.TestHR("GetSummary2", HResult.S_OK, hr);
                    }
                    else
                    {
                        throw new DidNotExecuteException("User did not have any messages");
                    }
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Sends a random message type to another user.
    ///
    /// Calls Load2 on all recipients.
    /// </summary>
    [StressTest, StressInstantiate]
    public class SendMsg : TestNode
    {
        public override void Run()
        {
            StressUser sender = null;
            UserMessage msg = null;

            sender = StressUserList.GetUser(StressUserInboxStatus.DontCare);

            // Pick a weighted number of recipients
            int numRecipients = 1;//Math.Min(
            //    MessagingTestConfig.GetRandomRecipientCount(),
            //    StressUserList.UserList.Count - 1
            //    );

            StressUser[] recipients = StressUserList.GetUser((ushort)numRecipients, StressUserInboxStatus.DontCare);

            if (sender != null && recipients != null)
            {
                try
                {
                    msg = MsgTestUtils.SendRandomMessage(sender, recipients, false, false);
                }
                catch (HResultException hrEx)
                {
                    // The Delete stress tests can block a sender, which is acceptable
                    ValueCheck.TestHR(
                        "SendRandomMessage",
                        new uint[] {
                            HResult.XONLINE_E_MESSAGE_SENDER_BLOCKED,
                            HResult.XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES
                        },
                        hrEx.HR
                        );
                }
                finally
                {
                    if (sender != null)
                    {
                        sender.Release();
                        StressUserList.AddUserToQueue(sender);
                    }
                    foreach (StressUser user in recipients)
                    {
                        if (user != null)
                        {
                            try
                            {
                                user.MsgFolder.LoadEx();
                            }
                            catch
                            { }

                            user.Release();
                            StressUserList.AddUserToQueue(user);

                        }
                    }
                }
            }
            else
            {
                throw new DidNotExecuteException("No users available");
            }
        }
    }

    /// <summary>
    /// Calls the SetFlags api
    /// </summary>
    [StressTest, StressInstantiate]
    public class SetMsgFlags : TestNode
    {
        public override void Run()
        {
            StressUser user = null;
            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.DontCare);

                if (user != null)
                {
                    if (user.MsgFolder.Count > 0)
                    {
                        int msgIndex = RandomEx.GlobalRandGen.Next(user.MsgFolder.Count);
                        UserMessage msg = user.MsgFolder.Inbox[msgIndex];

                        user.SetMsgFlags(msg.ID, XonPresNoti.MSG_FLAG_READ, 0);
                    }
                    else
                    {
                        throw new DidNotExecuteException("User did not have any messages");
                    }
                }
                else
                {
                    throw new DidNotExecuteException("No users available");
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Calls Dequeue on the presence fd
    /// </summary>
    [StressTest, StressInstantiate]
    public class Dequeue : TestNode
    {
        public override void Run()
        {
            StressUser user = null;

            try
            {
                user = StressUserList.GetUser(StressUserInboxStatus.DontCare);

                if (user != null && user.LoggedOn)
                {
                    QValPacket qval = null;
                    user.Xbox.ReadUserQValPacket(user.UserId, out qval);

                    if (qval != null)
                    {
                        uint QFlags = qval.QFlags;
                        ushort qt = 0;

                        if ((QFlags & XonPresNoti.QFLAG_MASK_INVITE) != 0)
                        {
                            qt = XonPresNoti.PQUEUE_INVITE;
                        }
                        if ((QFlags & XonPresNoti.QFLAG_MASK_INVITE_ANSWER) != 0)
                        {
                            qt = XonPresNoti.PQUEUE_INVITE_ANSWER;
                        }

                        uint left = 100;
                        while (0 != left)
                        {
                            QMsgDequeue dequeueMsg = new QMsgDequeue(user, qt, 0, 100, UInt16.MaxValue);
                            PNMsg replyMsg;
                            dequeueMsg.TransactFD(out replyMsg);

                            QDequeueReplyMsgData reply = (QDequeueReplyMsgData)replyMsg.Data;

                            ValueCheck.IsFalse(HResult.Failed(reply.Hdr.HR), "QMsgDequeue failed");

                            left = reply.Hdr.QLeft;
                        }
                    }
                    else
                    {
                        throw new DidNotExecuteException("No QVALs available");
                    }
                }
                else
                {
                    if (user == null)
                    {
                        throw new DidNotExecuteException("No users available");
                    }
                    else
                    {
                        throw new DidNotExecuteException("User was not logged on");
                    }
                }
            }
            finally
            {
                if (user != null)
                {
                    user.Release();
                    StressUserList.AddUserToQueue(user);
                }
            }
        }
    }

    /// <summary>
    /// Random helpful stress queue information
    /// </summary>
    [StressTest, StressInstantiate]
    public class StressInfoDump : TestNode
    {
        public override void Run()
        {
            const string format = "{0,25}: {1}";
            Global.RO.Success(format, "Users with invites", StressUserList.UserQueueCountWithInvites);
            Global.RO.Success(format, "Users without invites", StressUserList.UserQueueCountWithoutInvites);
            Global.RO.Success(format, "InboxCount for User0", StressUserList.UserList.Count > 0 ? StressUserList.UserList[0].MsgFolder.InboxCount : 0);
        }
    }
}
