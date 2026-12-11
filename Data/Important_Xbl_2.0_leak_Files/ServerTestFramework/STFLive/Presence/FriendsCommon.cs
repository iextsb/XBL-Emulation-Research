// FriendsCommon.cs
//
//  High level manipulation of presance and notification features
//
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Transactions;

using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using Microsoft.Webstore.WstClient;

using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.protocol.SubNoti;
using xonline.common.community;


namespace ServerTestFramework.LiveService.Presence
{
    /// <summary>
    /// Friends Common: high-level presence operation wrapper
    /// </summary>
    public class FriendsCommon
    {
        //
        // Default XBOX/XENON title ids.
        //
        // TODO: need a title store system that will give presence xlast data (currently
        // only way to do this is run the rich presence tests)
        //
        public const uint DefaultXenonTitleId = 0x20B00002;
        public const uint XenonDashTitleId = 0xFFFE07D1;
        public const uint MAXFRIENDS = 100;

        //
        // Pool user creations using bulk user creation
        //
        private static Queue _UserPool = new Queue();
        private static Report _Report = new Report(typeof(FriendsCommon).Name);
        public static uint UserAllocBlockSize = 128;
        public static string BlockAllocPrefix = "AA";

        //
        // Friends Common helper objects
        //
        public UacsCommon    UACS   = null;
        public RandomEx      Random = new RandomEx();

        /// <summary>
        /// Default constructor, friends common creates its own UACSCommon.
        /// </summary>
        public FriendsCommon() : this( new UacsCommon() ) {}

        /// <summary>
        /// Constructor, friends common uses given UACSCommon
        /// </summary>
        /// <param name="uacs">Provides access to high level uacs support</param>
        public FriendsCommon( UacsCommon uacs )
        {
            UACS = uacs;
        }

        /// <summary>
        /// Creates a new PNUser out of a newly createed UODB user
        /// </summary>
        /// <returns>New User</returns>
        public PNUser CreateUser()
        {
            return CreateUser( false );
        }

        /// <summary>
        /// Create a new xenon user in a online/offline state.
        /// <param name="alive">Alive new user</param>
        /// <returns>New User</returns>
        /// </summary>
        public PNUser CreateUser( bool alive )
        {
            return CreateXenonUser(alive);
        }


        /// <summary>
        /// Create a xenon version user using the last released version of the XDK.
        /// </summary>
        public PNUser CreateXenonUser(bool alive)
        {
            return CreateUser(alive, DefaultXenonTitleId, ClientVersions.LatestXenonClientVersion, CSGInfo.ClientType.Xenon);
        }

        /// <summary>
        /// Create a xenon version user using the last released version of the XDK.
        /// </summary>
        public PNUser CreateXenonUser(bool alive, uint titleId)
        {
            return CreateUser(alive, titleId, ClientVersions.LatestXenonClientVersion, CSGInfo.ClientType.Xenon);
        }

        /// <summary>
        /// Create a block of users using the CreateXenonUser() method
        /// </summary>
        public PNUser[] CreateXenonUsers(uint count, bool alive)
        {
            PNUser []users = new PNUser[count];
            for(uint i = 0; i < count; ++i)
            {
                users[i] = CreateXenonUser(alive);
            }
            return users;
        }

        /// <summary>
        /// Create a panorama version user using the last released version of the XDK.
        /// </summary>
        public PNUser CreatePanoramaUser(bool alive)
        {
            return CreateUser(alive, DefaultXenonTitleId, ClientVersions.LatestPCClientVersion, CSGInfo.ClientType.PC);
        }

        /// <summary>
        /// Create a panorama version user using the last released version of the XDK.
        /// </summary>
        public PNUser CreatePanoramaUser(bool alive, uint titleId)
        {
            return CreateUser(alive, titleId, ClientVersions.LatestPCClientVersion, CSGInfo.ClientType.PC);
        }

        /// <summary>
        /// Create a block of users using the CreateXenonUser() method
        /// </summary>
        public PNUser[] CreatePanoramaUsers(uint count, bool alive)
        {
            PNUser[] users = new PNUser[count];
            for (uint i = 0; i < count; ++i)
            {
                users[i] = CreatePanoramaUser(alive);
            }
            return users;
        }

        /// <summary>
        /// Legacy.  Use ClientType.
        /// </summary>
        public PNUser CreateUser(bool logon, uint titleId, ulong clientVersion, bool isXenon)
        {
            return CreateUser(logon, titleId, clientVersion, CSGInfo.ClientType.Xenon);
        }

