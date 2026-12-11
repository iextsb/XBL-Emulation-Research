// PMsgAddBuddy.cs
//
//  Presence Add Buddy Request Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Notification;

namespace ServerTestFramework.LiveService.Presence
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// determine if a user is on the sender's buddy list
    /// </summary>
    public class PMsgQueryAffiliates : PNRequestMsg
    {
        public PMsgQueryAffiliates( PNUser user, uint cdwLimit, uint dwListFlags, uint dwOnlineTitleID ) 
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

            Msg.Hdr.MsgType = XonPresNoti.PMSG_QUERY_AFFILIATES;
            PQueryAffiliatesMsgData data = new PQueryAffiliatesMsgData();

            data.qwSenderID = user.UserId;
            data.cdwLimit = cdwLimit;
            data.dwListFlags = dwListFlags;
            data.dwOnlineTitleID = dwOnlineTitleID;

            Msg.Data = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to QueryAffiliates request
    /// </summary>
    public class PQueryAffiliatesMsgData : PNMsgData
    {
        public ulong            qwSenderID;
        public uint             dwListFlags;
        public uint             cdwLimit;
        public uint             dwOnlineTitleID;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to QueryAffiliates reply
    /// </summary>
    public class PQueryAffiliatesReplyMsgData : PNMsgData
    {
        public uint             hr;
        public uint            cdwResults;

        [WireInfo(SizeParam="cdwResults")]
        public QueryAffiliatesReplyData[]      rgResults;
    }

    //
    // Structure representing a result from an affiliates query
    //  maps to P_QUERY_AFFILIATES_REPLY_DATA_MSG in xonline.x
    //
    public class QueryAffiliatesReplyData : WireData
    {
        public ulong            qwAffiliateID;
        public uint             dwListFlags;
        public uint             dwTitleID;
        public ulong            qwSessionID;
        public uint             mtDateUpdated;

        [WireInfo(ArraySize=16)]
        public string           szGamerTag; // ASCII Null terminated
    }
}

