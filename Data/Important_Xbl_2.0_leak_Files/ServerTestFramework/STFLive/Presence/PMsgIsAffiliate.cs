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
	///	determine if a user is on the sender's buddy list
	/// </summary>
	public class PMsgIsAffiliate : PNRequestMsg
	{
		public PMsgIsAffiliate( PNUser user, PNUser affiliate) : this(user, affiliate.UserId)
		{
		}
		
		public PMsgIsAffiliate( PNUser user, ulong qwAffiliateId ) 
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

			Msg.Hdr.MsgType = XonPresNoti.PMSG_IS_AFFILIATE;
			PIsAffiliateMsgData data = new PIsAffiliateMsgData();

			data.qwSenderID = user.UserId;
			data.qwAffiliateID = qwAffiliateId;
            
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to IsAffiliate request
	/// </summary>
	public class PIsAffiliateMsgData : PNMsgData
	{
            public ulong            qwSenderID;
            public ulong            qwAffiliateID;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to IsAffiliate reply
	/// </summary>
	public class PIsAffiliateReplyMsgData : PNMsgData
	{
            public uint             hr;
            public ulong            qwAffiliateID;
            public uint             dwListFlags;
	}
}
