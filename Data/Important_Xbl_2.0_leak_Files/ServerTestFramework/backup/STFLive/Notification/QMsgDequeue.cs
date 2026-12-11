// QMsgDequeue.cs
//
//	Notification Dequeue Message
//

using System;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Retrieves and deletes notificaion messege queue items for a user
	/// </summary>
	public class QMsgDequeue : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">Owner of queue</param>
		/// <param name="qType">One of the available Message Queue types (see XonPresNoti)</param>
		public QMsgDequeue( PNUser user, ushort qType )  : this(user, qType, 0, 100, UInt16.MaxValue)
		{
		}

		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">Owner of queue</param>
		/// <param name="qType">One of the available Message Queue types (see XonPresNoti)</param>
		/// <param name="startItemID">First queue item in list to dequeue</param>
		/// <param name="maxItems">The maximum number of items that can dequeue</param>
		/// <param name="maxTotalItemDataSize">The maximum number of bytes to allocate for the item buffer on the server</param>
		public QMsgDequeue( PNUser user, ushort qType, uint startItemID, ushort maxItems, uint maxTotalItemDataSize)
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Notification;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.QMSG_DEQUEUE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			QDequeueMsgData data = new QDequeueMsgData();
			data.UserID               = user.UserId;
			data.QType                = qType;
			data.StartItemID          = startItemID;
			data.MaxItems             = maxItems;
			data.MaxTotalItemDataSize = maxTotalItemDataSize;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Dequeue request
	/// </summary>
	public class QDequeueMsgData : PNMsgData
	{
		public ulong  UserID;
		public ushort QType; // const: PQUEUE_xxx
		public uint   StartItemID;
		public ushort MaxItems;
		public uint   MaxTotalItemDataSize;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Top level of message data specific to Dequeue reply
	/// </summary>
	public class QDequeueReplyMsgData : PNMsgData
	{
		public ListReplyHdr Hdr;
		public ushort       ItemsLen;
		public ListItem[]   Items;

		public override WireData ReadStream( BinaryReader reader )
		{
			Hdr = (ListReplyHdr) new ListReplyHdr().ReadStream( reader );
			ItemsLen = Hdr.ItemsLen;
			Items = new ListItem[ ItemsLen ];
			
			for( int i = 0; i < Items.Length; i++ )
			{
				Items[i] = new ListItem();
				Items[i].Hdr = new ListItemHdr();
				Items[i].Hdr.ReadStream( reader );

				// Get rest of data from stream
				byte[] itemData = new byte[ Items[i].Hdr.ItemLen ];
				reader.Read( itemData, 0, itemData.Length );

				switch( Hdr.QType )
				{
					case XonPresNoti.PQUEUE_PRESENCE:
						Items[i].Data = new PresenceItem();
						break;

					case XonPresNoti.PQUEUE_BUDDY_REQ:
					case XonPresNoti.PQUEUE_LIST_CHANGE:
						Items[i].Data = new ListChangeItem();
						break;

					case XonPresNoti.PQUEUE_INVITE:
						Items[i].Data = new InvitationItem();
						break;
					
					case XonPresNoti.PQUEUE_INVITE_ANSWER:
						Items[i].Data = new InvitationAnswerItem();
						break;

					case XonPresNoti.PQUEUE_PEER_PRESENCE:
						Items[i].Data = new PeerPresenceItem();
						break;
					
					case XonPresNoti.PQUEUE_PRESENCE_2:
						Items[i].Data = new Presence2Item();
						break;
					
					default:
						throw new Exception( "List reply queue type unknown" );
				}
				Items[i].Data.ReadBytes( itemData );
			}

			return this;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Header portion of message data specific to Dequeue reply.
	/// </summary>
	public class ListReplyHdr : WireData
	{
		public ulong     UserID;
		public ushort    QType;
		public uint      HR;
		public uint      NextItemID;
		public ushort    QLeft;
		public ushort    ItemsLen;
		public uint      TotalItemDataSize;
		public uint	     QValsLen;
		public uint[]    QVals;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Top level of List Item. One or more of these follow ListReplyHdr in message data 
	/// specific to Dequeue reply.
	/// </summary>
	public class ListItem	
	{
		public ListItemHdr  Hdr;
		public ListItemData Data;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Common header for all QType specific list items
	/// </summary>
	public class ListItemHdr : WireData
	{
		public uint   ItemID;
		public ushort ItemLen;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Base class for QType specific list items
	/// </summary>
	abstract public class ListItemData : WireData
	{
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Presence list item specific data
	/// </summary>
	public class PresenceItem : ListItemData
	{
		public ulong  BuddyID;
		public uint   TitleID;
		public uint   State;
		public ulong  MatchSessionID;
		public ushort NicknameLen;
		public ushort TitleStuffLen;
		public byte[] Nickname;
		public byte[] TitleStuff;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Presence2 list item specific data
	/// </summary>
	public class Presence2Item : ListItemData
	{
		public ulong    BuddyID;
		public uint     TitleID;
		public uint     State;
		public ulong    MatchSessionID;
        public uint     BuddyStateTime;        
        public ushort   RichPresenceLen;
        public ushort   DataLen;
        public string   RichPresence;        
        public byte[]   Data;
		
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Peer Presence list item specific data
	/// </summary>
	public class PeerPresenceItem : ListItemData
	{
		public ulong  UserID;
		public uint   TitleID;
		public uint   State;
		public ulong  MatchSessionID;
		public ushort TitleStuffLen;
		public byte[] TitleStuff;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// List Change list item specific data. (Also used for buddy requests.)
	/// </summary>
	public class ListChangeItem : ListItemData
	{
		public uint   ListVersion;
		public ulong  TargetID;
		public ushort OperationID; // const: PLIST_BUDDY_xxx
		public uint   HR;
		public ushort TargetAcctNameLen;
		public string TargetAcctName;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Inivitation list item specific data
	/// </summary>
	public class InvitationItem : ListItemData
	{
		public ulong       HostID;
		public ulong       MatchSessionID;
		public uint        TitleID;
		public DateTime    TimeSent;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Inivitation Answer list item specific data
	/// </summary>
	public class InvitationAnswerItem : ListItemData
	{
		public ulong       InviteeID;
		public ulong       MatchSessionID;
		public DateTime    TimeSent;
		public ushort      Answer; // const: PINVITE_REPLY_xxx
	}
}

