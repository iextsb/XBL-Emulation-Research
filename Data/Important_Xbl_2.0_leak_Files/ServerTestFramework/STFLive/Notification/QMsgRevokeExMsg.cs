// QMsgRevokeMsgEx.cs
//
//  Notification (Messaging) Revoke Ex Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Revoke a message for a user
    /// </summary>
    public class QMsgRevokeMsgEx : PNRequestMsg
    {
        //////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="sender">Sender of message</param>
        /// <param name="context">Message context</param>
        /// <param name="type">Message type</param>
        /// <param name="recipients">If recipients.dwMessageID is zero, all messages of this type with a matching sender and context are deleted</param>
        public QMsgRevokeMsgEx( PNUser user, 
                                ulong senderContext, 
                                uint revokeFlags,
                                byte msgType, 
                                MsgPropertyWrapped prop,
                                RecipientResult[] recipients )
        {
            SentFrom    = Requestor.Client;
            PortOnFD    = FDPort.Messaging;
            AuthMethod  = FDAuth.SGMsg;
            ServiceOnFD = FDService.Messaging;

            Msg.Hdr = new PNMsgHdr();
            Msg.Hdr.MsgType = XonPresNoti.QMSG_REVOKE_MESSAGE_EX;
            Msg.Hdr.MsgLen  = 0;
            Msg.Hdr.SeqNum  = PresSeqNum;
            
            Msg.Hdr.Sgaddr = new SGADDR();
            Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
            Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
            Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;


            QRevokeExMsgMsgData data = new QRevokeExMsgMsgData();
            data.SenderID       = user.UserId;
            data.SenderContext  = senderContext;
            data.Flags          = revokeFlags;
            data.MessageType    = msgType;

            if(null == prop)
            {
                data.PropTag        = 0;
                data.cbProp         = 0;
                data.rgbProp        = new byte[0];
            }
            else
            {
                data.PropTag        = prop.tag;
                switch (prop.type)
                {
                    case XonPresNoti.MSG_PROP_TYPE_NULL:
                    case XonPresNoti.MSG_PROP_TYPE_I1:
                    case XonPresNoti.MSG_PROP_TYPE_I2:
                    case XonPresNoti.MSG_PROP_TYPE_BOOL:
                        data.cbProp = sizeof(ushort);
                        data.rgbProp = BitConverter.GetBytes(prop.data);
                        break;
                    default:
                        data.cbProp = (ushort)prop.ExtraData.Length;
                        data.rgbProp = prop.ExtraData;
                        break;
                }
            }
            if(null == recipients)
            {
                data.RecipientsLen  =  0;
                data.Recipients     = null;
            }
            else
            {
                data.RecipientsLen  = (ushort)recipients.Length;
                data.Recipients     = recipients;
            }

            Msg.Data = data;
        }
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Revoke Msg request
    /// If recipients.dwMessageID is zero, all messages of this type with a matching sender 
    /// and context are deleted
    /// </summary>
    public class QRevokeExMsgMsgData : PNMsgData
    {
        public ulong                SenderID;
        public ulong                SenderContext;
        public uint                 Flags;
        public ushort               PropTag;
        public ushort               RecipientsLen;
        public ushort               cbProp;
        public byte                 MessageType;
        
        public RecipientResult[]    Recipients;
        [WireInfo(SizeParam="cbProp")]
        public byte[]               rgbProp;
    }

    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Message data specific to Revoke Msg By Prop reply
    /// </summary>
    public class QRevokeExMsgReplyMsgData : PNMsgData
    {
        public uint hr;
    }
}
