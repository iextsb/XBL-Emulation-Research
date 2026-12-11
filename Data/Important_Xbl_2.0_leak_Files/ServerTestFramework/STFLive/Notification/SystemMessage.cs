// SystemMessage.cs
//
//    System Message storage and mainipulation
//

using System;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// System Message Wrapper
    /// </summary>
    public class SystemMessage : Message
    {
        // Used by Delete to specify clearing of messages from user queues as well
        public enum RevokeAlso { Yes, No }

        // Message data unique to system messages
        public uint   Region;
        public string Description;

        // Default constructor only used by static factory methods
        private SystemMessage() {}

        /// <summary>
        /// Displays metadata about the message as a comma separated list of values
        /// </summary>
        /// <returns>Message metadata string</returns>
        public override string ToString()
        {
            return base.ToString() + String.Format(", Region = {0}, Description = \"{1}\"", Region, Description);
        }

        //////////////////////////////////////
        /// <summary>
        /// Creates a blank System message
        /// </summary>
        /// <returns>Blank system message ready to be loaded for sending</returns>
        public static SystemMessage CreateBlank()
        {
            SystemMessage msg = new SystemMessage();
            msg.Details = MsgDetails.CreateBlank();
            return msg;
        }

        //////////////////////////////////////
        /// <summary>
        /// Fully parametarized creation of sytem message
        /// </summary>
        /// <param name="senderName">Name of sender</param>
        /// <param name="titleID">Title message is for</param>
        /// <param name="region">Region message is for</param>
        /// <param name="context">Message specific context</param>
        /// <param name="sentTime">Message activation time</param>
        /// <param name="flags">Message flags</param>
        /// <param name="expireMinutes">Minutes until message expires after it is activated</param>
        /// <param name="type">Message Type</param>
        /// <param name="description">Message Descripion</param>
        /// <param name="details">Collection of message properties</param>
        /// <returns>A system message loaded and ready for sending</returns>
        public static SystemMessage Create(
            string     senderName,
            uint       titleID,
            uint       region,
            ulong      context,
            DateTime   sentTime,
            uint       flags,
            ushort     expireMinutes,
            byte       type,
            string     description,
            MsgDetails details )
        {
            SystemMessage msg = new SystemMessage();

            msg.SenderName    = senderName;
            msg.TitleID       = titleID;
            msg.Region        = region;
            msg.Context       = context;
            msg.SentTime      = sentTime;
            msg.Flags         = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type          = type;
            msg.Description   = description;
            msg.Details       = details;

            return msg;
        }

        //////////////////////////////////////
        /// <summary>
        /// Fully parametarized creaton of Live type system message
        /// </summary>
        /// <param name="priority">Message priority, used to set flags</param>
        /// <param name="senderName">Name of Sender</param>
        /// <param name="titleId">Title message is for</param>
        /// <param name="region">Region message is for</param>
        /// <param name="description">Message Descripion</param>
        /// <param name="stringId">ID for string server lookup</param>
        /// <param name="delayedSendMinutes">Minutes from now message will activate</param>
        /// <param name="expireMinutes">Minutes until message expires after it is activated</param>
        /// <returns>A complete Live type system message loaded and ready for sending</returns>
        public static SystemMessage CreateLiveMsg(
            Priority priority,
            string   senderName,
            uint     titleId,
            uint     region,
            string   description,
            uint     stringId,
            ushort   delayedSendMinutes,
            ushort   expireMinutes )
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty( XonPresNoti.MSG_PROP_SYSTEM_TEXT, stringId );

            uint flags = 0;
            switch( priority )
            {
                case Priority.Required:   flags = XonPresNoti.MSG_FLAG_REQUIRED;   break;
                case Priority.Recomended: flags = XonPresNoti.MSG_FLAG_RECOMMENDED; break;
            }

            return Create(
                senderName,
                titleId,
                region,
                0, // context required for Live Message type
                DateTime.UtcNow.AddMinutes( delayedSendMinutes ),
                flags,
                expireMinutes,
                XonPresNoti.MSG_TYPE_LIVE_MESSAGE,
                description,
                details );
        }

        //////////////////////////////////////
        /// <summary>
        /// Constuct with received message summary
        /// </summary>
        /// <param name="summary">Message summary wire data</param>
        public SystemMessage( SystemMsgSummary summary )
        {
            TitleID       = summary.TitleID;
            Context       = summary.SenderContext;
            SentTime      = summary.SentTime;
            Region        = summary.Region;
            ID            = summary.MessageID;
            Flags         = summary.MessageFlags;
            ExpireMinutes = summary.ExpireMinutes; // An offset in minutes from the sent time
            Type          = summary.MessageType;
            SenderName    = summary.SenderName;
            Description   = summary.Description;
        }

        //////////////////////////////////////
        /// <summary>
        /// Constuct with system details message
        /// </summary>
        /// <param name="titleId">Title message was for</param>
        /// <param name="msgId">ID of message</param>
        public SystemMessage( uint titleId, uint msgId )
        {
            QMsgSystemDetails detailsMsg = new QMsgSystemDetails( titleId, msgId );

            PNMsg replyMsg;
            detailsMsg.TransactFD( out replyMsg );

            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException(
                    replyData.HR,
                    String.Format("System Details Message HR = 0x{0:X08}", replyData.HR)
                    );

            TitleID       = replyData.Summary.TitleID;
            Context       = replyData.Summary.SenderContext;
            Region        = replyData.Summary.Region;
            ID            = replyData.Summary.MessageID;
            Flags         = replyData.Summary.MessageFlags;
            ExpireMinutes = replyData.Summary.ExpireMinutes;
            Type          = replyData.Summary.MessageType;
            SenderName    = replyData.Summary.SenderName;
            Description   = replyData.Summary.Description;
            SentTime      = replyData.Summary.SentTime;
            Details       = replyData.Details;
        }

        //////////////////////////////////////
        /// <summary>
        /// Send message based on current contents. Changes Message ID if send succedes
        /// </summary>
        /// <returns>Message ID if succesfull</returns>
        public uint Send()
        {
            QMsgSendSystemMsg sendMsg = new QMsgSendSystemMsg( this );

            PNMsg replyMsg;
            sendMsg.TransactFD( out replyMsg );

            QSendSystemMsgReplyMsgData replyData = (QSendSystemMsgReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException(
                    replyData.HR,
                    String.Format("Send System Message HR = 0x{0:X08}", replyData.HR)
                    );

            ID = replyData.MsgID;

            return ID;
        }

        //////////////////////////////////////
        /// <summary>
        /// Static fully parametarized deletion
        /// </summary>
        /// <param name="titleId">Title message was sent to</param>
        /// <param name="msgId">ID of message</param>
        /// <param name="revoke">option to also delete message already delivered to users</param>
        /// <param name="useDatacenterPort">Whether to use the datacenter port on the FD</param>
        public static void Delete( uint titleId, uint msgId, RevokeAlso revoke, bool useDatacenterPort )
        {
            QMsgDeleteSystemMsg delMsg = new QMsgDeleteSystemMsg( titleId, msgId, revoke == RevokeAlso.Yes );

            if (useDatacenterPort)
                delMsg.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;

            PNMsg replyMsg;
            delMsg.TransactFD( out replyMsg );

            QDeleteSystemMsgReplyMsgData replyData = (QDeleteSystemMsgReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException(
                    replyData.HR,
                    String.Format("Delete System Message HR = 0x{0:X08}", replyData.HR)
                    );
        }

        public static void Delete(uint titleId, uint msgId, RevokeAlso revoke)
        {
            Delete(titleId, msgId, revoke, false);
        }

        //////////////////////////////////////
        /// <summary>
        /// Delete this message (based on current contents)
        /// </summary>
        /// <param name="revoke">Option to also delete message already delivered to users</param>
        public void Delete( RevokeAlso revoke )
        {
            Delete( TitleID, ID, revoke, false );
        }

        //////////////////////////////////////
        /// <summary>
        /// Gets details and stores them, validates Summary recieved with current contents
        /// </summary>
        public void GetDetails()
        {
            QMsgSystemDetails detailsMsg = new QMsgSystemDetails( TitleID, ID );

            PNMsg replyMsg;
            detailsMsg.TransactFD( out replyMsg );

            QSystemDetailsReplyMsgData replyData = (QSystemDetailsReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException(
                    replyData.HR,
                    String.Format("System Details Message HR = 0x{0:X08}", replyData.HR)
                    );

            CheckSummary( replyData.Summary );

            Details = replyData.Details;
        }

        //////////////////////////////////////
        /// <summary>
        /// Checks current contents against Wire Data summary
        /// </summary>
        /// <param name="summary">System message summary wire data</param>
        public void CheckSummary( SystemMsgSummary summary )
        {
            ValueCheck.Test( "Title ID",       TitleID,       summary.TitleID );
            ValueCheck.Test( "Context",        Context,       summary.SenderContext );
            ValueCheck.Test( "Region",           Region,        summary.Region );
            ValueCheck.Test( "ID",             ID,            summary.MessageID );
            ValueCheck.Test( "Flags",          Flags,         summary.MessageFlags );
            ValueCheck.Test( "ExpireMinutes",  ExpireMinutes, summary.ExpireMinutes );
            ValueCheck.Test( "Type",           Type,          summary.MessageType );
            ValueCheck.Test( "SenderName",     SenderName,    summary.SenderName );
            ValueCheck.Test( "Description",    Description,   summary.Description );
            ValueCheck.Test( "SentTime",       SentTime,      summary.SentTime, new TimeSpan(0, 1, 0));
        }

        //////////////////////////////////////
        /// <summary>
        /// Checks current summary contents against that of another system message
        /// </summary>
        /// <param name="sysMsg">Other system message that should be identical (at least summary part)</param>
        public void CheckSystemMessage( SystemMessage sysMsg )
        {
            ValueCheck.Test( "Region",        Region,      sysMsg.Region );
            ValueCheck.Test( "Description", Description, sysMsg.Description );

            Check( sysMsg );
        }
    }
}
