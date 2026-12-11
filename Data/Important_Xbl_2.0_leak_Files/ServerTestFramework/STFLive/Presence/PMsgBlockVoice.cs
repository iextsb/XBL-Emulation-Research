// PMsgBlockVoice.cs
//
//	Presence Block voice (Mute) Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Add a user to my block (mute) list
	/// </summary>
	public class PMsgBlockVoice : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User making request</param>
		/// <param name="block">User being blocked</param>
		public PMsgBlockVoice( PNUser user, PNUser block ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_BLOCK;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PBlockVoiceMsgData data = new PBlockVoiceMsgData();
			data.UserID  = user.UserId;
			data.BlockID = block.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Block voice request
	/// </summary>
	public class PBlockVoiceMsgData : PNMsgData
	{
		public ulong UserID;
		public ulong BlockID;
	}
}
