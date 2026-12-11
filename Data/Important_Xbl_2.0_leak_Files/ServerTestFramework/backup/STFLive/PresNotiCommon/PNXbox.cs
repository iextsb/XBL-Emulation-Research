// PNXbox.cs
//
//    Presence and Notification Xbox Sim object
//

using System;
using System.Text;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ServerTestFramework.LiveService.FakeSG;

using ServerTestFramework.LiveService.XConnSrv;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;
using xonline.common.service;
using xonline.common.protocol;
using xonline.common.protocol.SubNoti;
using xonline.common.community;
using xonline.common.utilities2;


namespace ServerTestFramework.LiveService.PresNotiCommon
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Consolodates session info (title and client endpoint)
    /// </summary>
    public class XSessionInfo
    {
        public uint TitleId = PNXbox.DefTitleId;
        public uint TitleVer = PNXbox.DefTitleVersion;
        public uint TitleRegion = PNXbox.DefTitleRegion;

        public XNADDR XnAddr = new XNADDR();
        public XNKID XnKId = new XNKID();
        public XNKEY XnKey = new XNKEY();

        //////////////////////////////////////
        /// <summary>
        /// Compares current with given state and throws exception when differences found
        /// </summary>
        /// <param name="sessInfo">Data to compare against</param>
        public void Check(XSessionInfo sessInfo)
        {
            if (TitleId != sessInfo.TitleId)
            {
                throw new Exception("Check XSessionInfo: TitleId - Expected " + TitleId + ", Given " + sessInfo.TitleId);
            }
            if (TitleVer != sessInfo.TitleVer)
            {
                throw new Exception("Check XSessionInfo: TitleVer - Expected " + TitleVer + ", Given " + sessInfo.TitleVer);
            }
            if (TitleRegion != sessInfo.TitleRegion)
            {
                throw new Exception("Check XSessionInfo: TitleRegion - Expected " + TitleRegion + ", Given " + sessInfo.TitleRegion);
            }
            XnAddr.Check(sessInfo.XnAddr);
            XnKId.Check(sessInfo.XnKId);
            XnKey.Check(sessInfo.XnKey);
        }
    }

    // Client Library Version
    public class ClientVersions
    {
        public static ulong LatestXenonClientVersion = ClientVersion.Create(2, 0, 0, 8498);
        //public static ulong LatestXboxClientVersion = ClientVersion.Create(0, 0, 6, 5849);
        public static ulong LatestPCClientVersion = ClientVersion.Create(2, 0, 0, 687);

        public static ulong PCNoPartyInvitesVersion = ClientVersion.Create(1, 2, 0, 241); // supported with wMajorVersion >= 2
        public static ulong XenonNoPartyInvitesVersion = ClientVersion.Create(2, 0, 0, 7220); // supported with wBuildNumber > 7220
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Simulation state for an Xbox in the the presence and notificatiion system
    /// </summary>
    public class PNXbox
    {
        static public readonly uint DefTitleId = 0xFFC0FE00;  // Test title populated into UODB.
        static public readonly uint DefTitleVersion = 1;
        static public readonly uint DefTitleRegion = 1;

        // SGAddr related state data
        private uint _IpSg = 0;
        private uint _SpiSg = 0;
        private ulong _XboxId = 0;
        private uint _Reserved = 0;
        public uint IpSg { get { return _IpSg; } }
        public uint SpiSg { get { return _SpiSg; } }
        public ulong XboxId { get { return _XboxId; } }
        public uint Reserved { get { return _Reserved; } }

        // Session Info state data (and Accessors for commonly used values)
        public XSessionInfo SessInfo = new XSessionInfo();
        public uint TitleId { get { return SessInfo.TitleId; } }
        public uint TitleVer { get { return SessInfo.TitleVer; } }
        public uint TitleRegion { get { return SessInfo.TitleRegion; } }
        public XNADDR XnAddr { get { return SessInfo.XnAddr; } }
        public XNKID XnKId { get { return SessInfo.XnKId; } }
        public XNKEY XnKey { get { return SessInfo.XnKey; } }

        // Alt title storage
        private uint[] _AltTitles = new uint[4];

        // TBD!!! maybe this is the same as XnKey
        public byte[] Key = DefaultKey;
        public static byte[] DefaultKey = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
        public static byte[] AnotherKey = { 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4 };

        // type of client is this xbox
        private CSGInfo.ClientType _ClientType;
        public CSGInfo.ClientType ClientType
        {
            get
            {
                return _ClientType;
            }
        }

        public bool IsXenonTitle
        {
            get
            {
                return _ClientType == CSGInfo.ClientType.Xenon;
            }
        }

        protected ulong _ClientVersion = ClientVersions.LatestXenonClientVersion;
        public ulong ClientVersion
        {
            get { return _ClientVersion; }
            set
            {
                _ClientVersion = value;
                UpdateFakeSG();
            }
        }

        public uint[] AltTitles
        {
            get { return _AltTitles; }
            set
            {
                // Ensure we are connected to the fake sg, issue extra call to set alt titles
                _AltTitles = value;
                UpdateFakeSG();
                GlobalFakeSG.FakeSG.SetAltTitles(XboxId, _AltTitles);
            }
        }

        /// <summary>
        /// Is xbox connected to SG (fakeSG)
        /// </summary>
        public bool ConnectedToFakeSG
        {
            get { return _SpiSg != 0; }
        }

        // Default language to english
        protected uint _LanguageId = 1;
        public bool RestrictLanguageToSupported = true;
        public byte LanguageId
        {
            get { return (byte)_LanguageId; }
            set
            {
                // these values, at least max, should be pulled from xon.cs
                if ((value < 1 || value > 12) & (RestrictLanguageToSupported))
                {
                    // currently NPDB has locales 1-12
                    throw new ArgumentException("LanguageId must be between 1 and 12");
                }
                // Modify
                _LanguageId = (uint)value;
                UpdateFakeSG();
            }
        }

        /// <summary>
        /// Static initializer for clearing any Xbox that the FakeSG is tracking
        /// this should cleanup the corresponding data in presence the first time
        /// any PNXbox is used.
        /// </summary>
        static PNXbox()
        {
            GlobalFakeSG.FakeSG.ClearXboxes();
        }

        /// <summary>
        /// Creates an xbox with default data in connected state
        /// </summary>
        public PNXbox()
            : this(DefTitleId, ClientVersions.LatestXenonClientVersion, CSGInfo.ClientType.Xenon)
        {
        }

        /// <summary>
        /// Creates an xbox with default data in connected state with specified titleID
        /// </summary>
        /// <param name="titleId">Title ID to be initially connected with</param>
        public PNXbox(uint titleId)
            : this(titleId, ClientVersions.LatestXenonClientVersion, CSGInfo.ClientType.Xenon)
        {
        }


        /// <summary>
        /// Creates an existing xbox with default data in a connect state.
        /// </summary>
        public PNXbox(ulong machineID, uint titleId, CSGInfo.ClientType clientType)
        {
            _IpSg = PNClientInfo.LocalIP;
            _XboxId = machineID;
            _SpiSg = 0;
            SessInfo.TitleId = titleId;
            _ClientVersion = ClientVersions.LatestXenonClientVersion;
            _ClientType = clientType;

            ConnectToFakeSG();
        }

        /// <summary>
        /// Creates an xbox with default data in connected state with titleId and clientVersion
        /// </summary>
        /// <param name="titleId">Title ID to be initially connected with</param>
        /// <param name="clientVersion">Version of client, default is 5936</param>
        public PNXbox(uint titleId, ulong clientVersion)
            : this(titleId, clientVersion, CSGInfo.ClientType.Xenon)
        {
        }

        /// <summary>
        /// Creates an xbox with default data in connected state with titleId and clientVersion and Xenon client
        /// </summary>
        /// <param name="titleId">Title ID to be initially connected with</param>
        /// <param name="clientVersion">Version of client, default is 5936</param>
        /// <param name="isXenonTitle">Is this a Xenon title (client) or Xbox</param>
        public PNXbox(uint titleId, ulong clientVersion, bool isXenonTitle)
            : this(titleId, clientVersion, CSGInfo.ClientType.Xenon)
        {
        }
        public PNXbox(uint titleId, ulong clientVersion, CSGInfo.ClientType clientType)
            : this(titleId, clientVersion, CSGInfo.ClientType.Xenon, false)
        { 
        }
        public PNXbox(uint titleId, ulong clientVersion, CSGInfo.ClientType clientType, bool autoProcessNotifications)
        {
            _IpSg = PNClientInfo.LocalIP;
            _XboxId = baseBoxId | ((ulong)PNClientInfo.ClientId << 16) | masterBoxId++;
            _SpiSg = 0;
            SessInfo.TitleId = titleId;
            _ClientVersion = clientVersion;
            _ClientType = clientType;
            AutoProcessNotifications = autoProcessNotifications;

            _XboxId &= ~CSGInfo.ClientInfo.Mask;

            switch (clientType)
            {
                case CSGInfo.ClientType.Xenon:
                case CSGInfo.ClientType.XenonBackCompat:
                    _XboxId |= CSGInfo.ClientInfo.XenonMachineBase;
                    break;
                case CSGInfo.ClientType.PC:
                    _XboxId |= CSGInfo.ClientInfo.PcMachineBase;
                    break;
                default:
                    throw new Exception("Unknown client type: " + clientType.ToString());
            }

            ConnectToFakeSG();
        }

        private const ulong baseBoxId = 0x00090c5500000000; // default to xbox1
        private static uint masterBoxId = 1;
        private static uint masterSpi = 1;

        /// <summary>
        /// Create with raw values provided, intended for invalid test cases.
        /// Not initially connected
        /// </summary>
        /// <param name="ipsg">SgAddr IP</param>
        /// <param name="spisg">SgAddr SPI</param>
        /// <param name="xboxId">SgAddr Xbox ID</param>
        public PNXbox(uint ipsg, uint spisg, ulong xboxId)
        {
            _IpSg = ipsg;
            _SpiSg = spisg;
            _XboxId = xboxId;
        }



        public PNXbox(bool autoProcessNotifs)
            : this(DefTitleId, ClientVersions.LatestXenonClientVersion, CSGInfo.ClientType.Xenon, autoProcessNotifs)
        {
        }

        /// <summary>
        /// Establish this xbox in the fake SG. This method can be called more than once
        /// to update the associated information about this Xbox in the SG.
        /// </summary>
        public void ConnectToFakeSG()
        {
            // If we don't have a SPI get a new one
            if (!ConnectedToFakeSG)
            {
                _SpiSg = masterSpi++;
            }

            GlobalFakeSG.FakeSG.AddXbox(_IpSg, _SpiSg, _XboxId, TitleId, TitleVer, TitleRegion, Key, ClientVersion, _ClientType, _LanguageId);
        }

        /// <summary>
        /// Refresh data in Fake SG will throw if a SPI has not been generated
        /// indicating a 'disconnected' state.
        /// </summary>
        public void UpdateFakeSG()
        {
            if (!ConnectedToFakeSG)
            {
                throw new Exception("Xbox Id: " + XboxId.ToString("x") + " has not been connected to the FakeSG yet.");
            }
            GlobalFakeSG.FakeSG.AddXbox(_IpSg, _SpiSg, _XboxId, TitleId, TitleVer, TitleRegion, Key, ClientVersion, _ClientType, _LanguageId);
        }

        /// <summary>
        /// Clear SPI, remove this Xbox instance from the FakeSG
        /// </summary>
        public void DisconnectFromFakeSG()
        {
            _SpiSg = 0;
            GlobalFakeSG.FakeSG.RemoveXbox(_XboxId);
        }


        /// <summary>
        /// Send dead xbox message via the CSgMsgNotifyCliDelete
        /// </summary>
        public void DeadXbox()
        {
            GlobalFakeSG.FakeSG.DeadXbox(_XboxId);
            // SG should no longer report data for this xbox
            DisconnectFromFakeSG();
        }

        /// <summary>
        /// Change the Title ID, using the default title version and region
        /// </summary>
        /// <param name="titleId">New Title ID</param>
        public void ChangeTitle(uint titleId)
        {
            ChangeTitle(titleId, PNXbox.DefTitleVersion, PNXbox.DefTitleRegion);
        }

        /// <summary>
        /// Change title information on the local xbox object and in the fake sg
        /// </summary>
        /// <param name="titleId">New title Id</param>
        /// <param name="titleVer">New title version</param>
        /// <param name="titleRegion">New Title Region</param>
        public void ChangeTitle(uint titleId, uint titleVer, uint titleRegion)
        {
            SessInfo.TitleId = titleId;
            SessInfo.TitleVer = titleVer;
            SessInfo.TitleRegion = titleRegion;
            ConnectToFakeSG();
        }

        /// <summary>
        /// Returns True if this XBox is expecting to dequeue Presenece 2 items
        /// </summary>
        public bool CanConsumeRichPresence()
        {
//            if (_ClientType == CSGInfo.ClientType.XenonBackCompat)
//            {
//                return false;
//            }
            return true;
        }


        // all the following code is used to merge Connection Server and XPServer Testing.
        //private bool _fUseConnectionServer = false;
        public PNConnection ConnectionServerConnection = null;
        //private Queue QValQueue = Queue.Synchronized(new Queue());

        public void AddUser(ulong UserId, uint UserFlags)
        {
            GlobalFakeSG.FakeSG.AddUser(XboxId, UserId, UserFlags);

            this.InitConnectionServerIfNeeded();

            int[] userIndices;
            ulong[] userIds;
            GetConnecteduserIndicesAndUserIds(out userIndices, out userIds);

            CONNECT_REPLY reply = ConnectionServerConnection.Connect(userIndices, userIds);
            if (!HResult.Equals((uint)reply.hr, HResult.S_OK))
                throw new HResultException((uint)reply.hr, "AddUser: XConnSrv Connect failed for user " + UserId);

        }

        public void RemoveUser(ulong UserId)
        {
            GlobalFakeSG.FakeSG.RemoveUser(XboxId, UserId);

            if (ConnectionServerConnection == null)
                return;

            int[] userIndices;
            ulong[] userIds;
            this.GetConnecteduserIndicesAndUserIds(out userIndices, out userIds);

            CONNECT_REPLY reply = ConnectionServerConnection.Connect(userIndices, userIds);
            if (!HResult.Equals((uint)reply.hr, HResult.S_OK))
                throw new HResultException((uint)reply.hr, "RemoveUser: Connect failed for user " + UserId);

            //remove all remaining notifications.
            List<UserNotification> removeme = new List<UserNotification>();
            foreach (UserNotification un in NotificationReceived)
            {
                if (un.ForXuid == UserId)
                {
                    removeme.Add(un);
                }
            }
            foreach (UserNotification un in removeme)
            {
                lock (NotificationReceived)
                {
                    NotificationReceived.Remove(un);
                }
            }
        }

        private int GetUserIndexForUserId(ulong UserId, int[] userIndices, ulong[] userIds)
        {
            for (int i = 0; i < userIds.Length; i++)
            {
                if (UserId == userIds[i])
                    return userIndices[i];
            }

            // TODO: unexpected behaviour
            return -1;
        }

        //Build userindices and userid array to pass it to connect.
        private void GetConnecteduserIndicesAndUserIds(out int[] userIndices, out ulong[] userIds)
        {
            CSGInfo csg = GlobalFakeSG.FakeSG.GetSlot();
            GlobalFakeSG.FakeSG.LoadSlot(ref csg, XboxId);

            ulong[] connectedusers = new ulong[4] { csg.userPuid0, csg.userPuid1, csg.userPuid2, csg.userPuid3 };

            //Find out how many are connected first.
            int numConnected = 0;
            for (int i = 0; i < connectedusers.Length; i++)
            {
                if (connectedusers[i] != 0)
                {
                    numConnected++;
                }
            }

            //Init our array with numConnected. We are going to send this array to Connect.
            userIndices = new int[numConnected];
            userIds = new ulong[numConnected];

            //Fill in the values to array.
            int current = 0;
            for (int i = 0; i < connectedusers.Length; i++)
            {
                if (connectedusers[i] != 0)
                {
                    userIndices[current] = i;
                    userIds[current] = connectedusers[i];
                    current++;
                }
            }
        }

        public bool ReadUserQValPacket(ulong UserId, out QValPacket retPacket)
        {
            bool fServerQVAL = false;
            fServerQVAL = GlobalFakeSG.FakeSG.ReadUserQValPacket(XboxId, UserId, out retPacket);
            if (fServerQVAL)
                return true;
            return false;
        }

        public void conn_Notified(object oSender, ConnSrvConnection.NotifiedEventArgs oArgs)
        {
            DATA_NOTIFICATION dn = oArgs.In as DATA_NOTIFICATION;
            if (dn != null)
            {
                uint dwUserIndexFlags = dn.header.dwUserIndexFlags;
                int[] indexes = SubNotiDefs.UserFlagsToIndices(dwUserIndexFlags);
                foreach(int index in indexes)
                {
                    PNUser user = null;   
                    try
                    {
                        user = GetUserByIndex(index);
                    }
                    catch (Exception e)
                    {
                        //In case the user is not found in SG, we dont have to do anything. Continue in that case.
                        //This is the case where iether fakesg crashed big time or 'Dead' was called.
                        Global.RO.Error(e.Message);
                        continue;
                    }
                    
                    if (user == null)
                        continue;
                    if (dn.rgDataObjects[0] != null)
                    {
                        DATA_TYPES notityp = (DATA_TYPES)dn.rgDataObjects[0].wDataType;
                        Global.RO.Info("Notification Received for user: {0}, Type:{1}", user.UserId, notityp.ToString());
                        QueueTCPNotification(user.UserId, dn.rgDataObjects);
                    }
                    else
                        Global.RO.Warn("0 length rgDataObject found in received notification.");
                }
            }
        }

        private void QueueTCPNotification(ulong userId, SUBSCRIPTION_DATA[] received)
        {
            foreach (SUBSCRIPTION_DATA dr in received)
            {
                UserNotification un = new UserNotification();
                un.ForXuid = userId;
                un.FromXuid = dr.qwOwnerXUID;
                un.NotificationDataType = (DATA_TYPES)dr.wDataType;
                un.NotificationReceivedTime = DateTime.Now;
                un.SubscriptionData = dr;
                lock (NotificationReceived)
                {
                    NotificationReceived.Add(un);
                }
                if (AutoProcessNotifications)
                {
                    ProcessTCPNotification(un);
                }
            }

        }

        public void ProcessTCPNotification(ulong forXuid)
        {
            lock (NotificationReceived)
            {
                foreach (UserNotification un in NotificationReceived)
                {
                    if (un.ForXuid == forXuid)
                    {
                        ProcessTCPNotification(un);
                    }
                }
            }
        }

        public void ProcessTCPNotification(ulong forXuid, DATA_TYPES typ)
        {
            lock (NotificationReceived)
            {
                foreach (UserNotification un in NotificationReceived)
                {
                    if (un.ForXuid == forXuid && un.NotificationDataType == typ)
                    {
                        ProcessTCPNotification(un);
                    }
                }
            }
        }

        public void ProcessTCPNotification(ulong forXuid, ulong fromXuid, DATA_TYPES typ)
        {
            lock (NotificationReceived)
            {
                foreach (UserNotification un in NotificationReceived)
                {
                    if (un.ForXuid == forXuid && un.NotificationDataType == typ && un.FromXuid == fromXuid)
                    {
                        ProcessTCPNotification(un);
                    }
                }
            }
        }

        public void GetUserNotificationFromQueue(ulong forXuid, ulong fromXuid, DATA_TYPES notificationType, out List<UserNotification> notis)
        {
            notis = new List<UserNotification>();
            lock (NotificationReceived)
            {
                foreach (UserNotification n in NotificationReceived)
                {
                    if (n.ForXuid == forXuid && n.NotificationDataType == notificationType && n.FromXuid == fromXuid)
                        notis.Add(n);
                }
            }
        }
        public void GetUserNotificationFromQueue(ulong forXuid, DATA_TYPES notificationType, out List<UserNotification> notis)
        {
            notis = new List<UserNotification>();
            lock (NotificationReceived)
            {
                foreach (UserNotification n in NotificationReceived)
                {
                    if (n.ForXuid == forXuid && n.NotificationDataType == notificationType)
                        notis.Add(n);
                }
            }
        }
        public void GetUserNotificationFromQueue(ulong forXuid, out List<UserNotification> notis)
        {
            notis = new List<UserNotification>();
            lock (NotificationReceived)
            {
                foreach (UserNotification n in NotificationReceived)
                {
                    if (n.ForXuid == forXuid)
                        notis.Add(n);
                }
            }
        }
        
        public void ProcessTCPNotification(UserNotification notif)
        {
            PNUser user = PNUser.Find(notif.ForXuid);
            switch (notif.NotificationDataType)
            {
                case DATA_TYPES.eAvatar:
                    break;
                case DATA_TYPES.eBasicPresence:
                    {

                        BasicPresenceNotificationData bp = BasicPresenceNotificationData.Get(notif.SubscriptionData);
                        PNUser.BuddyInfo buddy = user.GetBuddyInfo(notif.FromXuid);
                        if (null != buddy)
                            buddy.BasicPresenceData = bp;
                        PNUser.PeerInfo peer = user.GetPeerInfo(notif.FromXuid);
                        if (null != peer)
                            peer.BasicPresenceData = bp;
                        if (buddy == null && peer == null)
                            Global.RO.Warn("Unexpected basic Notification.");

                        break;
                    }
                case DATA_TYPES.eBasicProfile:
                    break;
                case DATA_TYPES.eConnSrvLocation:
                    break;
                case DATA_TYPES.eExtendedPresence:
                    break;
                case DATA_TYPES.eExtendedProfile:
                    break;
                case DATA_TYPES.eFriendsList:
                        break;
                case DATA_TYPES.ePartyInfo:
                    break;
                case DATA_TYPES.eRichPresenceString:
                    {

                        RichPresenceNotificationData rp = RichPresenceNotificationData.Get(notif.SubscriptionData);
                        PNUser.BuddyInfo buddy = user.GetBuddyInfo(notif.FromXuid);
                        if (null != buddy)
                        {
                            buddy.RichPresenceData = rp;
                        }
                        PNUser.PeerInfo peer = user.GetPeerInfo(notif.FromXuid);
                        if (null != peer)
                        {
                            peer.RichPresenceData = rp;
                        }
                        break;
                    }
                default:
                    break;
            }

            //Once processed, remove the notification from the list.
            lock (NotificationReceived)
            {
                NotificationReceived.Remove(notif);
            }
        }


        private void InitConnectionServerIfNeeded()
        {
            if (ConnectionServerConnection == null)
            {
                ConnectionServerConnection = new PNConnection(XboxId);
                ConnectionServerConnection.Notified += new ConnSrvConnection.NotifiedEventHandler(conn_Notified);
            }
        }

        private UserData[] ExtractUserDataFromSubscriptionData(byte[] subData)
        {
            unsafe
            {
                fixed (byte* data = &subData[0])
                {
                    uint* dwListVersion = (uint*)data;
                    uint ver = *dwListVersion;

                    uint numuser = 0;
                    byte* pb2 = data + sizeof(uint);
                    uint* dwNumUsers = (uint*)pb2;
                    numuser = *dwNumUsers;

                    pb2 = pb2 + sizeof(uint);

                    UserData[] uds = new UserData[numuser];

                    MemoryStream ms = new MemoryStream(subData, (int)(pb2 - data), subData.Length - (int)(pb2 - data)); 
                    for (int i = 0; i < numuser; ++i)
                    {
                        uds[i] = new UserData();
                        uds[i].ReadStream(ms);
                    }

                    return uds;
                }
            }
        }
        
        //private DATA_OBJECT_SPECIFIER[] GetFriendsListDataObjectSpecifierArray(ulong qwUserXuid)
        //{
        //    //Get Dataobject Specifier for friends list.
        //    DATA_OBJECT_SPECIFIER[] friendsSpecifier = new DATA_OBJECT_SPECIFIER[1];
        //    DATA_OBJECT_SPECIFIER dos = new DATA_OBJECT_SPECIFIER();
        //    dos.wDataType = (ushort)DATA_TYPES.eFriendsList;
        //    dos.dwDataSubType = 0;
        //    dos.qwOwnerXUID = qwUserXuid;
        //    unsafe
        //    {
        //        dos.wObjectSize = (ushort)(sizeof(USER_LIST_DATA) + (sizeof(USER_DATA) * 100) + sizeof(BASE_DATA_HEADER));
        //    }
        //    friendsSpecifier[0] = dos;
        //    return friendsSpecifier;
        //}
        //public void SubscribetoFriendsList(ulong userId, int userIndex)
        //{
        //    DATA_OBJECT_SPECIFIER[] friendsSpecifier = GetFriendsListDataObjectSpecifierArray(userId);
        //    SUBSCRIBE_REPLY flSubscribeReply = ConnectionServerConnection.Subscribe(friendsSpecifier, new int[]{userIndex} );
        //    if (flSubscribeReply.hr == HResult.S_OK)
        //    {
        //        Global.RO.Info("Subscribed from PNXbox returns S_OK. Trying to GetNotificationPair and create P2Item.");
        //    }
        //    else
        //    {
        //        Global.RO.Warn("Subscription failed with HR: " + flSubscribeReply.hr);
        //    }

        //}

        public void SendSubscribeForUser(ulong UserId, DATA_OBJECT_SPECIFIER[] rgDataObjects)
        {
            this.SendSubscribeForUser(UserId, rgDataObjects, false);
        }
        public void SendSubscribeForUser(ulong UserId, DATA_OBJECT_SPECIFIER[] rgDataObjects, bool isAbsolute)
        {
            SUBSCRIBE_REPLY reply;
            this.SendSubscribeForUser(UserId, rgDataObjects, false, out reply);
        }
        public void SendSubscribeForUser(ulong UserId, DATA_OBJECT_SPECIFIER[] rgDataObjects, bool isAbsolute, out SUBSCRIBE_REPLY subreply)
        {
            PNUser user = PNUser.Find(UserId);
            int userIndex = user.UserControllerIndex;
            SUBSCRIBE_REPLY reply;
            if (! isAbsolute)
                reply = this.ConnectionServerConnection.Subscribe(rgDataObjects, new int[]{userIndex});
            else
                reply = this.ConnectionServerConnection.Subscribe(rgDataObjects, new int[]{userIndex}, SubNotiDefs.XONLINE_CONNSRV_SUBSCRIBE_ABSOLUTE_SYNC);
            subreply = reply;
            if (reply.hr == HResult.S_OK)
            {
                Global.RO.Info("Subscribed from PNXbox returns S_OK. Opening reply...");
                foreach (SUBSCRIPTION_DATA s in reply.rgDataObjects)
                {
                    switch ((DATA_TYPES)s.wDataType)
                    {
                        case DATA_TYPES.eAvatar:
                            break;
                        case DATA_TYPES.eBasicPresence:
                            {
                                BasicPresenceNotificationData bp = BasicPresenceNotificationData.Get(s);
                                PNUser.BuddyInfo buddy = user.GetBuddyInfo(s.qwOwnerXUID);
                                if (null != buddy)
                                    buddy.BasicPresenceData = bp;
                                PNUser.PeerInfo peer = user.GetPeerInfo(s.qwOwnerXUID);
                                if (null != peer)
                                    peer.BasicPresenceData = bp;
                                if (buddy == null && peer == null)
                                    Global.RO.Warn("Unexpected basic Notification.");

                                break;
                            }
                        case DATA_TYPES.eBasicProfile:
                            break;
                        case DATA_TYPES.eConnSrvLocation:
                            break;
                        case DATA_TYPES.eExtendedPresence:
                            break;
                        case DATA_TYPES.eExtendedProfile:
                            break;
                        case DATA_TYPES.eFriendsList:
                            break;
                        case DATA_TYPES.ePartyInfo:
                            break;
                        case DATA_TYPES.eRichPresenceString:
                            {
                                RichPresenceNotificationData rp = RichPresenceNotificationData.Get(s);
                                PNUser.BuddyInfo buddy = user.GetBuddyInfo(s.qwOwnerXUID);
                                if (buddy == null)
                                    Global.RO.Warn("Not in buddy list. How did we get this?");
                                else
                                    buddy.RichPresenceData = rp; 
                                break;
                            }
                        default:
                            break;
                    }
                }
            }
            else
            {
                Global.RO.Warn("Subscription failed with HR: " + reply.hr);
            }
        }

        public void SendUnsubscribeForUser(ulong UserId, DATA_OBJECT_SPECIFIER[] rgDataObjects)
        {
            UNSUBSCRIBE_REPLY rep;
            this.SendUnsubscribeForUser(UserId, rgDataObjects, out rep);
        }

        public void SendUnsubscribeForUser(ulong UserId, DATA_OBJECT_SPECIFIER[] rgDataObjects, out UNSUBSCRIBE_REPLY unsubReply)
        {
            int userIndex = PNUser.Find(UserId).UserControllerIndex;

            UNSUBSCRIBE_REPLY reply = this.ConnectionServerConnection.Unsubscribe(rgDataObjects, new int[] { userIndex });
            if (reply.hr != HResult.S_OK)
            {
                Global.RO.Warn("UnSubscribe failed with HR: " + reply.hr);
            }
            unsubReply = reply;
        }

        /// <summary>
        /// Return user on certain index on this controller.
        /// </summary>
        /// <param name="userIndex"></param>
        /// <returns></returns>
        public PNUser GetUserByIndex(int userIndex)
        {
            int[] userindices;
            ulong[] userids;

            GetConnecteduserIndicesAndUserIds(out userindices, out userids);

            int found = -1;
            for(int i = 0; i < userindices.Length ; i++)
            {
                if (userindices[i] == userIndex)
                    found = i;
            }

            if (found != -1)
            {
                return PNUser.Find(userids[found]);
            }
            Global.RO.Warn("No user found at this userindex.");
            return null;
        }

        public List<UserNotification> NotificationReceived = new List<UserNotification>();
        public bool AutoProcessNotifications = false;
    }

    public class UserNotification
    {
        public ulong ForXuid;
        public ulong FromXuid;
        public DATA_TYPES NotificationDataType;
        public SUBSCRIPTION_DATA SubscriptionData;
        public DateTime NotificationReceivedTime;
    }

    public class BasicPresenceNotificationData
    {
        public uint TitleId = 0;
        public uint State = XonPresNoti.P_STATE_MASK_NONE;
        public ulong MatchSessionId = 0;
        public uint mtLastSeen;
        public static BasicPresenceNotificationData Get(SUBSCRIPTION_DATA notificationSubData)
        {
            BasicPresenceNotificationData result = new BasicPresenceNotificationData();
            if (notificationSubData.data == null || notificationSubData.data.Length == 0)
            {
                Global.RO.Warn("Basic Notification with Null data received.");
                return result;
            }

            BasicPresence basic = new BasicPresence();
            basic.ReadBytes((byte[])notificationSubData);
            result.TitleId = basic.dwTitleID;
            result.mtLastSeen = basic.mtLastSeen;
            result.MatchSessionId = basic.qwSessionID;
            result.State = basic.dwState;

            return result;
        }
    }
    public class RichPresenceNotificationData
    {
        public ushort RichPresenceStringLength;
        public string RichPresenceString;

        public static RichPresenceNotificationData Get(SUBSCRIPTION_DATA notificationSubData)
        {
            RichPresenceNotificationData result = new RichPresenceNotificationData();
            if (notificationSubData.data == null || notificationSubData.data.Length == 0)
            {
                Global.RO.Warn("Rich Notification with Null data received.");
                return result;
            }

            RichPresenceData richPresence = new RichPresenceData();
            richPresence.ReadBytes((byte[])notificationSubData);
            result.RichPresenceStringLength = (ushort)richPresence.sRichPresence.Length;
            result.RichPresenceString = richPresence.sRichPresence;

            return result;
        }

    }
    public class FriendsListNotificationData
    {
        public uint ListVersion = 0;
        public uint NumUsers = 0;
        public UserData[] userData;

        public static FriendsListNotificationData Get(SUBSCRIPTION_DATA notificationSubData)
        {
            FriendsListNotificationData result = new FriendsListNotificationData();
            if (notificationSubData.data == null || notificationSubData.data.Length == 0)
            {
                Global.RO.Warn("FriendsList Notification with Null data received.");
            }
            UserListData ulData = new UserListData(DATA_TYPES.eFriendsList);
            ulData.ReadBytes((byte[])notificationSubData);
            
            result.ListVersion = ulData.dwListVersion;
            result.NumUsers = ulData.dwNumUsers;
            result.userData = ulData.rgUsers;

            return result;
        }
    }
}
