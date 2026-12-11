// PMsgLogonCheck.cs
//
//	Presence LogonCheck Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// determines if a user is already logged in at another location.
	/// </summary>
	public class PMsgLogonCheck : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">user to query logon status</param>
		public PMsgLogonCheck( PNUser user, ulong xboxid ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_LOGON_CHECK;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = xboxid;

			PLogonCheckMsgData data = new PLogonCheckMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to LogonCheck request
	/// </summary>
	public class PLogonCheckMsgData : PNMsgData
	{
		public ulong  UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to LogonCheck reply
	/// </summary>
	public class PLogonCheckReplyMsgData : PNMsgData
	{
		public uint        HR;
	}
}


