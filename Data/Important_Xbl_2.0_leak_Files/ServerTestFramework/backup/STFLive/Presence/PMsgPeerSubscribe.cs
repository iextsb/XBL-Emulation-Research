// PMsgPeerSubscribe.cs
//
//	Presence Subscibe to peer presence info Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Allows user to subscribe to presence notifications for other users that are not 
	/// friends
	/// </summary>
	public class PMsgPeerSubscribe : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User wanting presence notifications</param>
		/// <param name="peers">Users who's presence will be provided</param>
		//////////////////////////////////////
		public PMsgPeerSubscribe( PNUser user, PNUser[] peers ) : this(user, ConvertToPuids(peers))
		{
		}

		static ulong[] ConvertToPuids(PNUser[] peers)
		{
			ulong []rgqw = null;
			
			if(null != peers)
			{
				rgqw = new ulong[peers.Length];

				for(int i = 0; i < peers.Length; ++i)
				{
					rgqw[i] = peers[i].UserId;
				}
			}
			else
			{
				rgqw = new ulong[0];
			}

			return rgqw;
		}

		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User wanting presence notifications</param>
		/// <param name="peers">Users who's presence will be provided</param>
		public PMsgPeerSubscribe( PNUser user, ulong[] peers ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_PEER_SUBSCRIBE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PPeerSubscribeMsgData data = new PPeerSubscribeMsgData();
			data.UserID = user.UserId;
			data.Peers  = peers;
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Subscribe request
	/// </summary>
	public class PPeerSubscribeMsgData : PNMsgData
	{
		public ulong   UserID;
		public ushort  PeersLen = 0;
		public ulong[] Peers;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Peer Subscribe reply
	/// </summary>
	public class PPeerSubscribeReplyMsgData : PNMsgData
	{
		public uint HR = 0;
	}
}
