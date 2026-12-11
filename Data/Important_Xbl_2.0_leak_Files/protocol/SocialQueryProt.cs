/*==========================================================================
 *
 *  SocialQueryProt.cs -- This module defines the wire protocol for social query service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/
using xonline.common.service;

namespace xonline.common.protocol.socialquery
{
    #region Basic wiredata objects

    public class SocialQueryDefs
    {
        // SQ_FLAG_* constants correspond to XONLINE_FRIENDSTATE_FLAG_* constants on the client

        public const uint SQ_FLAG_ONLINE = 0x00000001; // Set if online

        public const uint SQ_FLAG_PARTY_PLAYING = 0x00000800; // Set if the user is in a party

        public const uint SQ_FLAG_FRIEND_REQUEST_ACCEPTED = 0x00000000;
        public const uint SQ_FLAG_SENTREQUEST = 0x40000000;
        public const uint SQ_FLAG_RECEIVEDREQUEST = 0x80000000;
    }

    public class SocialQueryUser : WireData
    {
        public SocialQueryUser()
        {
        }

        public SocialQueryUser(ulong Xuid, string Gamertag, uint UserState, uint FriendStatus, uint TitleId)
        {
            this.Xuid = Xuid;
            this.Gamertag = Gamertag;
            this.TitleId = TitleId;

            // Generate the Flags field that the client expects.
            if ((UserState & PresDefs.P_STATE_FLAG_ONLINE) == PresDefs.P_STATE_FLAG_ONLINE)
                this.Flags |= SocialQueryDefs.SQ_FLAG_ONLINE;

            if ((UserState & PresDefs.P_STATE_MASK_PARTY_PLAYING) == PresDefs.P_STATE_MASK_PARTY_PLAYING)
                this.Flags |= SocialQueryDefs.SQ_FLAG_PARTY_PLAYING;

            if ((FriendStatus & PresDefs.P_BUDDY_STATUS_PENDING) == PresDefs.P_BUDDY_STATUS_PENDING)
                this.Flags |= SocialQueryDefs.SQ_FLAG_SENTREQUEST;

            if ((FriendStatus & PresDefs.P_BUDDY_STATUS_REQUEST) == PresDefs.P_BUDDY_STATUS_REQUEST)
                this.Flags |= SocialQueryDefs.SQ_FLAG_RECEIVEDREQUEST;
        }

        public ulong Xuid;

        [WireInfo(ArraySize = PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string Gamertag;

        // User flags - party playing, online status, friend status
        // See SocialQueryDefs for valid values.
        public uint Flags;

        // Title currently being played
        public uint TitleId;
    }

    /// <summary>
    /// Types of sorting available to the GetFriendsXrlRequest
    /// </summary>
    public enum GetFriendSortType : uint
    {
        Activity,
        Gamertag,
        OnlineStatus
    }

    /// <summary>
    /// Describes the paging information requested by the client
    /// </summary>
    public class PagingInfo : WireData
    {
        /// <summary>
        /// Size of the page to return
        /// </summary>
        public int              PageSize;

        /// <summary>
        /// Index within the sorted response to begin the returned page
        /// </summary>
        public int              PageStart;

        /// <summary>
        /// Xuid of the user to focus on when pivoting.
        /// </summary>
        public ulong            FocusXuid;
    }

    #endregion

    #region XrlRequest objects

    /// <summary>
    /// The basic friends list request for the current user.
    /// </summary>
    public class GetFriendsXrlRequest : XRLObject2
    {
        /// <summary>
        /// The requesting user
        /// </summary>
        public ulong              RequestorXuid;

        /// <summary>
        /// The owner xuid
        /// </summary>
        public ulong              OwnerXuid;

        /// <summary>
        /// The locale id of the requesting user.
        /// </summary>
        public ushort             LocaleId;

        /// <summary>
        /// How the response should be sorted
        /// </summary>
        public GetFriendSortType  SortType;

        /// <summary>
        /// Title Id used when sorting by activity
        /// </summary>
        public uint               TitleId;

        /// <summary>
        /// Paging information.
        /// </summary>
        public PagingInfo         PagingInfo;

        /// <summary>
        /// The Xrl
        /// </summary>
        public override string  Xrl 
        {
            get { return ("/socialqueryfd/getfriends.ashx"); }
        }
    }

    #endregion

    #region XrlResponse objects

    /// <summary>
    /// Response to GetFriendsXrlRequest,
    /// GetFavoriteFriendsXrlRequest,
    /// GetOnlineFriendsXrlRequest
    /// & GetPendingAndSuggestedFriendsXrlRequest
    /// </summary>
    public class GetFriendsXrlResponse : XRLObject2
    {
        /// <summary>
        /// The hr.
        /// </summary>
        public HResult              hr;

        /// <summary>
        /// The requesting Xuid
        /// </summary>
        public ulong                RequestorXuid;

        /// <summary>
        /// The owner xuid
        /// </summary>
        public ulong                OwnerXuid;

        /// <summary>
        /// The version of the friend list
        /// </summary>
        public uint                 FriendListVersion;

        /// <summary>
        /// The total number of users in the response set
        /// </summary>
        public uint                 TotalNumUsers;

        /// <summary>
        /// The start index of the page within the total set
        /// </summary>
        public uint                 PageStartIndex;

        /// <summary>
        /// The number of friends in this page
        /// </summary>
        public uint                 NumFriends;

        /// <summary>
        /// The page of results
        /// </summary>
        [WireInfo(SizeParam = "NumFriends")]
        public SocialQueryUser[]    Friends;
    }

    #endregion

}

