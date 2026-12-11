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
	public class PMsgAddAffiliates : PNRequestMsg
	{
        public PMsgAddAffiliates( PNUser user, uint dwFlags, uint dwTitleId, PNUser[] pnuAffiliates ) 
        {
            ulong[] Affiliates = new ulong[pnuAffiliates.Length];
            for (int i=0; i<pnuAffiliates.Length; i++)
            {
                Affiliates[i] = pnuAffiliates[i].UserId;
            }
            this.Initialize(user, dwFlags, dwTitleId, Affiliates);
        }
        public PMsgAddAffiliates( PNUser user, uint dwFlags, uint dwTitleId, ulong[] Affiliates )
        {
            this.Initialize(user, dwFlags, dwTitleId, Affiliates);
        }
        private void Initialize( PNUser user, uint dwFlags, uint dwTitleId, ulong[] Affiliates ) 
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

			Msg.Hdr.MsgType = XonPresNoti.PMSG_ADD_AFFILIATES;
			PAddAffiliatesMsgData data = new PAddAffiliatesMsgData();

			data.qwSenderID = user.UserId;
			data.dwMessageFlags = dwFlags;
			data.dwTitleID = dwTitleId;
			data.cwAffiliates = (ushort)(Affiliates.Length);
            data.pqwAffiliates = Affiliates;
            
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to AddAffiliates request
	/// </summary>
	public class PAddAffiliatesMsgData : PNMsgData
	{
            public ulong            qwSenderID;
            public uint               dwMessageFlags;
            public uint               dwTitleID;
            public ushort           cwAffiliates;
     
            [WireInfo(SizeParam="cwAffiliates")]
            public ulong[]          pqwAffiliates;
	}

}
