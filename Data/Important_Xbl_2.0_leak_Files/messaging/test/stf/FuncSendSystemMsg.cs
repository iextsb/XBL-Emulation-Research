using System;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;

using xonline.common.protocol;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for SendSystemMessage
    /// </summary>
    /// Positive cases check for success hr, and that the message ID has system message bit set.
    ///   Also message contents are verified with QMSG_SYSTEM_MESSAGE_DETAILS and
    ///   QMSG_ENUM_SYSTEM_MESSAGES. Delivery, or not, to expected recipients once they Alive is
    ///   validated by QMSG_ENUM_MESSAGES with contents checked using QMSG_MESSAGE_DETAILS if needed.
    /// Negative Cases check for failure hr that makes sense and is consistent.
    [TestGroup]
    [TestTag("Unreviewed")]
    public class FuncSendSystemMsg : TestNode
    {
        public static uint DefaultSystemTitleID = 10;

        void ClearSystemMessages(uint titleId)
        {
            // Clean out system messages for this title everywhere
            SystemMsgFolder.DeleteAll(titleId, SystemMessage.RevokeAlso.Yes );
        }

        uint SendSystemMessage(string description, Message.Priority pri, uint titleId, uint region, ushort delayMinutes, ushort expireMinutes, uint flags)
        {
            // Build and send message
            SystemMessage msg =
                SystemMessage.CreateLiveMsg(
                pri,
                "MessagingTest",
                titleId,
                region,
                description,
                1, // string Id
                delayMinutes,
                expireMinutes );
            msg.Flags |= flags;
            uint msgId = msg.Send();

            // Fetch copy and validate message
            SystemMessage msgFetched = new SystemMessage( titleId, msgId );
            msg.CheckSystemMessage( msgFetched );

            return msgId;
        }

        static void CheckAliveHR(uint hr, uint msgFlags)
        {
            if (0 != (XonPresNoti.MSG_FLAG_REQUIRED & msgFlags))
            {
                ValueCheck.TestHR("AliveHR after required system message", HResult.XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT, hr);
            }
            else if (0 != (XonPresNoti.MSG_FLAG_RECOMMENDED & msgFlags))
            {
                ValueCheck.TestHR("AliveHR after recommended system message", HResult.XONLINE_S_LOGON_USER_HAS_MESSAGE, hr);
            }
            else
            {
                ValueCheck.TestHR("AliveHR after normal system message", HResult.XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED, hr);
            }
        }

        void CheckForMessage(uint titleId, uint region, uint msgFlags)
        {
            CheckForMessage(
                titleId,
                region,
                msgFlags,
                true,
                (uint)(MsgTestUtils.IsWelcomeMessageEnabled ? 2 : 1)
                );
        }

        void CheckForMessage(uint titleId, uint region, uint msgFlags, bool deleteMsg, uint expectCount)
        {
            CheckForMessage(titleId, region, msgFlags, deleteMsg, expectCount, false);
        }

        void CheckForMessage(uint titleId, uint region, uint msgFlags, bool deleteMsg, uint expectCount, bool subscribetoMarketing)
        {
            uint hr = 0;

            // Xenon
            PNUser xeu = MsgTestUtils.Fc.CreateUser(false, titleId, XboxVersion.FEB_2005_ALPHA_XEDK, true);
            if (subscribetoMarketing)
            {
                xeu.SubscribeToMSMarketing();
                xeu.SubscribeToPartnerMarketing();
            }
            xeu.Xbox.ChangeTitle(titleId, PNXbox.DefTitleVersion, region);

            try
            {
                hr = MsgTestUtils.Fc.LogonUser(xeu);
            }
            catch(HResultException ex)
            {
                hr = ex.HR;
            }
            CheckAliveHR(hr, msgFlags);

            UserMsgFolder xeumf = new UserMsgFolder(xeu);
            uint msgCount = xeumf.Load();
            ValueCheck.Test("Xenon UserMsgFolder.Count", expectCount, msgCount);
            if(deleteMsg)
            {
                xeumf.DeleteAllMessages();
            }
        }

        [TestCase, Description("Send a system message with the marketing flag")]
        public void P_Send_Marketing()
        {
            ClearSystemMessages(DefaultSystemTitleID);
            SendSystemMessage("Marketing", Message.Priority.Normal, DefaultSystemTitleID, 0, 0, 10, XonPresNoti.MSG_FLAG_MARKETING);
            CheckForMessage(
                DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                XonPresNoti.MSG_FLAG_MARKETING,
                true,
                (uint)(MsgTestUtils.IsWelcomeMessageEnabled ? 2 : 1),
                true
                );
        }

        [TestCase, Ignore("System messages do not support MS Marketing (0x400), only Marketing (0x200)"), Description("Send a system message with the MS Marketing flag")]
        public void P_Send_MsMarketing()
        {
            ClearSystemMessages(DefaultSystemTitleID);
            SendSystemMessage("Marketing", Message.Priority.Normal, DefaultSystemTitleID, 0, 0, 10, XonPresNoti.MSG_FLAG_MS_MARKETING);
            CheckForMessage(DefaultSystemTitleID, PNXbox.DefTitleRegion, XonPresNoti.MSG_FLAG_MS_MARKETING);
        }

        [TestCase, Description("Send a system message with more than 32 characters in the subject")]
        public void P_Send_Over32CharSubject()
        {
            ClearSystemMessages(DefaultSystemTitleID);
            SendSystemMessage("0123456789abcdef0123456789abcdefZ", Message.Priority.Normal, DefaultSystemTitleID, 0, 0, 10, 0);
            CheckForMessage(DefaultSystemTitleID, PNXbox.DefTitleRegion, 0);
        }

        [TestCase, Description("Send multiple required system messages")]
        public void P_Send_MultipleRequiredMessages()
        {
            ClearSystemMessages(DefaultSystemTitleID);
            SendSystemMessage("Test1", Message.Priority.Required, DefaultSystemTitleID, 0, 0, 10, 0);
            CheckForMessage(
                DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                XonPresNoti.MSG_FLAG_REQUIRED,
                false,
                (uint)(MsgTestUtils.IsWelcomeMessageEnabled ? 2 : 1)
                );
            SendSystemMessage("Test2", Message.Priority.Required, DefaultSystemTitleID, 0, 0, 10, 0);
            CheckForMessage(
                DefaultSystemTitleID,
                PNXbox.DefTitleRegion,
                XonPresNoti.MSG_FLAG_REQUIRED,
                true,
                (uint)(MsgTestUtils.IsWelcomeMessageEnabled ? 3 : 2)
                );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a normal priority system message" )]
        public void Normal()
        {
            MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Normal, MsgTestUtils.DefaultSystemTitleID, 0, 0, 10 );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a recomended priority system message" )]
        public void Recomended()
        {
            MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Recomended, MsgTestUtils.DefaultSystemTitleID, 0, 0, 10 );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a required priority system message" )]
        public void Required()
        {
            MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Required, MsgTestUtils.DefaultSystemTitleID, 0, 0, 10 );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a simple required priority system message to an alt title" )]
        public void Required_AltTitle()
        {
            SystemMessage msg =
                MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Required, PNXbox.DefTitleRegion, MsgTestUtils.DefaultSystemTitleID, 0, 10 );

            PNXbox xbox = new PNXbox(true);
            uint[] altTitle = { MsgTestUtils.DefaultSystemTitleID };
            ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.SetAltTitles( xbox.XboxId, altTitle );

            PNUser user = MsgTestUtils.Fc.CreateXenonUser(false);
            MsgTestUtils.Fc.LogonUser(user, xbox);

            // but login should have moved it to the user's queue
            UserMsgFolder folder = new UserMsgFolder( user );
            folder.Load();

            // Make sure its the message expected.
            UserMessage msgRecvd = folder[ msg.ID ];
            msg.Check( msgRecvd );
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a simple required priority system message to a specific region" )]
        public void Required_Regional()
        {

            PNXbox xbox = new PNXbox(MsgTestUtils.DefaultSystemTitleID, ClientVersions.LatestXenonClientVersion, true);
            PNUser user = MsgTestUtils.Fc.CreateXenonUser(false);

            try
            {
                SystemMessage msg =
                    MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Required,
                            xbox.TitleRegion, xbox.TitleId, 0, 10 );
                try
                {
                    MsgTestUtils.Fc.LogonUser(user, xbox);
                }
                catch(HResultException ex)
                {
                    ValueCheck.Test("Expected HR", HResult.XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT, ex.HR);
                }

                // Get the message out
                UserMsgFolder folder = new UserMsgFolder(user);
                folder.Load();

                // Make sure its the message expected.
                UserMessage msgRecvd = folder[ msg.ID ];
                msg.Check( msgRecvd );
                msgRecvd.Delete(user);

                // Make sure we can connect now.
                user.Alive();
            }
            catch(Exception ex)
            {
                throw ex;
            }
            finally
            {
                SystemMsgFolder.DeleteAll( MsgTestUtils.DefaultSystemTitleID, SystemMessage.RevokeAlso.Yes );
            }
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Description( "Send a simple required priority system message to activate in the future" )]
        public void Future_Activation()
        {
            MsgTestUtils.InitValidLiveMsg( this.Name, Message.Priority.Required, 0, MsgTestUtils.DefaultSystemTitleID, 2, 10 );

            // Log in user for this title
            PNUser user = MsgTestUtils.CreateCleanUser();
            MsgTestUtils.Fc.LogoffUser(user);
            MsgTestUtils.Fc.LogonUser(user, MsgTestUtils.DefaultSystemTitleID);

            // Set up a user message folder for the new user that should be empty
            UserMsgFolder userFolder = new UserMsgFolder( user.UserId );
            userFolder.Load();
            ValueCheck.Test( "UserMsgFolder.Count", (ushort)0, userFolder.Count );
            MsgTestUtils.Fc.LogoffUser(user);

            // Wait 2 minutes
            Thread.Sleep( 120000 );

            uint hr = 0;
            try
            {
                hr = MsgTestUtils.Fc.LogonUser(user);
            }
            catch(HResultException ex)
            {
                hr = ex.HR;
            }

            CheckAliveHR(hr, XonPresNoti.MSG_FLAG_REQUIRED);

            //// Log in user again and check validate delivery of new message
            //MsgTestUtils.Fc.LogonUser(user, MsgTestUtils.DefaultSystemTitleID);
            userFolder.Load();
            ValueCheck.Test("UserMsgFolder.Count", (ushort)1, userFolder.Count);
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "DataCenter Port (no SPI Data)" )]
        public void NoSpiData_DCPort()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "No X-Delay" )]
        public void NoXDelay()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Title ID zero Verify changed to Dash for users." )]
        public void TitleId_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Title ID Dash " )]
        public void TitleId_Dash()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Specific Title ID" )]
        public void Specific_TitleId()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Specific Alt Title ID" )]
        public void Specific_AltTitleId()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Context Random" )]
        public void Context_Random()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Region zero" )]
        public void Region_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Specific region" )]
        public void Specific_Region()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Voice, with all associated properties present.  Check for notification flag" )]
        public void Flagged_Voice()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Text, with all associated properties present.  Check for notification flag" )]
        public void Flagged_Text()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Non Exportable" )]
        public void Flagged_NonExportable()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged All title reserved.  Check for notification flag" )]
        public void Flagged_AllTitleReserved()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Marketing " )]
        public void Flagged_Marketing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Opt out users" )]
        public void Opt_Out()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Expiration zero, All Types" )]
        public void Expiration_Zero()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Expiration In range, All Types" )]
        public void Expiration_InRange()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Expiration Max, All Types" )]
        public void Expiration_Max()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Null Property    " )]
        public void Property_Null()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Byte Property" )]
        public void Property_Btye()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Word Property" )]
        public void Property_Word()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Dword Property" )]
        public void Property_Dword()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Qword Property" )]
        public void Property_Qword()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "String Property" )]
        public void Property_String()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Filetime Property" )]
        public void Property_Filetime()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Binary Property" )]
        public void Property_Binary()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Attachment Property" )]
        public void Property_Attachment()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Bool Property" )]
        public void Property_Bool()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "String ID Property" )]
        public void Property_StringID()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "All Properties" )]
        public void Properties_All()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Max Details Size" )]
        public void Details_MaxSize()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Live Type" )]
        public void Type_Live()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Lower bound Sender name" )]
        public void SenderName_Min()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Upper bound Sender name" )]
        public void SenderName_Max()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Upper bound description" )]
        public void Desc_Max()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "PresNotii FD port" )]
        public void FDPort_PresNoti()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Messaging FD port" )]
        public void FDPort_Messaging()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Notification" )]
        public void Url_Notification()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Presence" )]
        public void Url_Presence()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong URL, Messaging" )]
        public void Url_Messaging()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Wrong UA version" )]
        public void UserAgent_WrongVersion()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Already Expired" )]
        public void Expired_Already()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged both Required and Recommended" )]
        public void Flagged_BothRequiredAndRecomended()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Voice, with Data property missing" )]
        public void Flagged_Voice_DataMissing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Voice, with Codec property missing" )]
        public void Flagged_Voice_CodecMissing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Voice, with Duration property missing" )]
        public void Flagged_Voice_DurationMissing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Text, with Text property missing" )]
        public void Flagged_Text_TextMissing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Has Text, with Language property missing" )]
        public void Flagged_Voice_LanguageMissing()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged Read" )]
        public void Flagged_Read()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Flagged with other random invalid." )]
        public void Flagged_RandomInvalid()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Expiration to high, All Types" )]
        public void Expiration_TooHigh()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Details Too large" )]
        public void Details_TooLarge()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Too Many Properties" )]
        public void Properties_TooMany()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Duplicate Property Tags" )]
        public void Properties_DuplicateTags()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Duplicate Property Index (but different type)" )]
        public void Properties_DuplicateIndex()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Type Friend Request" )]
        public void Type_FriendRequest()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Type Game Invite" )]
        public void Type_GameInvite()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Type Live Message, no properties" )]
        public void LiveMessage_NoProperties()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Sender Name blank" )]
        public void SenderName_Null()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Sender Name too long" )]
        public void SenderName_TooLong()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Description too long" )]
        public void Desc_TooLong()
        {
        }

        ////////////////////////////////////////////////////////////////////////////////////
        [TestCase, Ignore, Description( "Description not null terminated" )]
        public void Desc_NoNullTerm()
        {
        }
    }
}
