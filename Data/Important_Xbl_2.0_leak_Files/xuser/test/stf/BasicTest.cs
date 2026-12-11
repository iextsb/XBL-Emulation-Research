using System;

using xonline.common.service;
using xonline.common.config;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

using System.ServiceModel;
using xonline.xuser.soap;

namespace XUserTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1), Description("General tests, not for any specific API.")]
    public class BasicTest: TestNode
    {
        [TestCase, Ignore("Here only as a helper to install the master key manually if for some reason the client is missing that standard prerequisite.  Not a real test.")]
        public void ManualInstallMasterKey()
        {
            if (!ServerTestFramework.LiveService.XSTS.XstsUtil.IsMasterKeyInstalled())
            {
                ServerTestFramework.LiveService.XSTS.XstsUtil.InstallMasterKey();
            }
        }

        [TestCase, Description("Test URL Long injection")]
        public void LongUrl()
        {
            String inputMessage = "xuser/xuser.svc=" + RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(1200, 1200);

            Puid userPuid = XUserTestUtil.CreateUser(null, "XUserTester2");
            xonline.xuser.soap.XUserTestSoapClient client = XUserTestUtil.GetUserClient(inputMessage);
            XUserTestUtil.ExecuteCallExpecting400(delegate{client.UserKeyGet(userPuid, true);});
        }

    }
}
