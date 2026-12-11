// QMsgAdd.cs
//
//	Notification Add Item Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Tell Notificaion to add a new item of the given item type to one or more users' 
	/// queues. (Only needed when isolating notification.  Presence normally does this 
	/// for it's QTypes.)
	/// </summary>
	public class QMsgAdd : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="qType">One of the available Message Queue types</param></param>
		/// <param name="users">PUIDS of users to get Message</param>
		/// <param name="itemData">Message Data</param>
		public QMsgAdd( ushort qType, ulong[] users, byte[] itemData )
		{
			SentFrom    = Requestor.PresInh;
			PortOnFD    = FDPort.None;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.None;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_ADD;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			QAddMsgData data = new QAddMsgData();
			data.QType    = qType;
			data.Users    = users;
			data.ItemData = itemData;

			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Add request
	/// </summary>
	public class QAddMsgData : PNMsgData
	{
		public ushort  QType; // const: PQUEUE_xxx
		public ushort  UsersLen; 
		public ulong[] Users;
		public byte[]  ItemData;
	}
}