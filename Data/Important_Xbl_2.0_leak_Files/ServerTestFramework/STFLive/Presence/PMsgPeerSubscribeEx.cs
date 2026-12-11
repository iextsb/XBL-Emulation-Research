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
	public class PMsgPeerSubscribeEx : PNRequestMsg
	{
        public const uint X_PEER_SUBSCRIBE_EX_FLAGS_USE_DIFFS = 0x1;
        public const ulong X_PEER_SUBSCRIBE_EX_USER_FLAGS_MASK = 0xFF00000000000000;
        public const ulong X_PEER_SUBSCRIBE_EX_USER_FLAGS_ADD = 0x0100000000000000;
        public const ulong X_PEER_SUBSCRIBE_EX_USER_FLAGS_REMOVE = 0x0200000000000000;
        
        public PMsgPeerSubscribeEx( PNUser user, PNUser[] pnuAdds, PNUser[] pnuSubs ) 
        {
            ulong[] targets = new ulong[pnuAdds.Length + pnuSubs.Length];
            for (int i=0; i<pnuAdds.Length; i++)
            {
                targets[i] = pnuAdds[i].UserId | X_PEER_SUBSCRIBE_EX_USER_FLAGS_ADD;
            }
            for (int i=pnuAdds.Length; i<pnuAdds.Length+pnuSubs.Length; i++)
            {
                targets[i] = pnuSubs[i-pnuAdds.Length].UserId | X_PEER_SUBSCRIBE_EX_USER_FLAGS_REMOVE;
            }
            this.Initialize(user, X_PEER_SUBSCRIBE_EX_FLAGS_USE_DIFFS, targets);
        }
        public PMsgPeerSubscribeEx( PNUser user, PNUser[] pnuAbsolute ) 
        {
            ulong[] targets = new ulong[pnuAbsolute.Length];
            for (int i=0; i<pnuAbsolute.Length; i++)
            {
                targets[i] = pnuAbsolute[i].UserId;
            }
            this.Initialize(user, 0, targets);
        }
        public PMsgPeerSubscribeEx( PNUser user, uint dwFlags, ulong[] targets )
        {
            this.Initialize(user, dwFlags, targets);
        }
        private void Initialize( PNUser user, uint dwFlags, ulong[] targets ) 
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

		Msg.Hdr.MsgType = XonPresNoti.PMSG_PEER_SUBSCRIBE_EX;
		PPeerSubscribeExMsgData data = new PPeerSubscribeExMsgData();

		data.qwUserID = user.UserId;
		data.dwFlags = dwFlags;
		data.cwTargets = (ushort)(targets.Length);
              data.pqwTargets = targets;
        
		Msg.Data = data;
	}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to AddAffiliates request
	/// </summary>
	public class PPeerSubscribeExMsgData : PNMsgData
	{
            public ulong            qwUserID;
            public uint               dwFlags;
            public ushort           cwTargets;
     
            [WireInfo(SizeParam="cwTargets")]
            public ulong[]          pqwTargets;
	}

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to QueryAffiliates reply
    /// </summary>
    public class PPeerSubscribeExReplyMsgData : PNMsgData
    {
        public uint             hr;
        public ushort         cwResults;

        [WireInfo(SizeParam="cwResults")]
        public PeerSubscribeExReplyData[]      rgResults;
    }

    //
    // Structure representing a result from an affiliates query
    //  maps to P_QUERY_AFFILIATES_REPLY_DATA_MSG in xonline.x
    //
    public class PeerSubscribeExReplyData : WireData
    {
        public ulong            qwUserID;
        public uint             dwState;
        public uint             dwTitleID;
        public uint             mtUserTime;

        [WireInfo(ArraySize=16)]
        public string           szGamerTag; // ASCII Null terminated
    }
}

