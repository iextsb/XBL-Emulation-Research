// PMsgPeerSession.cs
//
//	Presence Get Peer Session info Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Allows Retrieval of Client Winsock Endpoint info sent up with alives starting 
	/// with the aftershock release.
	/// </summary>
	public class PMsgPeerSession : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User making the request for data</param>
		/// <param name="host">User who's endpoint data is requested</param>
		public PMsgPeerSession( PNUser user, PNUser host ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_PEER_SESSION;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PPeerSessionMsgData data = new PPeerSessionMsgData();
			data.UserID     = user.UserId;
			data.HostUserID = host.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Session request
	/// </summary>
	class PPeerSessionMsgData : PNMsgData
	{
		public ulong UserID;
		public ulong HostUserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Session reply
	/// </summary>
	class PPeerSessionReplyMsgData : PNMsgData
	{
		public ulong  HostUserID   = 0;
		public uint   TitleID      = 0;
		public uint   TitleVersion = 0;
		public uint   TitleRegion  = 0;
		public XNADDR XnAddr       = new XNADDR();
		public XNKID  XnKId        = new XNKID();
		public XNKEY  XnKey        = new XNKEY();
	}
}