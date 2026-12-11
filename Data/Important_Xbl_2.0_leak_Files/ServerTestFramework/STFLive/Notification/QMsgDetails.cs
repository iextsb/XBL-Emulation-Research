// QMsgDetails.cs
//
//    Notification (Messaging) Details Message
//

using System;
using System.IO;

using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Get details of specified message for a user
    /// </summary>
    public class QMsgDetails : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="user">Owner of message</param>
        /// <param name="msgId">Id of message</param>
        /// <param name="setFlags"></param>
        /// <param name="unsetFlags"></param>
        public QMsgDetails( PNUser user, uint msgId, uint setFlags, uint unsetFlags )
        {
            SentFrom    = Requestor.Client;
            PortOnFD    = FDPort.Messaging;
            AuthMethod  = FDAuth.SGMsg;
            ServiceOnFD = FDService.Messaging;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.QMSG_MESSAGE_DETAILS;
            Msg.Hdr.MsgLen  = 0;
            Msg.Hdr.SeqNum  = PresSeqNum;

            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

            QDetailsMsgData data = new QDetailsMsgData();
            data.UserID     = user.UserId;
            data.MessageID  = msgId;
            data.SetFlags   = setFlags;
            data.UnsetFlags = unsetFlags;
            Msg.Data = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Details request
    /// </summary>
    public class QDetailsMsgData : PNMsgData
    {
        public ulong UserID;
        public uint  MessageID;
        public uint  SetFlags;
        public uint  UnsetFlags;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Details reply
    /// </summary>
    public class QDetailsReplyMsgData : PNMsgData
    {
        public uint           HR;
        public UserMsgSummary Summary;
        public MsgDetails     Details;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            // Read HR
            HR = binaryReader.ReadUInt32();

            // Read summary
            Summary = new UserMsgSummary();
            Summary.ReadStream(binaryReader);

            // Conditionally read details
            if(Summary.cbDetails > 0)
            {
                Details = new MsgDetails();
                Details.ReadStream(binaryReader);
            }

            return this;
        }
    }

}
