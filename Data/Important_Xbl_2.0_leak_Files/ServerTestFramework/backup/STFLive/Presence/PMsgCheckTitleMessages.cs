// PMsgCheckTitleMessages.cs
//
//	Presence CheckTitleMessages Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Request a dump of friend status information for a specified user
	/// </summary>
	public class PMsgCheckTitleMessages : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants friend status</param>
		public PMsgCheckTitleMessages( PNUser user, uint dwTitleId, uint dwTitleRegion ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_CHECK_TITLE_MESSAGES;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PCheckTitleMessagesMsgData data = new PCheckTitleMessagesMsgData();
			data.UserID = user.UserId;
			data.TitleID = dwTitleId;
			data.TitleRegion = dwTitleRegion;
			data.AltTitleID1 = 0;
			data.AltTitleID2 = 0;
			data.AltTitleID3 = 0;
			data.AltTitleID4 = 0;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends request
	/// </summary>
	public class PCheckTitleMessagesMsgData : PNMsgData
	{
		public ulong  UserID;
		public uint  TitleID;
		public uint  AltTitleID1;
		public uint  AltTitleID2;
		public uint  AltTitleID3;
		public uint  AltTitleID4;
		public uint  TitleVersion;
		public uint  TitleRegion;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends reply
	/// </summary>
	public class PCheckTitleMessagesReplyMsgData : PNMsgData
	{
		public uint        HR;
	}
}

