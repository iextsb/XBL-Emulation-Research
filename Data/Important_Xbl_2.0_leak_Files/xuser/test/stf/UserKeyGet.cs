using System;
using System.ServiceModel;
using XUserTests;

using xonline.common.service;
using xonline.xuser.soap;
using xonline.common.config;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XUserTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    class UserKeyGet : TestNode
    {
        public static UserKey UserKeyGetVerbose(ulong userPuid, XUserTestSoapClient client)
        {
            if (client==null)
            {
                client=new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling UserKeyGet: userPuid="+string.Format("0x{0:X}", userPuid));
            UserKey ret=client.UserKeyGet(userPuid, true);
            Global.RO.Debug("UserKeyGet returned: "+XUserTestUtil.UserKeyStringer(ret));
            return ret;
        }

        public static UserKey UserKeyGetVerbose(ulong userPuid)
        {
            return UserKeyGetVerbose(userPuid, null);
        }

        // -

        [TestCase, Description("Mainline case of getting a key for an existing user.  Auth using the internal claim.")]
        public void MainlineInternalClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            UserKey ret=UserKeyGetVerbose(user.Puid);
            XUserTestUtil.ValidateUserKeyAgainstUserEditor(ret, user);
        }

        [TestCase, Description("Mainline case of getting a key for an existing user.  Auth using the user claim.")]
        public void MainlineUserClaim()
        {
            UserEditor user=UserEditor.CreateNew();

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(user.Puid)});

            UserKey ret=UserKeyGetVerbose(user.Puid, client);
            XUserTestUtil.ValidateUserKeyAgainstUserEditor(ret, user);
        }

        [TestCase, Description("Attempt to reset a user that doesn't exist.")]
        public void UserDoesNotExist()
        {
            ulong unusedUserPuid=UserEditor.AllocatePuid();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                UserKeyGetVerbose(unusedUserPuid);
            },
                "Value does not fall within the expected range");
        }

        [TestCase, Description("No authorization header present.")]
        public void NoAuthHeader()
        {
            XUserTestSoapClient client=new XUserTestSoapClient();
            client.AllowAuthHeaderToBeAdded=false;

            UserEditor user=UserEditor.CreateNew();

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyGetVerbose(user.Puid, client);
            });
        }

        [TestCase, Description("XAuthdata contains no claims.")]
        public void NoClaims()
        {
            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[0]);

            UserEditor user=UserEditor.CreateNew();

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyGetVerbose(user.Puid, client);
            });
        }

        [TestCase, Description("XAuthdata contains the wrong user in the claim.")]
        public void WrongUserInClaim()
        {
            UserEditor userForCall=UserEditor.CreateNew();
            UserEditor userForClaim=UserEditor.CreateNew();

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(userForClaim.Puid)});

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyGetVerbose(userForCall.Puid, client);
            });
        }

        [TestCase, Description("Pass a machine puid instead of a user puid")]
        [CompoundCase("Xbox1", MachineType.Xbox1)]
        [CompoundCase("Xbox360", MachineType.Xbox360)]
        [CompoundCase("Xbox360Legacy", true)]
        [CompoundCase("PC", MachineType.PC)]
        public void PassMachinePuid(TestNode self)
        {
            MachineEditor mach=null;
            if (self.MyValues[0] is MachineType)
            {
                mach=MachineEditor.CreateNew((MachineType)self.MyValues[0]);
            }
            else if (self.MyValues[0] is bool)
            {
                mach=MachineEditor.CreateLegacyXbox360();
            }

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                UserKeyGetVerbose(mach.Id);
            },
                "Value does not fall within the expected range");
        }
    }
}
