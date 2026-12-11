// PNUser.cs
//
//  Presence and Notification User Sim Object
//

using System;
using System.Text;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.Web.Presence;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.GI;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.UserAccount;
using xonline.common.protocol.SubNoti;
using xonline.common.protocol.socialquery;
using xonline.common.community;
using xonline.common.utilities2;

using xonline.common.service;
using xonline.common.stfutil;

using AddUsersToNeverListMsg = xonline.common.protocol.AddUsersToNeverListMsg;
using RemoveUsersFromNeverListMsg = xonline.common.protocol.RemoveUsersFromNeverListMsg;
using CanSendMessageToUsersMsg = xonline.common.protocol.CanSendMessageToUsersMsg;
using CanSendMessageToUsersResponse = xonline.common.protocol.CanSendMessageToUsersResponse;

using MsgDefs = xonline.common.protocol.MsgDefs;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
    /// <summary>
    /// Simulation state for a user in the the presence and notificatiion system.
    /// This is state storage, the methods here to not attempt to maintain consistency
    /// or correctness of User state data.
    /// </summary>
    public class PNUser : IDisposable
    {
        public static uint   DefaultUserFlags = 0x02606700;       // English (1<<25), Silver tier (0x6) user in the US (0x67)
        public static double DefaultNotificationWait = 60.0;             // 60 seconds
        public static bool   Verbose=true;

        private bool _disposed = false;

        // Polling interval for qval changes in milliseconds(Dependent on QVal updates from
        // presence, but this is the rate that we will request qval updates from the
        // FakeSG over the remoting port.)
        public static int QValPollingInterval = 100;
        public static int NotificationPollingInterval = 100;
        public static Report RO = new Report(typeof(PNUser).Name);

        // Static Lookup table for All users
        public static Hashtable Lookup = new Hashtable();
        public static PNUser Find( ulong id )
        {
            return (PNUser)( Lookup.Contains( id ) ? Lookup[ id ] : null );
        }
        public static PNUser Service = new PNUser("LiveService", 0);

        /// <summary>
        /// Enumerated flags passed or'd together can be passed
        /// to HandleQValPacket to control how qval data is processed
        /// </summary>
        public const uint HQV_ReadMessages   = 0x00000001;   // Mark messages processed as read
        public const uint HQV_DeleteMessages = 0x00000002;   // Delete messages as read


        /// <summary>
        /// Used to store information about users buddies
        /// </summary>
        public class BuddyInfo
        {
            public PNUser User;
            public byte   Status = XonPresNoti.NOT_A_BUDDY; // or const: P_BUDDY_STATUS_xxx
            public string Name;
            public InvitationItem Invitation;   // Dequeued invitation record from presence.
            public BasicPresenceNotificationData BasicPresenceData;
            public RichPresenceNotificationData RichPresenceData;

            //public bool             Validate;

            ////May not need this since PNUser already has it.
            //public uint TitleId = 0;
            //public uint State = XonPresNoti.P_STATE_MASK_NONE;
            //public ulong MatchSessionId = 0;
            //public uint mtLastSeen;
            //public string RichPresence;

            public BuddyInfo( byte status, string name)
            {
                Status = status;
                Name   = name;
            }

            public BuddyInfo( byte status, PNUser user)
            {
                Status = status;
                Name = user.Name;
                User = user;
            }
        }

        /// <summary>
        /// Represents an invitation from a user to a game session. If the Host == this then this is
        /// an out going InvitationItem
        /// </summary>
        public class InvitationInfo
        {
            public bool            Owns;                  // True when the user created this invitation
            public PNUser          Host;                  // Host of the match session
            public ulong           MatchSession;          // Outgoing invites will have this field set but no dequeud invite item
            public ulong           Context;               // Extra context for use with competitions
            public PNUser[]        Invited;               // List of invited users
            public InvitationItem  Invitation;            // Dequeued invitation record from presence.
            public Hashtable       InvitationAnswers;     // Dequeued invitation answers from presence.
            public uint            MessageId;             // Message ID of the invitation

            public InvitationInfo()
            {
                Host         = null;
                MatchSession = 0;
                Invitation   = null;
                InvitationAnswers = new Hashtable();
            }

            public InvitationInfo(PNUser host)
            {
                Host         = host;
                MatchSession = 0;
                Invitation   = null;
                InvitationAnswers = new Hashtable();
            }

            public InvitationInfo(PNUser host, ulong sessionId)
            {
                Host         = host;
                MatchSession = sessionId;
                Invitation   = null;
                InvitationAnswers = new Hashtable();
            }
        }

        /// <summary>
        /// Represents a peer subscription to another user
        /// </summary>
        public class PeerInfo
        {
            public PNUser           User;         // Reference to peer

            ////May not need this since PNUser already has it.
            //public uint TitleId = 0;
            //public uint State = XonPresNoti.P_STATE_MASK_NONE;
            //public ulong MatchSessionId = 0;
            //public uint mtLastSeen;
            //public string RichPresence;

            public BasicPresenceNotificationData BasicPresenceData;
            public RichPresenceNotificationData RichPresenceData;
            public InvitationItem Invitation;   // Dequeued invitation record from presence.
            public PeerInfo()
            {
                User           = null;
            }

            public PeerInfo(PNUser user)
            {
                User           = user;
            }
        }

        /// <summary>
        /// Represents message data that was received in a messaging QVAL
        /// </summary>
        public class MessageInfo
        {
            public bool            Deleted;
            public uint            Id;
            public uint            Data;
            public UserMessage     Message;

            public byte MessageType
            {
                get {
                    return (byte)(Data >> 24);
                }
            }

            public bool IsSameTitle
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_SAME_TITLE));
                }
            }
            public bool IsSamePublisher
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_SAME_PUBLISHER));
                }
            }
            public bool IsInviteFromFriend
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_INVITE_FROM_FRIEND));
                }
            }
            public bool HasVoice
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_VOICE));
                }
            }
            public bool HasText
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_HAS_TEXT));
                }
            }
            public bool IsAltTitle
            {
                get {
                    return (0 != (Data & XonPresNoti.MSG_NOTIFICATION_FLAG_ALT_TITLE));
                }
            }

            public override string ToString()
            {
                return "Id: " + Id + "(" + XonPresNoti.BuildMsgNotificationFlagsString(Data) + "), Del?: " + Deleted.ToString();
            }

        }


        // Fixed state data
        public ulong     UserId;
        public uint      UserFlags;
        public string    Name;
        public PNXbox    Xbox;

        // Variable state data
        public byte[]    WebId          = {};
        public uint TitleId             = 0;
        public uint      State          = XonPresNoti.P_STATE_MASK_NONE;
        public byte[]    TitleStuff     = {};
        public byte[]    Nickname       = {};
        public ulong     MatchSessionId = 0;
        public uint      BuddyListVer   = 0;
        public uint      BlockListVer   = 0;
        //Basic presence
        public uint mtLastSeen;

        // When true use HttpHdr auth, set with WebAlive/unset with WebLogoff
        public enum UserPlatformType { Default, Web, Mobile }
        public UserPlatformType PlatformType = UserPlatformType.Default; 

        private Hashtable Buddies       = null; // Hash of friend PUID to BuddyInfo objects
        private ArrayList Blocks = null; // List of blocks created by this user
        private Hashtable Invites       = null; // Hash of invitee PUID to InviteInfo objects
        private Hashtable Peers         = null; // Hash of peer PUID to PeerInfo objects
        private Hashtable Messages      = null; // Hash of message ID to MessageInfo objects
        private GIBlob    _GIBlob       = null;
        private static Hashtable EmptyHash  = new Hashtable();
        private static ArrayList EmptyList  = new ArrayList();


        public IDictionaryEnumerator BuddyEnumerator
        {
            get {
                return (Buddies!=null) ? Buddies.GetEnumerator() : EmptyHash.GetEnumerator();
            }
        }

        public IEnumerator BlocksEnumerator
        {
            get {
                return (Blocks!=null) ? Blocks.GetEnumerator() : EmptyList.GetEnumerator();
            }
        }

        public IDictionaryEnumerator InviteEnumerator
        {
            get {
                return (Invites!=null) ? Invites.GetEnumerator() : EmptyHash.GetEnumerator();
            }
        }

        public IDictionaryEnumerator PeerEnumerator
        {
            get {
                return (Peers!=null) ? Peers.GetEnumerator() : EmptyHash.GetEnumerator();
            }
        }

        public IDictionaryEnumerator MessageEnumerator
        {
            get {
                return (Messages!=null) ? Messages.GetEnumerator() : EmptyHash.GetEnumerator();
            }
        }

        // counts on classes of buddies
        public uint BuddiesOK           // 0
        {
            get
            {
                uint c = 0;
                IDictionaryEnumerator enumerator = BuddyEnumerator;
                while(enumerator.MoveNext())
                {
                    BuddyInfo bi = enumerator.Value as BuddyInfo;
                    if(bi.Status == 0)
                    {
                        c++;
                    }
                }
                return c;
            }
        }

        public uint BuddiesPending      // 1
        {
            get
            {
                uint c = 0;
                IDictionaryEnumerator enumerator = BuddyEnumerator;
                while(enumerator.MoveNext())
                {
                    BuddyInfo bi = enumerator.Value as BuddyInfo;
                    if(bi.Status == 1)
                    {
                        c++;
                    }
                }
                return c;
            }
        }

        public uint BuddiesRequested    // 2
        {
            get
            {
                uint c = 0;
                IDictionaryEnumerator enumerator = BuddyEnumerator;
                while(enumerator.MoveNext())
                {
                    BuddyInfo bi = enumerator.Value as BuddyInfo;
                    if(bi.Status == 2)
                    {
                        c++;
                    }
                }
                return c;
            }
        }

        public uint BuddiesAny
        {
            get
            {
                return (uint)(null != Buddies ? Buddies.Count : 0);
            }
        }

        public uint PeerSubscriptions
        {
            get
            {
                return (uint)(null != Peers ? Peers.Count : 0);
            }
        }

        public PNUser[] PeerSubscribes
        {
            get
            {
                PNUser[] peerSubscribes = new PNUser[Peers != null ? Peers.Count : 0];
                int iPeer = 0;
                foreach (PeerInfo peerInfo in Peers.Values)
                {
                    peerSubscribes[iPeer] = peerInfo.User;
                    iPeer++;
                }

                return peerSubscribes;
            }
        }

        // counts on invitation that received
        public uint NumberOfInvitations
        {
            get
            {
                return (this.Invites != null) ? ((uint)this.Invites.Count) : 0;
            }
        }
        // Invitation signal count
        private uint LastInviteBlipCount;
        private QValPacket _LastQValPacket = new QValPacket();


        // Lastest QVal packet delivery
        public QValPacket LastQValPacket
        {
            get
            {
                ProcessQVals();
                return _LastQValPacket;
            }
        }

        public UserNotification LastNotification
        {
            get
            {
                List<UserNotification> notis = new List<UserNotification>();
                Xbox.GetUserNotificationFromQueue(UserId, out notis);
                return notis[0];
            }
        }

        public byte CountryId
        {
            set {
                UserFlags = UserFlagsUtil.SetUserCountryId(UserFlags, (uint)value);
                Reconnect();
            }
            get {
                return (byte)UserFlagsUtil.UserCountryId(UserFlags);
            }
        }

        public byte Tier
        {
            set {
                UserFlags = UserFlagsUtil.SetUserTierId(UserFlags, (uint)value);
                Reconnect();
            }
            get {
                return (byte)UserFlagsUtil.UserTierId(UserFlags);
            }
        }

        public byte LanguageId
        {
            set {
                UserFlags = UserFlagsUtil.SetUserLanguageId(UserFlags, (uint)value);
                Reconnect();
            }
            get {
                return (byte)UserFlagsUtil.UserTierId(UserFlags);
            }
        }

        // TODO-jacobr: Add the rest of the flags from XUIAndTrust when their effects are well understood
        // Xbox user is connected with

        public GIBlob GIBlob {
            get {
                if(null == _GIBlob)
                {
                    _GIBlob = new GIBlob();
                }
                return _GIBlob;
            }
            set {
                _GIBlob = value;
            }
        }

        public bool PartyPlaying
        {
            get
            {
                return ((State & XonPresNoti.P_STATE_MASK_PARTY_PLAYING) == XonPresNoti.P_STATE_MASK_PARTY_PLAYING);
            }

            set
            { 
                if (value && !PartyPlaying) 
                {
                    State |= XonPresNoti.P_STATE_MASK_PARTY_PLAYING;
                    SetTitleData();
                }
                else if (!value && PartyPlaying)
                {
                    State &= ~XonPresNoti.P_STATE_MASK_PARTY_PLAYING;
                    SetTitleData();
                }
            }
        }

        /// <summary>
        /// Creates an user with default data.
        /// Intended for PN testing only. (Real users get there Ids from UACS.)
        /// </summary>
        public PNUser()
        {
            UacsCommon UACS = new UacsCommon();
            RandomEx   Random = new RandomEx();

            Name = Random.GenerateRandomString( "StfPN", 15 );
            Owner owner = new Owner( Name );
            UserId = UACS.CreateUser( owner );
            UserFlags = DefaultUserFlags;

            Lookup[ UserId ] = this;
        }

        /// <summary>
        /// Create with name raw values provided
        /// </summary>
        /// <param name="name">User's gamertag</param>
        /// <param name="userId">User's PUID</param>
        public PNUser( string name, ulong userId )
        {
            Name   = name;
            UserId = userId;
            UserFlags = DefaultUserFlags;
          
            Lookup[ UserId ] = this;
        }

        /// <summary>
        /// Create with name raw values provided, link user to provided console
        /// </summary>
        /// <param name="name">User's gamertag</param>
        /// <param name="userId">User's PUID</param>
        /// <param name="xbox">Linked console</param>
        public PNUser( string name, ulong userId, PNXbox xbox)
        {
            Name = name;
            UserId = userId;
            UserFlags = DefaultUserFlags;
            Connect(xbox);

            Lookup[ UserId ] = this;
        }

        /// <summary>
        /// Create with users made using framework's UODB stuff
        /// </summary>
        /// <param name="puidName"></param>
        public PNUser( PuidName puidName )
        {
            Name   = puidName.GamerTag;
            UserId = puidName.Puid;
            UserFlags = DefaultUserFlags;
            WebId  = puidName.WebId;

            Lookup[ UserId ] = this;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    Disconnect();
                    Lookup.Remove(this.UserId);
                }

                _disposed = true;
            }
        }

        /// <summary>
        /// Checks users state bits to see in online flag is set
        /// </summary>
        public bool LoggedOn
        {
            get{ return( 0 != (State & XonPresNoti.P_STATE_MASK_ONLINE) ); }
        }

        /// <summary>
        /// Checks if an xbox is set for this user
        /// </summary>
        public bool Connected
        {
            get{ return( Xbox != null ); }
        }

        /// <summary>
        /// Establish connection with FakeSG so it will start collecting QVals
        /// for this user
        /// </summary>
        /// <param name="xbox">Xbox that user will connect to FakeSG through</param>
        public void Connect( PNXbox xbox )
        {
            // Clear user off existing xbox
            if(null != Xbox)
            {
                Xbox.RemoveUser(UserId);
            }

            // Replace our xbox reference
            Xbox = xbox;

            // Reconnect the new xbox
            Reconnect();
        }

        /// <summary>
        /// Manually reconnect a user to an xbox
        /// </summary>
        public void Reconnect()
        {
            if(null != Xbox)
            {
                Xbox.ConnectToFakeSG();
                Xbox.AddUser(UserId, UserFlags);
            }
        }

        /// <summary>
        /// Remove association with fake SG, QVal reply will start reporting this
        /// user as not found
        /// </summary>
        public void Disconnect()
        {
            if(null != Xbox)
            {
                //
                // Do a simulated SG disconnection for the user (DeadUser)
                // ----
                // Clear the user ID on the Xbox in the fake SG, the xbox stays registered
                // in the fake SG until it is explicitly removed. This can be solved with the
                // DisconnectFromFakeSG() method on PNXbox or by calling ClearXboxes() on the
                // FakeSG object.
                //
                // Presence FD wants to see 0 users in the ticket but wants to
                // do SG auth for the dead user message.
                //
                Xbox.RemoveUser(UserId);

                PNMsgDeadUser deadUser = new PNMsgDeadUser(this);
                deadUser.TransactFD();

                // Keep the pointer to the xbox so we can re-use it at a later time and our
                // title/language etc does not change underneath us
            }

            ClearState();
        }

        /// <summary>
        /// Reload the online presence record.
        /// </summary>
        public void Invalidate()
        {
            // Async message request
            PMsgInvalidateUser req = new PMsgInvalidateUser(this);
            req.TransactFD();
        }

        /// <summary>
        /// Cleans out user login state
        /// </summary>
        public void ClearState()
        {
            // Notify that the user is clearing state as this has impacts on testing
            // internal state between calls to presence
            if(XonPresNoti.P_STATE_MASK_NONE != State && null != Buddies)
            {
                if (Verbose)
                {
                    RO.Debug("ClearState[{0:x}]", UserId);
                }

                State          = XonPresNoti.P_STATE_MASK_NONE;
                TitleStuff     = new byte[0];
                Nickname       = new byte[0];
                MatchSessionId = 0;
                BuddyListVer   = 0;
                Buddies        = null;
                BlockListVer   = 0;
                Blocks         = null;
                Peers          = null;
                Invites        = null;
                Messages       = null;
            }
        }

        /// <summary>
        /// Build and send alive msg, then update state with default presecne flags and buddy
        /// and block list info returned
        /// </summary>
        public uint Alive()
        {
            PNMsg replyMsg;
            PMsgAlive2 aliveMsg = new PMsgAlive2( this );
            aliveMsg.TransactFD(out replyMsg);

            PAliveReplyMsgData reply = (PAliveReplyMsgData)replyMsg.Data;

            if( HResult.Failed( reply.HR ) )
            {
                throw new HResultException( reply.HR, "User[" + UserId.ToString("x") + "] Alive failed with HR = " + reply.HR.ToString( "X" ) + " in reply. " );
            }

            // Validate counts against actual data sent
            ValueCheck.Test("Alive BuddiesLen Consistency", reply.BuddiesLen, (ushort)reply.Buddies.Length);
            ValueCheck.Test("Alive BlocksLen Consistency", reply.BlocksLen, (ushort)reply.Blocks.Length);

            // Default State after a successfull alive
            State = XonPresNoti.P_STATE_MASK_ONLINE | XonPresNoti.P_STATE_MASK_CLOAKED;

            BuddyListVer = reply.BuddyListVersion;
            Buddies = new Hashtable( reply.Buddies.Length );
            DATA_OBJECT_SPECIFIER[] doSpecs = new DATA_OBJECT_SPECIFIER[reply.Buddies.Length*2];
            int ctr = 0;
            foreach( BuddyData buddy in reply.Buddies )
            {
                PNUser user = Find(buddy.BuddyID);
                if(user != null)
                {
                    Buddies[ buddy.BuddyID ] = new BuddyInfo( buddy.Status, user );
                }
                else
                {
                    Buddies[ buddy.BuddyID ] = new BuddyInfo( buddy.Status, buddy.Name );
                }
                doSpecs[ctr] = GetBasicPresenceDataObjectSpecifier(buddy.BuddyID);
                ctr++;
                doSpecs[ctr] = GetRichPresenceDataObjectSpecifier(buddy.BuddyID);
                ctr++;
            }
            if (doSpecs.Length !=0 )
                this.Xbox.SendSubscribeForUser(UserId, doSpecs);


            BlockListVer = reply.BlockListVersion;
            Blocks = new ArrayList( reply.Blocks );

            if (Verbose)
            {
                RO.Debug("Alive[{0:x}]: Title: {1:x}, IsXenon: {2}, HR: {3:x}",
                    UserId,
                    Xbox.TitleId,
                    Xbox.IsXenonTitle ? "yes" : "no",
                    reply.HR);
            }
            
            _LastQValPacket.Clear();

            return reply.HR;
        }

        public uint PhoneAlive()
        {
            PlatformType = UserPlatformType.Mobile;
            return WebAlive();
        }
        public uint WebAlive()
        {
            //If this is not set to Mobile, then set it to Web so that it doesn't break old test code.
            if (this.PlatformType == UserPlatformType.Default)
                PlatformType = UserPlatformType.Web;

            // Do a quick Xbox check, if it doesn't exist create
            // a dummy entry so we can use existing message constructors
            // without changing them
            if(null == Xbox)
            {
                Xbox = new PNXbox();
            }

            // Send the web alive request
            PMsgWebAlive aliveMsg = new PMsgWebAlive( this );
            PNMsg replyMsg;
            aliveMsg.TransactFD(out replyMsg);

            PWebAliveReplyMsgData reply = (PWebAliveReplyMsgData)replyMsg.Data;

            if( HResult.Failed( reply.HR ) )
            {
                throw new HResultException( reply.HR, "User[" + UserId.ToString("x") + "] WebAlive failed with HR = " + reply.HR.ToString( "X" ) + " in reply. " );
            }

            ValueCheck.Test("Reply.UserId", reply.UserID, UserId);

            if (Verbose)
            {
                RO.Debug("WebAlive[{0:x}]: HR: {1:x}", UserId, reply.HR);
            }

            return reply.HR;
        }

        public uint WebAlive2()
        {
            //If this is not set to Mobile, then set it to Web so that it doesn't break old test code.
            if (this.PlatformType == UserPlatformType.Default)
                PlatformType = UserPlatformType.Web;

            // Do a quick Xbox check, if it doesn't exist create
            // a dummy entry so we can use existing message constructors
            // without changing them
            if (null == Xbox)
            {
                Xbox = new PNXbox();
            }

            // Send the web alive request
            PMsgWebAlive2 aliveMsg = new PMsgWebAlive2(this);
            PNMsg replyMsg;
            aliveMsg.TransactFD(out replyMsg);

            PWebAliveReplyMsgData reply = (PWebAliveReplyMsgData)replyMsg.Data;

            if (HResult.Failed(reply.HR))
            {
                throw new HResultException(reply.HR, "User[" + UserId.ToString("x") + "] WebAlive2 failed with HR = " + reply.HR.ToString("X") + " in reply. ");
            }

            ValueCheck.Test("Reply.UserId", reply.UserID, UserId);

            if (Verbose)
            {
                RO.Debug("WebAlive2[{0:x}]: HR: {1:x}", UserId, reply.HR);
            }

            return reply.HR;
        }

        public void PhoneLogoff()
        {
            PlatformType = UserPlatformType.Default;
        }
        public void WebLogoff()
        {
            PlatformType = UserPlatformType.Default;
        }

        public void InternalTransactFD(PNRequestMsg request)
        {
            PNMsg reply;
            InternalTransactFD(request, out reply);
        }

        public void InternalTransactFD(PNRequestMsg request, out PNMsg reply)
        {
            if(PlatformType == UserPlatformType.Mobile || PlatformType == UserPlatformType.Web)
            {
                // Change the authentication type
                request.AuthMethod = PNRequestMsg.FDAuth.HttpHdr;

                // Convert the port
                switch(request.PortOnFD)
                {
                    case PNRequestMsg.FDPort.PresNoti:
                        request.PortOnFD = PNRequestMsg.FDPort.PresNoti_DC;
                        break;
                    case PNRequestMsg.FDPort.Messaging:
                        request.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;
                        break;
                }
            }
            request.TransactFD(out reply);
        }

        public uint CheckTitleMessages()
        {
            PMsgCheckTitleMessages req = new PMsgCheckTitleMessages( this, Xbox.TitleId, Xbox.TitleRegion);
            PNMsg resp;
            req.TransactFD(out resp);
            PCheckTitleMessagesReplyMsgData data = (PCheckTitleMessagesReplyMsgData)resp.Data;
            return data.HR;
        }


        /// <summary>
        /// Send dead user message to presence and notification clusters
        /// </summary>
        public void Dead()
        {
            if (Verbose)
            {
                RO.Debug("User: {0:x} sending DeadUser", UserId);
            }

            //UnSubscribe from all existing subscriptions on connection server.
            int totalSubscriptions = this.Xbox.ConnectionServerConnection.SubscribedUsers[0].Count;
            DATA_OBJECT_SPECIFIER[] dos = new DATA_OBJECT_SPECIFIER[totalSubscriptions];
            this.Xbox.ConnectionServerConnection.SubscribedUsers[0].Values.CopyTo(dos, 0);
            this.Xbox.ConnectionServerConnection.Unsubscribe(dos, new int[] { 0 });

            PNMsgDeadUser deadUserMsg = new PNMsgDeadUser( this );
            deadUserMsg.TransactFD();
        }

        /// <summary>
        /// Generate HTTP auth data block for this user
        /// </summary>
        public HTTPAuthData GetAuthData()
        {
            HTTPAuthData auth = new HTTPAuthData( 0xffff, 0, Xbox.XnKId.ab, UserId, Xbox.TitleId, 1, 5);
            auth.dwTitleRegion = Xbox.TitleRegion;
            auth.dwTitleVersion = Xbox.TitleVer;
            return auth;
        }

        /// <summary>
        /// Send a request to add a buddy.
        /// Buddy list update happens if/when notificaiton is handled
        /// </summary>
        /// <param name="buddy">User being asked to be a buddy</param>
        public void AddBuddy( PNUser buddy )
        {
            PMsgAddBuddy addMsg = new PMsgAddBuddy( this, buddy );
            InternalTransactFD(addMsg);

            ////Connection server Subscribe to eachother.
            //if (this.Xbox != null && this.Xbox.UseConnectionServer)
            //{
            //    this.Xbox.SendSubscribeForUser(this.UserId, new DATA_OBJECT_SPECIFIER[] { this.GetBasicPresenceDataObjectSpecifier(buddy.UserId) });
            //    this.Xbox.SendSubscribeForUser(this.UserId, new DATA_OBJECT_SPECIFIER[] { this.GetRichPresenceDataObjectSpecifier(buddy.UserId) });
            //}
        }

        public void ClearBuddyInfos()
        {
            Buddies.Clear();
        }

        public void AddBuddyInfo(BuddyInfo bi)
        {
            Buddies.Add(bi.User.UserId, bi);
        }

        public void RemoveBuddyInfo(ulong xuid)
        {
            Buddies.Remove(xuid);
        }

        /// <summary>
        /// Send accept of a buddy request.
        /// Buddy list update happens if/when notificaiton is handled
        /// </summary>
        /// <param name="buddy">User that asked to be buddies</param>
        public void AcceptBuddy( PNUser buddy )
        {
            PMsgAcceptBuddy acceptMsg = new PMsgAcceptBuddy( this, buddy );
            InternalTransactFD( acceptMsg );

            //if (this.Xbox != null && this.Xbox.UseConnectionServer)
            //{
            //    this.Xbox.SendSubscribeForUser(this.UserId, new DATA_OBJECT_SPECIFIER[] { this.GetBasicPresenceDataObjectSpecifier(buddy.UserId) });
            //    this.Xbox.SendSubscribeForUser(this.UserId, new DATA_OBJECT_SPECIFIER[] { this.GetRichPresenceDataObjectSpecifier(buddy.UserId) });
            //}
        }

        /// <summary>
        /// Send reject of a buddy request.
        /// Buddy list update happens if/when notificaiton is handled
        /// </summary>
        /// <param name="buddy">User that asked to be buddies</param>
        public void RejectBuddy( PNUser buddy )
        {
            RejectBuddy( buddy, false );
        }

        /// <summary>
        /// Send reject of a buddy request.
        /// Buddy list update happens if/when notificaiton is handled
        /// </summary>
        /// <param name="buddy">User that asked to be buddies</param>
        /// <param name="never">Never see buddy request from that user again</param>
        public void RejectBuddy( PNUser buddy, bool never )
        {
            PMsgRejectBuddy rejectMsg = new PMsgRejectBuddy( this, buddy, never );
            InternalTransactFD( rejectMsg );
        }

        /// <summary>
        /// Send delete of requested buddy (accepted or not).
        /// Buddy list update happens if/when notificaiton is handled
        /// </summary>
        /// <param name="buddy">Buddy being deleted</param>
        public void DeleteBuddy( PNUser buddy )
        {
            PMsgDeleteBuddy deletetMsg = new PMsgDeleteBuddy( this, buddy );
            InternalTransactFD( deletetMsg );
        }

        /// <summary>
        /// Send delete to all buddies and make sure all buddy lists (theirs and
        /// ours) get updated by waiting for and handling notifications.
        /// </summary>
        public void DeleteAllBuddies()
        {
            ArrayList dead = new ArrayList();
            ulong[] keys = new ulong[Buddies.Keys.Count];
            Buddies.Keys.CopyTo(keys,0);
            foreach( ulong buddyId in keys )
            {
                BuddyInfo bi    = GetBuddyInfo(buddyId);
                PNUser    buddy = PNUser.Find(buddyId);

                if( buddy == null )
                {
                    buddy = new PNUser( "DelAllBuds", buddyId );
                    DeleteBuddy( buddy );
                }
                else
                {
                    if( bi.Status == XonPresNoti.NOT_A_BUDDY )
                    {
                        // unlikely, normally removal happens when delete notification comes in.
                        dead.Add( buddyId );
                    }
                    else
                    {
                        DeleteBuddy( buddy );
                        WaitForBuddyStatusDeleted( buddy );
                        buddy.WaitForBuddyStatusDeleted( this );
                    }
                }
            }

            foreach( ulong buddyId in dead )
            {
                Buddies.Remove( buddyId );
            }
        }

        /// <summary>
        /// Lookup buddy information for any buddy state by the associated
        /// buddies user ID.
        /// </summary>
        public BuddyInfo GetBuddyInfo(ulong buddyId)
        {
            if(Buddies != null)
            {
                return Buddies[buddyId] as BuddyInfo;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Add a user to the list of peer subscribed users.
        /// </summary>
        public void AddPeerSubscription(PNUser peer)
        {
            AddPeerSubscription(new PNUser[]{peer});
        }

        /// <summary>
        /// Add an array of users to the list of peer subscribed users.
        /// </summary>
        public void AddPeerSubscription(PNUser []peers)
        {
            if(null == peers)
            {
                throw new ArgumentException("peers cannot be null");
            }

            // Create our new peer subscription array
            uint i = 0;
            PNUser []subscribe = new PNUser[PeerSubscriptions + peers.Length];

            // Add existing peers
            IDictionaryEnumerator e = PeerEnumerator;
            while(e.MoveNext())
            {
                PeerInfo info = (PeerInfo)e.Value;
                if(null != info)
                {
                    subscribe[i++] = info.User;
                }
            }

            // Add new peers
            foreach(PNUser peer in peers)
            {
                subscribe[i++] = peer;
            }

            // Update peer subscription
            PeerSubscribe(subscribe);
        }

        /// <summary>
        /// Remove one of the users that is subscribed and update subscriptions
        /// on server.
        /// </summary>
        public void RemovePeerSubscription(PNUser peer)
        {
            RemovePeerSubscription(new PNUser[]{peer});
        }

        /// <summary>
        /// Remove an array of users that are subscribed and update subscriptions
        /// on server.
        /// </summary>
        public void RemovePeerSubscription(PNUser []peers)
        {
            // Remove existing peers
            if(null != Peers && Peers.Count > 0)
            {
                foreach(PNUser peer in peers)
                {
                    if(Peers.Contains(peer.UserId))
                    {
                        Peers.Remove(peer.UserId);
                    }
                }
            }

            // Create new peer subscription
            PNUser []subscribe = new PNUser[PeerSubscriptions];
            uint i = 0;
            IDictionaryEnumerator e = PeerEnumerator;
            while(e.MoveNext())
            {
                PeerInfo info = (PeerInfo)e.Value;
                if(null != info)
                {
                    subscribe[i++] = info.User;
                }
            }

            // Update peer subscription
            PeerSubscribe(subscribe);
        }

        /// <summary>
        /// Peer subscribe to a single user. Replaces any subscriptions.
        /// </summary>
        public void PeerSubscribe(PNUser topeer)
        {
            PeerSubscribe(new PNUser[]{topeer});
        }

        /// <summary>
        /// Peer subscribe to a list of users. Replaces any subscriptions.
        /// </summary>
        public void PeerSubscribe(PNUser []topeerlist)
        {
            //Peer subscribe to connection server now?
            foreach (PNUser user in topeerlist)
            {
                //Basic subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetBasicPresenceDataObjectSpecifier(user.UserId) });
                //Rich subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetRichPresenceDataObjectSpecifier(user.UserId) });
            }

            // Allow the caller to pass in null for testing purposes, just clear
            // the peer hash if there is one and skip hash updates
            if(null == topeerlist)
            {
                if(null != Peers)
                {
                    Peers.Clear();
                }
                goto lbDone;
            }


            // Update the hash with new peer info structures keeping existing 
            // peer info unless we don't have any peer info yet in which case
            // we can do the cheaper straight import
            if (null != Peers && Peers.Count > 0)
            {
                Hashtable NewPeers = new Hashtable(topeerlist.Length);
                foreach (PNUser user in topeerlist)
                {
                    if (!Peers.Contains(user.UserId))
                    {
                        NewPeers[user.UserId] = new PeerInfo(user);
                    }
                    else
                    {
                        NewPeers[user.UserId] = Peers[user.UserId];
                    }
                }
                Peers = NewPeers;
            }
            else
            {
                if (null == Peers)
                {
                    Peers = new Hashtable(topeerlist.Length);
                }

                foreach(PNUser user in topeerlist)
                {
                    Peers[user.UserId] = new PeerInfo(user);
                }
            }

lbDone:
            return;
        }

        /// <summary>
        /// Peer subscribe to a single user. Replaces any subscriptions.
        /// </summary>
        public void PeerSubscribeEx(PNUser topeer)
        {
            PeerSubscribeEx(new PNUser[] { topeer });
        }


        /// <summary>
        /// Peer subscribe to a list of users. Replaces any subscriptions.
        /// </summary>
        public void PeerSubscribeEx(PNUser[] topeerlist)
        {

            // Allow the caller to pass in null for testing purposes, just clear
            // the peer hash if there is one and skip hash updates
            if (null == topeerlist)
            {
                if (null != Peers)
                {
                    Peers.Clear();
                }

                goto lbDone;
            }

            // Update the hash with new peer info structures keeping existing
            // peer info unless we don't have any peer info yet in which case
            // we can do the cheaper straight import
            if (null != Peers && Peers.Count > 0)
            {
                Hashtable NewPeers = new Hashtable(topeerlist.Length);
                foreach (PNUser user in topeerlist)
                {
                    if (!Peers.Contains(user.UserId))
                    {
                        NewPeers[user.UserId] = new PeerInfo(user);
                    }
                    else
                    {
                        NewPeers[user.UserId] = Peers[user.UserId];
                    }
                }
                Peers = NewPeers;
            }
            else
            {
                if (null == Peers)
                {
                    Peers = new Hashtable(topeerlist.Length);
                }

                foreach (PNUser user in topeerlist)
                {
                    Peers[user.UserId] = new PeerInfo(user);
                }
            }

        lbDone:
            //Peer subscribe to connection server now?
            foreach (PNUser user in topeerlist)
            {
                //Basic subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetBasicPresenceDataObjectSpecifier(user.UserId) });
                //Rich subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetRichPresenceDataObjectSpecifier(user.UserId) });
            }
            return;
        }


        /// <summary>
        /// Add Peer subscription to an add list of users. Remove any subscriptions from the delete list.
        /// </summary>
        public void PeerSubscribeEx(PNUser[] Add, PNUser[] Delete)
        {
            if (Add == null)
            {
                Add = new PNUser[0];
            }
            if (Delete == null)
            {
                Delete = new PNUser[0];
            }

            //Unsubscribe from connection server now?
            foreach (PNUser user in Delete)
            {
                //Basic subscription
                this.Xbox.SendUnsubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetBasicPresenceDataObjectSpecifier(user.UserId) });
                //Rich subscription
                this.Xbox.SendUnsubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetRichPresenceDataObjectSpecifier(user.UserId) });
            }
            //Peer subscribe to connection server now?
            foreach (PNUser user in Add)
            {
                //Basic subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetBasicPresenceDataObjectSpecifier(user.UserId) });
                //Rich subscription
                this.Xbox.SendSubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetRichPresenceDataObjectSpecifier(user.UserId) });
            }


            // Update the hash with new peer info structures keeping existing
            // peer info unless we don't have any peer info yet in which case
            // we can do the cheaper straight import
            if (null != Peers && Peers.Count > 0)
            {
                Hashtable NewPeers = new Hashtable(Add.Length + Peers.Count);
                Hashtable Removed = new Hashtable(Delete.Length);
                foreach (PNUser user in Delete)
                {
                    if (Peers.Contains(user.UserId))
                    {
                        Removed.Add(user.UserId, Peers[user.UserId]);
                        Peers.Remove(user.UserId);
                    }
                }
                foreach (PNUser user in Add)
                {
                    ulong userId = user.UserId;
                    if (!Peers.Contains(userId))
                    {
                        if (Removed.Contains(userId))
                        {
                            NewPeers[userId] = Removed[userId];
                        }
                        else
                        {
                            NewPeers[userId] = new PeerInfo(user);
                        }
                    }
                    else
                    {
                        NewPeers[userId] = Peers[userId];
                    }
                }
                foreach (PeerInfo peer in Peers.Values)
                {
                    if (!NewPeers.Contains(peer.User.UserId))
                    {
                        NewPeers[peer.User.UserId] = peer;
                    }
                }
                Peers = NewPeers;
            }
            else
            {
                if (null == Peers)
                {
                    Peers = new Hashtable(Add.Length);
                }

                foreach (PNUser user in Add)
                {
                    Peers[user.UserId] = new PeerInfo(user);
                }
            }

            return;
        }

        /// <summary>
        /// Tear down any existing peer subscriptions on server.
        /// </summary>
        public void PeerUnsubscribe()
        {
            foreach (PeerInfo pi in Peers.Values)
            {
                PNUser user = pi.User;
                //Basic subscription
                this.Xbox.SendUnsubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetBasicPresenceDataObjectSpecifier(user.UserId) });
                //Rich subscription
                this.Xbox.SendUnsubscribeForUser(UserId, new DATA_OBJECT_SPECIFIER[] { GetRichPresenceDataObjectSpecifier(user.UserId) });
            }

            // Clear the peer lookup table
            Peers = null;
        }

        /// <summary>
        /// Test peer subscription state.
        /// </summary>
        public bool IsPeerSubscribed(PNUser topeer)
        {
            return IsPeerSubscribed(topeer.UserId);
        }

        /// <summary>
        /// Test peer subscription state.
        /// </summary>
        public bool IsPeerSubscribed(ulong toPuid)
        {
            if(null == Peers)
            {
                return false;
            }
            return Peers.Contains(toPuid);
        }

        /// <summary>
        /// Lookup a peer info tracking struct.
        /// </summary>
        public PeerInfo GetPeerInfo(ulong userId)
        {
            if(Peers != null)
            {
                return Peers[userId] as PeerInfo;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Tell WaitForInviteBlip that you are waiting for an additional
        /// invite. (Stores current invite sequence number)
        /// </summary>
        public void ExpectInviteBlip()
        {
            LastInviteBlipCount = LastQValPacket.InviteSequenceNum;
        }

        /// <summary>
        /// Wait for the invite count to go above the last stored invite 
        /// blip count (see ExpectInviteBlip()).
        /// </summary>
        public void WaitForInviteBlip()
        {
            DateTime abortTime = DateTime.Now.AddSeconds( DefaultNotificationWait );

            while( true )
            {
                uint blipCount = LastQValPacket.InviteSequenceNum;
                if( blipCount > LastInviteBlipCount )
                {
                    return;
                }

                if( DateTime.Now > abortTime )
                {
                    throw new TimeOutException( (ushort)DefaultNotificationWait, "User[" + UserId.ToString("x") + "] Timed out waiting for Invite blip" );
                }

            }
        }

        /// <summary>
        /// Send game session invitation to one or more users
        /// </summary>
        /// <param name="invited">Users to invite</param>
        public void Invite( PNUser[] invited, ulong sessionId )
        {
            // EnterSession sets the session ID and calls SetTitleData, prompting an update on the fakeSG
            // Since sent invites are revoked when a user's state changes, if the invite was sent here before the user's
            // session ID is updated on the SG, the invite is revoked
            // To work around this, we pass in a user who will peer subscribe and wait for a notification, indicating
            // that the invitor's state has changed.
            EnterSessionWithObserver(sessionId, false, invited[0]);

            // Send the invite. Sending as PMSG_INVITE_2, since PMSG_INVITE has been deprecated
            MsgDetails msgDetails = MsgDetails.CreateBlank();
            msgDetails.AddProperty(MsgDefs.XONLINE_MSG_PROP_SESSION_ID, MatchSessionId);
            PMsgInvite2 inviteMsg = new PMsgInvite2( this, invited, 0, 0, msgDetails );
            inviteMsg.TransactFD();

            // Populate the outgoing invite
            if(null == Invites)
            {
                Invites = new Hashtable();
            }

            InvitationInfo invite = new InvitationInfo(this, sessionId);
            invite.Owns     = true;
            invite.Invited  = invited;
            Invites[UserId] = invite;
        }

        /// <summary>
        /// Send game session invitation to one or more users with extra
        /// messaging parameters and/or competition/team data.
        /// </summary>
        /// <param name="invited">Users to invite</param>
        public void Invite2( PNUser[] invited, ulong sessionId, ulong senderContext, uint msgFlags, MsgDetails msgDetails )
        {
            EnterSessionWithObserver(sessionId, false, invited[0]);

            // Send the invite
            PMsgInvite2 inviteMsg = new PMsgInvite2( this, invited, senderContext, msgFlags, msgDetails );
            inviteMsg.TransactFD();

            // Populate the outgoing invite
            if(null == Invites)
            {
                Invites = new Hashtable();
            }

            InvitationInfo invite = new InvitationInfo(this, sessionId);
            invite.Owns     = true;
            invite.Invited  = invited;
            invite.Context  = senderContext;
            Invites[UserId] = invite;
        }

        /// <summary>
        /// Send acceptance of invitation to game session
        /// </summary>
        /// <param name="host">User that sent the invitations</param>
        public void AcceptInvite( PNUser host )
        {
            QValPacket qval = null;
            InvitationInfo invite = GetInvitationInfo(host.UserId);

            if(null == invite)
            {
                // Try to dequeue invitation if the users are friends
                // or retrieve the message if they are not.
                if(null != GetBuddyInfo(host.UserId))
                {
                    // Try to get the invitation info if it doesn't exist. This will throw if
                    // an invite is not available in NotificationWait seconds.
                    qval = WaitForQFlags(XonPresNoti.QFLAG_MASK_INVITE);
                    HandleQValPacket(qval);

                    invite = GetInvitationInfo(host.UserId);
                    if(null == invite || null == invite.Invitation)
                    {
                        throw new UnexpectedTestResultException("Invite qflag notification came in but invitation data was not available");
                    }
                    if(host.UserId != invite.Invitation.HostID)
                    {
                        throw new UnexpectedTestResultException("Got an invite but it was from wrong user: " + invite.Invitation.HostID.ToString("x"));
                    }
                }

                // Users should always receive an invite message
                qval = WaitForNewMessageType(XonPresNoti.MSG_TYPE_GAME_INVITE);
                HandleQValPacket(qval, HQV_ReadMessages);

                invite = GetInvitationInfo(host.UserId);
                ValueCheck.TestNotNull("Invitation info after processing game invite qvals", invite);
            }

            // Send the answer
            PMsgInviteAnswer answerMsg = new PMsgInviteAnswer( this, host, true );
            answerMsg.TransactFD();

            // Change our virtual match session ID, notify presence of the change
            EnterSession(invite.MatchSession, false);

            // Cleanup our internal state
            if(null != Invites)
            {
                Invites.Remove(host.UserId);
            }

            // Remove the host invite if he is a buddy
            BuddyInfo buddy = GetBuddyInfo(host.UserId);
            if(null != buddy)
            {
                buddy.Invitation = null;
            }

            // Remove the host invite if he is a peer
            PeerInfo peer = GetPeerInfo(host.UserId);
            if(null != peer)
            {
                peer.Invitation = null;
            }

            // Remove any invite messages
            RemoveMessageInfo(invite.MessageId);
        }

        /// <summary>
        /// Lookup an invite tracking struct by host user ID
        /// </summary>
        public InvitationInfo GetInvitationInfo(ulong userId)
        {
            if(Invites != null)
            {
                return Invites[userId] as InvitationInfo;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Lookup an invite tracking struct by that is being hosted
        /// by this user. There can be only one.
        /// </summary>
        public InvitationInfo GetPendingOwnedInvite()
        {
            IDictionaryEnumerator enumerator = InviteEnumerator;
            while(enumerator.MoveNext())
            {
                InvitationInfo info = enumerator.Value as InvitationInfo;
                if(info.Owns)
                {
                    return info;
                }
            }

            // Could not find owned outgoing invite
            return null;
        }

        /// <summary>
        /// Check to see if an invite is pending from a buddy.
        /// </summary>
        /// <param name="host">User that might have sent the invitation</param>/
        public bool IsInvitedFromBuddy(PNUser host)
        {
            BuddyInfo buddy = GetBuddyInfo(host.UserId);
            return (buddy != null) && (buddy.Invitation != null);
        }

        /// <summary>
        /// Check to see if an invite is pending from a peer.
        /// </summary>
        /// <param name="host">User that might have sent the invitation</param>/
        public bool IsInvitedFromPeer(PNUser host)
        {
            PeerInfo peer = GetPeerInfo(host.UserId);
            return (peer != null) && (peer.Invitation != null);
        }

        /// <summary>
        /// Check to see if an invite is pending from anyone at all.
        /// </summary>
        /// <param name="host">User that might have sent the invitation</param>/
        public bool IsInvited(PNUser host)
        {
            return IsInvitedFromBuddy(host) || IsInvitedFromPeer(host);
        }

        /// <summary>
        /// Look for unanswereqd pending invite
        /// </summary>
        public bool HasUnAnsweredInvite()
        {
            IDictionaryEnumerator enumerator = InviteEnumerator;
            while(enumerator.MoveNext())
            {
                InvitationInfo info = enumerator.Value as InvitationInfo;
                if(info.Owns)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Send rejection of invitation to game session
        /// </summary>
        /// <param name="host">User that sent the invitations</param>
        public void RejectInvite( PNUser host )
        {
            RejectInvite( host, false );
        }

        /// <summary>
        /// Reject a pending invite.
        /// </summary>
        /// <param name="host">User that sent the invitations</param>
        /// <param name="never">Add host to user's never list</param>
        public void RejectInvite( PNUser host, bool never )
        {
            ushort reply = (never ? XonPresNoti.PINVITE_REPLY_NEVER : XonPresNoti.PINVITE_REPLY_NO);
            PMsgInviteAnswer answerlMsg = new PMsgInviteAnswer( this, host, reply );
            answerlMsg.TransactFD();

            BuddyInfo buddy = GetBuddyInfo(host.UserId);
            if(null != buddy)
            {
                buddy.Invitation = null;
            }

            PeerInfo peer = GetPeerInfo(host.UserId);
            if(null != peer)
            {
                peer.Invitation = null;
            }

            if(null != Invites)
            {
                Invites.Remove(host.UserId);
            }
        }

        /// <summary>
        /// Send revocation of game session invitation to one or more users
        /// </summary>
        /// <param name="invited">Users no longer invited</param>
        public void CancelInvite( PNUser[] invited )
        {
            PMsgCancelInvite cancelMsg = new PMsgCancelInvite( this, invited );
            cancelMsg.TransactFD();

            LeaveSession();

            if(null != Invites)
            {
                Invites.Remove(this.UserId);
            }
        }

        /// <summary>
        /// If we are not already in a session this will cause this user
        /// to appear to enter a session.
        /// </summary>
        public void EnterSession(ulong sessionId, bool joinable)
        {
            if(sessionId != MatchSessionId)
            {
                uint state = State;
                state |= XonPresNoti.P_STATE_MASK_PLAYING;

                if(joinable)
                {
                    state |= XonPresNoti.P_STATE_MASK_JOINABLE;
                }

                SetTitleData(state, sessionId, TitleStuff);
            }
        }

        /// <summary>
        /// Enter session and wait for the observer to receive a notification
        /// </summary>
        public void EnterSessionWithObserver(ulong sessionId, bool joinable, PNUser observer)
        {
            if (sessionId != MatchSessionId)
            {
                uint state = State;
                state |= XonPresNoti.P_STATE_MASK_PLAYING;

                if (joinable)
                {
                    state |= XonPresNoti.P_STATE_MASK_JOINABLE;
                }

                SetTitleDataWait(state, sessionId, observer);
            }
        }

        /// <summary>
        /// Make it appear to presence and reporting that we have left any session
        /// that we might have been a part of
        /// </summary>
        public void LeaveSession()
        {
            if(0 != MatchSessionId )
            {
                uint state = State;
                state &= ~(XonPresNoti.P_STATE_MASK_PLAYING|XonPresNoti.P_STATE_MASK_JOINABLE);
                SetTitleData(state, 0, TitleStuff);
            }
        }

        /// <summary>
        /// Lookup a stored message tracking struct by the message ID.
        /// </summary>
        public MessageInfo GetMessageInfo(uint msgId)
        {
            if(null != Messages)
            {
                return Messages[msgId] as MessageInfo;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Lookup all stored message tracking structs by the sending user ID.
        /// </summary>
        public MessageInfo[] GetMessageInfoFrom(PNUser sender)
        {
            return GetMessageInfoTypeFrom(sender, 0);
        }

        /// <summary>
        /// Lookup all stored message tracking structs by the sending user ID and message type.
        /// If the message type is 0 all messages from this user will be returned.
        /// </summary>
        public MessageInfo[] GetMessageInfoTypeFrom(PNUser sender, byte msgType)
        {
            ArrayList messages = new ArrayList();
            IDictionaryEnumerator enumerator = MessageEnumerator;

            while(enumerator.MoveNext())
            {
                MessageInfo info = enumerator.Value as MessageInfo;
                if(info.Message != null && info.Message.SenderID == sender.UserId)
                {
                    if(0 == msgType || msgType == info.Message.Type)
                    {
                        messages.Add(info);
                    }
                }
            }

            return (MessageInfo[])messages.ToArray(typeof(MessageInfo));
        }

        /// <summary>
        /// Delete a message by it's ID. Also removes any tracking structs.
        /// </summary>
        public uint DeleteMessage(uint msgId)
        {
            uint hr = HResult.S_OK;
            PNMsg replyMsg;
            QMsgDeleteMsg deleteMsg = new QMsgDeleteMsg( this, msgId, 0 );
            deleteMsg.TransactFD(out replyMsg);

            QDeleteMsgReplyMsgData deleteReplyData = (QDeleteMsgReplyMsgData)(replyMsg.Data);
            hr = deleteReplyData.HR;

            if(HResult.Failed(hr))
            {
                RO.Error("DeleteMessage[{0:x}]: failed for MsgId: {1:x}, HR: 0x{2:x8}",
                        UserId,
                        msgId,
                        hr);
            }
            else
            {
                RemoveMessageInfo(msgId);
            }

            return hr;
        }

        /// <summary>
        /// Remove messages that have been revoked or deleted on the server (we have received
        /// a deleted message qval for this message ID)
        /// </summary>
        public void RemoveDeletedMessages()
        {
            IDictionaryEnumerator enumerator = MessageEnumerator;
            ArrayList toRemove = new ArrayList();
            while(enumerator.MoveNext())
            {
                MessageInfo info = enumerator.Value as MessageInfo;
                if(info.Deleted)
                {
                    toRemove.Add(info);
                }
            }

            foreach(MessageInfo info in toRemove)
            {
                Messages.Remove(info.Id);
            }
        }

        /// <summary>
        /// For all tracking message structs delete the message on the server. Also
        /// removes tracking struct and returns the array of hresults returned from
        /// DeleteMessage().
        /// </summary>
        public uint[] DeleteAllMessages()
        {
            uint []hresults = null;
            if(null != Messages && Messages.Values.Count > 0)
            {
                hresults = new uint[Messages.Values.Count];
                uint i = 0;
                IDictionaryEnumerator enumerator = MessageEnumerator;

                while(enumerator.MoveNext())
                {
                    MessageInfo info = enumerator.Value as MessageInfo;
                    if(null != info)
                    {
                        hresults[i] = DeleteMessage(info.Id);
                    }

                    i++;
                }
            }

            return hresults;
        }

        /// <summary>
        /// Remove a message tracking struct.
        /// </summary>
        public void RemoveMessageInfo(uint msgId)
        {
            if(null != Messages && Messages.Contains(msgId))
            {
                Messages.Remove(msgId);
            }
        }

        /// <summary>
        /// Send addition to list of voice blocked users
        /// </summary>
        /// <param name="block">User to shut up</param>
        public void Mute( PNUser block )
        {
            PMsgBlockVoice blockMsg = new PMsgBlockVoice( this, block );
            blockMsg.TransactFD();

            Blocks.Add( block.UserId );
            if( Blocks.Count > 250 )
            {
                Blocks.RemoveRange( 0, 25 );
            }

            BlockListVer++;
        }

        /// <summary>
        /// Send deletion from list of voice blocked users
        /// </summary>
        /// <param name="unblock">User to listen to again</param>
        public void UnMute( PNUser unblock )
        {
            PMsgUnblockVoice unBlockMsg = new PMsgUnblockVoice( this, unblock );
            unBlockMsg.TransactFD();

            Blocks.Remove( unblock.UserId );

            BlockListVer++;
        }

        /// <summary>
        /// Send deletion from all voice blocked users
        /// </summary>
        public void UnMuteAll()
        {
            PMsgUnblockVoice unBlockMsg = new PMsgUnblockVoice(this);
            unBlockMsg.TransactFD();

            Blocks.Clear();

            BlockListVer++;
        }

        public void AddUsersToNeverList(ushort count, ulong[] usersToAdd)
        {
            //setup the request object
            AddUsersToNeverListMsg req = new AddUsersToNeverListMsg();
            req.qwUserID = this.UserId;
            req.rgqwNeverListUsers = usersToAdd;
            req.cNeverListUserCount = count;

            //get and send in the SG slot
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.userPuid0 = UserId;
            slot.machinePuid = this.Xbox.XboxId;

            req.header.sgaddr = new xonline.common.protocol.SGADDR();
            req.header.sgaddr.inaSg = this.Xbox.IpSg;
            req.header.sgaddr.dwSpiSg = this.Xbox.SpiSg;
            req.header.sgaddr.qwXboxId = this.Xbox.XboxId;


            //setup the response object
            XRLObject2 resp = new XRLObject2();

            //call the social query XRL
            uint hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.PresNotification, false, req.Xrl, req, ref resp);
            if (hr != HResult.S_OK)
                throw new HResultException(hr, string.Format("AddUsersToNeverList failed. Recieved hr = {0}", hr.ToString("X8")));
        }

        public void RemoveUsersFromNeverList(ushort count, ulong[] usersToRemove)
        {
            //setup the request object
            RemoveUsersFromNeverListMsg req = new RemoveUsersFromNeverListMsg();
            req.qwUserID = this.UserId;
            req.rgqwNeverListUsers = usersToRemove;
            req.cNeverListUserCount = count;

            //get and send in the SG slot
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.userPuid0 = UserId;
            slot.machinePuid = this.Xbox.XboxId;

            req.header.sgaddr = new xonline.common.protocol.SGADDR();
            req.header.sgaddr.inaSg = this.Xbox.IpSg;
            req.header.sgaddr.dwSpiSg = this.Xbox.SpiSg;
            req.header.sgaddr.qwXboxId = this.Xbox.XboxId;

            //setup the response object
            XRLObject2 resp = new XRLObject2();

            //call the social query XRL
            uint hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.PresNotification, false, req.Xrl, req, ref resp);
            if (hr != HResult.S_OK)
                throw new HResultException(hr, string.Format("RemoveUsersFromNeverList failed. Recieved hr = {0}", hr.ToString("X8")));
        }

        public uint[] CanSendMessageToUsers(ushort count, ulong[] usersToCheck)
        {
            //setup the request object
            CanSendMessageToUsersMsg req = new CanSendMessageToUsersMsg();

            req.qwUserID = this.UserId;
            req.rgqwUsers = usersToCheck;
            req.cUserListCount = count;

            //get and send in the SG slot
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.userPuid0 = UserId;
            slot.machinePuid = this.Xbox.XboxId;

            req.header.sgaddr = new xonline.common.protocol.SGADDR();
            req.header.sgaddr.inaSg = this.Xbox.IpSg;
            req.header.sgaddr.dwSpiSg = this.Xbox.SpiSg;
            req.header.sgaddr.qwXboxId = this.Xbox.XboxId;

            //setup the response object
            CanSendMessageToUsersResponse replyData = new CanSendMessageToUsersResponse();
            XRLObject2 resp = replyData;

            //call the social query XRL
            uint hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.PresNotification, false, req.Xrl, req, ref resp);
            if (hr != HResult.S_OK)
                throw new HResultException(hr, string.Format("CanSendMessageToUsers failed. Recieved hr = {0}", hr.ToString("X8")));

            return replyData.rghrResponses;
        }

        /// <summary>
        /// Sets the Console Type Bits in the Local State
        /// </summary>
        private void AddConsoleStateInfo(ref uint state)
        {
            state &= ~XonPresNoti.P_STATE_MASK_CONSOLE_TYPE;
            switch(this.Xbox.ClientType)
            {
                case CSGInfo.ClientType.Xenon:
                    state |= XonPresNoti.P_STATE_ENUM_CONSOLE_XENON;
                    break;
                case CSGInfo.ClientType.PC:
                    state |= XonPresNoti.P_STATE_ENUM_CONSOLE_WINPC;
                    break;
//                case CSGInfo.ClientType.XenonBackCompat:
                default:
                    throw new ApplicationException("Invalid ClientType");
            }
        }

        /// <summary>
        /// Send current state flags, match session and Title data to server
        /// </summary>
        public void SetTitleData()
        {
            uint state = State;
            AddConsoleStateInfo(ref state);
            if(null != _GIBlob)
            {
                SetTitleData( state, MatchSessionId, _GIBlob.GetBytes() );
            }
            else
            {
                SetTitleData( state, MatchSessionId, TitleStuff );
            }
        }

        /// <summary>
        /// Store new value(s). Then send current state flags, match session and Title
        /// data to server
        /// </summary>
        /// <param name="state">New state flags</param>
        public void SetTitleData( uint state )
        {
            uint internalstate = state;
            AddConsoleStateInfo(ref internalstate);

            if(null != _GIBlob)
            {
                SetTitleData(internalstate, MatchSessionId, _GIBlob.GetBytes());
            }
            else
            {
                SetTitleData(internalstate, MatchSessionId, TitleStuff);
            }
        }

        /// <summary>
        /// Store new value(s). Then send current state flags, match session and Title
        /// data to server
        /// </summary>
        /// <param name="matchId">New match session ID</param>
        public void SetTitleData( ulong matchId )
        {
            uint state = State;
            AddConsoleStateInfo(ref state);
            if (null != _GIBlob)
            {
                SetTitleData( state, matchId, _GIBlob.GetBytes() );
            }
            else
            {
                SetTitleData( state, matchId, TitleStuff );
            }
        }

        /// <summary>
        /// Store new value(s). Then send current state flags, match session and Title
        /// data to server
        /// </summary>
        /// <param name="titleStuff">New title data</param>
        public void SetTitleData( byte[] titleStuff )
        {
            uint state = State;
            AddConsoleStateInfo(ref state);
            SetTitleData(state, MatchSessionId, titleStuff);
        }

        /// <summary>
        /// Store new value(s). Then send current state flags, match session and Title
        /// data to server
        /// </summary>
        /// <param name="state">New state flags</param>
        /// <param name="matchId">New match session ID</param>
        /// <param name="titleStuff">New title data</param>
        public void SetTitleData( uint state, ulong matchSessionId, byte[] titleStuff )
        {
            State          = state;
            MatchSessionId = matchSessionId;
            TitleStuff     = titleStuff;

            if(Xbox.ConnectedToFakeSG && LoggedOn)
            {
                GlobalFakeSG.FakeSG.SetUserState(Xbox.XboxId, UserId, matchSessionId, state, titleStuff, (ushort)titleStuff.Length);
            }
        }

        /// <summary>
        /// Store new value(s). Then send current state flags, match session and Title
        /// data to server. The observer subscribes to the user and waits to receive a notification
        /// that state has changed.
        /// </summary>
        /// <param name="state">New state flags</param>
        /// <param name="matchId">New match session ID</param>
        private void SetTitleDataWait(uint state, ulong matchSessionId, PNUser observer)
        {
            if (State == state && MatchSessionId == matchSessionId)
            {
                return;
            }
            
            State = state;
            MatchSessionId = matchSessionId;
            
            if (observer.LoggedOn && LoggedOn)
            {
                observer.AddPeerSubscription(this);
            }

            if (Xbox.ConnectedToFakeSG && LoggedOn)
            {
                GlobalFakeSG.FakeSG.SetUserState(Xbox.XboxId, UserId, matchSessionId, state, TitleStuff, (ushort)TitleStuff.Length);
                if (observer.LoggedOn)
                {
                    try
                    {
                        UserNotification n = observer.WaitForUserNotifications(DATA_TYPES.eBasicPresence);
                        HandleTCPNotification(n);
                    }
                    catch (TimeOutException)
                    {
                        RO.Warn("Timed out waiting for notification");
                    }
                }
                else
                {
                    // Wait for FakeSG to send sgnotifyupdate request
                    Thread.Sleep(5000);
                }
            }
        }

        /// <summary>
        /// Get web friends direct from FD (not webcache)
        /// </summary>
        public PWebFriendReplyMsgData GetWebFriends()
        {
            PNMsg replyMsg;
            PMsgWebFriends webFriendMsg = new PMsgWebFriends( this );
            webFriendMsg.TransactFD(out replyMsg);

            PWebFriendReplyMsgData replyData = (PWebFriendReplyMsgData) replyMsg.Data;

            if( replyData.HR != HResult.S_OK )
                throw new HResultException( replyData.HR, "Get Web Friends LimitedPresence HR = 0x"+replyData.HR.ToString( "X8" ) );

            ValueCheck.Test( "UserId", UserId, replyData.UserID );

            return replyData;
        }

        /// <summary>
        /// Get web friends direct from FD (not webcache)
        /// </summary>
        public PFriendsLimitedPresenceReplyMsgData GetFriendsLimitedPresence()
        {
            PNMsg replyMsg;
            PMMsgFriendsLimitedPresence friendsLimitedPresence = new PMMsgFriendsLimitedPresence(this);
            friendsLimitedPresence.TransactFD(out replyMsg);

            PFriendsLimitedPresenceReplyMsgData replyData = (PFriendsLimitedPresenceReplyMsgData)replyMsg.Data;

            if (replyData.HR!= HResult.S_OK)
                throw new HResultException(replyData.HR, "Get Web Friends HR = 0x" + replyData.HR.ToString("X8"));

            ValueCheck.Test("UserId", UserId, replyData.UserID);

            return replyData;
        }


        /// <summary>
        /// Get web friends direct from FD (not webcache)
        /// </summary>
        public PFriendsNoPresenceReplyMsgData GetFriendsNoPresence()
        {
            PNMsg replyMsg;
            PMMsgFriendsNoPresence friendsNoPresence = new PMMsgFriendsNoPresence(this);
            friendsNoPresence.TransactFD(out replyMsg);

            PFriendsNoPresenceReplyMsgData replyData = (PFriendsNoPresenceReplyMsgData)replyMsg.Data;

            if (replyData.HR != HResult.S_OK)
                throw new HResultException(replyData.HR, "Get Friends No Presence HR = 0x" + replyData.HR.ToString("X8"));

            ValueCheck.Test("UserId", UserId, replyData.UserID);

            return replyData;
        }

        /// <summary>
        /// Get web friends direct from FD (not webcache)
        /// </summary>
        public PGetFriendsListReplyMsgData GetFriendsList(PNUser target)
        {
            PMsgGetFriendsList pMsg = new PMsgGetFriendsList(this, target);
            PNMsg reply;
            pMsg.TransactFD(out reply);
            PGetFriendsListReplyMsgData replyData = (PGetFriendsListReplyMsgData)(reply.Data);

            if (replyData.HR != HResult.S_OK)
                throw new HResultException(replyData.HR, "Get Friends List HR = 0x" + replyData.HR.ToString("X8"));

            return replyData;
        }

        /// <summary>
        /// Get a user's friends list directly from social query FD and matches the passed in HR.
        /// </summary>
        public GetFriendsXrlResponse GetFriendsList(ulong requestingXuid,
            ulong ownerXuid,
            GetFriendSortType sortType,
            int pageSize,
            int pageStart,
            uint expectedResult)
        {
            return GetFriendsList(requestingXuid,
                ownerXuid,
                sortType,
                0,
                0,
                pageSize,
                pageStart,
                expectedResult);
        }
        public GetFriendsXrlResponse GetFriendsList(ulong requestingXuid, 
            ulong ownerXuid, 
            GetFriendSortType sortType, 
            uint titleId,
            ushort localeId,
            int pageSize, 
            int pageStart, 
            uint expectedResult)
        {
            //setup the request object
            GetFriendsXrlRequest req = new GetFriendsXrlRequest();
            req.RequestorXuid = requestingXuid;
            req.OwnerXuid = ownerXuid;
            req.SortType = sortType;
            req.TitleId = titleId;
            req.LocaleId = localeId;
            req.PagingInfo = new PagingInfo();
            req.PagingInfo.PageSize = pageSize;
            req.PagingInfo.PageStart = pageStart;

            //get and send in the SG slot
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.userPuid0 = UserId;

            //setup the response object
            GetFriendsXrlResponse replyData = new GetFriendsXrlResponse();
            XRLObject2 resp = replyData;

            //call the social query XRL
            uint hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.SocialQuery, false, req.Xrl, req, ref resp);
            if (hr != expectedResult)
                throw new HResultException(hr, string.Format("Get User List returned an unexpected HR. Expected hr = {0}. Recieved = {1}", expectedResult.ToString("X8"), hr.ToString("X8")));

            return replyData;
        }

        /// <summary>
        /// Get a user's friends list directly from social query FD
        /// </summary>
        public GetFriendsXrlResponse GetFriendsList(GetFriendSortType sortType, int pageSize, int pageStart)
        {
            return GetFriendsList(this.UserId, this.UserId, sortType, pageSize, pageStart, HResult.S_OK);
        }

        /// <summary>
        /// Request another user's friends list directly from social query FD
        /// </summary>
        public GetFriendsXrlResponse GetFriendsList(ulong ownerXuid, int pageSize, int pageStart)
        {
            return GetFriendsList(this.UserId, ownerXuid, GetFriendSortType.OnlineStatus, pageSize, pageStart, HResult.S_OK);
        }

        /// <summary>
        /// Request another user's friends list sorted by parameter directly from social query FD
        /// </summary>
        public GetFriendsXrlResponse GetFriendsList(ulong ownerXuid, GetFriendSortType sortType, int pageSize, int pageStart)
        {
            return GetFriendsList(this.UserId, ownerXuid, sortType, pageSize, pageStart, HResult.S_OK);
        }

        /// <summary>
        /// Use datacenter port to query presence info for a target.
        /// </summary>
        public ServerTestFramework.LiveService.Presence.PresenceInfo GetPresenceInfo(PNUser target)
        {
            PMsgGetPresenceInfo req = new PMsgGetPresenceInfo(this, target);
            PNMsg rep;

            req.TransactFD(out rep);

            PPresenceInfoReplyMsgData repData = (PPresenceInfoReplyMsgData)rep.Data;
            if(null != repData && null != repData.rgUsers && repData.cdwUsers > 0)
            {
                return repData.rgUsers[0];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Get host sesion data, including windosk endpoint
        /// </summary>
        /// <param name="host">User being asked about</param>
        /// <param name="sessInfo">Session data retrieved</param></param>
        public void GetPeerSession( PNUser host, out XSessionInfo sessInfo )
        {
            PNMsg replyMsg;
            PMsgPeerSession peerSessionMsg = new PMsgPeerSession( this, host );
            peerSessionMsg.TransactFD(out replyMsg);

            PPeerSessionReplyMsgData psReplyMsg = (PPeerSessionReplyMsgData) replyMsg.Data;

            if( psReplyMsg.HostUserID != host.UserId )
            {
                throw new Exception( "got peer session info reply for wrong host" );
            }

            sessInfo = new XSessionInfo();
            sessInfo.TitleId     = psReplyMsg.TitleID;
            sessInfo.TitleVer    = psReplyMsg.TitleVersion;
            sessInfo.TitleRegion = psReplyMsg.TitleRegion;
            sessInfo.XnAddr      = psReplyMsg.XnAddr;
            sessInfo.XnKId       = psReplyMsg.XnKId;
            sessInfo.XnKey       = psReplyMsg.XnKey;
        }

        /// <summary>
        /// Checks for outgoing buddy request
        /// </summary>
        /// <param name="buddy">User being checked</param>
        /// <returns>A request has been sent to buddy</returns>
        public bool BuddyStatusPending( PNUser buddy )
        {
            return BuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_PENDING );
        }

        /// <summary>
        /// Checks for incoming buddy request
        /// </summary>
        /// <param name="buddy">User being checked</param>
        /// <returns>A request has come from buddy</returns>
        public bool BuddyStatusRequested( PNUser buddy )
        {
            return BuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_REQUEST );
        }

        /// <summary>
        /// Checks for established buddy relationship
        /// </summary>
        /// <param name="buddy">User being checked</param>
        /// <returns>User is a fully accepted buddy</returns>
        public bool BuddyStatusOK( PNUser buddy )
        {
            return BuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_OK );
        }

        /// <summary>
        /// Checks for specified buddy stats
        /// </summary>
        /// <param name="buddy">User being checked</param>
        /// <param name="status">Status being checked for</param>
        /// <returns>Is a user a buddy with the given status</returns>
        public bool BuddyStatus( PNUser buddy, byte status )
        {
            BuddyInfo info = GetBuddyInfo(buddy.UserId);
            return (info != null) && (info.Status == status);
        }

        /// <summary>
        /// Checks for existence of buddy list entry (regardless of Status)
        /// </summary>
        /// <param name="buddy">User being checked</param>
        /// <returns>User is in buddy list</returns>
        public bool IsBuddy( PNUser buddy )
        {
            BuddyInfo info = GetBuddyInfo(buddy.UserId);
            return (info != null) && (info.Status != XonPresNoti.NOT_A_BUDDY);
        }

        static public void MutualWaitForDelete(PNUser sender, PNUser receiver)
        {
            MutualWaitForStatus( sender, receiver, XonPresNoti.NOT_A_BUDDY );
        }

        static public void MutualWaitForSentRequest(PNUser sender, PNUser receiver)
        {
            MutualWaitForStatus( sender, receiver, XonPresNoti.P_BUDDY_STATUS_PENDING );
        }

        static public void MutualWaitForRecvRequest(PNUser sender, PNUser receiver)
        {
            MutualWaitForStatus( sender, receiver, XonPresNoti.P_BUDDY_STATUS_REQUEST );
        }

        static public void MutualWaitForFullFriend(PNUser sender, PNUser receiver)
        {
            MutualWaitForStatus( sender, receiver, XonPresNoti.P_BUDDY_STATUS_OK );
        }

        /// <summary>
        /// Wait for a buddy request to a user to be confirmed
        /// </summary>
        /// <param name="buddy">User request was sent to</param>
        public void WaitForBuddyStatusPending( PNUser buddy )
        {
            WaitForBuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_PENDING );
        }

        /// <summary>
        /// Wait for a buddy request from a user to come in
        /// </summary>
        /// <param name="buddy">User that made request</param>
        public void WaitForBuddyStatusRequested( PNUser buddy )
        {
            WaitForBuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_REQUEST );
        }

        /// <summary>
        /// Wait for an accepted buddy request to be confirmed
        /// </summary>
        /// <param name="buddy">User that either made or accepted the request</param>
        public void WaitForBuddyStatusOK( PNUser buddy )
        {
            WaitForBuddyStatus( buddy, XonPresNoti.P_BUDDY_STATUS_OK );
        }

        /// <summary>
        /// Wait for a buddy deletion to be confirmed.
        /// </summary>
        /// <param name="buddy">User that is to be removed</param>
        public void WaitForBuddyStatusDeleted( PNUser buddy )
        {
            WaitForBuddyStatus( buddy, XonPresNoti.NOT_A_BUDDY );
        }

        /// <summary>
        /// Waits and watches Qflags and gets list change and buddy request notifications
        /// (if flags indicate the need to) in order to try for specified buddy stats.
        /// </summary>
        /// <param name="buddy">User waiting on</param>
        /// <param name="status">Satus being watied for</param>
        static public void MutualWaitForStatus( PNUser sender, PNUser receiver, byte status )
        {
            DateTime abortTime = DateTime.Now.AddSeconds(DefaultNotificationWait);

            while (true)
            {

                sender.ProcessQVals();
                receiver.ProcessQVals();

                BuddyInfo sendbi = sender.GetBuddyInfo(receiver.UserId);
                BuddyInfo recvbi = receiver.GetBuddyInfo(sender.UserId);

                if (status == XonPresNoti.NOT_A_BUDDY)
                {
                    // Check if buddy is absent or irelevant
                    if (((sendbi == null) || (sendbi.Status == XonPresNoti.NOT_A_BUDDY)) &&
                        ((recvbi == null) || (recvbi.Status == XonPresNoti.NOT_A_BUDDY)))
                    {
                        break;
                    }
                }
                else if (status == XonPresNoti.P_BUDDY_STATUS_OK)
                {
                    if ((sendbi != null && sendbi.Status == status &&
                          recvbi != null && recvbi.Status == status))
                    {
                        break;
                    }
                }
                else
                {
                    // Check if buddy is present and relevant
                    if ((sendbi != null && sendbi.Status == status &&
                         recvbi != null && recvbi.Status == 3 - status))
                    {
                        break;
                    }
                }

                if (DateTime.Now > abortTime)
                {
                    string message = String.Format("MutualWaitforBuddyStatus(): Sender: {0:x} and Receiver: {1:x} timed out {2} seconds waiting for buddy status: {3}",
                            sender.UserId,
                            receiver.UserId,
                            DefaultNotificationWait,
                            XonPresNoti.BuddyStatusToString(status));
                    throw new TimeOutException((ushort)DefaultNotificationWait, message);
                }


                Thread.Sleep(NotificationPollingInterval);
            }
        }

        /// <summary>
        /// Waits and watches Qflags and gets list change and buddy request notifications
        /// (if flags indicate the need to) in order to try for specified buddy stats.
        /// </summary>
        /// <param name="buddy">User waiting on</param>
        /// <param name="status">Satus being watied for</param>
        public void WaitForBuddyStatus( PNUser buddy, byte status )
        {
            DateTime abortTime = DateTime.Now.AddSeconds( DefaultNotificationWait );

            while( true )
            {
                ProcessQVals();

                BuddyInfo bi = GetBuddyInfo(buddy.UserId);
                if( status == XonPresNoti.NOT_A_BUDDY )
                {
                    // Check if buddy is absent or irelevant
                    if( (bi == null) || (bi.Status == XonPresNoti.NOT_A_BUDDY) )
                    {
                        break;
                    }
                }
                else
                {
                    // Check if buddy is present and relevant
                    if( (bi != null) && (bi.Status == status) )
                    {
                        break;
                    }
                }

                if( DateTime.Now > abortTime )
                {
                    string message = String.Format("WaitForBuddyStatus(): User: {0:x} timed out {1} seconds waiting for buddy status: {2} on user {3:x}",
                            UserId,
                            DefaultNotificationWait,
                            XonPresNoti.BuddyStatusToString(status),
                            buddy.UserId);
                    throw new TimeOutException( (ushort)DefaultNotificationWait, message);
                }

                Thread.Sleep( NotificationPollingInterval );
            }
        }

        public enum PresenceFields
        {
            SessionID = 0x1,
            NickName = 0x2,
            State = 0x4,
            TitleID = 0x8,
            TitleData = 0x10,
            All = 0x1F
        }

        /// <summary>
        /// Gets and processes List Change notification queue items
        /// </summary>
        public void GetListChangeNotifications()
        {
            GetNotifications(XonPresNoti.PQUEUE_LIST_CHANGE);
        }

        /// <summary>
        /// Gets and processes Buddy Request notification queue items
        /// </summary>
        public void GetBuddyRequestNotifications()
        {
            GetNotifications(XonPresNoti.PQUEUE_BUDDY_REQ);
        }

        /// <summary>
        /// Gets and processes Invite notification queue items
        /// </summary>
        public void GetInviteNotifications()
        {
            GetNotifications( XonPresNoti.PQUEUE_INVITE );
        }

        /// <summary>
        /// Gets and processes Invite Answer notification queue items
        /// </summary>
        public void GetInviteAnswerNotifications()
        {
            GetNotifications( XonPresNoti.PQUEUE_INVITE_ANSWER );
        }

        public List<UserNotification> GetRawNotifications(DATA_TYPES notificationType)
        {
            List<UserNotification> result = new List<UserNotification>();
            Xbox.GetUserNotificationFromQueue(UserId, out result);
            return result;
        }

        public ListItem[] GetRawQVals(ushort qType)
        {
            QDequeueReplyMsgData reply = DequeueNotifications(qType);
            return reply.Items;
        }

        /// <summary>
        /// Provide granular control over the dequeue message
        /// </summary>
        /// <param name="qType">Queue to dequeue from</param>
        /// <returns>Dequeue reply data</returns>/
        public QDequeueReplyMsgData DequeueNotifications(ushort qType)
        {
            return DequeueNotifications(qType, 0, 100, UInt16.MaxValue);
        }

        /// <summary>
        /// Provide granular control over the dequeue message
        /// </summary>
        /// <param name="qType">Queue to dequeue from</param>
        /// <param name="startItemID">Item in queue to start with</param>
        /// <param name="maxItems">Max items to return</param>
        /// <param name="maxTotalItemsDataSize">Max total payload data size to return in bytes</param>
        /// <returns>Dequeue reply data</returns>/
        public QDequeueReplyMsgData DequeueNotifications(ushort qType, uint startItemID, ushort maxItems, uint maxTotalItemDataSize)
        {
            uint left = 100;
            QDequeueReplyMsgData reply = null;

            // Spool the dequeue requests
            while (0 != left)
            {
                ServerTestFramework.LiveService.Notification.ListItem[] replyLists = null;
                if (qType == XonPresNoti.PQUEUE_PRESENCE_2)
                {
                    throw new Exception("Only messaging is allowed to call this.");
                }
                else
                {
                    QMsgDequeue dequeueMsg = new QMsgDequeue(this, qType, startItemID, maxItems, maxTotalItemDataSize);
                    PNMsg replyMsg;
                    dequeueMsg.TransactFD(out replyMsg);

                    reply = (QDequeueReplyMsgData)replyMsg.Data;

                    if (HResult.Failed(reply.Hdr.HR))
                    {
                        RO.Error("DequeueNotifications[{0:x}]: failed with HR: 0x{1:x8} ({2})",
                                UserId,
                                reply.Hdr.HR,
                                Global.XErrToString(reply.Hdr.HR));

                        break;
                    }

                    ValueCheck.Test("Dequeue QType", qType, reply.Hdr.QType);
                    ValueCheck.Test("Dequeue UserId", UserId, reply.Hdr.UserID);
                    ValueCheck.Test("Dequeue QValCount", (uint)15, reply.Hdr.QValsLen);
                    replyLists = reply.Items;

                    // Figure out how many items we have left to dequeue
                    left = reply.Hdr.QLeft;

                }

                // TODO-jacobr: Copy the updated qval data into our local qval data, this requires some more
                // work in order to requeue these qvals.
                //
                //_LastQValPacket.Data = reply.Hdr.QVals;
                //_LastQValPacket.DeliveryTime = DateTime.Now;

                //RO.Debug("DequeueNotifications: QVals updated from dequeue: Sequence: {0}, Flags: 0x{1:x8} ({2})",
                //_LastQValPacket.QValSequenceNum,
                //_LastQValPacket.QFlags,
                //XonPresNoti.BuildQFlagsString(_LastQValPacket.QFlags));

                // Distill the raw notification items
                ProcessDequeue(qType, replyLists);
            }

            return reply;
        }

        /// <summary>
        /// Gets and processes notification queue items
        /// </summary>
        /// <param name="qType">ID of Queue to get items from</param>
        public void GetNotifications(ushort qType)
        {
            // Dequeue all of the notifications (this will send them
            // through an internal process that changes state based
            // on the ListIems
            DequeueNotifications(qType);
        }

        /// <summary>
        /// Wait for next message (any).
        /// </summary>
        public QValPacket WaitForNewMessage()
        {
            return WaitForNewMessage(0, 0);
        }

        /// <summary>
        /// Wait for a specific type of message to be delivered to the user.
        /// </summary>
        public QValPacket WaitForNewMessageType(byte messageType)
        {
            return WaitForNewMessage((uint)(messageType << 24), 0xff000000);
        }

        /// <summary>
        /// Wait for a message matching data flags to appear in the 0th slot of the
        /// messaging qvals. Passing zero will return the first non-zero qval.
        /// </summary>
        public QValPacket WaitForNewMessage(uint dataFlags, uint dataMask)
        {
            DateTime abortTime = DateTime.Now.AddSeconds( DefaultNotificationWait );
            QValPacket retPacket = null;

            if (Verbose)
            {
                RO.Debug("WaitForNewMessage[{0:x}]: Waiting on new data: 0x{1:x8} ({2})",
                    UserId,
                    dataFlags,
                    XonPresNoti.BuildMsgNotificationFlagsString(dataFlags));
            }

            while (true)
            {
                if (DateTime.Now > abortTime)
                {
                    throw new TimeOutException((ushort)DefaultNotificationWait, "User[" + UserId.ToString("x") + "] Timed out waiting for new message qval, dataFlags: " + dataFlags.ToString("x8"));
                }

                // Get all delivered qvals for this timeslice
                while (Xbox.ReadUserQValPacket(UserId, out retPacket))
                {
                    for (uint i = 0; i < 3; ++i)
                    {
                        if ((0 != retPacket.NewMessageId(i)) && (dataFlags == (retPacket.NewMessageData(i) & dataMask)))
                        {
                            // got match
                            goto lbFinished;
                        }
                    }

                    // Unmatched packets should still be processed, just warn when
                    // we have some actual flags that will be acted on but were not
                    // caught by the flags filter
                    if (retPacket.QFlags != 0)
                    {
                        RO.Warn("WaitForNewMessage[{0:x}]: Unmatched QValPacket: Sequence: {1}, Flags: 0x{2:x8} ({3}) Ids({4}, {5}, {6}), Data({7:x8}, {8:x8}, {9:x8})",
                            UserId,
                            retPacket.QValSequenceNum,
                            retPacket.QFlags,
                            XonPresNoti.BuildQFlagsString(retPacket.QFlags),
                            retPacket.NewMessageId(0),
                            retPacket.NewMessageId(1),
                            retPacket.NewMessageId(2),
                            retPacket.NewMessageData(0),
                            retPacket.NewMessageData(1),
                            retPacket.NewMessageData(2));
                    }

                    HandleQValPacket(retPacket);
                }

                Thread.Sleep(NotificationPollingInterval);
            }
        lbFinished:

            return retPacket;
        }

        /// <summary>
        /// Wait for a non-zero message ID on the deleted message qval payload
        /// </summary>
        public QValPacket WaitForDeletedMessage()
        {
            return WaitForDeletedMessage(0xffffffff);
        }

        /// <summary>
        /// Wait for a specific message ID on the deleted message qval payload
        /// </summary>
        public QValPacket WaitForDeletedMessage(uint msgId)
        {
            DateTime abortTime = DateTime.Now.AddSeconds( DefaultNotificationWait );
            QValPacket retPacket = null;

            if (Verbose)
            {
                RO.Debug("WaitForDeletedMessage[{0:x}]: Waiting on deleted message", UserId);
            }

            while (true)
            {
                if (DateTime.Now > abortTime)
                {
                    throw new TimeOutException((ushort)DefaultNotificationWait, "User[" + UserId.ToString("x") + "] Timed out waiting for new message qval");
                }

                // Get all delivered qvals for this timeslice
                while (Xbox.ReadUserQValPacket(UserId, out retPacket))
                {
                    // Match any message first, specific message after
                    if (msgId == 0xffffffff && retPacket.DeletedMessageId(0) != 0)
                    {
                        goto lbFinished;
                    }
                    else if (retPacket.DeletedMessageId(0) == msgId)
                    {
                        goto lbFinished;
                    }
                    else
                    {
                        // Unmatched packets should still be processed, just warn when
                        // we have some actual flags that will be acted on but were not
                        // caught by the flags filter
                        if (retPacket.QFlags != 0)
                        {
                            RO.Warn("WaitForDeletedMessage[{0:x}]: Unmatched QValPacket: Sequence: {1}, Flags: 0x{2:x8} ({3})",
                                UserId,
                                retPacket.QValSequenceNum,
                                retPacket.QFlags,
                                XonPresNoti.BuildQFlagsString(retPacket.QFlags));
                        }

                        HandleQValPacket(retPacket);
                    }
                }

                Thread.Sleep(NotificationPollingInterval);
            }
        lbFinished:

            return retPacket;
        }

        /// <summary>
        /// Wait for a single qval flag, note that this method can be bad for internal state since
        /// it doesn't ensure that the items are dequeued or that the qvals are updated correctly.
        /// Also any flags that come in before the one specified will not be correctly handled.
        /// </summary>
        public QValPacket WaitForQFlags(uint qFlagsMask)
        {
            DateTime abortTime = DateTime.Now.AddSeconds(DefaultNotificationWait);
            QValPacket retPacket = null;

            if (Verbose)
            {
                RO.Debug("WaitForQFlags[{0:x}]: Waiting on qflags {1:x} ({2})",
                    UserId,
                    qFlagsMask,
                    XonPresNoti.BuildQFlagsString(qFlagsMask));
            }

            while (true)
            {
                if (DateTime.Now > abortTime)
                {
                    throw new TimeOutException((ushort)DefaultNotificationWait, "User[" + UserId.ToString("x") + "] Timed out waiting for QFlags: " + qFlagsMask.ToString("X8"));
                }

                // Get all delivered qvals for this timeslice
                while (Xbox.ReadUserQValPacket(UserId, out retPacket))
                {
                    if ((retPacket.QFlags & qFlagsMask) == qFlagsMask)
                    {
                        // got match
                        goto lbFinished;
                    }
                    else
                    {
                        // Unmatched packets should still be processed, just warn when
                        // we have some actual flags that will be acted on but were not
                        // caught by the flags filter
                        if (retPacket.QFlags != 0)
                        {
                            RO.Warn("WaitForQFlags[{0:x}]: Unmatched QValPacket: Sequence: {1}, Flags: 0x{2:x8} ({3})",
                                UserId,
                                retPacket.QValSequenceNum,
                                retPacket.QFlags,
                                XonPresNoti.BuildQFlagsString(retPacket.QFlags));
                        }

                        HandleQValPacket(retPacket);
                    }
                }

                Thread.Sleep(QValPollingInterval);
            }
        lbFinished:

            return retPacket;
        }

        public void ProcessQVals(uint seconds, uint hqvFlags)
        {
            if (Verbose)
            {
                RO.Debug("ProcessQVals[{0:x}]: processing qvals for: {1} seconds", UserId, seconds);
            }

            DateTime abortTime = DateTime.Now.AddSeconds(seconds);
            while (abortTime > DateTime.Now)
            {
                Thread.Sleep((int)((1000 * seconds) / 100));
                ProcessQVals(hqvFlags);
            }
        }

        /// <summary>
        /// Process qvals with default settings.
        /// </summary>
        public void ProcessQVals()
        {
            ProcessQVals(0);
        }

        /// <summary>
        /// Process qvals on the wire, dequeue and updating internal state with dequeues.
        /// Flags may be 0 or a combination of the HQV flags to control how the processed
        /// qvals should be processed.
        /// </summary>
        public void ProcessQVals(uint hqvFlags)
        {
            // While we have qval packets queued for this user
            // Dequeue the latest qval packet
            QValPacket packet;
            while (Xbox.ReadUserQValPacket(UserId, out packet))
            {
                TimeSpan Delta = DateTime.Now - packet.DeliveryTime;
                if (Verbose)
                {
                    RO.Debug("ProcessQVals[{0:x}]: Sequence: {1}, QFlags: {2:x8}, ProcessLag: {3}",
                        UserId,
                        packet.QValSequenceNum,
                        packet.QFlags,
                        Delta);
                }

                HandleQValPacket(packet, hqvFlags);
                _LastQValPacket.Copy(packet);
            }
        }

        public void HandleQValPacket(QValPacket packet)
        {
            HandleQValPacket(packet, 0);
        }

        public void HandleQValPacket(QValPacket packet, uint hqvFlags)
        {
            if (packet.QValSequenceNum > _LastQValPacket.QValSequenceNum)
            {
                uint QFlags = packet.QFlags;

                if (Verbose)
                {
                    RO.Debug("HandleQValPacket[{0:x}]: consuming QValSequence: {1}, QFlags: 0x{2:x8}",
                        UserId,
                        packet.QValSequenceNum,
                        packet.QFlags);
                }

                // Process the dequeues based on pending qflags markers
                if ((QFlags & XonPresNoti.QFLAG_MASK_BUDDY_REQ) != 0)
                {
                    GetNotifications(XonPresNoti.PQUEUE_BUDDY_REQ);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_LIST_CHANGE) != 0)
                {
                    GetNotifications(XonPresNoti.PQUEUE_LIST_CHANGE);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_PRESENCE) != 0)
                {
                    throw new Exception("Only messaging is allowed to call this."); //GetNotifications(XonPresNoti.PQUEUE_PRESENCE);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_INVITE) != 0)
                {
                    GetNotifications(XonPresNoti.PQUEUE_INVITE);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_INVITE_ANSWER) != 0)
                {
                    GetNotifications(XonPresNoti.PQUEUE_INVITE_ANSWER);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_TRANSIENT_MSGS) != 0)
                {
                    throw new UnexpectedTestResultException("Got QFLAG_MASK_TRANSIENT_MSGS but Transient messages cannot be dequeued");
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_PEER_PRESENCE) != 0)
                {
                    throw new Exception("Only messaging is allowed to call this."); //GetNotifications(XonPresNoti.PQUEUE_PEER_PRESENCE);
                }
                if ((QFlags & XonPresNoti.QFLAG_MASK_PRESENCE_2) != 0)
                {
                    throw new Exception("Only messaging is allowed to call this."); //GetNotifications(XonPresNoti.PQUEUE_PRESENCE_2);
                }
            }

            if (packet.NewMessageSequenceNum > _LastQValPacket.NewMessageSequenceNum)
            {
                if (Verbose)
                {
                    RO.Debug("HandleQValPacket[{0:x}]: consuming message qval sequence: {1}, Ids: {2:x}, {3:x}, {4:x}",
                        UserId,
                        packet.NewMessageSequenceNum,
                        packet.NewMessageId(0),
                        packet.NewMessageId(1),
                        packet.NewMessageId(2));
                }

                ProcessNewMessages(packet, hqvFlags);
            }

            if (packet.DeletedMessageSequenceNum > _LastQValPacket.DeletedMessageSequenceNum)
            {
                if (Verbose)
                {
                    RO.Debug("HandleQValPacket[{0:x}]: consuming deleted qval sequence: {1}, Ids: {2:x}, {3:x}, {4:x}",
                        UserId,
                        packet.DeletedMessageSequenceNum,
                        packet.DeletedMessageId(0),
                        packet.DeletedMessageId(1),
                        packet.DeletedMessageId(2));
                }

                ProcessDeletedMessages(packet, hqvFlags);
            }
        }

        // Handle all items delivered in the dequeue
        private void ProcessDequeue(uint qType, ListItem[] items)
        {
            if (Verbose)
            {
                RO.Debug("ProcessDequeue[{0:x}]: QType: {1} ({2}), Items.Length: {3}",
                    UserId,
                    qType,
                    XonPresNoti.QTypeToString(qType),
                    items.Length);
            }

            for (int i = 0; i < items.Length; ++i)
            {
                switch (qType)
                {
                    case XonPresNoti.PQUEUE_LIST_CHANGE:
                    case XonPresNoti.PQUEUE_BUDDY_REQ:
                        {
                            ListChangeItem item = (ListChangeItem)items[i].Data;

                            if (HResult.Failed(item.HR))
                            {
                                RO.Error("ProcessDequeue[{0:x}]: failure item index: {1}, HR: {2:x8} ({3})",
                                        i,
                                        UserId,
                                        item.HR,
                                        Global.XErrToString(item.HR));

                                if (item.HR == HResult.XONLINE_E_NOTIFICATION_USER_ALREADY_EXISTS)
                                {
                                    // They're already friends
                                    continue;
                                }
                                else
                                {
                                    throw new HResultException(item.HR, "Negative HRESULT on listchange item: " + i);
                                }
                            }

                            if (item.ListVersion > BuddyListVer)
                            {
                                BuddyListVer = item.ListVersion;
                            }
                            else if (HResult.Succeeded(item.HR))
                            {
                                Global.RO.Warn("ProcessDequeue[{0:x}]: ListChangeItem received with list version <= current BuddyListVer: {1} <= {2}",
                                        UserId,
                                        item.ListVersion,
                                        BuddyListVer);
                            }

                            BuddyInfo buddy = GetBuddyInfo(item.TargetID);
                            if (buddy == null)
                            {
                                PNUser user = Find(item.TargetID);
                                if (user != null)
                                {
                                    buddy = new BuddyInfo(XonPresNoti.NOT_A_BUDDY, user);
                                }
                                else
                                {
                                    buddy = new BuddyInfo(XonPresNoti.NOT_A_BUDDY, item.TargetAcctName);
                                }
                                Buddies[item.TargetID] = buddy;
                            }

                            if (Verbose)
                            {
                                RO.Debug("ProcessDequeue[{0:x}]: BuddyListOperation: {1}, User: {2:x}, UserName: {3}",
                                    UserId,
                                    XonPresNoti.ListChangeOpToString(item.OperationID),
                                    item.TargetID,
                                    item.TargetAcctName);
                            }

                            ValidateListChangeItem(item);

                            switch (item.OperationID)
                            {
                                case XonPresNoti.PLIST_BUDDY_NOP:
                                    if (buddy.Status == XonPresNoti.NOT_A_BUDDY)
                                    {
                                        Buddies.Remove(item.TargetID);
                                    }
                                    break;

                                case XonPresNoti.PLIST_BUDDY_ADD:
                                    if (HResult.Succeeded(item.HR))
                                    {
                                        buddy.Status = XonPresNoti.P_BUDDY_STATUS_PENDING;
                                    }
                                    else
                                    {
                                        Global.RO.Error("Buddy add failed for buddy {0:x}, HR: {1:x}, removing temporary buddy record", item.TargetID, item.HR);
                                        Buddies.Remove(item.TargetID);
                                    }
                                    break;

                                case XonPresNoti.PLIST_BUDDY_ADDED:
                                    buddy.Status = XonPresNoti.P_BUDDY_STATUS_REQUEST;
                                    break;

                                case XonPresNoti.PLIST_BUDDY_ACCEPT:
                                    buddy.Status = XonPresNoti.P_BUDDY_STATUS_OK;
                                    break;

                                case XonPresNoti.PLIST_BUDDY_REJECT:
                                case XonPresNoti.PLIST_BUDDY_DELETE:
                                    Buddies.Remove(item.TargetID);
                                    break;
                                default:
                                    Global.RO.Error("ProcessDequeue[{0:x}]: Invalid ListChange OperationID: {1}",
                                            UserId, item.OperationID);
                                    break;
                            }
                            break;
                        }
                    case XonPresNoti.PQUEUE_INVITE:
                        {
                            InvitationItem item = (InvitationItem)items[i].Data;

                            PNUser invitor = Find(item.HostID);

                            if (Verbose)
                            {
                                RO.Debug("ProcessDequeue[{0:x}]: Invitation received from: {1}",
                                    UserId,
                                    invitor != null ? invitor.Name : item.HostID.ToString("x"));
                            }

                            ValidateInvitationItem(item);

                            BuddyInfo buddy = GetBuddyInfo(item.HostID);
                            if (null != buddy)
                            {
                                buddy.Invitation = item;
                            }

                            PeerInfo peer = GetPeerInfo(item.HostID);
                            if (null != peer)
                            {
                                peer.Invitation = item;
                            }

                            // Add the new invitation object
                            InvitationInfo invite = new InvitationInfo(invitor, item.MatchSessionID);
                            invite.Invitation = item;

                            if (null == Invites)
                            {
                                Invites = new Hashtable();
                            }
                            Invites[item.HostID] = invite;

                            break;
                        }
                    case XonPresNoti.PQUEUE_INVITE_ANSWER:
                        {
                            InvitationAnswerItem item = (InvitationAnswerItem)items[i].Data;

                            if (Verbose)
                            {
                                RO.Debug("ProcessDequeue[{0:x}]: InvitationAnswer received from: {1:x}",
                                    UserId,
                                    item.InviteeID);
                            }

                            ValidateInvitationAnswerItem(item);

                            if (null == Invites)
                            {
                                Invites = new Hashtable();
                            }

                            InvitationInfo invite = Invites[UserId] as InvitationInfo;

                            if (null == invite)
                            {
                                RO.Warn("InvitationAnswer arrived which does not have a corresponding invitation info object, creating one");
                                invite = new InvitationInfo(this, item.MatchSessionID);
                                invite.Owns = true;
                                Invites[UserId] = invite;
                            }
                            else if (invite.Owns == false)
                            {
                                RO.Warn("InvitationAnswer arrived on user who was tracking an invitation but does not own it, setting ownership flag");
                                invite.Owns = true;
                            }

                            invite.InvitationAnswers[item.InviteeID] = item;

                            break;
                        }
                    case XonPresNoti.PQUEUE_PRESENCE:
                        {
                            throw new Exception("Only messaging is allowed to call this.");
                        }
                    case XonPresNoti.PQUEUE_PEER_PRESENCE:
                        {
                            throw new Exception("Only messaging is allowed to call this.");
                        }
                    case XonPresNoti.PQUEUE_PRESENCE_2:
                        {
                            throw new Exception("Only messaging is allowed to call this.");
                        }

                    default:
                        {
                            throw new Exception("Get Notifications wierdness: Bad QType");
                        }
                }
            }
        }

        public UserNotification WaitForUserNotifications(DATA_TYPES notificationType)
        {
            DateTime abortTime = DateTime.Now.AddSeconds(DefaultNotificationWait);
            while (true)
            {
                if (DateTime.Now > abortTime)
                {
                    throw new TimeOutException((ushort)DefaultNotificationWait, "User[" + UserId.ToString("x") + "] Timed out waiting for QFlags: " + notificationType.ToString());
                }

                List<UserNotification> Notis = new List<UserNotification>();
                Xbox.GetUserNotificationFromQueue(UserId, out Notis);
                foreach (UserNotification n in Notis)
                {
                    if (n.NotificationDataType == notificationType)
                    {
                        //match
                        return n;
                    }
                    else
                    {
                        //no match. Handle anyway.
                        RO.Warn("Unmatched Notification found: Type: {0}, ForXuid: {1}, FromXuid: {2}, Recieved on: {3}",
                                n.NotificationDataType,
                                n.ForXuid,
                                n.FromXuid,
                                n.NotificationReceivedTime);
                        Xbox.ProcessTCPNotification(n);
                    }
                }
                Thread.Sleep(NotificationPollingInterval);
            }
        }

        public void ProcessNotifications(uint seconds, DATA_TYPES notificationType)
        {
            if (Verbose)
            {
                RO.Debug("ProcessNotification[{0:x}]: processing notif for: {1} seconds", UserId, seconds);
            }

            DateTime abortTime = DateTime.Now.AddSeconds(seconds);
            while (abortTime > DateTime.Now)
            {
                Thread.Sleep((int)((1000 * seconds) / 100));
                //Handle Notificatin
            }
        }

        public void ProcessNotifications()
        {
            //This is Evil. But there has been instances that external codes do call this immidiately after state change or logon/off. In order not to add sleeps at all those places
            //we put it at one place here. :( We dont like it, but as Jack Bauer says, 'we don't have choice'. Now dont tell me we always have choice. I dont buy it. oh well...
            Thread.Sleep(2000);
            List<UserNotification> notis = new List<UserNotification>();
            Xbox.GetUserNotificationFromQueue(UserId, out notis);
            foreach (UserNotification n in notis)
            {
                Global.RO.Debug("ProcessNotifications: Type:{0}, From:{1}", n.NotificationDataType.ToString(), n.FromXuid);
                HandleTCPNotification(n);
            }
        }

        public void ProcessNotifications(DATA_TYPES notificationType)
        {
            List<UserNotification> notis = new List<UserNotification>();
            Xbox.GetUserNotificationFromQueue(UserId, notificationType, out notis);
            foreach (UserNotification n in notis)
            {
                TimeSpan Delta = DateTime.Now - n.NotificationReceivedTime;
                if (Verbose)
                {
                    RO.Debug("ProcessNotifications for: [{0:x}], From: [{1:x}], Delta:{2}",
                        UserId,
                        n.FromXuid,
                        Delta);
                }
                //Handle Notification.
                HandleTCPNotification(n);
            }

        }

        public void HandleTCPNotification(UserNotification notif)
        {
            switch (notif.NotificationDataType)
            {
                case DATA_TYPES.eAvatar:
                    break;
                case DATA_TYPES.eBasicPresence:
                    {
                        Xbox.ProcessTCPNotification(notif);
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
                    {
                        Xbox.ProcessTCPNotification(notif);
                        break;
                    }
                case DATA_TYPES.ePartyInfo:
                    break;
                case DATA_TYPES.eRichPresenceString:
                    {
                        Xbox.ProcessTCPNotification(notif);
                        break;
                    }
                default:
                    break;
            }

        }

        private void ProcessNewMessages(QValPacket packet, uint hqvFlags)
        {
            for(uint i = 0; i < 3; ++i)
            {
                uint msgId = packet.NewMessageId(i);
                uint msgData = packet.NewMessageData(i);

                if(0 != msgId && 0 != msgData)
                {
                    if (Verbose)
                    {
                        RO.Debug("ProcessNewMessages[{0:x}]: processing MsgId: {1:x}, Data: {2:x8} ({3})",
                            UserId,
                            msgId,
                            msgData,
                            XonPresNoti.BuildMsgNotificationFlagsString(msgData));
                    }

                    if(null != GetMessageInfo(msgId))
                    {
                        // The message has already been indexed on a previous read, we can skip it
                        continue;
                    }

                    //
                    // Retreive the message data
                    //
                    UserMessage msg = UserMessage.CreateBlank();
                    uint setFlags = (0 != (hqvFlags & HQV_ReadMessages)) ? XonPresNoti.MSG_FLAG_READ : 0;

                    uint hr = msg.GetDetails(this, msgId, setFlags, 0);

                    if(HResult.XONLINE_E_MESSAGE_INVALID_MESSAGE_ID == hr)
                    {
                        // This log message is deprecated for now. Test cases in messaging should cover this explicity
                        // this is such a common occurrence when quickly making buddies that it has become a bit annoying
                        //RO.Warn("ProcessNewMessages[{0:x}]: MsgId: {1:x} did not exist may have been revoked or read by another action",
                        //        UserId,
                        //        msgId);
                        continue;
                    }
                    else if(!HResult.Succeeded(hr))
                    {
                        RO.Warn("ProcessNewMessages[{0:x}]: GetDetails() failed for MsgId: {1:x}, HR: 0x{2:x8}",
                                UserId,
                                msgId,
                                hr);
                        continue;
                    }

                    // Save the summary
                    MessageInfo info = new MessageInfo();
                    info.Id          = msgId;
                    info.Data        = msgData;
                    info.Message     = msg;

                    // Index message
                    if(null == Messages)
                    {
                        Messages = new Hashtable();
                    }

                    Messages[info.Id] = info;

                    //
                    // Do special by-type processing
                    //
                    if(XonPresNoti.MSG_TYPE_GAME_INVITE == info.MessageType)
                    {
                        InvitationInfo invite = GetInvitationInfo(info.Message.SenderID);

                        if(null == invite)
                        {
                            invite = new InvitationInfo();

                            invite.Owns         = false;
                            invite.Host         = Lookup[info.Message.SenderID] as PNUser;
                            invite.MatchSession = (ulong)msg.Details.GetQwordProperty( XonPresNoti.MSG_PROP_SESSION_ID );

                            if(null == Invites)
                            {
                                Invites = new Hashtable();
                            }

                            Invites[info.Message.SenderID] = invite;
                        }

                        invite.MessageId = msgId;
                    }

                    //
                    // Handle messaging HQV post process flags
                    //
                    if(0 != (HQV_DeleteMessages & hqvFlags))
                    {
                        DeleteMessage(msgId);
                    }
                }
            }
        }

        private void ProcessDeletedMessages(QValPacket packet, uint hqvFlags)
        {
            for(uint i = 0; i < 3; ++i)
            {
                uint msgId = packet.DeletedMessageId(i);

                if(0 != msgId)
                {
                    if (Verbose)
                    {
                        RO.Debug("ProcessDeletedMessages[{0:x}]: processing MsgId: {1:x}",
                            UserId,
                            msgId);
                    }

                    MessageInfo info = GetMessageInfo(msgId);
                    if(null == info)
                    {
                        info = new MessageInfo();
                        info.Id          = msgId;
                        info.Data        = 0;
                        info.Message     = null;
                    }

                    info.Deleted     = true;

                    // Index message
                    if(null == Messages)
                    {
                        Messages = new Hashtable();
                    }

                    Messages[info.Id] = info;
                }
            }
        }

        //------------------------------------------------------------------------------
        //
        // List Item Validators
        //
        //------------------------------------------------------------------------------
        private void ValidateListChangeItem(ListChangeItem item)
        {

            PNUser target = PNUser.Find(item.TargetID);
            if(target != null)
            {
                // Failures and deletions do not contain the buddy acct name
                if(HResult.Succeeded(item.HR) && item.OperationID != XonPresNoti.PLIST_BUDDY_DELETE && item.OperationID != XonPresNoti.PLIST_BUDDY_REJECT)
                {
                    ValueCheck.Test("ValidateListChangeItem(): TargetAcctName", target.Name.ToLower(), item.TargetAcctName.ToLower());

                    // If the names are different case we trust the server has sent us the canonical buddy name (there are functional
                    // tests that validate this)
                    if(target.Name != item.TargetAcctName)
                    {
                        target.Name = item.TargetAcctName;
                    }
                }
            }
            else
            {
                RO.Warn("ValidateListChangeItem(): TargetID not found in global lookup table");
            }

        }

        private void ValidateInvitationItem(InvitationItem item)
        {

            if(item.TimeSent <= DateTime.Now.AddMinutes(-10))
            {
                RO.Warn("ValidateInvitationItem(): Invitation was sent more than 10 minutes ago");
            }

            PNUser target = PNUser.Find(item.HostID);
            if(target != null)
            {
                ValueCheck.Test("ValidateInvitationItem(): MatchSessionID", target.MatchSessionId, item.MatchSessionID);
                ValueCheck.Test("ValidateInvitationItem(): TitleID", target.Xbox.TitleId, item.TitleID);
            }
            else
            {
                RO.Warn("ValidateInvitationItem(): HostID not found in global lookup table");
            }

        }

        private void ValidateInvitationAnswerItem(InvitationAnswerItem item)
        {
            if(item.TimeSent <= DateTime.Now.AddMinutes(-10))
            {
                RO.Warn("ValidateInvitationAnswerItem(): Invitation answer was sent more than 10 minutes ago");
            }

            if(item.Answer > 2)
            {
                RO.Warn("ValidateInvitationAnswerItem(): Invalid answer value: " + item.Answer);
            }

            PNUser target = PNUser.Find(item.InviteeID);
            if(null != target)
            {
                // If we do not have an outstanding invite don't expect the other user to be in a session
                // they may have rejected the invite
                InvitationInfo invite = target.GetInvitationInfo(UserId);
                if(null != invite)
                {
                    ValueCheck.Test("ValidateInvitationAnswerItem(): MatchSessionID", target.MatchSessionId, item.MatchSessionID);
                }
            }
            else
            {
                RO.Warn("ValidateInvitationAnswerItem(): InviteeID not found in global lookup table");
            }
        }

        private void ValidatePresenceItem(PresenceItem item)
        {
            if(0 == item.State)
            {
                if (Verbose)
                {
                    RO.Debug("Received offline presence record for: {0:x}", item.BuddyID);
                }
                return;
            }

            PNUser target = PNUser.Find(item.BuddyID);
            if(target != null)
            {
                if(0 == (item.State & XonPresNoti.P_STATE_MASK_CLOAKED))
                {
                    ValueCheck.Test("ValidatePresenceItem(): TitleID", target.Xbox.TitleId, item.TitleID);
                    ValueCheck.Test("ValidatePresenceItem(): State", target.State, item.State);
                    ValueCheck.Test("ValidatePresenceItem(): MatchSessionId", target.MatchSessionId, item.MatchSessionID);
                    //ValueCheck.Test("ValidatePresenceItem(): NicknameLengthConsistency", item.Nickname.Length, item.NicknameLen);
                    //ValueCheck.Test("ValidatePresenceItem(): Nickname", target.Name, new UTF8Encoding().GetString(item.Nickname));
                    //ValueCheck.Test("ValidatePresenceItem(): DataLenConsistency", item.TitleStuff.Length, item.TitleStuffLen);
                    //ValueCheck.Test("ValidatePresenceItem(): Data", target.TitleStuff, item.TitleStuff);
                }
            }
            else
            {
                RO.Warn("ValidatePresenceItem(): BuddyID not found in global lookup table");
            }
        }

        private void ValidatePeerPresenceItem(PeerPresenceItem item)
        {
            if(0 == item.State)
            {
                if (Verbose)
                {
                    RO.Debug("Received offline peer presence record for: {0:x}", item.UserID);
                }
                return;
            }

            PNUser target = PNUser.Find(item.UserID);
            if(target != null)
            {
                if(0 == (item.State & XonPresNoti.P_STATE_MASK_CLOAKED))
                {
                    ValueCheck.Test("ValidatePeerPresenceItem(): TitleID", target.Xbox.TitleId, item.TitleID);
                    ValueCheck.Test("ValidatePeerPresenceItem(): State", target.State, item.State);
                    ValueCheck.Test("ValidatePeerPresenceItem(): MatchSessionId", target.MatchSessionId, item.MatchSessionID);
                    ValueCheck.Test("ValidatePeerPresenceItem(): DataLenConsistency", item.TitleStuff.Length, item.TitleStuffLen);
                    ValueCheck.Test("ValidatePeerPresenceItem(): Data", target.TitleStuff, item.TitleStuff);
                }
            }
            else
            {
                RO.Warn("ValidatePeerPresenceItem(): UserID not found in global lookup table");
            }
        }

        private void ValidatePeerSubscribeExResult(PeerSubscribeExReplyData item)
        {
            if (0 == item.dwState)
            {
                if (Verbose)
                {
                    RO.Debug("Received offline peer presence data from PeerSubscribeEx for: {0:x}", item.qwUserID);
                }
                return;
            }

            PNUser target = PNUser.Find(item.qwUserID);
            if (target != null)
            {
                if (0 == (item.dwState & XonPresNoti.P_STATE_MASK_CLOAKED))
                {
                    ValueCheck.Test("ValidatePeerSubscribeExResult(): State", target.State, item.dwState);
                    ValueCheck.Test("ValidatePeerSubscribeExResult(): TitleID", target.Xbox.TitleId, item.dwTitleID);
                    ValueCheck.Test("ValidatePeerSubscribeExResult(): GamerTag", target.Name, item.szGamerTag);
                }
                else
                {
                    RO.Warn("Received cloaked bit set for peer presence data from PeerSubscribeEx for: {0:x}", item.qwUserID);
                }
            }
            else
            {
                RO.Warn("ValidatePeerSubscribeExResult(): UserID not found in global lookup table");
            }
        }

        private void ValidateBasicPresenceNotification(UserNotification item)
        {
            ValueCheck.Test("ValidateBasicPresenceNotification : NotificationType", DATA_TYPES.eBasicPresence, item.NotificationDataType);
            PNUser target = PNUser.Find(item.FromXuid);
            if (target != null)
            {
                if (0 == (target.State & XonPresNoti.P_STATE_MASK_CLOAKED))
                {
                    BasicPresence basic = new BasicPresence();
                    basic.ReadBytes((byte[])item.SubscriptionData);
                    ValueCheck.Test("ValidateBasicPresenceNotification(): TitleID", target.Xbox.TitleId, basic.dwTitleID);
                    ValueCheck.Test("ValidateBasicPresenceNotification(): State", target.State, basic.dwState);
                    ValueCheck.Test("ValidateBasicPresenceNotification(): MatchSessionId", target.MatchSessionId, basic.qwSessionID);
                }
            }
            else
            {
                RO.Warn("ValidateBasicPresenceNotification(): BuddyID {0:x} not found in global lookup table",
                        item.FromXuid);
            }

            // See if this user should even be sending us presence
            bool found = false;
            found = (null != GetBuddyInfo(item.FromXuid));

            if (!found)
            {
                found = (null != GetPeerInfo(item.FromXuid));
            }

            if (!found)
            {
                RO.Error("ValidateBasicPresenceNotification(): BuddyID {0:x} was not in buddies or peers lookup tables for user {1:x}",
                        item.FromXuid, UserId);
            }

        }

        private void ValidateRichPresenceNotification(UserNotification item)
        {
            ValueCheck.Test("ValidateRichPresenceNotification : NotificationType", DATA_TYPES.eRichPresenceString, item.NotificationDataType);
            PNUser target = PNUser.Find(item.FromXuid);
            if (target != null)
            {
                if (0 == (target.State & XonPresNoti.P_STATE_MASK_CLOAKED))
                {
                    RichPresenceData richPresence = new RichPresenceData();
                    richPresence.ReadBytes((byte[])item.SubscriptionData);
                    string rpstring = richPresence.sRichPresence;
                }
            }
            else
            {
                RO.Warn("ValidateRichPresenceNotification(): BuddyID {0:x} not found in global lookup table",
                        item.FromXuid);
            }

            // See if this user should even be sending us presence
            bool found = false;
            found = (null != GetBuddyInfo(item.FromXuid));

            if (!found)
            {
                found = (null != GetPeerInfo(item.FromXuid));
            }

            if (!found)
            {
                RO.Error("ValidateRichPresenceNotification(): BuddyID {0:x} was not in buddies or peers lookup tables for user {1:x}",
                        item.FromXuid, UserId);
            }

        }

        public UserTitle[] EnumerateTitles()
        {
            QMsgEnumTitles req = new QMsgEnumTitles(this);
            PNMsg rep;
            req.TransactFD(out rep);

            QEnumTitlesReplyMsgData repData = (QEnumTitlesReplyMsgData)rep.Data;

            if(HResult.Failed(repData.HR))
            {
                throw new HResultException(repData.HR, "EnumerateTitles() failed failed for user: " + UserId);
            }

            ValueCheck.Test("QEnumTitlesReplyMsgData.TitlesLen", repData.TitlesLen, repData.Titles.Length);

            return repData.Titles;
        }

        public void DeleteTitle(uint titleId)
        {
            QMsgDeleteTitle req = new QMsgDeleteTitle(this, titleId);
            PNMsg rep;
            req.TransactFD(out rep);

            QDeleteTitleReplyMsgData repData = (QDeleteTitleReplyMsgData)rep.Data;

            if(HResult.Failed(repData.HR))
            {
                throw new HResultException(repData.HR, "DeleteTitle() failed failed for user: " + UserId);
            }
        }

        public DATA_OBJECT_SPECIFIER GetBasicPresenceDataObjectSpecifier(ulong subscribeId)
        {
            unsafe
            {
                DATA_OBJECT_SPECIFIER dos = new DATA_OBJECT_SPECIFIER();
                dos.qwOwnerXUID = subscribeId;
                dos.dwDataSubType = 0;
                dos.wDataType = (ushort)DATA_TYPES.eBasicPresence;
                BasicPresence pres = new BasicPresence();
                dos.wObjectSize = (ushort)pres.Size();
                return dos;
            }
        }

        public DATA_OBJECT_SPECIFIER GetRichPresenceDataObjectSpecifier(ulong subscribeId)
        {
            unsafe
            {
                DATA_OBJECT_SPECIFIER dos = new DATA_OBJECT_SPECIFIER();
                dos.qwOwnerXUID = subscribeId;
                dos.dwDataSubType = 0;
                dos.wDataType = (ushort)DATA_TYPES.eRichPresenceString;
                // maximum length of rich presence string is 128 bytes
                RichPresenceData rich = new RichPresenceData();
                rich.sRichPresence = new string(' ', 128);
                dos.wObjectSize = (ushort)rich.Size();
                return dos;
            }
        }

        public int UserControllerIndex
        {
            get
            {
                CSGInfo csg = GlobalFakeSG.FakeSG.GetSlot();
                GlobalFakeSG.FakeSG.LoadSlot(ref csg, this.Xbox.XboxId);

                ulong[] connectedusers = new ulong[4] { csg.userPuid0, csg.userPuid1, csg.userPuid2, csg.userPuid3 };

                //Find out where am I connected.
                for (int i = 0; i < connectedusers.Length; i++)
                {
                    if (connectedusers[i] == this.UserId)
                        return i;
                }

                return -1;

            }
        }

        public void SetMsgFlags(uint msgId, uint setFlags, uint unsetFlags)
        {
            SetMsgFlags(msgId, setFlags, unsetFlags, false);
        }

        public void SetMsgFlags(uint msgId, uint setFlags, uint unsetFlags, bool useDatacenterPort)
        {

            QMsgFlags msgFlags = new QMsgFlags(this, msgId, setFlags, unsetFlags);

            if (useDatacenterPort)
                msgFlags.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;

            PNMsg reply;
            msgFlags.TransactFD(out reply);
            ValueCheck.Test("Reply Data Type", typeof(QFlagsReplyMsgData).Name, reply.Data.GetType().Name);

            QFlagsReplyMsgData replyData = (QFlagsReplyMsgData)(reply.Data);
            if (replyData.hr != HResult.S_OK)
            {
                throw new HResultException(replyData.hr, "Set Flags Message HR = " + replyData.hr.ToString("X08"));
            }
        }

        public void SubscribeToPartnerMarketing()
        {
            UodbWS.SetUserProperty(this.UserId, "f_partner_opt_in", "1");
            FriendsCommon.WaitForXCache();
        }

        public void SubscribeToMSMarketing()
        {
            UodbWS.SetUserProperty(this.UserId, "f_ms_opt_in", "1");
            FriendsCommon.WaitForXCache(); 
        }
    }
}
