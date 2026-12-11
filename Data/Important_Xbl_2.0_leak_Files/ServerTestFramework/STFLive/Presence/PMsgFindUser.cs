// PMsgFindUser.cs
//
//  Presence FindUser Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Allows update of title specific data stored by Presence for a particular user. 
    /// Title initiates immediate update all the way to server. Because of this and the 
    /// potential for misuse this message has been phased out for new titles.
    /// </summary>
    public class PMsgFindUser : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="user">User who's data is being updated</param>
        /// <param name="nickname">new nickname data</param>
        public PMsgFindUser( PNUser user, ulong puid, string gamertag ) 
        {
            SentFrom                = Requestor.Client;
            PortOnFD                = FDPort.PresNoti;
            AuthMethod              = FDAuth.SGMsg;
            ServiceOnFD             = FDService.Presence;

            Msg.Hdr                 = new PNMsgHdr();
            Msg.Hdr.MsgType         = XonPresNoti.PMSG_FIND_USER;
            Msg.Hdr.MsgLen          = 0;
            Msg.Hdr.SeqNum          = PresSeqNum;

            Msg.Hdr.Sgaddr          = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg    = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg    = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID   = user.Xbox.XboxId;

            PFindUserMsgData data   = new PFindUserMsgData();
            data.UserID             = user.UserId;

            data.FindID             = puid;
            data.GamerTag           = gamertag;
            Msg.Data                = data;
        }
    }

    public class PMsgFindUsers : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="user">User who's data is being updated</param>
        /// <param name="nickname">new nickname data</param>
        public PMsgFindUsers( PNUser user, ulong[] puids, string[] gamertags ) 
        {
            SentFrom                = Requestor.Client;
            PortOnFD                = FDPort.PresNoti;
            AuthMethod              = FDAuth.SGMsg;
            ServiceOnFD             = FDService.Presence;

            Msg.Hdr                 = new PNMsgHdr();
            Msg.Hdr.MsgType         = XonPresNoti.PMSG_FIND_USERS;
            Msg.Hdr.MsgLen          = 0;
            Msg.Hdr.SeqNum          = PresSeqNum;

            Msg.Hdr.Sgaddr          = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg    = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg    = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID   = user.Xbox.XboxId;

            if (puids.Length != gamertags.Length)
            {
                throw new ArgumentException("puid and gamertag arrays must be identical lengths.");
            }

            PFindUsersMsgData data   = new PFindUsersMsgData();
            data.UserID             = user.UserId;
            data.cdwQueries = (uint)puids.Length;
            data.rgQueries = new PFindUsersData[puids.Length];

            for (int iQuery = 0; iQuery < puids.Length; iQuery++)
            {
                data.rgQueries[iQuery] = new PFindUsersData();
                data.rgQueries[iQuery].FindID = puids[iQuery];
                data.rgQueries[iQuery].GamerTag = gamertags[iQuery];
            }
            
            Msg.Data                = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to FindUser request
    /// </summary>
    public class PFindUserMsgData : PNMsgData
    {
        public ulong    UserID;

        public ulong    FindID;         // UserID to find, 0 if use GamerTag
        [WireInfo(ArraySize=16)]        // XONLINE_GAMERTAG_SIZE
        public string   GamerTag;       // ASCII Null terminated, user to find
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to FindUser response
    /// </summary>
    public class PFindUserReplyMsgData : PNMsgData
    {
        public ulong    FoundID;        // PUID of found user. 0 if not found
        [WireInfo(ArraySize=16)]        // XONLINE_GAMERTAG_SIZE
        public string   GamerTag;       // ASCII Null terminated, user found
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to FindUsers request
    /// </summary>
    public class PFindUsersMsgData : PNMsgData
    {
        public ulong    UserID;
        public uint cdwQueries;
        [WireInfo(SizeParam="cdwQueries")]
        public PFindUsersData[] rgQueries;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to FindUsers response
    /// </summary>
    public class PFindUsersReplyMsgData : PNMsgData
    {
        public uint cdwResults;
        [WireInfo(SizeParam="cdwResults")]
        public PFindUsersData[] rgResults;
    }

    public class PFindUsersData : PNMsgData
    {
        public ulong    FindID;         // UserID to find, 0 if use GamerTag
        [WireInfo(ArraySize=16)]        // XONLINE_GAMERTAG_SIZE
        public string   GamerTag;       // ASCII Null terminated, user to find
    }
}

