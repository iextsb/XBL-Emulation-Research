// QMsgDeleteMsg.cs
//
//	Notification (Messaging) Delete Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Delete message for a user
	/// </summary>
	public class QMsgDeleteMsg : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">Owner of message</param>
		/// <param name="msgId">Id of message</param>
		/// <param name="flags"></param>
		public QMsgDeleteMsg( PNUser user, uint msgId, uint flags )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_DELETE_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QDeleteMsgMsgData data = new QDeleteMsgMsgData();
			data.UserID    = user.UserId;
			data.MessageID = msgId;
			data.Flags     = flags;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete Msg request
	/// </summary>
	public class QDeleteMsgMsgData : PNMsgData
	{
		public ulong UserID;
		public uint  MessageID;
		public uint  Flags;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete Msg reply
	/// </summary>
	public class QDeleteMsgReplyMsgData : PNMsgData
	{
		public uint HR;
	}
}
