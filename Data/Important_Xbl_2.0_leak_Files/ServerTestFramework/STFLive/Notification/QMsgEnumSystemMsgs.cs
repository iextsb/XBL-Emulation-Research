// QMsgEnumSystemMsgs.cs
//
//	Notification (Messaging) Enumerate System Messages Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Enumerate non user specific messages for a particular title. 
	/// System will be 0 or Dash title ID - TBD.
	/// </summary>
	public class QMsgEnumSystemMsgs : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="titleId">Title responsible for message</param>
		public QMsgEnumSystemMsgs( uint titleId )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_ENUM_SYSTEM_MESSAGES;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			QEnumSystemMsgsMsgData data = new QEnumSystemMsgsMsgData();
			data.TitleID = titleId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate System Msgs request
	/// </summary>
	public class QEnumSystemMsgsMsgData : PNMsgData
	{
		public uint TitleID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Enumerate System Msgs reply
	/// </summary>
	public class QEnumSystemMsgsReplyMsgData : PNMsgData
	{
		public uint               HR;
		public ushort             SummariesLen;
		public SystemMsgSummary[] Summaries;
	}
}
