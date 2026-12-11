
using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
    
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Request a dump of friend status information for a specified user
	/// </summary>
	public class PMsgGetFriendsList : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants friend status</param>
		public PMsgGetFriendsList( PNUser sender, PNUser target ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_GET_FRIENDS_LIST;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = sender.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = sender.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = sender.Xbox.XboxId;

			PGetFriendsListMsgData data = new PGetFriendsListMsgData();
			data.SenderID = sender.UserId;
			data.TargetID = target.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends request
	/// </summary>
	public class PGetFriendsListMsgData : PNMsgData
	{
		public ulong  SenderID;
		public ulong  TargetID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends reply
	/// </summary>
	public class PGetFriendsListReplyMsgData : PNMsgData
	{
		public uint        HR;
		public ulong       UserID;
		public uint        Version;
		public uint      cdwFriends;
        
              [WireInfo(SizeParam="cdwFriends")]
		public GetFriendsListData[] rgFriends;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Online friend data included in Web Friends reply
	/// </summary>
	public class GetFriendsListData : WireData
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

