using System;
using System.Collections.Generic;
using System.Threading;
using System.Reflection;
using ServerTestFramework.LiveService.GI;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.UserAccount;
using xonline.common.diagnostics;
using xonline.common.protocol.SubNoti;

using xonline.common.community;
using xonline.common.service;

namespace ServerTestFramework.LiveService.XConnSrv
{
    /// <summary>
    /// A class to hold custom event info for when a user is created within the PNUsers Builder
    /// </summary>
    public class PNUserCreationEventArgs : EventArgs
    {
        private PNUser user;

        public PNUserCreationEventArgs(PNUser u)
        {
            user = u;
        }

        public PNUser User
        {
            get { return user; }
            set { user = value; }
        }
    }

    /// <summary>
    /// 
    /// This class is used to create PNUsers with different options including: friend/peer status, online/offline, same/remote console, and presence privacy settings.
    /// 
    /// Sample usage:
    ///
    ///     // Create a single user
    ///     PNUser[] users = PNUsersBuilder.GetLiveXenonUsers(1, true, true);
    ///
    ///     // Create users
    ///     PNUsersBuilder pnub = new PNUsersBuilder();
    ///     pnub.Online_Friends = 5;
    ///     pnub.Offline_Friends_PrivFriends = 2;
    ///     pnub.Online_Peers_SameConsole_PrivBlocked = 1
    ///     pnub.CreateUsers(users);
    ///     
    ///     // To access your newly created users
    ///     PNUser[] friends = pnub.Friends;
    ///     PNUser[] peers = pnub.Peers;
    ///     
    /// </summary>
    public class PNUsersBuilder
    {
        // Settings representing all user relationship, location, and privacy options to be created with CreateSubscribees
        public uint Online_Friends = 0;
        public uint Online_Friends_PrivBlocked = 0;
        public uint Online_Friends_PrivFriends = 0;
        public uint Online_Friends_SameConsole = 0;
        public uint Online_Friends_SameConsole_PrivBlocked = 0;
        public uint Online_Friends_SameConsole_PrivFriends = 0;

        public uint Online_Peers = 0;
        public uint Online_Peers_PrivBlocked = 0;
        public uint Online_Peers_PrivFriends = 0;
        public uint Online_Peers_SameConsole = 0;
        public uint Online_Peers_SameConsole_PrivBlocked = 0;
        public uint Online_Peers_SameConsole_PrivFriends = 0;

        public uint Offline_Friends = 0;
        public uint Offline_Friends_PrivBlocked = 0;
        public uint Offline_Friends_PrivFriends = 0;
        public uint Offline_Friends_SameConsole = 0;
        public uint Offline_Friends_SameConsole_PrivBlocked = 0;
        public uint Offline_Friends_SameConsole_PrivFriends = 0;

        public uint Offline_Peers = 0;
        public uint Offline_Peers_PrivBlocked = 0;
        public uint Offline_Peers_PrivFriends = 0;
        public uint Offline_Peers_SameConsole = 0;
        public uint Offline_Peers_SameConsole_PrivBlocked = 0;
        public uint Offline_Peers_SameConsole_PrivFriends = 0;

        public class PNUserDetails
        {
            public ulong UserId;
            public int PrivacySetting;
        }

        // List to hold all subscribees
        public List<PNUserDetails> AllCreatedUsers = new List<PNUserDetails>();

        // Lists to store the newly created users by type, so they can be received later if wished for
        private List<PNUser> FriendsPNUserList = new List<PNUser>();
        private List<PNUser> PeersPNUserList = new List<PNUser>();

        // Event declaration
        public event EventHandler<PNUserCreationEventArgs> PNUserCreationEvent;

        #region USER CREATION

        /// <summary>
        /// Creates real Live Xenon users (with presence privacy set to Everyone)
        /// </summary>
        public static PNUser[] GetLiveXenonUsers(uint numUsers, bool alive, bool onSameConsole)
        {
            return GetLiveXenonUsers(numUsers, alive, onSameConsole, CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE);
        }

        /// <summary>
        /// Creates real Live Xenon users with the given privacy
        /// </summary>
        public static PNUser[] GetLiveXenonUsers(uint numUsers, bool alive, bool onSameConsole, int privacy)
        {
            return GetLiveXenonUsers(numUsers, alive, onSameConsole, privacy, true);
        }

        /// <summary>
        /// Creates real Live Xenon users with the given settings
        /// </summary>
        public static PNUser[] GetLiveXenonUsers(uint numUsers, bool alive, bool onSameConsole, int privacy, bool autoProcessNotifications)
        {
            FriendsCommon fc = new FriendsCommon();
            PNUser[] users = fc.CreateXenonUsers(numUsers, false);

            //Get all users on same xbox.
            if (onSameConsole)
            {
                PNXbox box = new PNXbox(autoProcessNotifications);
                for (int i = 0; i < users.Length; i++)
                {
                    users[i].Xbox = box;
                    fc.LogonUser(users[i]);
                }
            }
            else
            {
                for (int i = 0; i < users.Length; i++)
                {
                    PNXbox box = new PNXbox(autoProcessNotifications);
                    users[i].Xbox = box;
                    fc.LogonUser(users[i]);
                }
            }

            // Set privacy, ignore if it is the default
            if (privacy != CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE)
            {
                for (int i = 0; i < users.Length; ++i)
                {
                    SetPrivacy(users[i], privacy);
                    fc.LogoffUser(users[i]);
                    fc.LogonUser(users[i]);
                }
            }

            if (!alive)
            {
                for (int i = 0; i < users.Length; i++)
                {
                    fc.LogoffUser(users[i]);
                }

            }
            Global.RO.Info("Created " + numUsers.ToString() + " as required.");
            return users;
        }

