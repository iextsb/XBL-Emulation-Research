// QMsgFlags.cs
//
//    Notification (Messaging) Flags Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Set flags of specified message for a user
    /// </summary>
    public class QMsgFlags : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="user">Owner of message</param>
        /// <param name="msgId">Id of message</param>
        /// <param name="setFlags"></param>
        /// <param name="unsetFlags"></param>
        public QMsgFlags( PNUser user, uint msgId, uint setFlags, uint unsetFlags )
        {
            SentFrom    = Requestor.Client;
            PortOnFD    = FDPort.Messaging;
            AuthMethod  = FDAuth.SGMsg;
            ServiceOnFD = FDService.Messaging;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.QMSG_MESSAGE_FLAGS;
            Msg.Hdr.MsgLen  = 0;
            Msg.Hdr.SeqNum  = PresSeqNum;

            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

            QFlagsMsgData data = new QFlagsMsgData();
            data.UserID     = user.UserId;
            data.MessageID  = msgId;
            data.SetFlags   = setFlags;
            data.UnsetFlags = unsetFlags;
            Msg.Data = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Flags request
    /// </summary>
    public class QFlagsMsgData : PNMsgData
    {
        public ulong UserID;
        public uint  MessageID;
        public uint  SetFlags;
        public uint  UnsetFlags;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Flags reply
    /// </summary>
    public class QFlagsReplyMsgData : PNMsgData
    {
        public uint hr;
    }
}
