// QMsgDeleteTitle.cs
//
//	Notification (Messaging) Delete Title Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Delete title
	/// </summary>
	public class QMsgDeleteTitle : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User making request</param>
		/// <param name="titleId">Id of title</param>
		public QMsgDeleteTitle( PNUser user, uint titleId )
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.Messaging;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Messaging;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_DELETE_TITLE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QDeleteTitleMsgData data = new QDeleteTitleMsgData();
			data.UserID  = user.UserId;
			data.TitleID = titleId;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete Title request
	/// </summary>
	public class QDeleteTitleMsgData : PNMsgData
	{
		public ulong UserID;
		public uint  TitleID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Delete Title reply
	/// </summary>
	public class QDeleteTitleReplyMsgData : PNMsgData
	{
		public uint HR;
	}
}
