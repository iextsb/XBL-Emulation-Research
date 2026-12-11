// QMsgDeleteSystemMsg.cs
//
//	Notification (Messaging) Delete System Msg message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Delete specified system message
	/// </summary>
	public class QMsgDeleteSystemMsg : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="titleId">Title responsible for message</param>
		/// <param name="msgId">Id of message</param>
		public QMsgDeleteSystemMsg( uint titleId, uint msgId, bool RevokeAlso )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_DELETE_SYSTEM_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			QDeleteSystemMsgMsgData data = new QDeleteSystemMsgMsgData();
			data.TitleID = titleId;
			data.MsgID   = msgId;
			data.Flags   = RevokeAlso ? XonPresNoti.DELETE_SYSTEM_MESSAGE_FLAG_REVOKE_ALL : 0x0;

			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete System Msg request
	/// </summary>
	public class QDeleteSystemMsgMsgData : PNMsgData
	{
		public uint TitleID;
		public uint MsgID;
		public uint Flags;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete System Msg reply
	/// </summary>
	public class QDeleteSystemMsgReplyMsgData : PNMsgData
	{
		public uint HR;
	}
}
