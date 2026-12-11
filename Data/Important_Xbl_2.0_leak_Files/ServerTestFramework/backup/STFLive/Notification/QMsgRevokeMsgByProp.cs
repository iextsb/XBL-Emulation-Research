// QMsgRevokeMsgByProp.cs
//
//	Notification (Messaging) Revoke by Property Message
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
	public class QMsgRevokeMsgByProp : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="sender">Sender of message</param>
		/// <param name="context">Message context</param>
		/// <param name="type">Message type</param>
		/// <param name="recipients">If recipients.dwMessageID is zero, all messages of this type with a matching sender and context are deleted</param>
		public QMsgRevokeMsgByProp( PNUser sender, ulong context, byte type, RecipientResult[] recipients )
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

			QRevokeMsgByPropMsgData data = new QRevokeMsgByPropMsgData();
			// TBD! Figure out how to load this
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Revoke Msg request
	/// If recipients.dwMessageID is zero, all messages of this type with a matching sender 
	/// and context are deleted
	/// </summary>
	public class QRevokeMsgByPropMsgData : PNMsgData
	{
		public ulong  SenderID; // XPNFD requires that UserID be the first member
		public ushort RecipientIdsLen;
		public byte   MessageType; // If4 recipients.dwMessageID is zero, all messages of this type with a matching sender and context are deleted
		public uint   Flags;
		public ushort PropTag;
		// TBD! Figure out how to get the property setup for wiredata, not doing this now 
		//		because this is not valid from the FD so I won't be using this message
		// WORD cbProp;
		// BYTE rgbProp[];
		public ulong RecipientIds;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Revoke Msg By Prop reply
	/// </summary>
	public class QRevokeMsgByPropReplyMsgData : PNMsgData
	{
		public uint hr;
	}
}
