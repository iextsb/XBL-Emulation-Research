// QMsgSendSystemMsg.cs
//
//	Notification (Messaging) Send System Msg message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Send a system message
	/// </summary>
	public class QMsgSendSystemMsg : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="msg">System Message Object</param>
		public QMsgSendSystemMsg( SystemMessage msg )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_SEND_SYSTEM_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			QSendSystemMsgMsgData data = new QSendSystemMsgMsgData();
			data.TitleID       = msg.TitleID;
			data.SentTime      = msg.SentTime;
			data.SenderContext = msg.Context;
			data.Region        = msg.Region;
			data.MsgFlags      = msg.Flags;
			data.MsgType       = msg.Type;
			data.ExpireMinutes = msg.ExpireMinutes;
			data.SenderName    = msg.SenderName;
			data.cbDetails     = msg.Details.size;
			data.Details       = msg.Details;
			data.Description   = msg.Description;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Send System Msg request
	/// </summary>
	public class QSendSystemMsgMsgData : PNMsgData
	{
		public uint       TitleID;
		public ulong      SenderContext;
		public DateTime	  SentTime;
		public uint       Region; 
		public uint       MsgFlags;
		public ushort     ExpireMinutes;
		public ushort     cbDetails;
		public byte       MsgType;
		[WireInfo(ArraySize=15)] // XONLINE_GAMERTAG_SIZE-1      
		public string     SenderName;
		[WireInfo(ArraySize=64)] // XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN
		public string   Description;
		public MsgDetails Details;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Send System Msg reply
	/// </summary>
	public class QSendSystemMsgReplyMsgData : PNMsgData
	{
		public uint HR;
		public uint MsgID;
	}
}
