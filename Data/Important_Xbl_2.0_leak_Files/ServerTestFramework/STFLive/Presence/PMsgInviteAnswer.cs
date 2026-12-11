// PMsgInviteAnswer.cs
//
//	Presence Game Invite Answer Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Single user answers an invitaion to a particular session
	/// </summary>
	public class PMsgInviteAnswer : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User responding to the invitation</param>
		/// <param name="host">Session host that made the invitaion</param>
		/// <param name="accept">Is invitaion accepted</param>
		public PMsgInviteAnswer( PNUser user, PNUser host, bool accept ) :
			this( user, host, (accept ? XonPresNoti.PINVITE_REPLY_YES : XonPresNoti.PINVITE_REPLY_NO) )
		{}
		
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User responding to the invitation</param>
		/// <param name="host">Session host that made the invitaion</param>
		/// <param name="reply">Reply code for yes, no, or never</param>
		public PMsgInviteAnswer( PNUser user, PNUser host, ushort reply ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_INVITE_ANSWER;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PInviteAnswerMsgData data = new PInviteAnswerMsgData();
			data.UserID         = user.UserId;
			data.HostID         = host.UserId;
			data.MatchSessionID = host.MatchSessionId;
			data.Answer         = reply;

			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Invite Answer request
	/// </summary>
	public class PInviteAnswerMsgData : PNMsgData
	{
		public ulong  UserID;
		public ulong  HostID;
		public ulong  MatchSessionID;
		public ushort Answer; // const: PINVITE_REPLY_NO or PINVITE_REPLY_YES
	}
}