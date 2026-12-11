using System;
using System.IO;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;

namespace MessagingTest
{
    /// <summary>
    /// Functional Tests for DeleteTitle
    /// </summary>
    /// Positive cases check for success hr.  QMSG_ENUM_TITLES used to verify changes.
    /// Negative Casescheck for failure hr that makes sense and is consistent.
    [TestGroup]
    public class FuncDeleteTitle : MessagingTestGroup
    {
        [TestCase]
        public void P_Mainline()
        {
            UserTitle[] titles;
            PNUser u = Globals.Fc.CreateXboxUser(true);

            titles = u.EnumerateTitles();
            ValidateContains(titles, u.Xbox.TitleId);

            u.DeleteTitle(u.Xbox.TitleId);
            titles = u.EnumerateTitles();

            ValueCheck.Test("EnumTitles.Length", 0, titles.Length);
        }

        [TestCase, Description( "Other Title" ), Ignore]
        public void P_OtherTitle()
        {
        }

        [TestCase, Description( "User Not Logged On" ), Ignore]
        public void P_User_NotAlive()
        {
        }

        [TestCase, Description( "User Doesn't Exist" ), Ignore]
        public void N_User_DoesNotExist()
        {
        }

        [TestCase, Description( "User PUID zero" ), Ignore]
        public void N_User_Zero()
        {
        }

        [TestCase, Description( "Title ID zero" ), Ignore]
        public void N_TitleId_Zero()
        {
        }

        [TestCase, Description( "Title ID invalid, not in user's list" ), Ignore]
        public void N_TitleId_Invalid()
        {
        }
    }
}
