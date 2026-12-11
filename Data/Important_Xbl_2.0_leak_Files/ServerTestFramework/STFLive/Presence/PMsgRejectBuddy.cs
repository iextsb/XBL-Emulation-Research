// PMsgRejectBuddy.cs
//
//	Presence Reject Buddy Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Reject a request to be someone's buddy. If never is indicated all future buddy 
	/// requests from the user being rejected will be blocked at the server.  The "never"
	/// list is stored on the server and there is no way to remove someone explicitly from 
	/// it, but sending someone on it a buddy request will remove them implicitly.
	/// </summary>
	public class PMsgRejectBuddy : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User rejecting the buddy</param>
		/// <param name="buddy">Buddy being rejected</param>
		/// <param name="never">Block all future requests</param>
		public PMsgRejectBuddy( PNUser user, PNUser buddy, bool never ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_REJECT;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PRejectBuddyMsgData data = new PRejectBuddyMsgData();
			data.UserID  = user.UserId;
			data.BuddyID = buddy.UserId;
			data.Never   = never;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Reject buddy request
	/// </summary>
	public class PRejectBuddyMsgData : PNMsgData
	{
		public ulong  UserID;
		public ulong  BuddyID;
		public int    _Never;  // BOOL

		public bool Never
		{
			get{ return( (_Never == 0) ? false : true ); }
			set{ _Never = ( value ? 1 : 0 ); }
		}
	}
}