        /// <summary>
        /// Explicitly create a user in a known title, client version and using xenon/xbox authdataflags
        /// </summary>
        public PNUser CreateUser( bool logon, uint titleId, ulong clientVersion, CSGInfo.ClientType clientType)
        {
            PNUser user = null;
            lock(_UserPool)
            {
                if(0 == _UserPool.Count)
                {
                    _Report.Debug("CreateUser(): out of free user objects");
                    AllocateUsers(UserAllocBlockSize);
                    WaitForXCache();
                }
                user = _UserPool.Dequeue() as PNUser;
            }

            if(user == null)
            {
                throw new UnexpectedTestResultException("Fatal: could not get an allocated user from the user pool");
            }

            this.UserChangeTitle(user, titleId, clientVersion, clientType);

            if( logon )
            {
                LogonUser( user, user.Xbox, false );
            }

            return user;
        }

        /// <summary>
        /// Release a block of users see ReleaseUser(PNUser user)
        /// </summary>
        public void ReleaseUsers(PNUser [] list)
        {
            foreach(PNUser user in list)
            {
                ReleaseUser(user);
            }
        }

        /// <summary>
        /// Release a user back the global shared user pool. Don't do this
        /// unless you know this user is clean for another test. This is mainly
        /// used a test case speed optimization or could be used during stress.
        ///
        /// In practice this is rarely neccessary.
        /// </summary>
        public void ReleaseUser(PNUser user)
        {
            lock(_UserPool)
            {
                _UserPool.Enqueue(user);
            }
        }

        /// <summary>
        /// Creates a new PNUser out of a newly createed Web Linked UODB user
        /// </summary>
        /// <returns>New User</returns>
        public PNUser CreateLinkedUser()
        {
            return CreateLinkedUser( false );
        }

        /// <summary>
        /// Creates a new PNUser out of a newly createed Web Linked UODB user,
        /// and optionally logs that user on.
        /// </summary>
        /// <param name="logon">Log on (Alive) new user</param>
        /// <returns>New User</returns>
        public PNUser CreateLinkedUser( bool logon )
        {
            Owner owner = new Owner( Random.GenerateRandomString( "StfPN", 15 ) );
            ulong userId = UACS.CreateUser( owner );
            byte[] webId = UACS.GenerateWebId( userId );

            LinkUser( owner, userId, webId );

            // Wait for link to propegate
            WaitForXCache();

            PNUser user = new PNUser( owner.gamertag, userId );
            user.WebId = webId;

            if( logon )
            {
                LogonUser( user );
            }

            return user;
        }

        /// <summary>
        /// Link an account using the owner puid and owner object
        /// return the user puid (used for testing minor accounts).
        /// </summary>
        protected void LinkUser(Owner owner, ulong userPuid, byte[] webPuid)
        {
            XRLLinkWebAccountResponse resp;
            XRLLinkWebAccount req = new XRLLinkWebAccount();
            req.cardHolder = owner.cardHolder;
            req.cardNumber = owner.cardNumber;
            req.postalCode = owner.postalCode;
            req.phoneExtension = owner.phoneExtension;
            req.phoneNumber = owner.phoneNumber;
            req.phonePrefix = owner.phonePrefix;
            req.gamertag = owner.gamertag;
            req.webId = webPuid;

            if(!req.Execute(out resp))
            {
                UnexpectedXRLTestResultException e = new UnexpectedXRLTestResultException("FriendsCommon.LinkUser() failed to link owner account: " + req.GetDumpString());
                e.xrl=req;
                throw e;
            }

            Global.RO.Debug("Account linked: OwnerPuid: " + resp.OwnerPuid.ToString("x") + ", UserPuid: " + resp.UserPuid.ToString("x") + ", WebPuid: " + Hexer.tohex(webPuid));
        }

        /// <summary>
        /// Alives a user into presence seting up a new PNXbox for the user to connect to the
        /// FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser( PNUser user )
        {
            return LogonUser( user, user.Xbox, false );
        }

        /// <summary>
        /// Alives a user into presence seting up a new PNXbox for the user to connect to the
        /// FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <param name="appearOffline">Set this flag to logon cloaked</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser(PNUser user, bool appearOffline)
        {
            return LogonUser( user, user.Xbox, appearOffline);
        }

        /// <summary>
        /// Alives a user into presence with a particular Tittle ID, seting up a new PNXbox for the user to
        /// connect to the FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <param name="titleId">Title to log into</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser( PNUser user, uint titleId )
        {
            return LogonUser( user, titleId, false );
        }

