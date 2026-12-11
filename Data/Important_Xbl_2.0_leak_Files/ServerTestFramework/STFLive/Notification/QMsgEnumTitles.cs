// QMsgEnumTitles.cs
//
//	Notification (Messaging) Enumerate Titles Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Enumerate titles
	/// </summary>
	public class QMsgEnumTitles : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User making request</param>
		public QMsgEnumTitles( PNUser user )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_ENUM_TITLES;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QDeleteTitleMsgData data = new QDeleteTitleMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate Titles request
	/// </summary>
	public class QEnumTitlesMsgData : PNMsgData
	{
		public ulong UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate Titles reply
	/// </summary>
	public class QEnumTitlesReplyMsgData : PNMsgData
	{
		public uint        HR;
		public ushort      TitlesLen;
		public UserTitle[] Titles;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Per title info retruned when a user enumerates titlte.
	/// </summary>
	public class UserTitle : WireData
	{
		public uint     TitleID;
		public DateTime LastLogon;
		public uint     Flags;
	}
}
