// PMsgInvite.cs
//
//	Presence Game Invite Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Invite 1 or more users to a title session
	/// </summary>
	public class PMsgInvite : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User sending the invitaion</param>
		/// <param name="buddies">Array of buddies being invited</param>
		public PMsgInvite( PNUser user, PNUser[] buddies ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_INVITE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PInviteMsgData data = new PInviteMsgData();
			data.UserID         = user.UserId;
			data.TitleID        = user.Xbox.TitleId;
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
	/// Message data specific to Invite request
	/// </summary>
	public class PInviteMsgData : PNMsgData
	{
		public ulong   UserID;
		public uint    TitleID;
		public ulong   MatchSessionID;
		public ushort  InviteesLen;
		public ulong[] Invitees;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Invite 1 or more users to a session, new version that supports messaging and team
	/// and competition invitations
	/// </summary>
	public class PMsgInvite2 : PNRequestMsg
	{
		public PMsgInvite2( PNUser user, PNUser[] buddies, ulong context, uint flags, MsgDetails details ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_INVITE_2;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PInvite2MsgData data = new PInvite2MsgData();
			data.UserID        = user.UserId;
			data.SenderContext = context;
			data.TitleID       = user.Xbox.TitleId;
			data.MessageFlags  = flags;
            data.Invitees      = new ulong[ buddies.Length ];
			for( int i = 0; i< data.Invitees.Length; ++i )
			{
				data.Invitees[i] = buddies[i].UserId;
			}
			data.cbDetails = details.size;
			data.Details   = details;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Invite 2 request
	/// </summary>
	public class PInvite2MsgData : PNMsgData
	{
		public ulong      UserID;
		public ulong      SenderContext;
		public uint       TitleID;
		public uint	      MessageFlags;
		public ushort     InviteesLen;
		public ushort     cbDetails; 
		public ulong[]    Invitees;
		public MsgDetails Details;
	}
}