        /// <summary>
        /// Alives a user into presence with a particular Tittle ID, seting up a new PNXbox for the user to
        /// connect to the FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <param name="titleId">Title to log into</param>
        /// <param name="appearOffline">Set this flag to logon cloaked</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser( PNUser user, uint titleId, bool appearOffline)
        {
            PNXbox xbox = null;

            // If the user has a Xbox change their title ID
            // else log them in on a brand new xbox
            if(null != user.Xbox)
            {
                xbox = user.Xbox;
                xbox.ChangeTitle(titleId);
            }
            else
            {
                 xbox = new PNXbox( titleId );
            }
            return LogonUser( user, xbox, appearOffline);
        }

        /// <summary>
        /// Alives a user into presence, optionally seting up a new PNXbox for the user
        /// to connect to the FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <param name="xbox">Xbox to connect user through, null to create one</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser( PNUser user, PNXbox xbox )
        {
            return LogonUser(user, xbox, false);
        }

        /// <summary>
        /// Alives a user into presence, optionally seting up a new PNXbox for the user
        /// to connect to the FakeSG with.
        /// </summary>
        /// <param name="user">User to logon</param>
        /// <param name="xbox">Xbox to connect user through, null to create one</param>
        /// <param name="appearOffline">Set this flag to logon cloaked</param>
        /// <returns>Success Flavor of HR returned in alive reply msg</returns>
        public uint LogonUser( PNUser user, PNXbox xbox, bool appearOffline)
        {
            if( user.LoggedOn )
            {
                Global.RO.Error( "FriendsCommon.LoginUser(): User Already Logged On" );
                return HResult.S_OK;
            }

            // If the user passes a null xbox create a default xbox
            if( xbox == null )
            {
                xbox = new PNXbox();
            }

            // Make sure they exist on the xbox both in the STF appdomain and in the
            // FakeSG appdomain
            user.Connect(xbox);

            // By default when you alive you are cloaked, this is enforced on
            // the server
            uint hr = user.Alive();
            if(HResult.Succeeded(hr))
            {
                if(appearOffline)
                {
                    // Don't change the state bits
                    user.SetTitleData();
                }
                else
                {
                    user.State &= ~(XonPresNoti.P_STATE_MASK_CLOAKED);
                    user.SetTitleData();
                }
            }

            return hr;
        }

        /// <summary>
        /// Disconnect the user on the xbox living in the fake sg (clears their user
        /// slot) and clear the user's internal presence state.
        /// </summary>
        /// <param name="user"></param>
        public void LogoffUser( PNUser user )
        {
            if( ! user.LoggedOn )
            {
                Global.RO.Error( "FriendsCommon: User already logged off" );
            }
            else
            {
                user.Disconnect();
                user.ClearState();
            }
        }

        /// <summary>
        /// Used to setup operations that require users to be logged on and stores their
        /// initail state so it can be restored
        /// </summary>
        /// <param name="user1">First user</param>
        /// <param name="wasOffline1">Original logon state of first user</param>
        /// <param name="user2">Second user</param>
        /// <param name="wasOffline2">Original logon state of second user</param>
        private void PrepUserPair( PNUser user1, out bool wasOffline1, PNUser user2, out bool wasOffline2 )
        {
            wasOffline1 = !user1.LoggedOn;
            if( wasOffline1 )
            {
                LogonUser( user1 );
            }

            wasOffline2 = !user2.LoggedOn;
            if( wasOffline2 )
            {
                LogonUser( user2 );
            }
        }

        /// <summary>
        /// Used to cleanup after operations that required users to be logged on based on
        /// their initail state
        /// </summary>
        /// <param name="user1">First user</param>
        /// <param name="wasOffline1">Original logon state of first user</param>
        /// <param name="user2">Second user</param>
        /// <param name="wasOffline2">Original logon state of second user</param>
        private void RestoreUserPair( PNUser user1, bool wasOffline1, PNUser user2, bool wasOffline2 )
        {
            if( wasOffline1 && user1.LoggedOn )
            {
                LogoffUser( user1 );
            }

            if( wasOffline2 && user2.LoggedOn )
            {
                LogoffUser( user2 );
            }
        }

