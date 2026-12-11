// PMsgWebFriends.cs
//
//	Presence Web Friends Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// login a user from the web
	/// </summary>
	public class PMsgWebAlive : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants to log in</param>
		public PMsgWebAlive( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;
			if (user.PlatformType == PNUser.UserPlatformType.Mobile)
				SenderPlatform = SenderPlatformType.Mobile;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_WEB_ALIVE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PWebAliveMsgData data = new PWebAliveMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}


    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// login a user from the web (WebAlive 2)
    /// </summary>
    public class PMsgWebAlive2 : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="user">User that wants to log in</param>
        public PMsgWebAlive2(PNUser user)
        {
            SentFrom = Requestor.Client;
            PortOnFD = FDPort.PresNoti_DC;
            AuthMethod = FDAuth.HttpHdr;
            ServiceOnFD = FDService.Presence;
            if (user.PlatformType == PNUser.UserPlatformType.Mobile)
                SenderPlatform = SenderPlatformType.Mobile;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.PMSG_WEB_ALIVE2;
            Msg.Hdr.MsgLen = 0;
            Msg.Hdr.SeqNum = PresSeqNum;

            // Fill out the SGADDR so we can resolve the psuedo 
            // XBOX info from the FakeSG for creating HTTP auth
            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

            PWebAlive2MsgData data = new PWebAlive2MsgData();
            data.UserID = user.UserId;
            data.TitleID = user.Xbox.TitleId;
            Msg.Data = data;
        }
    }

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Alive request
	/// </summary>
	public class PWebAliveMsgData : PNMsgData
	{
		public ulong  UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Alive reply
	/// </summary>
	public class PWebAliveReplyMsgData : PNMsgData
	{
		public uint        HR;
		public ulong       UserID;
	}

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Web Alive2 request
    /// </summary>
    public class PWebAlive2MsgData : PNMsgData
    {
        public ulong UserID;
        public uint TitleID;
    }
    
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Request a dump of friend status information for a specified user
	/// </summary>
	public class PMsgWebFriends : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants friend status</param>
		public PMsgWebFriends( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_WEB_FRIENDS;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PWebFriendsMsgData data = new PWebFriendsMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends request
	/// </summary>
	public class PWebFriendsMsgData : PNMsgData
	{
		public ulong  UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends reply
	/// </summary>
	public class PWebFriendReplyMsgData : PNMsgData
	{
		public uint        HR;
		public ulong       UserID;
		public uint        Version;
		public uint      cdwFriends;
        
              [WireInfo(SizeParam="cdwFriends")]
		public WebFriend[] rgFriends;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Online friend data included in Web Friends reply
	/// </summary>
	public class WebFriend : WireData
	{
		public ulong  BuddyID;
		public uint   Status;
		public uint   OnlineState;
		public uint   TitleID;
		public uint   mtLastActive;
		public ushort cbStateData;
		public uint   cbRichPresence;

              [WireInfo(ArraySize=16)]
		public string szGamerTag;
              
              [WireInfo(SizeParam="cbStateData")]
		public byte[] StateData;
              
              [WireInfo(SizeParam="cbRichPresence")]
		public byte[] szRichPresence;
	}
}
