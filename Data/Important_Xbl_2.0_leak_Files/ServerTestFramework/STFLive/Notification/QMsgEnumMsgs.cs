// QMsgEnumMsgs.cs
//
//	Notification (Messaging) Enumerate Messages message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Enumerates messages for a user
	/// </summary>
	public class QMsgEnumMsgs : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User messages are to</param>
		public QMsgEnumMsgs( PNUser user )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_ENUM_MESSAGES;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QEnumMsgsMsgData data = new QEnumMsgsMsgData();
			data.UserID = user.UserId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate Msgs request
	/// </summary>
	public class QEnumMsgsMsgData : PNMsgData
	{
		public ulong  UserID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate Msgs reply
	/// </summary>
	public class QEnumMsgsReplyMsgData : PNMsgData
	{
		public uint             HR;
		public ushort           MessagesLen;
		public UserMsgSummary[] Messages;
	}
}
