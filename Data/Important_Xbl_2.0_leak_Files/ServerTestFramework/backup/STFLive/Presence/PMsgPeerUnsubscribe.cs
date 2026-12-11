// PMsgPeerUnsubscribe.cs
//
//	Presence Unsubscibe to peer presence info Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Cancels subcription to presence notifications for other users that are not 
	/// friends
	/// </summary>
	public class PMsgPeerUnsubscribe : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User wanting to cancel presence notifications</param>
		public PMsgPeerUnsubscribe( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_PEER_UNSUBSCRIBE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PPeerUnsubscribeMsgData data = new PPeerUnsubscribeMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Unsubscribe request
	/// </summary>
	class PPeerUnsubscribeMsgData : PNMsgData
	{
		public ulong UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Unsubscribe reply
	/// </summary>
	class PPeerUnsubscribeReplyMsgData : PNMsgData
	{
		public uint HR = 0;
	}
}
