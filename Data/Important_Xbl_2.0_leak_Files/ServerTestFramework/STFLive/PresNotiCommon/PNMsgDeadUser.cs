// PNMsgDeadUser.cs
//
//	Presence or Notification Dead User Message
//

using System;
using ServerTestFramework;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Inform the presence or notification server that the given user just went offline.
	/// Format is the same for both Presence and Notification
	///
	/// DeadUser is a forged user message, it requires a valid auth data response from the
	/// SG but the user ID cannot be in the ticket.
	/// </summary>
	public class PNMsgDeadUser : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that is offline</param>
		/// <param name="service">Presence or Notificaion</param>
		public PNMsgDeadUser( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_DEAD_USER;
			Msg.Hdr.SeqNum  = PresSeqNum;
			Msg.Hdr.MsgLen  = 0;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PNDeadUserMsgData data = new PNDeadUserMsgData();
			data.UserID = user.UserId;

			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Dead User request
	/// </summary>
	public class PNDeadUserMsgData : PNMsgData
	{
		public ulong UserID;
	}
}
