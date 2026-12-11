// PMsgAlive.cs
//
//	Presence Alive Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	///	The pre aftershock way to establish a user's Presence in the system. 
	///	Translated to P_ALIVE_INTERNAL_MSG by the Front Door. Old unused fields were 
	/// kept for client compatability, but they've never actually been relied upon
	/// </summary>
	public class PMsgAlive : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User being logged in</param>
		public PMsgAlive( PNUser user ) 
		{
			SentFrom      = Requestor.Client;
			PortOnFD      = FDPort.PresNoti;
			AuthMethod    = FDAuth.SGMsg;
			ServiceOnFD   = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_ALIVE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

            Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PAliveMsgData data = new PAliveMsgData();
			data.UserID           = user.UserId;
			data.TitleID          = user.Xbox.TitleId;
			data.BuddyListVersion = user.BuddyListVer;
			data.BlockListVersion = user.BlockListVer;
			data.State            = XonPresNoti.P_STATE_MASK_ONLINE | 
				                    XonPresNoti.P_STATE_MASK_CLOAKED;           
			data.MatchSessionID   = 0;           // dropped 
			data.AcctName         = user.Name;
			data.TitleStuff       = new byte[0]; // dropped 
			data.Nickname         = new byte[0]; // dropped 
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Alive request
	/// </summary>
	public class PAliveMsgData : PNMsgData
	{
		public ulong  UserID;
		public uint   TitleID;
		[WireInfo(NullTerminated=true)]
		public ushort AcctNameLen;
		public uint   BuddyListVersion;
		public uint   BlockListVersion;
		public uint   State;            // const: (P_STATE_MASK_ONLINE | P_STATE_MASK_CLOAKED)
		public ulong  MatchSessionID;   // Must be zero
		public ushort NicknameLen;      // Must be zero
		public ushort TitleStuffLen;    // Must be xero
		[WireInfo(NullTerminated=true)] 
		public string AcctName;
		public byte[] TitleStuff;
		public byte[] Nickname;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to all Alive replies
	/// </summary>
	public class PAliveReplyMsgData : PNMsgData
	{
		public uint        HR;
		public uint        BuddyListVersion;
		public ushort      BuddiesLen;
		public uint        BlockListVersion;
		public ushort      BlocksLen;
		public BuddyData[] Buddies;
		public ulong[]     Blocks;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Buddy data included in Alive replies
	/// </summary>
	public class BuddyData : WireData
	{
		public ulong  BuddyID;
		public ushort NameLen;
		public byte   Status; // const: P_BUDDY_STATUS_xxx
		public string Name;
	}
}