// PMsgAcceptBuddy.cs
//
//	Presence Accept Buddy Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Accept a request to be someone's buddy
	/// </summary>
	public class PMsgAcceptBuddy : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User accepting the request</param>
		/// <param name="buddy">Buddy that made the request</param>
		public PMsgAcceptBuddy( PNUser user, PNUser buddy ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_ACCEPT;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PAcceptBuddyMsgData data = new PAcceptBuddyMsgData();
			data.UserID  = user.UserId;
			data.BuddyID = buddy.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Accept buddy request
	/// </summary>
	public class PAcceptBuddyMsgData : PNMsgData
	{
		public ulong UserID;
		public ulong BuddyID;
	}
}