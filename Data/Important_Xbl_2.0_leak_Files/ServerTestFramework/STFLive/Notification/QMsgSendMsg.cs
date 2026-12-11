// QMsgSendMsg.cs
//
//	Notification (Messaging) Send Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Send a message for a user
	/// </summary>
	public class QMsgSendMsg : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="sender">User sending message</param>
		/// <param name="msg">Message being sent</param>
		/// <param name="recipients">UserIds message is too</param>
		public QMsgSendMsg( PNUser sender, UserMessage msg, ulong[] recipients )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_SEND_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();

            // Possible system message
            if(null == sender || null == sender.Xbox)
            {
			    Msg.Hdr.Sgaddr.inaSg  = 0;
			    Msg.Hdr.Sgaddr.SpiSg  = 0;
			    Msg.Hdr.Sgaddr.XboxID = 0;
            }
            else
            {
			    Msg.Hdr.Sgaddr.inaSg  = sender.Xbox.IpSg;
			    Msg.Hdr.Sgaddr.SpiSg  = sender.Xbox.SpiSg;
			    Msg.Hdr.Sgaddr.XboxID = sender.Xbox.XboxId;
            }

			QSendMsgMsgData data = new QSendMsgMsgData();
			data.SenderID      = msg.SenderID;
			data.SenderName    = msg.SenderName;
			data.SenderTitleID = msg.TitleID;
			data.SenderContext = msg.Context;
			data.MessageFlags  = msg.Flags;
			data.ExpireMinutes = msg.ExpireMinutes;
			data.MessageType   = msg.Type;
			data.Recipients    = recipients;
			data.Details       = msg.Details;
			data.cbDetails	   = msg.Details.size; 
			Msg.Data = data;
		}

		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="msg">Message being sent</param>
		/// <param name="recipients">UserIds message is too</param>
		public QMsgSendMsg( UserMessage msg, ulong[] recipients )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_SEND_MESSAGE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			QSendMsgMsgData data = new QSendMsgMsgData();
			data.SenderID      = msg.SenderID;
			data.SenderName    = msg.SenderName;
			data.SenderTitleID = msg.TitleID;
			data.SenderContext = msg.Context;
			data.MessageFlags  = msg.Flags;
			data.ExpireMinutes = msg.ExpireMinutes;
			data.MessageType   = msg.Type;
			data.Recipients    = recipients;
			data.Details       = msg.Details;
			data.cbDetails	   = msg.Details.size; 
			Msg.Data = data;
		}
	}


	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Send Msg request
	/// </summary>
	public class QSendMsgMsgData : PNMsgData
	{
		public ulong      SenderID;
		public ulong      SenderContext;
		public uint       MessageFlags;
		public uint       SenderTitleID;
		public ushort     ExpireMinutes;
		public ushort     cbDetails; 
		public ushort     RecipientsLen;
		public byte       MessageType;
		[WireInfo(ArraySize=15)] // XONLINE_GAMERTAG_SIZE-1      
		public string     SenderName;
		public ulong[]    Recipients;
		public MsgDetails Details;
	}

//	//
//	// Invite Messages between Presence & Notification clusters include the following information
//	//  tacked on to the end of a Q_SEND_MESSAGE_MSG, one per recipient.
//	//
//	struct Q_SEND_MESSAGE_ADDENDUM 
//	{
//		BYTE        fFriend;
//		ULONGLONG   qwWebID;
//	};

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Send Msg reply
	/// </summary>
	public class QSendMsgReplyMsgData : PNMsgData
	{
		public uint              hr;
		public ushort            recipientsLen;
		public RecipientResult[] recipients;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Recipient result is message Id on success and HR on failure
	/// </summary>
	public class RecipientResult : WireData
	{
		public ulong  userId;
		public uint   data;

		public uint msgId {
            get{ return data; }
            set{ data = value; }
        }
		public uint hr {
            get{ return data; }
            set{ data = value; }
        }
	}
}
