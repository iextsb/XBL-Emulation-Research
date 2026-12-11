// PMsgDeleteBuddy.cs
//
//	Presence Delete Buddy Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Delete a buddy from my buddy list
	/// </summary>
	public class PMsgDeleteBuddy : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User deleting the buddy</param>
		/// <param name="buddy">Buddy being deleted</param>
		public PMsgDeleteBuddy( PNUser user, PNUser buddy ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_DELETE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PDeleteBuddyMsgData data = new PDeleteBuddyMsgData();
			data.UserID  = user.UserId;
			data.BuddyID = buddy.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete buddy request
	/// </summary>
	public class PDeleteBuddyMsgData : PNMsgData
	{
		public ulong UserID;
		public ulong BuddyID;
	}
}

