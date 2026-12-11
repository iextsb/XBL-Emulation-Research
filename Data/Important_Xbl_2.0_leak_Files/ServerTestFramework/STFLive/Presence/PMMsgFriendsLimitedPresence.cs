using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
    /// <summary>
    /// GetFriends Limited Presence
    /// </summary>
    public class PMMsgFriendsLimitedPresence : PNRequestMsg
	{
        /// <summary>
        /// ctor
        /// </summary>
        /// <param name="sender">sender</param>
        public PMMsgFriendsLimitedPresence(PNUser sender) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.PMSG_FRIENDSLIST_LIMITED_PRECENSE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = sender.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = sender.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = sender.Xbox.XboxId;

            PFriendsLimitedPresenceMsgData data = new PFriendsLimitedPresenceMsgData();
			data.SenderId = sender.UserId;
			Msg.Data = data;
		}
	}

    /// <summary>
    /// GetFriends Limited Presence request data
    /// </summary>
    public class PFriendsLimitedPresenceMsgData : PNMsgData
    {
        public ulong SenderId;
    }

    /// <summary>
    /// Response data for GetFriends Limited Presence request
    /// </summary>
    public class PFriendsLimitedPresenceReplyMsgData : PNMsgData
    {
        public uint HR;
        public ulong UserID;
        public uint cdwFriends;

        [WireInfo(SizeParam = "cdwFriends")]
        public PFriendsLimitedPresenceData[] rgFriends;
    }

    /// <summary>
    /// PFriendsLimitedPresenceData
    /// </summary>
    public class PFriendsLimitedPresenceData : WireData
    {
        public ulong Puid;
        public uint FriendStatus;
        public uint OnlineState;
        public uint TitleId;
        public uint mtLastActive;
        [WireInfo(ArraySize = 16)]
        public string szGamerTag;
    }   

    /// <summary>
    /// GetFriends Limited Presence
    /// </summary>
    public class PMMsgFriendsNoPresence : PNRequestMsg
    {
        /// <summary>
        /// ctor
        /// </summary>
        /// <param name="sender">sender</param>
        public PMMsgFriendsNoPresence(PNUser sender)
        {
            SentFrom = Requestor.Client;
            PortOnFD = FDPort.PresNoti_DC;
            AuthMethod = FDAuth.HttpHdr;
            ServiceOnFD = FDService.Presence;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.PMSG_FRIENDSLIST_NO_PRECENSE;
            Msg.Hdr.MsgLen = 0;
            Msg.Hdr.SeqNum = PresSeqNum;

            // Fill out the SGADDR so we can resolve the psuedo 
            // XBOX info from the FakeSG for creating HTTP auth
            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg = sender.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg = sender.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID = sender.Xbox.XboxId;

            PFriendsNoPresenceMsgData data = new PFriendsNoPresenceMsgData();
            data.SenderId = sender.UserId;
            Msg.Data = data;
        }
    }

    /// <summary>
    /// GetFriends Limited Presence request data
    /// </summary>
    public class PFriendsNoPresenceMsgData : PNMsgData
    {
        public ulong SenderId;
    }

    /// <summary>
    /// Response data for GetFriends Limited Presence request
    /// </summary>
    public class PFriendsNoPresenceReplyMsgData : PNMsgData
    {
        public uint HR;
        public ulong UserID;
        public uint cdwFriends;

        [WireInfo(SizeParam = "cdwFriends")]
        public PFriendsNoPresenceData[] rgFriends;
    }

    /// <summary>
    /// PFriendsLimitedPresenceData
    /// </summary>
    public class PFriendsNoPresenceData : WireData
    {
        public ulong Puid;
        public uint FriendStatus;
    }
}
