using System;
using System.IO;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Storage;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using Microsoft.Webstore.WstClient;
using xonline.common.config;
using xonline.common.sql.webstore;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for EnumTitles
    /// </summary>
    /// Positive cases check for success hr, and verify count and contents of title info blocks.
    /// Negative Casescheck for failure hr that makes sense and is consistent
    [TestGroup]
    public class FuncEnumTitles : MessagingTestGroup
    {
        [TestCase, Description( "Alive with no Alt titles" )]
        public void P_Alive_NoAlt()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();
            UserTitle[] titles = u.EnumerateTitles();
            ValidateContains(titles, u.Xbox.TitleId);
        }

        [TestCase, Description( "Alive in multiple titles" )]
        public void P_Alive_MultipleTitles()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();
            uint firstTitle = u.Xbox.TitleId;
            uint nextTitle = firstTitle + 1;
            MsgTestUtils.Fc.LogoffUser(u);
            u.Xbox.ChangeTitle(nextTitle, 0, 0);
            MsgTestUtils.Fc.LogonUser(u);
            UserTitle []titles = u.EnumerateTitles();

            ValidateContains(titles, firstTitle);
            ValidateContains(titles, nextTitle);
        }


        [TestCase, Description( "Alt title ID does not appear in played games list" )]
        public void P_Alive_OneAltNotPlayed()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();

            // Set one alternate title ID in each slot
            for (uint i = 0; i < 4; ++i)
            {
                GlobalFakeSG.FakeSG.SetAltTitles(
                    u.Xbox.XboxId,
                    new uint[] {
                        i == 0 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 1 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 2 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 3 ? u.Xbox.TitleId + i + 1 : 0
                    });

                UserTitle[] titles = u.EnumerateTitles();

                // We should only ever have our base title ID because we haven't
                // actually played the alternate title IDs
                ValueCheck.Test("Titles Count", (int)1, titles.Length);
                ValidateContains(titles, u.Xbox.TitleId);
            }
        }

        [TestCase, Description("Play an alt title ID, verify it appears in the list")]
        public void P_Alive_OneAltPlayed()
        {
            // Set one alternate title ID in each slot
            for (uint i = 0; i < 4; ++i)
            {
                PNUser u = MsgTestUtils.CreateCleanUser();
                uint origTitleId = u.Xbox.TitleId;

                GlobalFakeSG.FakeSG.SetAltTitles(
                    u.Xbox.XboxId,
                    new uint[] {
                        i == 0 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 1 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 2 ? u.Xbox.TitleId + i + 1 : 0,
                        i == 3 ? u.Xbox.TitleId + i + 1 : 0
                    });

                MsgTestUtils.Fc.LogoffUser(u);
                u.Xbox.ChangeTitle(origTitleId + i + 1);
                MsgTestUtils.Fc.LogonUser(u);

                // Both the primary and the single alternate should be in the list
                UserTitle[] titles = u.EnumerateTitles();
                ValueCheck.Test("Titles Count", (int)2, titles.Length);
                ValidateContains(titles, origTitleId);
                ValidateContains(titles, origTitleId + i + 1);
            }
        }

        [TestCase, Description("Play primary title ID with 4 alt title IDs, only the primary should appear")]
        public void P_Alive_FourAltNotPlayed()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();

            // Set four alternate title IDs
            GlobalFakeSG.FakeSG.SetAltTitles(
                u.Xbox.XboxId,
                new uint[] {
                    u.Xbox.TitleId + 1,
                    u.Xbox.TitleId + 2,
                    u.Xbox.TitleId + 3,
                    u.Xbox.TitleId + 4
                });

            // We should only have the primary title ID
            UserTitle[] titles = u.EnumerateTitles();
            ValueCheck.Test("Titles Count", (int)1, titles.Length);
            ValidateContains(titles, u.Xbox.TitleId);
        }

        [TestCase, Description("Play all four alternate title IDs, verify they all appear in the list")]
        public void P_Alive_FourAltPlayed()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();
            uint origTitleId = u.Xbox.TitleId;

            // Set four alternate title IDs
            GlobalFakeSG.FakeSG.SetAltTitles(
                u.Xbox.XboxId,
                new uint[] {
                    u.Xbox.TitleId + 1,
                    u.Xbox.TitleId + 2,
                    u.Xbox.TitleId + 3,
                    u.Xbox.TitleId + 4
                });

            // Play each title ID
            for (uint i = 1; i < 5; ++i)
            {
                MsgTestUtils.Fc.LogoffUser(u);
                u.Xbox.ChangeTitle(origTitleId + i);
                MsgTestUtils.Fc.LogonUser(u);
            }

            // All five (primary + 4 alts) title IDs should appear in the list
            UserTitle[] titles = u.EnumerateTitles();
            ValueCheck.Test("Titles Count", (int)5, titles.Length);

            for (uint i = 0; i < 5; ++i)
                ValidateContains(titles, origTitleId + i);
        }

        [TestCase, Description("Alive cache doesn't change last logon time.")]
        public void P_Alive_LastLogonUnchanged()
        {
            PNUser u = MsgTestUtils.CreateCleanUser();
            UserTitle[] titles = u.EnumerateTitles();
            ValidateContains(titles, u.Xbox.TitleId);
            MsgTestUtils.Fc.LogoffUser(u);
            MsgTestUtils.Fc.LogonUser(u);
            ValueCheck.Test("EnumTitles.Length", 1, titles.Length);
            ValidateContains(titles, u.Xbox.TitleId);
        }

        [TestCase, Description("Enumerate a user with lots of titles played")]
        public void P_MaxNumTitles()
        {
            const uint c_NumTitlesToTest = XonPresNoti.MAX_RETURNED_USER_TITLES + 5;
            PNUser u = MsgTestUtils.CreateCleanUser();

            Global.RO.Info("Creating {0} total titles", c_NumTitlesToTest);

            // Insert all the titles by using the sproc directly
            for (uint i = 1; i < c_NumTitlesToTest; ++i)
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.SetHashVal(u.UserId);

                    ws.StoredProc = "dbo.p_xmsg_user_title_update";
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                    ws.AddParameter("@bi_user_puid", u.UserId);
                    ws.AddParameter("@i_title_id", u.Xbox.TitleId + i);
                    ws.AddParameter("@i_user_region", 1); // TODO
                    ws.AddParameter("@dt_system_msg_read", DateTime.UtcNow);
                    ws.AddParameter("@dt_now", DateTime.UtcNow);
                    ws.AddParameter("@si_hash_bucket", ws.Partition);
                    ws.AddParameter("@f_partner_opt_in", (short)0);
                    ws.AddParameter("@f_ms_opt_in", (short)0);
                    ws.AddParameter(ParamType.OUTPUT, "@f_system_msgs_found", 0);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@RETVAL");
                    if (HResult.Failed(hr))
                        Global.RO.Warn("{0} failed with HR = {1}, i = {2}", ws.GetCallSignature(), hr, i);
                }
            }

            UserTitle[] titles = u.EnumerateTitles();
            ValueCheck.Test("Title Count", XonPresNoti.MAX_RETURNED_USER_TITLES, titles.Length);

            for (uint i = 0; i < XonPresNoti.MAX_RETURNED_USER_TITLES; ++i)
                ValidateContains(titles, u.Xbox.TitleId + i);
        }

        [TestCase, Description("User Doesn't Exist")]
        public void N_User_DoesNotExist()
        {
            PNUser u = MsgTestUtils.Fc.CreateUser(true);

            u.UserId += 0x1000000;
            QMsgEnumTitles qMsgEnumTitles = new QMsgEnumTitles(u);
            PNMsg reply;
            qMsgEnumTitles.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QEnumTitlesReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumTitlesReplyMsgData msgData = (QEnumTitlesReplyMsgData)reply.Data;
            ValueCheck.TestHR("Reply HR", HResult.E_NO_SUCH_USER, msgData.HR);
        }

        [TestCase, Description( "User Not Logged On" )]
        public void N_User_NotAlive()
        {
            PNUser u = MsgTestUtils.Fc.CreateUser(false);

            QMsgEnumTitles qMsgEnumTitles = new QMsgEnumTitles(u);
            PNMsg reply;
            qMsgEnumTitles.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QEnumTitlesReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumTitlesReplyMsgData msgData = (QEnumTitlesReplyMsgData)reply.Data;
            ValueCheck.TestHR("Reply HR", HResult.E_NO_SUCH_USER, msgData.HR);
        }

        [TestCase, Description( "User PUID zero" )]
        public void N_User_Zero()
        {
            PNUser u = MsgTestUtils.Fc.CreateUser(false);
            u.UserId = 0;

            QMsgEnumTitles qMsgEnumTitles = new QMsgEnumTitles(u);
            PNMsg reply;
            qMsgEnumTitles.TransactFD( out reply);

            ValueCheck.Test("Reply Data Type", typeof(QEnumTitlesReplyMsgData).Name, reply.Data.GetType().Name);

            QEnumTitlesReplyMsgData msgData = (QEnumTitlesReplyMsgData)reply.Data;
            ValueCheck.TestHR("Reply HR", HResult.E_INVALIDARG, msgData.HR);
        }
    }
}
