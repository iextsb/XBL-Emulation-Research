// QMsgSystemDetails.cs
//
//    Notification (Messaging) System Msg Details message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Get details of specified system message
    /// </summary>
    public class QMsgSystemDetails : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="titleId">Title responsible for message</param>
        /// <param name="msgId">Id of message</param>
        public QMsgSystemDetails( uint titleId, uint msgId )
        {
            SentFrom    = Requestor.Client;
            PortOnFD    = FDPort.Messaging_DC;
            AuthMethod  = FDAuth.SGMsg;
            ServiceOnFD = FDService.Messaging;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.QMSG_SYSTEM_MESSAGE_DETAILS;
            Msg.Hdr.MsgLen  = 0;
            Msg.Hdr.SeqNum  = PresSeqNum;

            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg  = 0;
            Msg.Hdr.Sgaddr.SpiSg  = 0;
            Msg.Hdr.Sgaddr.XboxID = 0;

            QSystemDetailsMsgData data = new QSystemDetailsMsgData();
            data.TitleID = titleId;
            data.MsgID   = msgId;
            Msg.Data = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to System Msg Details request
    /// </summary>
    public class QSystemDetailsMsgData : PNMsgData
    {
        public uint TitleID;
        public uint MsgID;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to System Msg Details reply
    /// </summary>
    public class QSystemDetailsReplyMsgData : PNMsgData
    {
        public uint             HR;
        public SystemMsgSummary Summary;
        public MsgDetails       Details;

        public override WireData ReadStream(System.IO.BinaryReader binaryReader)
        {
            // Read HR
            HR = binaryReader.ReadUInt32();

            // Read summary
            Summary = new SystemMsgSummary();
            Summary.ReadStream(binaryReader);

            // Conditionally read details
            if (Summary.cbDetails > 0)
            {
                Details = new MsgDetails();
                Details.ReadStream(binaryReader);
            }

            return this;
        }
    }
}