        /// <summary>
        /// Changes the privacy of the given user in the database
        /// </summary>
        public static void SetPrivacy(PNUser user, int privacy)
        {
            if (privacy == 0) // Blocked
            {
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE, false);
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE_FRIENDS_ONLY, false);
            }
            else if (privacy == CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE)
            {
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE, true);
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE_FRIENDS_ONLY, true);
            }
            else if (privacy == CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_FRIENDS)
            {
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE, false);
                SetPrivilege(user, XOn.XPRIVILEGE_PRESENCE_FRIENDS_ONLY, true);
            }
        }

        /// <summary>
        /// Actually sets the privileges for the user
        /// </summary>
        private static void SetPrivilege(PNUser user, uint priv, bool grant)
        {
            // Create a grant request
            XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();
            request.UserPuid = user.UserId;
            request.Source = "STF-PRES-FPC";

            ServerTestFramework.LiveService.UserAccount.UserPrivileges grants = new ServerTestFramework.LiveService.UserAccount.UserPrivileges();
            ServerTestFramework.LiveService.UserAccount.UserPrivileges restrictions = new ServerTestFramework.LiveService.UserAccount.UserPrivileges();

            // Populate the new requested privilege
            if (grant)
            {
                grants[(int)priv] = true;
            }
            else
            {
                restrictions[(int)priv] = true;
            }

            request.UserGrantPrivileges = grants.ToArray();
            request.UserRestrictPrivileges = restrictions.ToArray();
            request.ExecuteSafe();

            Thread.Sleep(5000);
        }

        /// <summary>
        /// Event to be triggered when a user is created
        /// </summary>
        protected virtual void OnPNUserCreationEvent(PNUserCreationEventArgs e)
        {
            // Make a temporary copy of the event to avoid possibility of
            // a race condition if the last subscriber unsubscribes
            // immediately after the null check and before the event is raised.
            EventHandler<PNUserCreationEventArgs> handler = PNUserCreationEvent;

            // Event will be null if there are no subscribers
            if (handler != null)
            {
                // Use the () operator to raise the event.
                handler(this, e);
            }
        }

        #endregion // USER CREATION

        #region SUBSCRIBEE RETRIEVAL

        /// <summary>
        /// Gets the list of friends created
        /// </summary>
        public PNUser[] Friends
        {
            get
            {
                return FriendsPNUserList.ToArray();
            }
        }

        /// <summary>
        /// Get the list of peers created
        /// </summary>
        public PNUser[] Peers
        {
            get
            {
                return PeersPNUserList.ToArray();
            }
        }

        /// <summary>
        /// Gets a specific friend subscribee based on their User Id
        /// </summary>
        public PNUser GetFriend(ulong userId)
        {
            foreach (PNUser user in FriendsPNUserList)
            {
                if (user.UserId == userId)
                    return user;
            }

            return null;
        }

        /// <summary>
        /// Gets a specific peer subscribee based on their User Id
        /// </summary>
        public PNUser GetPeer(ulong userId)
        {
            foreach (PNUser user in PeersPNUserList)
            {
                if (user.UserId == userId)
                    return user;
            }

            return null;
        }

        #endregion // SUBSCRIBEE RETRIEVAL

        #region CREATE/ADD SUBSCRIBEES

        /// <summary>
        /// Create all users who will be subscribed to, with no subscribers
        /// </summary>
        public void CreateUsers()
        {
            CreateUsers(new PNUser[] { });
        }

        /// <summary>
        /// Create all users who will be subscribed to, with a single subscriber
        /// </summary>
        public void CreateUsers(PNUser friend)
        {
            CreateUsers(new PNUser[] { friend });
        }

        /// <summary>
        /// Create all users who will be subscribed to, with multiple subscribers
        /// </summary>
        public void CreateUsers(PNUser[] friends)
        {
            PNUser[] users = null;
            FriendsCommon fc = new FriendsCommon();

            Type t = this.GetType();
            MemberInfo[] ms = t.GetMembers();
            FieldInfo[] fi = t.GetFields(BindingFlags.Public | BindingFlags.Instance);

            foreach (FieldInfo f in fi)
            {
                if (f.FieldType.FullName == "System.UInt32" && uint.Parse(f.GetValue(this).ToString()) != 0)
                {
                    bool online = f.Name.StartsWith("Online");
                    bool friend = !f.Name.Contains("Peers");
                    bool sameconsole = f.Name.Contains("SameConsole");
                    bool blocked = f.Name.Contains("PrivBlocked");
                    bool friendsonly = f.Name.Contains("PrivFriends");

                    int privsetting = CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE; //DEFAULT IS OPEN 

                    if (blocked)
                        privsetting = 0; //BLOCKED

                    if (friendsonly)
                        privsetting = CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_FRIENDS;

                    users = GetLiveXenonUsers(uint.Parse(f.GetValue(this).ToString()), online, sameconsole, privsetting, false);

                    foreach (PNUser user in users)
                    {
                        if (friend)
                        {
                            Assert.IsTrue(friends.Length > 0, "CreateSubscribees: Friends were requested to be made, but no subscribers were given to make friends with.");

                            // Make friends with the subscribers
                            foreach (PNUser fr in friends)
                            {
                                fc.MakeFriend(fr, user);
                            }
                            FriendsPNUserList.Add(user);
                        }
                        else
                            PeersPNUserList.Add(user);

                        PNUserDetails sd = new PNUserDetails();
                        sd.UserId = user.UserId;
                        sd.PrivacySetting = privsetting;
                        AllCreatedUsers.Add(sd);


                        // TODO: Insert Creation Event HERE
                        OnPNUserCreationEvent(new PNUserCreationEventArgs(user));
                    }
                }
            }
        }

        #endregion // CREATE/ADD SUBSCRIBEES
    }
}