        /// <summary>
        /// Asks someone who isn't already a buddy to be one or just verifies that the
        /// request has been made
        /// </summary>
        /// <param name="requestor">User doing asking</param>
        /// <param name="requestee">User being asked</param>
        public void RequestFriend( PNUser requestor, PNUser requestee )
        {
            // Get initial logon state of users and log them in if they're not
            bool requestorOffline;
            bool requesteeOffline;
            PrepUserPair( requestor, out requestorOffline, requestee, out requesteeOffline );

            // Make sure we're not already buddies
            if( requestor.BuddyStatusOK( requestee ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Making a request to someone who's arleady a buddy." );
            }
            if( requestee.BuddyStatusOK( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Asking someone to be my buddy who thinks I already am." );
            }

            // If requestor hasn't arleady made the request do it
            if( ! requestor.BuddyStatusPending( requestee ) )
            {
                requestor.AddBuddy( requestee );
                requestor.WaitForBuddyStatusPending( requestee );
                requestee.WaitForBuddyStatusRequested( requestor );
            }

            // Requestee had to have been asked by now
            if( ! requestee.BuddyStatusRequested( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Buddy with request status missing." );
            }

            // Restore users original logon state
            RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
        }

        /// <summary>
        /// Verifies tht a buddy request can be accepted and does it
        /// </summary>
        /// <param name="requestee">User that been asked</param>
        /// <param name="requestor">User that did asking</param>
        public void AcceptFriend( PNUser requestee, PNUser requestor )
        {
            // Get initial logon state of users and log them in if they're not
            bool requestorOffline;
            bool requesteeOffline;
            PrepUserPair( requestor, out requestorOffline, requestee, out requesteeOffline );

            // Make sure we're not already buddies
            if( requestee.BuddyStatusOK( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Accepting a buddy request from someone that arleady a buddy." );
            }
            if( requestor.BuddyStatusOK( requestee ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Getting a reaquest from someone who thinks we're already buddies." );
            }

            // Make sure request is pending
            if( ! requestee.BuddyStatusRequested( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Trying to accept a request when I haven't been asked." );
            }
            if( ! requestor.BuddyStatusPending( requestee ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Trying to accept a request from someone that doesn't think they asked." );
            }

            // Seal the deal
            requestee.AcceptBuddy( requestor );
            requestee.WaitForBuddyStatusOK( requestor );
            requestor.WaitForBuddyStatusOK( requestee );

            // Restore users original logon state
            RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
        }

        /// <summary>
        /// Verifies tht a buddy request can be rejected and does it
        /// </summary>
        /// <param name="requestee">User that been asked</param>
        /// <param name="requestor">User that did asking</param>
        public void RejectFriend( PNUser requestee, PNUser requestor )
        {
            RejectFriend( requestee, requestor, false);
        }

        /// <summary>
        /// Verifies tht a buddy request can be rejected and does it
        /// </summary>
        /// <param name="requestee">User that been asked</param>
        /// <param name="requestor">User that did asking</param>
        /// <param name="never">Put them on never list?</param>
        public void RejectFriend( PNUser requestee, PNUser requestor, bool never )
        {
            // Get initial logon state of users and log them in if they're not
            bool requestorOffline;
            bool requesteeOffline;
            PrepUserPair( requestor, out requestorOffline, requestee, out requesteeOffline );

            // Make sure we're not already buddies
            if( requestee.BuddyStatusOK( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Rejecting a buddy request from someone that arleady a buddy." );
            }
            if( requestor.BuddyStatusOK( requestee ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Getting a reject from someone who thinks we're already buddies." );
            }

            // Make sure request is pending
            if( ! requestee.BuddyStatusRequested( requestor ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Trying to reject a request when I haven't been asked." );
            }
            if( ! requestor.BuddyStatusPending( requestee ) )
            {
                RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                throw new Exception( "Buddy status problem. Trying to reject a request from someone that doesn't think they asked." );
            }

            // Seal the deal
            requestee.RejectBuddy( requestor, never );
            requestee.WaitForBuddyStatusDeleted( requestor );
            requestor.WaitForBuddyStatusDeleted( requestee );

            // Restore users original logon state
            RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
        }

        /// <summary>
        /// Establish a one to many friend relationship
        /// </summary>
        public void MakeFriends( PNUser requestor, PNUser []requestee)
        {
            foreach(PNUser f in requestee)
            {
                MakeFriend(requestor, f);
            }
        }

        /// <summary>
        /// Verifies, Finishes, or completes from the start the exstablishment of buddy
        /// relationship for two users.
        /// </summary>
        /// <param name="requestor">User doing asking</param>
        /// <param name="requestee">User being asked</param>
        public void MakeFriend( PNUser requestor, PNUser requestee )
        {
            // Get initial logon state of users and log them in if they're not
            bool requestorOffline;
            bool requesteeOffline;
            PrepUserPair( requestor, out requestorOffline, requestee, out requesteeOffline );

            // if requestor areledy thinks requestee is a buddy
            bool friendsAlready = false;
            if( requestor.BuddyStatusOK( requestee ) )
            {
                // Make sure requestee agrees they are and flag the deal as done
                if( ! requestee.BuddyStatusOK( requestor ) )
                {
                    RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                    throw new Exception( "Buddy status mismatch. If one is OK, both should be." );
                }
                friendsAlready = true;
            }
            else
            {
                // Make Sure requestee also thinks they're not buddies yet
                if( requestee.BuddyStatusOK( requestor ) )
                {
                    RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                    throw new Exception( "Buddy status mismatch. If one isn't OK, both should be." );
                }
            }

            // Do the Deal
            if( ! friendsAlready )
            {
                // If requestor has arleady recived request, accept it
                if( requestor.BuddyStatusRequested( requestee ) )
                {
                    requestor.AcceptBuddy( requestee );
                }
                else
                {
                    // If requestor hasn't arleady made the request do it
                    if( ! requestor.BuddyStatusPending( requestee ) )
                    {
                        requestor.AddBuddy( requestee );
                        requestor.WaitForBuddyStatusPending( requestee );
                        requestee.WaitForBuddyStatusRequested( requestor );
                    }

                    // Requestee had to have been asked by now
                    if( ! requestee.BuddyStatusRequested( requestor ) )
                    {
                        RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                        throw new Exception( "Buddy status problem. Buddy with request status missing." );
                    }

                    requestee.AcceptBuddy( requestor );
                }
                requestee.WaitForBuddyStatusOK( requestor );
                requestor.WaitForBuddyStatusOK( requestee );

                requestor.Xbox.SendSubscribeForUser(requestor.UserId, new DATA_OBJECT_SPECIFIER[] { requestor.GetBasicPresenceDataObjectSpecifier(requestee.UserId) });
                Thread.Sleep(100);
                requestor.Xbox.SendSubscribeForUser(requestor.UserId, new DATA_OBJECT_SPECIFIER[] { requestor.GetRichPresenceDataObjectSpecifier(requestee.UserId) });
                requestee.Xbox.SendSubscribeForUser(requestee.UserId, new DATA_OBJECT_SPECIFIER[] { requestee.GetBasicPresenceDataObjectSpecifier(requestor.UserId) });
                Thread.Sleep(100);
                requestee.Xbox.SendSubscribeForUser(requestee.UserId, new DATA_OBJECT_SPECIFIER[] { requestee.GetRichPresenceDataObjectSpecifier(requestor.UserId) });

                ProcessInitialAnnounce(requestee, requestor);
                ProcessInitialAnnounce(requestor, requestee);
            }

            // Restore users original logon state
            RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );



        }

        /// <summary>
        /// Makes 2 users friends of each other, given their puids.
        /// This version is much faster to execute than MakeFriend:
        ///   It pokes directly at the uodb sproc rather than going through the normal process.
        ///   No major verification is done.
        /// </summary>
        public void MakeFriendFast(ulong puid0, ulong puid1)
        {
            //get gamertags for these users
            string tag0 = UodbWS.GetGamertag(puid0);
            string tag1 = UodbWS.GetGamertag(puid1);

            //add friend request from 0 to 1
            {
                WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);

                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_pres_add_friend_V2";
                ws.SetHashVal(puid0);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", puid0);
                ws.AddParameter("@bi_friend_puid", puid1);
                ws.AddParameter("@vc_friend_gamertag", tag1);

                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    string extraInfo="";
                    if (hr==2148868098) extraInfo+=" (E_NOTIFICATION_LIST_FULL)";

                    throw new System.Exception("MakeFriendFast: sproc failed: p_pres_add_friend_V2: hr=" + hr + extraInfo);
                }
            }

            //1 gets friend request from 0
            {
                WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);

                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_pres_added_friend_V2";
                ws.SetHashVal(puid1);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", puid1);
                ws.AddParameter("@bi_friend_puid", puid0);
                ws.AddParameter("@vc_friend_gamertag", tag0);

                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    string extraInfo="";
                    if (hr==2148868105) extraInfo+=" (E_NOTIFICATION_OTHER_LIST_FULL)";

                    throw new System.Exception("MakeFriendFast: sproc failed: p_pres_added_friend: hr=" + hr + extraInfo);
                }
            }

            //1 accepts friend request from 0
            {
                WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);

                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_pres_accept_friend_V2";
                ws.SetHashVal(puid1);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", puid1);
                ws.AddParameter("@bi_friend_puid", puid0);

                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new System.Exception("MakeFriendFast: sproc failed: p_pres_accept_friend: hr=" + hr);
                }
            }

            //0 gets acceptance of friend request from 1
            {
                WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);

                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_pres_accepted_friend_V2";
                ws.SetHashVal(puid0);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", puid0);
                ws.AddParameter("@bi_friend_puid", puid1);

                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new System.Exception("MakeFriendFast: sproc failed: p_pres_accepted_friend: hr=" + hr);
                }
            }
        }

        // The buddy setup will do an initial announce/subscribed and we
        // receive a single presence item which we should dequeue to keep
        // from interfering with tests that will be expecting later presence
        // items
        public void ProcessInitialAnnounce(PNUser user, PNUser target)
        {
            UserNotification unoti = null ;
            PNUser.BuddyInfo bi = null;

            bi = user.GetBuddyInfo(target.UserId);
            ValueCheck.TestNotNull("BuddyInfo", bi);
            if(user.Xbox.CanConsumeRichPresence())
            {
                // Make sure we've gotten a presence item
                if(null == bi.RichPresenceData)
                {
                    unoti = user.WaitForUserNotifications(DATA_TYPES.eRichPresenceString);
                }
            }
            else
            {
                if(0== bi.BasicPresenceData.State)
                {
                    unoti = user.WaitForUserNotifications(DATA_TYPES.eBasicPresence);
                }
            }

            // Process the initial presence item dequeue if it hasn't already been handled
            if(null != unoti)
            {
                user.HandleTCPNotification(unoti);
            }
        }

        /// <summary>
        /// Verifies or does the removal of a buddy relationship for two uesrs
        /// </summary>
        /// <param name="requestor">User doing asking</param>
        /// <param name="requestee">User being asked</param>
        public void DeleteFriend( PNUser requestor, PNUser requestee )
        {
            // Get initial logon state of users and log them in if they're not
            bool requestorOffline;
            bool requesteeOffline;
            PrepUserPair( requestor, out requestorOffline, requestee, out requesteeOffline );

            // if requestor areledy thinks requestee isn't a buddy
            bool estrangedAlready = false;
            if( ! requestor.IsBuddy( requestee ) )
            {
                // Make sure requestee aggrees they're not and flag the delete already done
                if( requestee.IsBuddy( requestor ) )
                {
                    RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                    throw new Exception( "Buddy status mismatch. If one is missing, both should be." );
                }
                estrangedAlready = true;
            }
            else
            {
                // Make Sure requestee thinks they're buddies
                if( ! requestee.IsBuddy( requestor ) )
                {
                    RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
                    throw new Exception( "Buddy status mismatch. If one is there, both should be." );
                }
            }

            // Do the delete
            if( ! estrangedAlready )
            {
                if( requestor.BuddyStatusRequested( requestee ) )
                {
                    requestor.RejectBuddy( requestee );
                }
                else
                {
                    requestor.DeleteBuddy( requestee );
                }
                requestor.WaitForBuddyStatusDeleted( requestee );
                requestee.WaitForBuddyStatusDeleted( requestor );
            }

            // Restore users original logon state
            RestoreUserPair( requestor, requestorOffline, requestee, requesteeOffline );
        }

        /// <summary>
        /// Manually allocate users in the global PNUser queue using the bulk user allocator
        /// </summary>
        private void AllocateUsers(uint count)
        {
            _Report.Debug("Allocating {0} users...", count);
            ProgressInfo progress = new ProgressInfo("Allocating users", count, 1);

            // Create the new bulk user set
            BulkUserSet userSet;
            UodbWS.CreateBulkUsers(
                /*GT Prefix*/BlockAllocPrefix, 
                count,
                /*OfferID. we are using OfferType.StarterKit12Month*/ 0xFFFE000080000008, 
                /*Country code*/(byte)103, 
                /*isXenon*/true, 
                /*Partner Optin*/false, 
                /*Out userset*/out userSet
                );
            for(uint i = 0; i < userSet.Count; ++i)
            {
                // Create the user object
                PNUser user = new PNUser(userSet.IndexToGamertag(i), userSet.IndexToPuid(i));

                // Put user onto free stack
                _UserPool.Enqueue(user);
                progress.Step();
            }

            progress.Finish();
            _Report.Debug("Allocated {0} users", count);
        }

        /// <summary>
        /// Manually allocate a block of xenon users. These users will not be populated
        /// in the default user pool.
        /// <summary>
        public PNUser[] CreateXenonUsers(string prefix, uint count, byte countryCode)
        {
            prefix = prefix.Trim().Substring(0, 2);
            PNUser[] returned = new PNUser[count];

            // Create the new bulk user set
            BulkUserSet userSet;
            UodbWS.CreateBulkUsers(
                /*GT Prefix*/BlockAllocPrefix,
                count,
                /*OfferID. we are using OfferType.StarterKit12Month*/ 0xFFFE000080000008,
                /*Country code*/countryCode,
                /*isXenon*/true,
                /*Partner Optin*/false,
                /*Out userset*/out userSet
                );

            for(uint i = 0; i < userSet.Count; ++i)
            {
                // Create the user object, connect user to xenon version xbox
                PNUser user = new PNUser(userSet.IndexToGamertag(i), userSet.IndexToPuid(i));
                PNXbox xbox = new PNXbox(DefaultXenonTitleId, ClientVersions.LatestXenonClientVersion, true);
                user.Connect(xbox);
                returned[i] = user;
            }

            return returned;
        }


        /// <summary>
        ///  Legacy.  Use ClientType
        /// </summary>
        public void UserChangeTitle(PNUser user, uint titleId, ulong clientVersion, bool isXenon)
        {
            UserChangeTitle(user, titleId, clientVersion, CSGInfo.ClientType.Xenon );
        }

        /// <summary>
        /// High level title change function. Automatically changes title of the currently connected
        /// xbox on the user or intantiates a new xbox with the provided title information.
        /// </summary>
        public void UserChangeTitle(PNUser user, uint titleId, ulong clientVersion, CSGInfo.ClientType clientType )
        {
            // Create a new xbox for the user if one is not linked or it is not the correct
            // type of client
            //
            // else reconnect to existing xbox
            if(     null == user.Xbox ||
                (user.Xbox.ClientType != clientType) ||
                (user.Xbox.ClientVersion != clientVersion))
            {
                user.Xbox = new PNXbox(titleId, clientVersion, clientType);
            }
            else
            {
                if(user.Xbox.TitleId != titleId)
                {
                    user.Xbox.ChangeTitle(titleId);
                }
            }
        }

        /// <summary>
        /// Wait for time for xcache.
        /// </summary>
        public static void WaitForXCache()
        {
            int wait = Config.GetIntSetting(Setting.xcache_db_pollingInterval);
            Global.RO.Debug("Sleeping " + wait.ToString() + "s (for Xcache)");
            Thread.Sleep(wait * 1000);
        }

        /// <summary>
        /// Makes two users friends by hitting the databases directly 
        /// Cache layer is NOT updated.
        /// </summary>
        public static void LightWeightMakeFriends(ulong userId, ulong friendId, string userGamertag, string friendGamertag)
        {
            LightWeightFriendAdd(userId, friendId, userGamertag, friendGamertag);
            LightWeightFriendAccept(friendId, userId);
        }

        /// <summary>
        /// Adds a friend relationship by doing inserts on both UODB partitions by passing the cache layer. 
        /// </summary>
        /// <param name="userId">xuid of user requesting friendship</param>
        /// <param name="friendId">xuid of target user</param>
        /// <param name="userGamertag">gamertag of requesting user</param>
        /// <param name="friendGamertag">request target gamertag</param>
        public static void LightWeightFriendAdd(ulong userId, ulong friendId, string userGamertag, string friendGamertag)
        {
            if (string.IsNullOrEmpty(userGamertag) || userGamertag.Length >= PresDefs.XONLINE_GAMERTAG_SIZE)
            {
                throw new ArgumentException("userGamertag is the wrong length", "userGamertag");
            }

            if (string.IsNullOrEmpty(friendGamertag) || friendGamertag.Length >= PresDefs.XONLINE_GAMERTAG_SIZE)
            {
                throw new ArgumentException("friendGamertag is the wrong length", "friendGamertag");
            }

            using (TransactionScope txnScope = new TransactionScope())
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE),
                        ws2 = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    /*
                    * Do the sproc calls in the same order as the xuids.
                    * This prevents issues if both users are making friend requests to each other at the same time.
                    */
                    ws.ClearParameters();

                    ws.StoredProc = "dbo.p_pres_add_friend_V2";
                    ws.Partition = ws.CalcPartition(userId);

                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                    ws.AddParameter("@bi_user_puid", userId);
                    ws.AddParameter("@bi_friend_puid", friendId);
                    ws.AddParameter("@vc_friend_gamertag", friendGamertag);
                    ws.AddParameter("@i_friend_limit", Config.GetSetting("presence_MaxFriends"));

                    WstDataReader reader = ws.Execute();
                    uint hr = (uint)ws.GetIntParameter("@RETVAL");

                    if (HResult.Failed(hr))
                    {
                        throw new Exception("Error calling p_pres_add_friend_V2");
                    }
                    reader.Close();

                    ws2.StoredProc = "dbo.p_pres_added_friend_V2";
                    ws2.Partition = ws2.CalcPartition(friendId);

                    ws2.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                    ws2.AddParameter("@bi_user_puid", friendId);
                    ws2.AddParameter("@bi_friend_puid", userId);
                    ws2.AddParameter("@vc_friend_gamertag", userGamertag);
                    ws2.AddParameter("@i_friend_limit", Config.GetSetting("presence_MaxFriends"));

                    WstDataReader reader2 = ws2.Execute();
                    hr = (uint)ws2.GetIntParameter("@RETVAL");

                    if (HResult.Failed(hr))
                    {
                        throw new Exception("Error calling p_pres_added_friend_V2");
                    }
                    reader.Close();
                }

