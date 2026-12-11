// UserMessage.cs
//
//  User Message storage and mainipulation
//

using System;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    public class UserMessage : Message
    {
        // Message data unique to user messages
        public ulong             SenderID;
        public string            Subject;

        // Default constructor only used by static factory methods
        private UserMessage() {}

        /// <summary>
        /// Displays metadata about the message as a comma separated list of values
        /// </summary>
        /// <returns>Message metadata string</returns>
        public override string ToString()
        {
            return base.ToString() + String.Format(", SenderID = {0:X}, Subject = \"{1}\"", SenderID, Subject);
        }

        /// <summary>
        /// Create and load a new message for recpient with message ID
        /// </summary>
        /// <returns>New message object with details and summary or exception</return>
        public static UserMessage CreateAndLoad(PNUser recipient, uint inID)
        {
            return CreateAndLoad(recipient, inID, 0, 0);
        }

        /// <summary>
        /// Create and load a new message for recpient with message ID, set flags and
        /// unsetflags are passed to details request.
        /// </summary>
        /// <returns>New message object with details and summary or exception</return>
        public static UserMessage CreateAndLoad(PNUser recipient, uint inID, uint setFlags, uint unsetFlags)
        {
            UserMessage msg = new UserMessage();

            uint hr = msg.GetDetails(recipient, inID, setFlags, unsetFlags);
            if(!HResult.Succeeded(hr))
            {
                throw new HResultException(hr, "CreateAndLoad(): Failed to load message details");
            }

            return msg;
        }

        /// <summary>
        /// Creates a blank User message
        /// </summary>
        /// <returns>Blank user message ready to be loaded for sending</returns>
        public static UserMessage CreateBlank()
        {
            UserMessage msg = new UserMessage();
            msg.Details = MsgDetails.CreateBlank();
            return msg;
        }

        /// <summary>
        /// Fully parametarized creation of xbox 1 user message with details
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="type">Message Type</param>
        /// <param name="context">Message specific context</param>
        /// <param name="flags">Message flags</param>
        /// <param name="expireMinutes">Minutes until message expires</param>
        /// <param name="details">Collection of message properties</param>
        /// <returns>A user message loaded and ready for sending</returns>
        public static UserMessage Create(
            PNUser     sender,
            byte       type,
            ulong      context,
            uint       flags,
            ushort     expireMinutes,
            MsgDetails details )
        {
            UserMessage msg = new UserMessage();

            msg.SenderID      = sender.UserId;
            msg.SenderName    = sender.Name;

            // Live  messages are sent as xbox 1 dash
            msg.TitleID       = (null != sender.Xbox) ? sender.Xbox.TitleId : 0xfffe0000;
            msg.Context       = context;
            msg.Flags         = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type          = type;
            msg.Details       = details;

            return msg;
        }

        public static UserMessage Create(PNUser sender, byte type, ulong context, uint flags, ushort expireMinutes, uint titleId)
        {
            UserMessage msg = new UserMessage();

            msg.SenderID = sender.UserId;
            msg.SenderName = sender.Name;
            msg.TitleID = titleId;
            msg.Context = context;
            msg.Flags = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type = type;
            msg.Details = MsgDetails.CreateBlank(); 

            return msg;
        }

        /// <summary>
        /// Fully parametarized creation of xbox 1 user message without details
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="type">Message Type</param>
        /// <param name="context">Message specific context</param>
        /// <param name="flags">Message flags</param>
        /// <param name="expireMinutes">Minutes until message expires</param>
        /// <returns>A user message loaded and ready for sending</returns>
        public static UserMessage Create(
            PNUser sender,
            byte   type,
            ulong  context,
            uint   flags,
            ushort expireMinutes )
        {
            UserMessage msg = new UserMessage();

            msg.SenderID      = sender.UserId;
            msg.SenderName    = sender.Name;
            msg.TitleID       = (null != sender.Xbox) ? sender.Xbox.TitleId : 0;
            msg.Context       = context;
            msg.Flags         = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type          = type;
            msg.Details       = MsgDetails.CreateBlank();

            return msg;
        }

        /// <summary>
        /// Fully parametarized creation of xenon user message with details
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="subject">Subject from message summary</param>
        /// <param name="type">Message type</param>
        /// <param name="context">Message specific context</param>
        /// <param name="flags">Message flags</param>
        /// <param name="expireMinutes">Minutes until message expires</param>
        /// <param name="details">Collection of message properties</param>
        /// <returns>A user message loaded and ready for sending</returns>
        public static UserMessage Create(
            PNUser     sender,
            string     subject,
            byte       type,
            ulong      context,
            uint       flags,
            ushort     expireMinutes,
            MsgDetails details)
        {
            UserMessage msg = new UserMessage();

            msg.SenderID      = sender.UserId;
            msg.SenderName    = sender.Name;
            msg.TitleID       = (null != sender.Xbox) ? sender.Xbox.TitleId : 0;
            msg.Subject       = subject;
            msg.Context       = context;
            msg.Flags         = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type          = type;
            msg.Details       = details;

            return msg;
        }

        /// <summary>
        /// Fully parametarized creation of xenon user message without details
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="subject">Subject from message summary</param>
        /// <param name="type">Message type</param>
        /// <param name="context">Message specific context</param>
        /// <param name="flags">Message flags</param>
        /// <param name="expireMinutes">Minutes until message expires</param>
        /// <returns>A user message loaded and ready for sending</returns>
        public static UserMessage Create(
            PNUser sender,
            string subject,
            byte   type,
            ulong  context,
            uint   flags,
            ushort expireMinutes )
        {
            UserMessage msg = new UserMessage();

            msg.SenderID      = sender.UserId;
            msg.SenderName    = sender.Name;
            msg.TitleID       = (null != sender.Xbox) ? sender.Xbox.TitleId : 0;
            msg.Subject       = subject;
            msg.Context       = context;
            msg.Flags         = flags;
            msg.ExpireMinutes = expireMinutes;
            msg.Type          = type;
            msg.Details       = MsgDetails.CreateBlank();

            return msg;
        }

        /// <summary>
        /// Creation of basic custom message type
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <returns>Most basic custom message</returns>
        public static UserMessage CreateTitleCustomMsg( PNUser sender )
        {
            return Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 0 );
        }

        /// <summary>
        /// Creation of basic friends request message
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <returns>Most basic friend request message</returns>
        public static UserMessage CreateFriendsRequestMsg( PNUser sender )
        {
            UserMessage msg = Create( sender, XonPresNoti.MSG_TYPE_FRIEND_REQUEST, 0, 0, 0 , Presence.FriendsCommon.XenonDashTitleId);
            return msg;
        }

        /// <summary>
        /// Creation of basic team recruit message
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="teamId">Id of team being recruited into</param>
        /// <returns>Most basic team recruit message</returns>
        public static UserMessage CreateTeamRecruitMsg( PNUser sender, ulong teamId )
        {
            return Create( sender, XonPresNoti.MSG_TYPE_TEAM_RECRUIT, teamId, XonPresNoti.MSG_FLAG_TEAM_CONTEXT, 0);
        }

        /// <summary>
        /// Creation of a service originated comp reminder, see comps\query\elimination.cs
        /// </summary>
        public static UserMessage CreateCompReminderMsg(
                ulong entityId,  // Round that entry should join
                string compName,
                ushort round,
                DateTime roundStart,
                uint titleId,
                ushort expireMin)
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty(XonPresNoti.MSG_PROP_COMP_NAME, compName);
            details.AddProperty(XonPresNoti.MSG_PROP_COMP_START, roundStart);
            details.AddProperty(XonPresNoti.MSG_PROP_COMP_ROUND, round);

            UserMessage msg = Create(
                    PNUser.Service,
                    XonPresNoti.MSG_TYPE_COMP_REMINDER,
                    entityId,                           // sender context
                    XonPresNoti.MSG_FLAG_COMP_CONTEXT,
                    expireMin,
                    details);
            msg.TitleID = titleId;

            return msg;
        }

        /// <summary>
        /// Creation of a user originated competition join request to another user he would
        /// like to join the competition.
        /// </summary>
        public static UserMessage CreateCompRequestMsg(
                PNUser sender,
                ulong compEntityId,
                string compName,
                DateTime compStart,
                DateTime compRegClose,
                uint titleId,
                ushort expireMin)
        {
            return CreateCompRequestMsg(sender, compEntityId, compName, compStart, compRegClose, titleId, 0, expireMin, MsgDetails.CreateBlank());
        }

        public static UserMessage CreateCompRequestMsg(
                PNUser sender,
                ulong compEntityId,
                string compName,
                DateTime compStart,
                DateTime compRegClose,
                uint titleId,
                uint flags,
                ushort expireMin,
                MsgDetails details)
        {
            UserMessage msg = Create(
                    sender,
                    XonPresNoti.MSG_TYPE_COMP_REQUEST,
                    compEntityId,
                    flags,
                    expireMin,
                    details);
            msg.TitleID = titleId;

            details.AddProperty(XonPresNoti.MSG_PROP_COMP_NAME, compName);
            details.AddProperty(XonPresNoti.MSG_PROP_COMP_START, compStart);
            details.AddProperty(XonPresNoti.MSG_PROP_COMP_REG_CLOSE, compRegClose);
            msg.Flags |= XonPresNoti.MSG_FLAG_COMP_CONTEXT;

            return msg;
        }

        /// <summary>
        /// Creation of basic game invite message
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="sessionId">Id of session being invited to</param>
        /// <returns>Most basic game invite message</returns>
        public static UserMessage CreateGameInviteMsg( PNUser sender, ulong sessionId )
        {
            MsgDetails details = MsgDetails.CreateBlank();
            details.AddProperty( XonPresNoti.MSG_PROP_SESSION_ID, sessionId );

            return Create( sender, XonPresNoti.MSG_TYPE_GAME_INVITE, 0, 0, 0, details );
        }

        /// <summary>
        /// Creation of basic game invite message
        /// </summary>
        /// <param name="sender">User sending the message</param>
        /// <param name="sessionId">Id of session being invited to</param>
        /// <returns>Most basic game invite message</returns>
        public static UserMessage CreatePersonalMessage( PNUser sender, string text )
        {
            UserMessage msg = Create( sender, XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE, 0, 0, 0, null );
            UserMessage.AttachText(msg, text);
            return msg;
        }

        /// <summary>
        /// Attach a basic string text summary to a message
        /// </summary>
        /// <param name="msg">Message to attach details</param>
        /// <param name="strData">String to attach as a text property</param>
        public static void AttachText(UserMessage msg, string strData)
        {
            MsgDetails details = msg.Details;
            if(null == details)
            {
                details = msg.Details = MsgDetails.CreateBlank();
            }
            // Add text summary
            details.AddProperty(XonPresNoti.MSG_PROP_TEXT, strData);
            details.AddProperty(XonPresNoti.MSG_PROP_TEXT_LANGUAGE, (int)1);
            msg.Flags |= XonPresNoti.MSG_FLAG_HAS_TEXT;
        }

        /// <summary>
        /// Deprecated, call specific voice attachment function per platform
        /// </summary>
        public static void AttachVoice(UserMessage msg)
        {
            AttachXboxVoice(msg);
        }

        /// <summary>
        /// Attach a generic xbox 1 fake voice attachment to a message
        /// </summary>
        /// <param name="msg">Message to attach details</param>
        public static void AttachXboxVoice(UserMessage msg)
        {
            MsgDetails details = msg.Details;
            if(null == details)
            {
                details = msg.Details = MsgDetails.CreateBlank();
            }
            // Add voice
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA, 10*1024, 0/*flags*/, "http://xonline.msgbuilder/attachment.wav");
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, (ushort)2);
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (int)200);
            msg.Flags |= XonPresNoti.MSG_FLAG_HAS_VOICE;
        }

        /// <summary>
        /// Attach a generic fake voice attachment to a message
        /// </summary>
        /// <param name="msg">Message to attach details</param>
        public static void AttachXenonVoice(UserMessage msg)
        {
            MsgDetails details = msg.Details;
            if(null == details)
            {
                details = msg.Details = MsgDetails.CreateBlank();
            }
            // Add voice
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA, 10*1024, 0/*flags*/, "http://xonline.msgbuilder/attachment.wav");
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_CODEC, (ushort)2);
            details.AddProperty(XonPresNoti.MSG_PROP_VOICE_DATA_DURATION, (int)200);
            msg.Flags |= XonPresNoti.MSG_FLAG_HAS_VOICE;
        }

        /// <summary>
        /// Constuct with received xbox 1 message summary
        /// </summary>
        /// <param name="summary">Message summary wire data</param>
        public UserMessage( UserMsgSummary summary )
        {
            SenderID      = summary.SenderID;
            Context       = summary.SenderContext;
            SentTime      = summary.SentTime.dt;
            ID            = summary.MessageID;
            Flags         = summary.MessageFlags;
            TitleID       = summary.SenderTitleID;
            ExpireMinutes = summary.ExpireMinutes;
            Type          = summary.MessageType;
            SenderName    = summary.SenderName;
        }

        /// <summary>
        /// Constuct with received xenon message summary
        /// </summary>
        /// <param name="summary">Message summary wire data</param>
        public UserMessage( UserMsgSummary2 summary2 )
        {
            PopulateMetadata(summary2);

        }

        public uint GetSummary( PNUser recipient, uint msgId )
        {
            uint hr = HResult.S_OK;

            //
            // Retreive the message summary
            //
            PNMsg replyMsg;
            QMsgSummary summaryMsg = new QMsgSummary( recipient, msgId );
            summaryMsg.TransactFD(out replyMsg);

            QSummaryReplyMsgData summaryReplyData = (QSummaryReplyMsgData)replyMsg.Data;
            hr = summaryReplyData.HR;

            if(!HResult.Succeeded(hr))
            {
                Global.RO.Error("GetSummary2(): failed for User: {0:x}, MsgID: {1}, HR = {2:x8}",
                        recipient.UserId,
                        msgId,
                        hr);
            }
            else
            {
                PopulateMetadata(summaryReplyData.Summary);
            }

            return hr;
        }

        public uint GetSummary2( PNUser recipient, uint msgId )
        {
            uint hr = HResult.S_OK;

            //
            // Retreive the message summary
            //
            PNMsg replyMsg;
            QMsgSummary2 summaryMsg = new QMsgSummary2( recipient, msgId );
            summaryMsg.TransactFD(out replyMsg);

            QSummary2ReplyMsgData summaryReplyData = (QSummary2ReplyMsgData)replyMsg.Data;
            hr = summaryReplyData.HR;

            if(!HResult.Succeeded(hr))
            {
                Global.RO.Error("GetSummary2(): failed for User: {0:x}, MsgID: {1}, HR = {2:x8}",
                        recipient.UserId,
                        msgId,
                        hr);
            }
            else
            {
                PopulateMetadata(summaryReplyData.Summary);
            }

            return hr;
        }

        public uint GetDetails( PNUser recipient )
        {
            return GetDetails( recipient, 0, 0 );
        }

        public uint GetDetails( PNUser recipient, uint setFlags, uint unsetFlags )
        {
            return GetDetails( recipient, ID, setFlags, unsetFlags );
        }

        public uint GetDetails( PNUser recipient, uint inID)
        {
            return GetDetails( recipient, inID, 0, 0 );
        }

        public uint GetDetails( PNUser recipient, uint inID, uint setFlags, uint unsetFlags)
        {
            uint hr = HResult.S_OK;

            // Allow loading when ID is not yet known (message hasn't been enumerated but
            // we can load directly from messaging QVals.
            if(ID != inID)
            {
                ID = inID;
            }

            QMsgDetails detailsMsg = new QMsgDetails( recipient, ID, setFlags, unsetFlags );

            PNMsg replyMsg;
            detailsMsg.TransactFD(out replyMsg);

            QDetailsReplyMsgData replyData = (QDetailsReplyMsgData)(replyMsg.Data);
            hr = replyData.HR;

            if(HResult.Succeeded(hr))
            {
                // These checks are used when when the message has been enumerated to validate
                // that the details match the enumerated summary data.
                if(0 != SenderID)
                {
                    ValueCheck.Test( "Sender ID",       SenderID,      replyData.Summary.SenderID );
                    ValueCheck.Test( "Context",         Context,       replyData.Summary.SenderContext );
                    ValueCheck.Test( "Type",            Type,          replyData.Summary.MessageType );
                    ValueCheck.Test( "Sent Time",       SentTime,      replyData.Summary.SentTime.dt, new TimeSpan(0, 1, 0) );
                    ValueCheck.Test( "ID",              ID,            replyData.Summary.MessageID );
                    ValueCheck.Test(
                        "Expiration",
                        ExpireMinutes == 0 ? XonPresNoti.GetDefaultExpirationForMsgType(Type) : ExpireMinutes,
                        replyData.Summary.ExpireMinutes
                        );
                    ValueCheck.Test( "Sender Name",     SenderName,    replyData.Summary.SenderName );
                    ValueCheck.Test( "Sender Title ID", TitleID,       replyData.Summary.SenderTitleID );

                    uint expFlags = (Flags | setFlags) & ~unsetFlags;
                    ValueCheck.Test( "Flags", expFlags, replyData.Summary.MessageFlags );
                }
                else
                {
                    // Populate the metadata from included summary
                    PopulateMetadata(replyData.Summary);
                }

                Details = replyData.Details;
                Flags = replyData.Summary.MessageFlags;
            }

            return hr;
        }


        public uint Send(PNUser recipient)
        {
            return Send(PNUser.Find(SenderID), new PNUser[]{recipient}, PNRequestMsg.FDPort.Messaging);
        }
        public uint Send(PNUser recipient, PNRequestMsg.FDPort port)
        {
            return Send(PNUser.Find(SenderID), new PNUser[]{recipient}, port);
        }
        public uint Send(PNUser sender, PNUser recipient)
        {
            return Send(sender, new PNUser[]{recipient}, PNRequestMsg.FDPort.Messaging);
        }
        public uint Send(PNUser sender, PNUser recipient, PNRequestMsg.FDPort port)
        {
            return Send(sender, new PNUser[]{recipient}, PNRequestMsg.FDPort.Messaging);
        }
        public uint Send(PNUser sender, PNUser []recipients)
        {
            return Send(sender, recipients, PNRequestMsg.FDPort.Messaging);
        }

        public uint Send( PNUser sender, PNUser []recipients, PNRequestMsg.FDPort port)
        {
            ulong[] recipientIds = new ulong[recipients.Length];

            // Copy the recipient IDs
            for(uint i = 0; i < recipients.Length; ++i)
            {
                recipientIds[i] = recipients[i].UserId;
            }

            QMsgSendMsg sendMsg = new QMsgSendMsg( sender, this, recipientIds );
            sendMsg.PortOnFD = port;
            PNMsg replyMsg;
            sendMsg.TransactFD(out replyMsg);

            QSendMsgReplyMsgData replyData = (QSendMsgReplyMsgData)(replyMsg.Data);

            // Validate the basic message reply
            ValueCheck.Test("QMsgSendMsgReply.RecipientsLen", (ushort)replyData.recipients.Length, replyData.recipientsLen);

            // Store the recipients and sent time
            Recipients = replyData.recipients;
            SentTime = DateTime.UtcNow;

            if(Recipients.Length == 1)
            {
                // Check reply results
                if (HResult.Failed(replyData.recipients[0].hr))
                {
                    throw new HResultException(replyData.recipients[0].hr, "QMsgSendMsgReply.Recipient.HR");
                }
                ID = replyData.recipients[0].msgId;
            }
            else if (Recipients.Length > 1)
            {
                ID = MANY_RECIPIENTS;
            }

            // Check reply results
            if(HResult.Failed(replyData.hr))
            {
                throw new HResultException(replyData.hr, "QMsgSendMsgReply.HR");
            }

            // Validate all the recipients
            for(uint i = 0; i < replyData.recipientsLen; ++i)
            {
                RecipientResult result = replyData.recipients[i];
                ValueCheck.TestNonZero("QMsgSendMsgReply.RecipientResult[" + i +"].msgId", result.msgId);
            }


            return ID;
        }

        public void Delete( PNUser deleter )
        {
            Delete( deleter, false, false );
        }

        public void Delete(PNUser deleter, bool block)
        {
            Delete( deleter, block, false );
        }

        public void Delete( PNUser deleter, bool block, bool useDatacenterPort )
        {
            uint flags = block ? XonPresNoti.DELETE_MESSAGE_FLAG_BLOCK_SENDER : 0;
            QMsgDeleteMsg deleteMsg = new QMsgDeleteMsg( deleter, ID, flags );

            if (useDatacenterPort)
                deleteMsg.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;

            PNMsg replyMsg;
            deleteMsg.TransactFD(out replyMsg);

            QDeleteMsgReplyMsgData replyData = (QDeleteMsgReplyMsgData)(replyMsg.Data);
            if( replyData.HR != HResult.S_OK )
            {
                throw new HResultException( replyData.HR, "Delete Message HR = "+replyData.HR.ToString( "x" ) );
            }
        }

        public void PopulateMetadata(UserMsgSummary summary)
        {
            SenderID      = summary.SenderID;
            Context       = summary.SenderContext;
            SentTime      = summary.SentTime.dt;
            ID            = summary.MessageID;
            Flags         = summary.MessageFlags;
            TitleID       = summary.SenderTitleID;
            ExpireMinutes = summary.ExpireMinutes;
            Type          = summary.MessageType;
            SenderName    = summary.SenderName;
            Subject       = "";
        }

        public void PopulateMetadata(UserMsgSummary2 summary2)
        {
            SenderID      = summary2.SenderID;
            Context       = summary2.SenderContext;
            SentTime      = summary2.SentTime.dt;
            ID            = summary2.MessageID;
            Flags         = summary2.MessageFlags;
            TitleID       = summary2.SenderTitleID;
            ExpireMinutes = summary2.ExpireMinutes;
            Type          = summary2.MessageType;
            SenderName    = summary2.SenderName;
            Subject       = summary2.Subject;
        }

        public void CreateRecipients(int count)
        {
            Recipients = new RecipientResult[count];
            for(int i = 0; i < count; ++i)
            {
                Recipients[i] = new RecipientResult();
            }
        }
    }
}
