// QMsgRevokeMsg.cs
//
//	Notification (Messaging) Revoke Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Revoke a message for a user
	/// </summary>
	public class QMsgRevokeMsg : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="sender">Sender of message</param>
		/// <param name="context">Message context</param>
		/// <param name="type">Message type</param>
		/// <param name="recipients">If recipients.dwMessageID is zero, all messages of this type with a matching sender and context are deleted</param>
		public QMsgRevokeMsg( PNUser sender, ulong context, byte type, RecipientResult[] recipients )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_REVOKE_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = sender.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = sender.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = sender.Xbox.XboxId;

			QRevokeMsgMsgData data = new QRevokeMsgMsgData();
			data.SenderID      = sender.UserId;
			data.SenderContext = context;
			data.MessageType   = type;
			data.Recipients    = recipients;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Revoke Msg request
	/// If recipients.dwMessageID is zero, all messages of this type with a matching sender 
	/// and context are deleted
	/// </summary>
	public class QRevokeMsgMsgData : PNMsgData
	{
		public ulong             SenderID;
		public ulong			 SenderContext;  // Never used, must be zero
		public ushort            RecipientsLen;
		public byte	             MessageType;    // Never used, must be zero
		public RecipientResult[] Recipients;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Revoke Msg reply
	/// </summary>
	public class QRevokeMsgReplyMsgData : PNMsgData
	{
		public uint hr;
	}
}
