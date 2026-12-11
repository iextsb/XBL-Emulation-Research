// PMsgUnblockVoice.cs
//
//	Presence Unblock voice (un-Mute) Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Remove a particular user (or all users) from my blocklist.
	/// </summary>
	public class PMsgUnblockVoice : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants someone unblocked</param>
		/// <param name="block">User being unblocked</param>
		public PMsgUnblockVoice( PNUser user, PNUser block )
			: this( user, block.UserId ) 
		{}

		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants blocklist emptied</param>
		public PMsgUnblockVoice( PNUser user )
			: this( user, 0 ) 
		{}
		
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants someone unblocked</param>
		/// <param name="blockId">User PUID being unblocked</param>
		private PMsgUnblockVoice( PNUser user, ulong blockId ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_UNBLOCK;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PNUnblockVoiceMsgData data = new PNUnblockVoiceMsgData();
			data.UserID  = user.UserId;
			data.BlockID = blockId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Unblock request
	/// </summary>
	public class PNUnblockVoiceMsgData : PNMsgData
	{
		public ulong UserID;
		public ulong BlockID;
	}
}

