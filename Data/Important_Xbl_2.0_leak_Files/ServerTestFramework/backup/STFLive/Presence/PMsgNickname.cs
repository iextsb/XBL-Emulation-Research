// PMsgNickname.cs
//
//	Presence Set Nickname (UserData) Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Allows update of title specific data stored by Presence for a particular user. 
	/// Title initiates immediate update all the way to server. Because of this and the 
	/// potential for misuse this message has been phased out for new titles.
	/// </summary>
	public class PMsgNickname : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User who's data is being updated</param>
		/// <param name="nickname">new nickname data</param>
		public PMsgNickname( PNUser user, byte[] nickname ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_NICKNAME;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PNicknameMsgData data = new PNicknameMsgData();
			data.UserID   = user.UserId;
			data.Nickname = nickname;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Nickname request
	/// </summary>
	public class PNicknameMsgData : PNMsgData
	{
		public ulong  UserID;
		public ushort NicknameLen;
		public byte[] Nickname;
	}
}