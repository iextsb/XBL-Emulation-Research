// StressUser.cs
//
//    Wrapper for stress related state of a PNUser
//

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;
using xonline.common.diagnostics;
using xonline.common.service;

namespace MessagingTest
{
    public enum StressUserInboxStatus
    {
        HasInvite,
        NoInvite,
        DontCare
    }

    public class StressUser : PNUser
    {
        private int fLocked = 0;
        public UserMsgFolder MsgFolder;

        public bool HasInvite
        {
            get
            {
                //MsgFolder.Load2();

                foreach (UserMessage msg in MsgFolder.Inbox)
                {
                    if (msg.Type == XonPresNoti.MSG_TYPE_GAME_INVITE)
                        return true;
                }

                return false;

                //IDictionaryEnumerator inviteEnum = this.InviteEnumerator;
                //if (inviteEnum.MoveNext())
                //    return true;
                //else
                //    return false;
            }
        }

        ////////////////////////////////////////////////
        // Ctor
        //
        public StressUser( PuidName puidName ) : base(puidName.GamerTag, puidName.Puid, new PNXbox(true))
        {
            AliveMsg();
            MsgFolder = new UserMsgFolder(this);
        }

        /// <summary>
        /// Sends the alive message
        /// </summary>
        public void AliveMsg()
        {
            if (!this.Xbox.ConnectedToFakeSG)
                this.Xbox.ConnectToFakeSG();

            ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.AddUser(this.Xbox.XboxId, this.UserId, this.UserFlags);

            PNMsg replyMsg;
            PMsgAlive2 aliveMsg = new PMsgAlive2(this);
            aliveMsg.TransactFD(out replyMsg);

            PAliveReplyMsgData reply = (PAliveReplyMsgData)replyMsg.Data;
            if (reply.HR != HResult.S_OK && reply.HR != HResult.XONLINE_S_LOGON_USER_HAS_MESSAGE)
                Global.RO.Error("Alive message return HR:" + reply.HR);

            //Default state after alive.
            this.State = XonPresNoti.P_STATE_MASK_ONLINE;
            //CAREFUL: This will also trigger state2.
            this.SetTitleData();
        }

        public void Release()
        {
            Interlocked.Exchange(ref fLocked, 0);
        }

        public bool Acquire()
        {
            return Interlocked.Exchange(ref fLocked, 1) == 0;
        }
    }

    ////////////////////////////////////////////////
    // Stress User List
    //    Manages the list of Stress Users
    //
    public class StressUserList
    {
        public static ulong basePuid = 0;
        public static int puidCount;

        // only used for reference not for making requests
        public static List<StressUser> UserList = null;

        // used for making requests
        private static Queue UsersWithInvites = Queue.Synchronized(new Queue());
        private static Queue UsersWithoutInvites = Queue.Synchronized(new Queue());

        public static void Initialize()
        {
            BulkUserSet userSet = STFLiveGlobal.GetUserSet("xenon");
            puidCount = (int)userSet.Count;
            basePuid = userSet.Base;
            CPUIDList puidList = userSet.GetPuidList();
            UserList = new List<StressUser>(puidList.GetSize());

            Global.RO.Info("Logging in users...");

            for (int i = 0; i < puidList.GetSize(); ++i)
            {
                StressUser user = null;

                try
                {
                    user = new StressUser(puidList[i]);
                }
                catch (Exception ex)
                {
                    Global.RO.Error("Exception creating StressUser: {0}", ex.Message);
                    continue;
                }

                UserList.Add(user);

                if (user.HasInvite)
                    UsersWithInvites.Enqueue(user);
                else
                    UsersWithoutInvites.Enqueue(user);

                if (i % 100 == 0)
                    Global.RO.Info("" + i + " of " + puidList.GetSize() + " users logged in.");
            }

            Global.RO.Info("Logged in all " + puidList.GetSize() + " users.");
        }

        public static void AddUserToQueue(StressUser user)
        {
            if (!user.LoggedOn)
            {
                Global.RO.Error("Use was offline somehow? Sending alive again...");
                user.AliveMsg();
            }

            Queue q = UsersWithoutInvites;
            try
            {
                q = user.HasInvite ? UsersWithInvites : UsersWithoutInvites;
            }
            catch (Exception /*e*/)
            {
                Global.RO.Info("user.HasInvite failed, just adding user to UsersWithoutInvites so they aren't leaked...");
            }

            lock (q.SyncRoot)
            {
                q.Enqueue(user);
            }
        }

        private static StressUser GetUserFromQueue(Queue q, bool acquireLock)
        {
            int iUser = 0;
            StressUser user = null;

            lock (q.SyncRoot)
            {
                int iUserCount = q.Count;
                while (iUser < iUserCount)
                {
                    user = (StressUser)q.Dequeue();

                    if (!acquireLock || user.Acquire())
                        break;

                    // Caller is responsible for enqueue in success case
                    iUser++;
                    q.Enqueue(user);
                }

                if (iUser == iUserCount)
                {
                    // all locked
                    user = null;
                }
            }

            return user;
        }

        public static StressUser GetUser(StressUserInboxStatus inboxStatus)
        {
            return GetUser(inboxStatus, true);
        }

        public static StressUser GetUser(StressUserInboxStatus inboxStatus, bool acquireLock)
        {
            StressUser user = null;
            Queue q = null;

            switch (inboxStatus)
            {
                case StressUserInboxStatus.DontCare:
                    bool randBool = RandomEx.GlobalRandGen.NextBool();
                    q = RandomEx.GlobalRandGen.NextBool() ? UsersWithInvites : UsersWithoutInvites;
                    break;
                case StressUserInboxStatus.HasInvite:
                    q = UsersWithInvites;
                    break;
                case StressUserInboxStatus.NoInvite:
                    q = UsersWithoutInvites;
                    break;
                default:
                    throw new ArgumentException("Unknown StressUserInboxStatus value " + inboxStatus.ToString());
            }

            user = GetUserFromQueue(q, acquireLock);

            // If there wasn't a user available and the caller doesn't care which queue they
            // come from, try the other one
            if (user == null && inboxStatus == StressUserInboxStatus.DontCare)
            {
                user = GetUserFromQueue(q == UsersWithInvites ? UsersWithoutInvites : UsersWithInvites, acquireLock);
            }

            return user;
        }

        public static StressUser[] GetUser(ushort numUsers, StressUserInboxStatus inboxStatus)
        {
            return GetUser(numUsers, inboxStatus, true);
        }

        public static StressUser[] GetUser(ushort numUsers, StressUserInboxStatus inboxStatus, bool acquireLock)
        {
            int iUser = 0;
            StressUser[] users = new StressUser[numUsers];

            while (iUser < numUsers)
            {
                StressUser user = GetUser(inboxStatus, acquireLock);
                if (user != null)
                {
                    users[iUser] = user;
                    iUser++;
                }
                else
                {
                    break;
                }
            }

            if (iUser < numUsers)
            {
                for(int i = 0; i < iUser; ++i)
                {
                    users[i].Release();
                    AddUserToQueue(users[i]);
                }

                users = null;
            }

            return users;
        }

        public static int UserQueueCountWithInvites
        {
            get
            {
                lock (UsersWithInvites.SyncRoot)
                {
                    return UsersWithInvites.Count;
                }
            }
        }

        public static int UserQueueCountWithoutInvites
        {
            get
            {
                lock (UsersWithoutInvites.SyncRoot)
                {
                    return UsersWithoutInvites.Count;
                }
            }
        }
    }
}
