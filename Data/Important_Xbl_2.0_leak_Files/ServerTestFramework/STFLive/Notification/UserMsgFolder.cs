// UserMsgFolder.cs
//
//    User message container
//

using System;
using System.Collections;
using System.Threading;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    /// <summary>
    /// Collection of a particular user's messages
    /// </summary>
    public class UserMsgFolder
    {
        public static Report Report;

        static UserMsgFolder()
        {
            Report = new Report("UserMsgFolder");
            Report.DisableFilter(Report.DEBUG);

            // Debugging can be enabled at runtime with a call to UserMsgFolder.Report.EnableFilter(Report.DEBUG)
        }

        //------------------------------------------------------------------------------
        // Public property accessors
        //------------------------------------------------------------------------------

        public PNUser Owner
        {
            get {
                return _Owner;
            }
        }

        public ushort InboxCount {
            get {
                return (ushort)(_Inbox.Count);
            }
        }
        // Alias for inbox count
        public ushort Count {
            get {
                return (ushort)_Inbox.Count;
            }
        }

        public ushort OutboxCount {
            get {
                return (ushort)(_Outbox.Count);
            }
        }

        public UserMessage [] Inbox {
            get {
                return (UserMessage[])_Inbox.ToArray(typeof(UserMessage));
            }
        }

        public UserMessage [] Outbox {
            get {
                return (UserMessage[])_Outbox.ToArray(typeof(UserMessage));
            }
        }

        public UserMessage FirstMessage {
            get {
                if(0 == _Inbox.Count)
                {
                    throw new StfException("No messages in the inbox");
                }
                return (UserMessage)_Inbox[0];
            }
        }


        //------------------------------------------------------------------------------
        // Internal properties
        //------------------------------------------------------------------------------
        private PNUser      _Owner;
        private ArrayList   _Inbox = new ArrayList();
        private ArrayList   _Outbox = new ArrayList();


        //------------------------------------------------------------------------------
        // Public API
        //------------------------------------------------------------------------------

        /// <summary>
        /// Construct an empty folder for a user, by PUID.
        /// </summary>
        /// <param name="ownerId">PUID of owning user</param>
        public UserMsgFolder( ulong ownerId )
        {
            _Owner = PNUser.Find( ownerId );
            if( _Owner == null )
            {
                Report.Debug("Generated new owner object for puid: {0:x}", ownerId);
                _Owner = new PNUser( "MsgFolderDummy", ownerId ); // Name doesn't matter here
                _Owner.Xbox = new PNXbox( 0, 0, 0 );  // Also doesn't matter, just needs to be something
            }
        }


        /// <summary>
        /// Construct an empty folder for a user
        /// </summary>
        /// <param name="owner">Owner user</param>
        public UserMsgFolder( PNUser owner )
        {
            _Owner = owner;
        }

        /// <summary>
        /// Deletes all messages from the server
        /// </summary>
        public void DeleteInbox()
        {
            DeleteInbox(false);
        }

        // Alias for DeleteInbox()
        public void DeleteAllMessages()
        {
            DeleteInbox();
        }
        // Alias for DeleteInbox()
        public void DeleteAllMessages(bool block)
        {
            DeleteInbox(block);
        }

        /// <summary>
        /// Deletes all messages from the server
        /// </summary>
        public void DeleteInbox(bool block)
        {
            try
            {
                foreach(UserMessage msg in _Inbox)
                {
                    msg.Delete(_Owner, block);
                }
            }
            finally
            {
                _Inbox.Clear();
            }
        }

        /// <summary>
        /// Clear all of the sent messages stored
        /// </summary>
        public void ClearOutbox()
        {
            _Outbox.Clear();
        }

        /// <summary>
        /// Manually add a message to the collection.
        /// </summary>
        public void AddSentMessage(UserMessage msg)
        {
            _Outbox.Add(msg);
        }

        /// <summary>
        /// Indexer to sent message table
        /// </summary>
        public UserMessage this[ uint msgId ]
        {
            get {
                UserMessage msg = FindMessage(msgId);
                if(null == msg)
                {
                    throw new IndexOutOfRangeException( "MsgId: "+msgId+", is not in folder" );
                }

                return msg;
            }
        }


        /// <summary>
        /// Enumerate messages from server
        /// </summary>
        /// <returns>Number of messages present </returns>
        public ushort Load()
        {
            _Inbox.Clear();

            QMsgEnumMsgs enumMsg = new QMsgEnumMsgs( _Owner );

            PNMsg replyMsg;
            enumMsg.TransactFD(out replyMsg);

            QEnumMsgsReplyMsgData replyData = (QEnumMsgsReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException( replyData.HR, "Enum Messages HR = 0x"+Hexer.tohex( replyData.HR ));

            foreach( UserMsgSummary summary in replyData.Messages )
            {
                CacheSummary(summary);
            }

            return InboxCount;
        }

        /// <summary>
        /// Enumerate messages from server using new enum2 message type
        /// </summary>
        /// <returns>Number of messages present </returns>
        public ushort Load2()
        {
            _Inbox.Clear();

            QMsgEnumMsgs2 enumMsg = new QMsgEnumMsgs2( _Owner );

            PNMsg replyMsg;
            enumMsg.TransactFD(out replyMsg);

            QEnumMsgs2ReplyMsgData replyData = (QEnumMsgs2ReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException( replyData.HR, "Enum Messages HR = 0x"+Hexer.tohex( replyData.HR ));

            foreach( UserMsgSummary2 summary in replyData.Messages )
            {
                CacheSummary(summary);
            }

            return InboxCount;
        }

        /// <summary>
        /// Enumerate messages from server using new enum2 message type if the user is
        /// a xenon user or enumerate using old API for xbox 1 user.
        /// </summary>
        /// <returns>Number of messages present </returns>
        public ushort LoadEx()
        {
            if(_Owner.Xbox.IsXenonTitle)
            {
                return Load2();
            }
            else
            {
                return Load();
            }
        }


        /// <summary>
        /// Finds messages in folder that match given criteria
        /// </summary>
        /// <param name="type">Messsage type</param>
        /// <param name="senderId">User ID of sender</param>
        /// <returns>Array of messages that match</returns>
        public UserMessage[] FindBySender( byte type, ulong senderId )
        {
            ArrayList msgList = new ArrayList();
            foreach(UserMessage msg in _Inbox)
            {
                if( (msg.SenderID == senderId) && ((0 == type) || (msg.Type == type)) )
                {
                    msgList.Add( msg );
                }
            }

            return (UserMessage[])msgList.ToArray(typeof(UserMessage));
        }


        /// <summary>
        /// Finds messages in folder that match given criteria
        /// </summary>
        /// <param name="type">Messsage type</param>
        /// <param name="context">Message type specific context (ie. comp ID)</param>
        /// <returns>Array of messages that match</returns>
        public UserMessage[] FindByContext( byte type, ulong context )
        {
            ArrayList msgList = new ArrayList();
            foreach(UserMessage msg in _Inbox)
            {
                if( (msg.Type    == type) && (msg.Context == context) )
                {
                    msgList.Add( msg );
                }
            }

            return (UserMessage[])msgList.ToArray(typeof(UserMessage));
        }


        /// <summary>
        /// Finds messages in folder that match given criteria
        /// </summary>
        /// <param name="type">Messsage type</param>
        /// <param name="senderId">User ID of sender</param>
        /// <param name="context">Message type specific context (ie. comp ID)</param>
        /// <returns>Array of messages that match</returns>
        public UserMessage[] Find( byte type, ulong senderId, ulong context )
        {
            ArrayList msgList = new ArrayList();
            foreach(UserMessage msg in _Inbox)
            {
                if( (msg.SenderID == senderId) && (msg.Type == type) && (msg.Context  == context) )
                {
                    msgList.Add( msg );
                }
            }

            return (UserMessage[])msgList.ToArray(typeof(UserMessage));
        }


        /// <summary>
        /// Waits for a message that matches given criteria
        /// </summary>
        /// <param name="type">Message type</param>
        /// <param name="senderId">User ID of sender</param>
        /// <param name="waitSec">Seconds to wait</param>
        /// <returns>The first message found that matches</returns>
        public UserMessage WaitForMsgBySender( byte type, ulong senderId, ushort waitSec )
        {
            DateTime abortTime = DateTime.Now.AddSeconds( waitSec );

            while( true )
            {
                Load();
                UserMessage[] msgs = FindBySender( type, senderId );
                if( msgs.Length != 0 )
                {
                    return msgs[0];
                }

                if( DateTime.Now > abortTime )
                    throw new TimeOutException( waitSec, "Timed out waiting for Message" );

                Thread.Sleep( (int)((float)(waitSec / 10) * 1000.0) );
            }
        }


        /// <summary>
        /// Waits for a message that matches given criteria
        /// </summary>
        /// <param name="type">Message type</param>
        /// <param name="context">Message type specific context (ie. comp ID)</param>
        /// <param name="waitSec">Seconds to wait</param>
        /// <returns>The first message found that matches</returns>
        public UserMessage WaitForMsgByContext( byte type, ulong context, ushort waitSec )
        {
            DateTime abortTime = DateTime.Now.AddSeconds( waitSec );

            while( true )
            {
                Load();
                UserMessage[] msgs = FindByContext( type, context );
                if( msgs.Length != 0 )
                {
                    return msgs[0];
                }

                if( DateTime.Now > abortTime )
                    throw new TimeOutException( waitSec, "Timed out waiting for Message" );

                Thread.Sleep( (int)((float)(waitSec / 10) * 1000.0) );
            }
        }


        /// <summary>
        /// Waits for a message that matches given criteria
        /// </summary>
        /// <param name="type">Message type</param>
        /// <param name="senderId">User ID of sender</param>
        /// <param name="context">Message type specific context (ie. comp ID)</param>
        /// <param name="waitSec">Seconds to wait</param>
        /// <returns>The first message found that matches</returns>
        public UserMessage WaitForMsg( byte type, ulong senderId, ulong context, ushort waitSec )
        {
            DateTime abortTime = DateTime.Now.AddSeconds( waitSec );

            while( true )
            {
                Load();
                UserMessage[] msgs = Find( type, senderId, context );
                if( msgs.Length != 0 )
                {
                    return msgs[0];
                }

                if( DateTime.Now > abortTime )
                    throw new TimeOutException( waitSec, "Timed out waiting for Message" );

                Thread.Sleep( (int)((float)(waitSec / 10) * 1000.0) );
            }
        }

        /// <summary>
        /// Look for a message matching the ID with parameters matching the input
        /// template.
        ///
        /// This method does not do any waiting so it is best to pair with something like
        /// WaitForNewMessage() on the PNUser to get the message ID.
        /// </summary>
        public void ValidateContainsMessage(uint msgId, UserMessage template)
        {
            bool bMsgFound = false;

            if(_Owner.Xbox.IsXenonTitle)
            {
                Load();
            }
            else
            {
                Load2();
            }


            foreach(UserMessage msg in _Inbox)
            {
                if(msg.ID == msgId)
                {
                    bMsgFound = true;

                    // compare against template
                    ValueCheck.Test("UserMessage.Type", template.Type, msg.Type);
                    ValueCheck.Test("UserMessage.Context", template.Context, msg.Context);
                    ValueCheck.Test("UserMessage.TitleID", template.TitleID, msg.TitleID);
                    ValueCheck.Test("UserMessage.SenderName", template.SenderName, msg.SenderName);
                    ValueCheck.Test("UserMessage.Flags", template.Flags, msg.Flags);

                    // conditional template checks
                    if(template.SentTime > DateTime.Now.AddHours(-1000))
                    {
                        ValueCheck.Test("UserMessage.SentTime", template.SentTime, msg.SentTime, new TimeSpan(0, 1, 0));
                    }
                    if(template.ExpireMinutes > 0)
                    {
                        ValueCheck.Test("UserMessage.ExpireMinutes", template.ExpireMinutes, msg.ExpireMinutes);
                    }
                }
            }

            if(!bMsgFound)
            {
                throw new UnexpectedTestResultException("A message with ID: " + msgId + " was not found in the user message folder");
            }
        }

        public bool ContainsMessage(uint msgId)
        {
            bool found = false;
            foreach(UserMessage msg in _Inbox)
            {
                if(msg.ID == msgId)
                {
                    found = true;
                    break;
                }
            }

            return found;
        }

        //------------------------------------------------------------------------------
        // Internal API
        //------------------------------------------------------------------------------
        UserMessage FindMessage(uint msgId)
        {
            foreach(UserMessage msg in _Inbox)
            {
                if(msg.ID == msgId)
                {
                    return msg;
                }
            }
            return null;
        }

        void CacheSummary(UserMsgSummary summary) {
            UserMessage msg = FindMessage(summary.MessageID);
            if(null == msg)
            {
                Report.Debug( "CacheSummary[{0:x}] (NEW) MsgId: {1:x}, SenderId: {2:x}, Expire(Min): {3}",
                    _Owner.UserId, summary.MessageID, summary.SenderID, summary.ExpireMinutes);
                msg = new UserMessage(summary);
            }
            else
            {
                Report.Debug( "CacheSummary[{0:x}] (UPDATE) MsgId: {1:x}, SenderId: {2:x}, Expire(Min): {3}",
                    _Owner.UserId, summary.MessageID, summary.SenderID, summary.ExpireMinutes);
                msg.PopulateMetadata(summary);
            }
            _Inbox.Add(msg);
        }

        void CacheSummary(UserMsgSummary2 summary)
        {
            UserMessage msg = FindMessage(summary.MessageID);
            if(null == msg)
            {
                Report.Debug( "CacheSummary2[{0:x}] (NEW) MsgId: {1:x}, SenderId: {2:x}, Expire(Min): {3}",
                    _Owner.UserId, summary.MessageID, summary.SenderID, summary.ExpireMinutes);
                msg = new UserMessage(summary);
            }
            else
            {
                Report.Debug( "CacheSummary2[{0:x}] (UPDATE) MsgId: {1:x}, SenderId: {2:x}, Expire(Min): {3}",
                    _Owner.UserId, summary.MessageID, summary.SenderID, summary.ExpireMinutes);
                msg.PopulateMetadata(summary);
            }
            _Inbox.Add(msg);
        }
    }
}
