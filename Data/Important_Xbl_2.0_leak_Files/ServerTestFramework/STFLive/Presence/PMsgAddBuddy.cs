// PMsgAddBuddy.cs
//
//	Presence Add Buddy Request Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	///	Attempt to add the given person to the sender's buddy list, either by the
	/// person's ID or name. Either Buddy ID or Nmae size must be zero.
	/// </summary>
	public class PMsgAddBuddy : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor, defaults to old style add, by PUID
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddy">User being asked to be buddies</param>
		public PMsgAddBuddy( PNUser user, PNUser buddy ) 
			: this( user, buddy, false ) 
		{} 

		//////////////////////////////////////
		/// <summary>
		/// Constructor, defaults to old style add 
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddy">User being asked to be buddies</param>
		/// <param name="byName">Ask using buddy name instead of PUID</param>
		public PMsgAddBuddy( PNUser user, PNUser buddy, bool byName )
            : this(user, buddy, 0, MsgDetails.CreateBlank(), byName)
		{}

		//////////////////////////////////////
		/// <summary>
		/// Constructor, allows flags and details for add2, defaults to add by PUID
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddy">User being asked to be buddies</param>
		/// <param name="flags">Message flags</param>
		/// <param name="details">Message details</param>
		public PMsgAddBuddy( PNUser user, PNUser buddy, uint flags, MsgDetails details ) 
			: this( user, buddy, flags, details, false ) 
		{} 

		/// <summary>
		/// Constructor, allows flags and details for add2, defaults to add by PUID
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddy">User being asked to be buddies</param>
		/// <param name="flags">Message flags</param>
		/// <param name="details">Message details</param>
		/// <param name="byName">Ask using buddy name instead of PUID</param>
		public PMsgAddBuddy( PNUser user, PNUser buddy, uint flags, MsgDetails details, bool byName ) 
			: this( user, 
					byName ? 0 : buddy.UserId, 
					byName ? buddy.Name : null,
					flags, 
					details )
		{}

		/// <summary>
		/// Constructor, buddyId or buddyName can be specified. Leave
		/// the either of them blank to change the behavior (add by name, add by id)
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddyId">User being asked to be buddies</param>
		/// <param name="buddyName">User being asked to be buddies</param>
		public PMsgAddBuddy( PNUser user, ulong buddyId, string buddyName)
            : this(user, buddyId, buddyName, 0, MsgDetails.CreateBlank())
		{}

		/// <summary>
		/// Constructor, allows flags and details for add2, buddyId or buddyName can be specified. Leave
		/// the either of them blank to change the behavior (add by name, add by id)
		/// </summary>
		/// <param name="user">User asking to be buddies</param>
		/// <param name="buddyId">User being asked to be buddies</param>
		/// <param name="buddyName">User being asked to be buddies</param>
		/// <param name="flags">Message flags</param>
		/// <param name="details">Message details</param>
		public PMsgAddBuddy( PNUser user, ulong buddyId, string buddyName, uint flags, MsgDetails details)
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			Msg.Hdr.MsgType = XonPresNoti.PMSG_ADD_2;
			PAddBuddyMsgData2 data = new PAddBuddyMsgData2();

			data.UserID       = user.UserId;
			data.BuddyID      = buddyId;
			data.BuddyName    = buddyName;

                                                            if (details != null)
                                                            {
                                                                  data.Details = details;
                                                                  data.cbDetails = details.size;
                                                             }
           
                                                            data.MessageFlags = flags;

			Msg.Data          = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Add buddy request
	/// </summary>
	public class PAddBuddyMsgData : PNMsgData
	{
		public ulong  UserID;
		public ulong  BuddyID;
		public ushort BuddyNameLen;
		public string BuddyName; // ASCII Null terminated, only used if qwBuddyID == 0
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Add buddy 2 request
	/// </summary>
	public class PAddBuddyMsgData2 : PNMsgData
	{
		public ulong      UserID;
		public ulong      BuddyID;
		public uint       MessageFlags;
		public ushort     cbDetails;
		[WireInfo(ArraySize=16)] // XONLINE_GAMERTAG_SIZE
		public string     BuddyName; // ASCII Null terminated, only used if qwBuddyID == 0
		public MsgDetails Details;
	}

}
