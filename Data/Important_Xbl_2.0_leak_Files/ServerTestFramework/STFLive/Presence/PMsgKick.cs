// PMSGKick.cs
//
//	Presence Kick Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;

namespace ServerTestFramework.LiveService.Presence
{
	public class PMSGKick : PNRequestMsg
	{
        public PMSGKick(PNUser u) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = u.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = u.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = u.Xbox.XboxId;

            Msg.Hdr.MsgType = (uint)xonline.common.protocol.P_MSG_TYPES.PMSG_KICK;
            PKickMsgData data = new PKickMsgData();

            data.qwUserID = u.UserId;
			
            Msg.Data = data;
		}
	}

	public class PKickMsgData : PNMsgData
	{
        public ulong  qwUserID;
        public uint fFlush = 1;    
	}

	public class PKickReplyMsgData : PNMsgData
	{
            public uint             hr;
	}
}
