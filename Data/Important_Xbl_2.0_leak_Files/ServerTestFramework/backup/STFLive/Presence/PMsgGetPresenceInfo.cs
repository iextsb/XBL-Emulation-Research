// PMsgWebFriends.cs
//
//	Presence Web Friends Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Request a dump of friend status information for a specified user
	/// </summary>
	public class PMsgGetPresenceInfo : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants friend status</param>
		public PMsgGetPresenceInfo( PNUser user, PNUser target ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_GET_PRESENCE_INFO;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;
                        
			PGetPresenceInfoMsgData data = new PGetPresenceInfoMsgData();
			data.dwContext = 0;
			data.qwSenderID = user.UserId;
			data.cdwUsers = 1;
			data.rgUsers = new ulong[1];
			data.rgUsers[0] = target.UserId;
            
			Msg.Data = data;
		}

		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User that wants friend status</param>
		public PMsgGetPresenceInfo( PNUser user, PNUser[] target ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.HttpHdr;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_GET_PRESENCE_INFO;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;
                        
			PGetPresenceInfoMsgData data = new PGetPresenceInfoMsgData();
			data.dwContext = 0;
			data.qwSenderID = user.UserId;
			data.cdwUsers = (uint)target.Length;
			data.rgUsers = new ulong[target.Length];
			for(int i = 0; i < target.Length; ++i)
			{
                data.rgUsers[i] = target[i].UserId;
			}
            
			Msg.Data = data;
		}

		// Craft all fields of get presence info request
		public PMsgGetPresenceInfo(uint dwContext, ulong qwXboxId, ulong qwSenderId, uint cdwPuids, ulong[] rgqwPuids)
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_GET_PRESENCE_INFO;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;
			
			// Fill out the SGADDR so we can resolve the psuedo 
			// XBOX info from the FakeSG for creating HTTP auth
			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = qwXboxId;
                        
			PGetPresenceInfoMsgData data = new PGetPresenceInfoMsgData();
			data.dwContext = dwContext;
			data.qwSenderID = qwSenderId;
			data.cdwUsers = cdwPuids;
			data.rgUsers = rgqwPuids;
            
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends request
	/// </summary>
	public class PGetPresenceInfoMsgData : PNMsgData
	{
            public uint dwContext;
            public ulong qwSenderID;
            public uint cdwUsers;

            [WireInfo(SizeParam="cdwUsers")]
            public ulong[] rgUsers;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Web Friends reply
	/// </summary>
	public class PPresenceInfoReplyMsgData : PNMsgData
	{
            public uint dwContext;
            public ulong qwSenderID;
            public uint cdwUsers;

            [WireInfo(SizeParam="cdwUsers")]
            public PresenceInfo[] rgUsers;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Online friend data included in Web Friends reply
	/// </summary>
	public class PresenceInfo : WireData
	{
		public ulong  SenderID;
		public uint   OnlineState;
		public uint   TitleID;
		public uint   mtLastActive;
		public ulong  qwSessionID;
		public ushort cbStateData;
		public uint   cbRichPresence;

              [WireInfo(ArraySize=16)]
		public string szGamerTag;
              
              [WireInfo(SizeParam="cbStateData")]
		public byte[] StateData;
              
              [WireInfo(SizeParam="cbRichPresence")]
		public byte[] szRichPresence;
	}
}

