using System;
using System.IO;
using System.Text;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for EnumMessages
    /// </summary>
    ///
    /// Positive cases check for success hr.  Because this message is used to validate the
    ///   exhaustive set of Send cases this list is short.  Summary contents will be checked
    ///   against expected.
    /// Negative Casescheck for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncEnumMsgs_PositiveCases : MessagingTestGroup
    {
        static Report ro = new Report("FuncEnumMsgs_PositiveCases");

        [TestCase]
        public void P_Mainline()
        {
            PNUser sender = Globals.Fc.CreateXboxUser(true);
            PNUser user   = Globals.Fc.CreateXboxUser(true);

            UserMessage msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 10 );
            msg.Send( sender, user );

            WaitAndValidateMessage(user, msg);
        }


        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "No messages, they Expired" )]
        public void NoMessages_Expired()
        {
            PNUser sender = Globals.Fc.CreateXboxUser(true);
            PNUser user   = Globals.Fc.CreateXboxUser(true);

            UserMessage msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, 0, 0, 1 );

            msg.Send( sender, user );
            WaitAndValidateMessage(user, msg);

            ro.Debug( "Waiting for message to expire" );
            Thread.Sleep( new TimeSpan( 0, 2, 0 ) ); // 2 Minutes
            UserMsgFolder inbox = new UserMsgFolder(user);
            inbox.LoadEx();
            ValueCheck.Test( "Message Count", (ushort)0, inbox.Count );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Required messaged won't get implicitly deleted when list gets full" )]
        public void RequiredMessages_NotPushedOut()
        {
            // Create Users
            PNUser[] senders = new PNUser[10];
            for(int iUser = 0; iUser < senders.Length; iUser++)
            {
                senders[iUser] = Globals.Fc.CreateXboxUser(true);
            }
            PNUser reqsender = Globals.Fc.CreateXboxUser(true);
            PNUser user      = Globals.Fc.CreateXboxUser(true);

            // Deliver required message to user
            UserMessage reqMsg = UserMessage.Create( reqsender, XonPresNoti.MSG_TYPE_LIVE_MESSAGE, 0, XonPresNoti.MSG_FLAG_REQUIRED, 0 );
            reqMsg.Send( reqsender, user );
            UserMsgFolder inbox = new UserMsgFolder( user );
            UserMessage inMsg = inbox.WaitForMsg( XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0, 30 );
            ulong reqMsgId = inMsg.ID;

            // now send a couple hundred non required messages
            int j = 0;
            foreach (PNUser sender in senders)
            {
                for (int i = 1; i <= 20; ++i)
                {
                    UserMessage msg = UserMessage.Create(sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)(i+j), 0, 0);
                    msg.Send(sender, user);
                    inbox.WaitForMsgByContext(XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)(i + j), 30);
                }
                j += 20;
            }

            // Make sure required message is still there
            inbox.LoadEx();
            UserMessage[] msgs = inbox.Find( XonPresNoti.MSG_TYPE_LIVE_MESSAGE, reqsender.UserId, 0 );
            ValueCheck.Test( "Req Message Count", 1, msgs.Length );
            ValueCheck.Test( "Req Message ID", reqMsgId, msgs[0].ID );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Checck deletion of oldest messsages" )]
        public void P_OldestPushedOut_MultiSender()
        {
            // Create Users
            PNUser sender = Globals.Fc.CreateXboxUser(true);
            PNUser user   = Globals.Fc.CreateXboxUser(true);

            // Deliver required message to user
            UserMsgFolder inbox = new UserMsgFolder( user );

            UserMessage msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)1, 0, 0 );
            uint firstMsgID = msg.Send( sender, user );
            inbox.WaitForMsgByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)1, 30 );

            // now send a couple hundred non required messages
            for( int i = 2; i <= 100; ++i )
            {
                sender = Globals.Fc.CreateXboxUser(true);
                msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)i, 0, 0 );
                msg.Send( sender, user );
                inbox.WaitForMsgByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)i, 30 );
            }

            msg = UserMessage.Create( sender, XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)101, 0, 0 );
            uint oneHundredFirstMsgID = msg.Send( sender, user );
            inbox.WaitForMsgByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)101, 30 );

            // Make sure 101st is still there
            inbox.LoadEx();
            ValueCheck.Test( "Message Count", (ushort)100, inbox.Count );

            UserMessage[] msgs = inbox.FindByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)1 );
            ValueCheck.Test( "Messages with context = 1", 0, msgs.Length );

            msgs = inbox.FindByContext( XonPresNoti.MSG_TYPE_TITLE_CUSTOM, (ulong)101 );
            ValueCheck.Test( "Messages with context = 101", 1, msgs.Length );
            ValueCheck.Test( "ID of contest 101 Message", oneHundredFirstMsgID, msgs[0].ID );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Flagged Non Exportable" ), Ignore]
        public void P_Flagged_NonExportable()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "DataCenter Port (no SPI Data)" ), Ignore]
        public void P_NoSpiData_DCPort()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User Not Logged On" ), Ignore]
        public void P_User_NotAlive()
        {
        }
    }

    [TestGroup]
    public class FuncEnumMsgs_NegativeCases : MessagingTestGroup
    {
        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User Doesn't Exist" ), Ignore]
        public void N_User_DoesNotExist()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "User PUID zero" ), Ignore]
        public void N_User_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Flagged Non Exportable, Datacenter Port" ), Ignore]
        public void N_Flagged_NonExportable_DCPort()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "No messages" ), Ignore]
        public void N_NoMessages()
        {
        }
    }
}
