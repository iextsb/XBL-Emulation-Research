// PMsgCancelInvite.cs
//
//	Presence Cancel Game Invite Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Cancel invitaion of 1 or more users to a particular session
	/// </summary>
	public class PMsgCancelInvite : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User canceling invitation</param>
		/// <param name="buddies">Array of buddies getting uninvited</param>
		public PMsgCancelInvite( PNUser user, PNUser[] buddies ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_CANCEL;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PCancelInviteMsgData data = new PCancelInviteMsgData();
			data.UserID         = user.UserId;
			data.MatchSessionID = user.MatchSessionId;
			data.Invitees       = new ulong[ buddies.Length ];
			for( int i = 0; i< data.Invitees.Length; ++i )
			{
				data.Invitees[i] = buddies[i].UserId;
			}
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Cancel invite request
	/// </summary>
	public class PCancelInviteMsgData : PNMsgData
	{
		public ulong   UserID;
		public ulong   MatchSessionID;
		public ushort  InviteesLen;
		public ulong[] Invitees;
	}
}