                txnScope.Complete();
            }

            return;
        }

        /// <summary>
        /// Accepts an existing friend request by passing the cache layer
        /// </summary>
        /// <param name="userId">xuid of user doing the accepting</param>
        /// <param name="friendId">xuid of user who sent the request</param>
        public static void LightWeightFriendAccept(ulong userId, ulong friendId)
        {
            using (TransactionScope txnScope = new TransactionScope())
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE),
                        ws2 = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                        ws.ClearParameters();

                        ws.StoredProc = "dbo.p_pres_accept_friend_V2";
                        ws.Partition = ws.CalcPartition(userId);

                        ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                        ws.AddParameter("@bi_user_puid", userId);
                        ws.AddParameter("@bi_friend_puid", friendId);

                        WstDataReader reader = ws.Execute();
                        uint hr = (uint)ws.GetIntParameter("@RETVAL");

                        if (HResult.Failed(hr))
                        {
                            throw new Exception("Error calling p_pres_accept_friend_V2");
                        }

                        reader.Close();
                        ws2.ClearParameters();

                        ws2.StoredProc = "dbo.p_pres_accepted_friend_V2";
                        ws2.Partition = ws2.CalcPartition(friendId);

                        ws2.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                        ws2.AddParameter("@bi_user_puid", friendId);
                        ws2.AddParameter("@bi_friend_puid", userId);

                        WstDataReader reader2 = ws2.Execute();
                        hr = (uint)ws2.GetIntParameter("@RETVAL");

                        if (HResult.Failed(hr))
                        {
                            throw new Exception("Error calling p_pres_accepted_friend_V2");
                        }
                }

                txnScope.Complete();
            }
        }


        // gets the list of titles propped to the service 
        public static uint[] GetListOfProppedTitleIds()
        {
            //TitleConfig tcfg = TitleConfig();
            List<uint> titleIds = new List<uint>();

            using (WSClient ws = new WSClient(ConfigUtil.NpdbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.ClearParameters();
                ws.CommandSql = "select i_title_id from t_game_config where i_title_id < 3131943500 and i_title_id > 570425359 and not (i_title_id  >= 1347420161 and i_title_id <= 1347420677) and not (i_title_id  >= 1480675328 and i_title_id <= 1480679425) and not (i_title_id  >= 1481770961 and i_title_id <= 1481953281)";
                using (WstDataReader reader = ws.Execute())
                {
                    int titleIdOrd = reader.GetOrdinal("i_title_id");

                    while (reader.Read())
                    {
                        uint titleId = (uint)reader.GetInt32(titleIdOrd);
                        titleIds.Add(titleId);
                    }
                }
            }

            return titleIds.ToArray();
        }

        public SettingState SetMaxFriends(uint newVal)
        {
            XConfig xconfig = new XConfig();
            SettingState st =  xconfig.OverrideSetting("ALL", "ALL", Setting.presence_MaxFriends, newVal.ToString());
            Thread.Sleep(5000);
            xconfig.ForceConfigReload(VirtualInterface.xpnfd_presence);
            xconfig.ForceConfigReload(VirtualInterface.xpnfd_presence_int);
            xconfig.CheckForUpdates();
            return st;
        }
        public bool ResetMaxFriends(SettingState  originalState)
        {
            XConfig xconfig = new XConfig();
            xconfig.RestoreOverrideSettingState(originalState);
            Thread.Sleep(5000);
            xconfig.ForceConfigReload(VirtualInterface.xpnfd_presence);
            xconfig.ForceConfigReload(VirtualInterface.xpnfd_presence_int);
            xconfig.CheckForUpdates();
            return true;
        }

    }


}



