// SystemMsgFolder.cs
//
//    System message container
//

using System;
using System.Collections;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    ////////////////////////////////////////////////////////////////////////////////////
    /// <summary>
    /// Collection of a particular title's system messages
    /// </summary>
    public class SystemMsgFolder
    {
        // Title ID set by constrctor and can't change
        private uint titleId;
        public  uint TitleId {get{ return titleId; }}

        // Table of messages
        private Hashtable messages = new Hashtable();
        public ushort Count {get{ return (ushort)(messages.Count); }}
        public SystemMessage this[uint msgId] { get { return (SystemMessage)messages[msgId]; } }

        public SystemMessage[] Messages
        {
            get
            {
                SystemMessage[] msgList = new SystemMessage[messages.Count];
                messages.Values.CopyTo(msgList, 0);
                return msgList;
            }
        }

        //////////////////////////////////////
        /// <summary>
        /// Cretae empty folder for given title ID
        /// </summary>
        /// <param name="titleId">Title ID messages are for</param>
        public SystemMsgFolder( uint titleId )
        {
            this.titleId = titleId;
        }

        //////////////////////////////////////
        /// <summary>
        /// Enumerate messages from server
        /// </summary>
        /// <returns>Number of messages retrieved</returns>
        public ushort Load(bool useDatacenterPort)
        {
            messages.Clear();

            QMsgEnumSystemMsgs enumMsg = new QMsgEnumSystemMsgs( titleId );

            if (useDatacenterPort)
                enumMsg.PortOnFD = PNRequestMsg.FDPort.Messaging_DC;

            PNMsg replyMsg;
            enumMsg.TransactFD( out replyMsg );

            if (replyMsg.Data.GetType() != typeof(QEnumSystemMsgsReplyMsgData))
                throw new UnexpectedTestResultException(
                    String.Format(
                        "Mismatched reply data type; expected {0}, got {1}",
                        typeof(QEnumSystemMsgsReplyMsgData).Name,
                        replyMsg.Data.GetType().Name
                        )
                        );

            QEnumSystemMsgsReplyMsgData replyData = (QEnumSystemMsgsReplyMsgData)(replyMsg.Data);

            if( replyData.HR != HResult.S_OK )
                throw new HResultException( replyData.HR, "Enum System Messages HR = 0x"+Hexer.tohex( replyData.HR ));

            foreach( SystemMsgSummary summary in replyData.Summaries )
            {
                if( messages[ summary.MessageID ] == null )
                {
                    messages[ summary.MessageID ] = new SystemMessage( summary );

                    Console.WriteLine( "SystemMsgFolder: Loading MsgId: {0}", summary.MessageID );
                }
                else
                {
                    throw new UnexpectedTestResultException( "SystemMsgFolder: Duplicate MsgId: "+summary.MessageID );
                }
            }

            return Count;
        }

        public ushort Load()
        {
            return Load(false);
        }

        //////////////////////////////////////
        /// <summary>
        /// Delete all loaded messages from server
        /// </summary>
        /// <param name="revoke">Option to also delete message already delivered to users</param>
        public void DeleteAll( SystemMessage.RevokeAlso revoke )
        {
            DateTime timeoutTime = DateTime.Now.AddSeconds(15);

            do
            {
                foreach (uint msgId in messages.Keys)
                {
                    try
                    {
                        ((SystemMessage)messages[msgId]).Delete(revoke);
                    }
                    catch (Exception ex)
                    {
                        // Deleting each message is best effort
                        Global.RO.Warn("Exception deleting system message {0}: {1}", msgId, ex.Message);
                    }
                }
            } while (Load() > 0 && DateTime.Now < timeoutTime);

            messages.Clear();

            if (Count > 0)
                throw new UnexpectedTestResultException("System message folder still has " + Count + " messages after deletion timeout");
        }

        //////////////////////////////////////
        /// <summary>
        /// Delete all messages for specified title from server
        /// </summary>
        /// <param name="titleId">Title messages are for</param>
        /// <param name="revoke">Option to also delete message already delivered to users</param>
        public static void DeleteAll( uint titleId, SystemMessage.RevokeAlso revoke )
        {
            SystemMsgFolder folder = new SystemMsgFolder( titleId );
            folder.Load();
            folder.DeleteAll( revoke );
        }
    }
}
