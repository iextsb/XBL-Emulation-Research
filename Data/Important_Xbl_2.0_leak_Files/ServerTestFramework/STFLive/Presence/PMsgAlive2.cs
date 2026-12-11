// PMsgAlive2.cs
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
	///	The post aftershock way to establish a user's Presence in the system. 
	///	Translated to P_ALIVE_INTERNAL_MSG by the Front Door. 
	/// </summary>
	public class PMsgAlive2 : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User being logged in</param>
		public PMsgAlive2( PNUser user ) 
		{
			SentFrom      = Requestor.Client;
			PortOnFD      = FDPort.PresNoti;
			AuthMethod    = FDAuth.SGMsg;
			ServiceOnFD   = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_ALIVE_2;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PAlive2MsgData data = new PAlive2MsgData();
			data.UserID           = user.UserId;
			data.xnaddr           = user.Xbox.XnAddr;
			data.xnkid			  = user.Xbox.XnKId;
			data.xnkey            = user.Xbox.XnKey;
			data.BuddyListVersion = user.BuddyListVer;
			data.BlockListVersion = user.BlockListVer;
            data.ClientVersion = user.Xbox.ClientVersion;
			data.TitleID          = user.Xbox.TitleId;
			data.TitleVersion     = user.Xbox.TitleVer;
			data.TitleRegion      = user.Xbox.TitleRegion;
			data.PortI            = 0; // TBD!!
			data.IpI              = 0; // TBD!!
			data.Nonce            = 0; // TBD!!
			data.TimeInit         = DateTime.Now;
			data.AcctName         = user.Name;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Alive_2 request
	/// </summary>
	public class PAlive2MsgData : PNMsgData
	{
		public ulong    UserID;
		[WireInfo(NullTerminated=true)]
		public ushort   AcctNameLen;
		public XNADDR   xnaddr;
		public XNKID    xnkid;
		public XNKEY    xnkey;
		public uint     BuddyListVersion;
		public uint     BlockListVersion;
		public ulong    ClientVersion; // XBOX_LIBRARY_VERSION
		public uint     TitleID;
		public uint     TitleVersion;
		public uint     TitleRegion;
		public ushort   PortI; 
		public uint     IpI; // IN_ADDR 
		public long     Nonce; 
		public DateTime TimeInit; // FILETIME
		[WireInfo(NullTerminated=true)]
		public string   AcctName;
	}
}
