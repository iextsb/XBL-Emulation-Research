

using System;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.FakeSG
{
	/// <summary>
	/// A representation of the QVAL data that is delivered from notification
	/// to the SG and from the SG to the client. This class packages up the data
	/// and flags so that we can percolate the data from the wire up to the test
	/// infrastructure.
	/// </summary>
	[Serializable]
	public class QValPacket
	{
		private uint []_Data = new uint[15];

		/// <summary>
		///	File time when this qval was delivered
		/// </summary>
		public DateTime DeliveryTime;

		/// <summary>
		/// Push flag set to indicate urgent data delivery
		/// </summary>
		public bool Push;

		/// <summary>
		/// Set the qvals in the packet, copy them into an internal 
		/// buffer.
		/// </summary>
		public uint[] Data
		{
			get {
				return _Data;
			}
			set {
				Array.Copy(value, _Data, 15);
			}
		}

		/// <summary>
		/// Notification Queue Flags
		/// </summary>
		public uint QVal 
		{
			get {
				return _Data[0];
			}
		}

		public uint QValSequenceNum
		{
			get {
				return _Data[0] >> 8;
			}
		}

		/// <summary>
		/// Indication of payload available in queue.
		/// </summary>
		public uint QFlags
		{
			get {
				return _Data[1];
			}
		}

		/// <summary>
		/// Low byte indicates positive existence
		/// of invite transient message, high 24 bits
		/// indicate the sequence number of the invite.
		/// </summary>
		public uint InviteQVal
		{
			get { 
				return _Data[2];
			}
		}

		/// <summary>
		/// Read invite sequence from invite qval.
		/// </summary>
		public uint InviteSequenceNum
		{
			get {
				return _Data[2] >> 8;
			}
		}

		public uint NewMesageIdQVal 
		{
			get {
				return _Data[3];
			}
		}

		/// <summary>
		/// This value is the same for both msg data and id qvals
		/// </summary>
		public uint NewMessageSequenceNum
		{
			get {
				return _Data[3] >> 8;
			}
		}
		
		/// <summary>
		/// The last 3 message IDs that arrived.
		/// </summary>
		public uint NewMessageId(uint index)
		{
			if(index > 2)
				throw new IndexOutOfRangeException("Only values between 0 and 2 are accepted");
			return _Data[4+index];
		}
		
		/// <summary>
		/// </summary>
		public uint NewMessageDataQVal 
		{
			get {
				return _Data[7];
			}
		}

		/// <summary>
		/// Data for the last 3 messages that arrived
		/// </summary>
		public uint NewMessageData(uint index)
		{
			if(index > 2)
				throw new IndexOutOfRangeException("Only values between 0 and 2 are accepted");
			return _Data[8 + index];
		}
		
		/// <summary>
		/// Raw qval value for deleted message payload.
		/// </summary>
		public uint DeletedMessageQVal 
		{
			get {
				return _Data[11];
			}
		}
		
		/// <summary>
		/// Last sequence number for the delete message qval and associated payloads.
		/// </summary>
		public uint DeletedMessageSequenceNum
		{
			get {
				return _Data[11] >> 8;
			}
		}

		

		/// <summary>
		/// Last 3 messages deleted
		/// </summary>
		public uint DeletedMessageId(uint index)
		{
			if(index > 2)
				throw new IndexOutOfRangeException("Only values between 0 and 2 are accepted");
			return _Data[12 + index];
		}
		
		/// <summary>
		/// Validate internal consistency of QVAL packet throw an exception
		/// if something does not match up.
		/// </summary>
		public void Validate()
		{
			if((InviteQVal & 0x00000008) == 0)
            {
                throw new UnexpectedTestResultException( "Invite QVal is bad: 0x" + InviteQVal.ToString("x"));
            }

            if((QVal & 0x00000001) == 0)
            {
                throw new UnexpectedTestResultException( "Qflags QVal is bad : 0x" + QVal.ToString("x"));
            }
		} 

		/// <summary>
		/// Perform copy operation on data rather than object assignment.
		/// </summary>
		public void Copy(QValPacket packet)
		{
			Push          = packet.Push;
			Data          = packet.Data;
			DeliveryTime  = packet.DeliveryTime;
		}

		/// <summary>
		/// Clear the qval payload data.
		/// </summary>
		public void Clear()
		{
			_Data = new uint[15];
		}

		/// <summary>
		/// Find the first matching message type in messaging qvals for provided type ID.
		/// If no appropriate message is found returns 0.
		/// </summary>
		public uint FirstMessageIdMatchingType(byte msgType)
		{
			uint msgId = 0;
			uint msgData = 0;
			uint msgIdMatch = 0;
			uint msgDataMatch = (uint)(msgType << 24);

			for(uint i = 0; i < 3; ++i)
			{
				msgId   = NewMessageId(i);
				msgData = NewMessageData(i);

				if(0 != msgId && 0 != msgData)
				{
					if((msgData & 0xff000000) == msgDataMatch)
					{
						msgIdMatch = msgId;
						break;
					}
				}
			}

			return msgIdMatch;
		}


		//------------------------------------------------------------------------------
		//
		// QFlag property accessors
		//
		//------------------------------------------------------------------------------
		
		public bool HasBuddyRequest
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_BUDDY_REQ);
			}
		}
		public bool HasListChange
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_LIST_CHANGE);
			}
		}
		public bool HasPresence
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_PRESENCE);
			}
		}
		public bool HasInvite
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_INVITE);
			}
		}
		public bool HasInviteAnswer
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_INVITE_ANSWER);
			}
		}
		public bool HasTransientMessage
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_TRANSIENT_MSGS);
			}
		}
		public bool HasPeerPresence
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_PEER_PRESENCE);
			}
		}
		public bool HasRichPresence
		{
			get {
				return 0 != (_Data[1] & XonPresNoti.QFLAG_MASK_PRESENCE_2);
			}
		}
	}
}
