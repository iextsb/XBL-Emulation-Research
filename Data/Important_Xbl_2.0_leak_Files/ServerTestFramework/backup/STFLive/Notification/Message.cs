// Message.cs
//
//  Friendly wrapper for an invidual message
//

using System;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    public abstract class Message
    {
        public const uint MANY_RECIPIENTS = 0xffffffff;

        // Priority type, used to set appropiate flag
        public enum Priority { Normal, Required, Recomended }

        // Message data common to derived message types (sytem and user)
        public byte                 Type;
        public ulong                Context;
        public uint                 TitleID;
        public DateTime             SentTime;
        public ushort               ExpireMinutes;  // An offset in minutes from the sent time
        public string               SenderName;
        public uint                 Flags;
        public uint                 ID;             // ID may be MANY_RECIPIENTS when a message is sent to multiple recipients (see Recipients)
        public RecipientResult[]    Recipients;     // Set on Send()

        // Must be created to send or retrieved separately on recieve
        public MsgDetails Details;

        //////////////////////////////////////
        /// <summary>
        /// Checks current summary contents
        /// </summary>
        /// <param name="msg"></param>
        public void Check( Message msg )
        {
            ValueCheck.Test( "Type",          Type,          msg.Type );
            ValueCheck.Test( "Context",       Context,       msg.Context );
            ValueCheck.Test( "Title ID",      TitleID,       msg.TitleID );
            ValueCheck.Test( "ExpireMinutes", ExpireMinutes, msg.ExpireMinutes );
            ValueCheck.Test( "Flags",         Flags,         msg.Flags );
            ValueCheck.Test( "SenderName",    SenderName,    msg.SenderName );
            ValueCheck.Test( "ID",            ID,            msg.ID );
            ValueCheck.Test( "SentTime",      SentTime,      msg.SentTime, new TimeSpan(0, 1, 0));
        }

        /// <summary>
        /// Displays metadata about the message as a comma separated list of values
        /// </summary>
        /// <returns>Message metadata string</returns>
        public override string ToString()
        {
            return String.Format(
                "Type = {0}, Context = {1}, TitleID = 0x{2:X08}, ExpireMinutes = {3}, Flags = 0x{4:X08}, SenderName = \"{5}\", ID = {6}, SentTime = {7}",
                Type,
                Context,
                TitleID,
                ExpireMinutes,
                Flags,
                SenderName,
                ID,
                SentTime
                );
        }
    }
}
