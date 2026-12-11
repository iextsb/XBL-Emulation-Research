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
	/// Establishes the user's Presence in the system.  This version of alive only goes from 
	/// FD to INH. FD maps what it can from client alives and adds SG session data such as 
	/// alternate title ID's and client winsockx enpoint info.
	/// </summary>
	public class PMsgAliveInternal : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User being logged in</param>
		public PMsgAliveInternal( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.None;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.None;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_ALIVE_INTERNAL;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PAliveInternalMsgData data = new PAliveInternalMsgData();
			data.UserID           = user.UserId;
			data.xnaddr           = user.Xbox.XnAddr;
			data.xnkid			  = user.Xbox.XnKId;
			data.xnkey            = user.Xbox.XnKey;
			data.BuddyListVersion = user.BuddyListVer;
			data.BlockListVersion = user.BlockListVer;
			data.ClientVersion    = user.Xbox.ClientVersion;
			data.TitleID          = user.Xbox.TitleId;
			data.AltTitleID1      = 0; // TBD!!
			data.AltTitleID2      = 0; // TBD!!
			data.AltTitleID3      = 0; // TBD!!
			data.AltTitleID4      = 0; // TBD!!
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
	/// Message data specific to AliveInternal request
	/// </summary>
	public class PAliveInternalMsgData : PNMsgData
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
		public uint     AltTitleID1;
		public uint     AltTitleID2;
		public uint     AltTitleID3;
		public uint     AltTitleID4;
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
