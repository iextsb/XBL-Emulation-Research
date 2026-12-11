// QMsgSummary.cs
//
//	Notification (Messaging) Summary Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Get summary of specified message for a user
	/// </summary>
	public class QMsgSummary : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">Owner of message</param>
		/// <param name="messageId">Id of message</param>
		public QMsgSummary( PNUser user, uint messageId )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_MESSAGE_SUMMARY;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QSummaryMsgData data = new QSummaryMsgData();
			data.UserID    = user.UserId;
			data.MessageID = messageId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Summary request
	/// </summary>
	public class QSummaryMsgData : PNMsgData
	{
		public ulong UserID;
		public uint  MessageID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Summary reply
	/// </summary>
	public class QSummaryReplyMsgData : PNMsgData
	{
		public uint           HR;
		public UserMsgSummary Summary;
	}
}
