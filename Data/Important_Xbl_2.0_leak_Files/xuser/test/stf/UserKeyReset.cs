using System;
using XUserTests;
using System.ServiceModel;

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
    class UserKeyReset: TestNode
    {
        public static UserKey UserKeyResetVerbose(ulong userPuid, XUserTestSoapClient client)
        {
            if (client==null)
            {
                client=new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling UserKeyReset: userPuid="+string.Format("0x{0:X}", userPuid));
            UserKey ret=client.UserKeyReset(userPuid, true);
            Global.RO.Debug("UserKeyReset returned: "+XUserTestUtil.UserKeyStringer(ret));
            return ret;
        }

        public static UserKey UserKeyResetVerbose(ulong userPuid)
        {
            return UserKeyResetVerbose(userPuid, null);
        }

        // --

        [TestCase, Description("Mainline case of resetting an existing user.  Auth using the internal claim.")]
        public void MainlineInternalClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            UserKey origKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            System.DateTime origResetDate=user.ResetDate;
            Global.RO.Debug("Original key: "+XUserTestUtil.UserKeyStringer(origKey));

            System.Threading.Thread.Sleep(10); //put some delay between creation and reset so that we can correctly validate that the reset date is changing
            UserKey ret=UserKeyResetVerbose(user.Puid);
            XUserTestUtil.ValidateUserKeyAgainstUserEditor(ret, user);

            UserKey newKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            XUserTestUtil.ValidateKeysAreDifferent(origKey, newKey);
            ValueCheck.TestGreaterThan("User ResetDate", origResetDate, user.ResetDate);
        }

        [TestCase, Description("Mainline case of resetting an existing user.  Auth using the user claim.")]
        public void MainlineUserClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            UserKey origKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            System.DateTime origResetDate=user.ResetDate;
            Global.RO.Debug("Original key: "+XUserTestUtil.UserKeyStringer(origKey));

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(user.Puid)});

            System.Threading.Thread.Sleep(10); //put some delay between creation and reset so that we can correctly validate that the reset date is changing
            UserKey ret=UserKeyResetVerbose(user.Puid, client);
            XUserTestUtil.ValidateUserKeyAgainstUserEditor(ret, user);

            UserKey newKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            XUserTestUtil.ValidateKeysAreDifferent(origKey, newKey);
            ValueCheck.TestGreaterThan("User ResetDate", origResetDate, user.ResetDate);
        }

        [TestCase, Description("Attempt to reset a user that doesn't exist.")]
        public void UserDoesNotExist()
        {
            ulong unusedUserPuid=UserEditor.AllocatePuid();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                UserKeyResetVerbose(unusedUserPuid);
            },
                "Value does not fall within the expected range");
        }

        [TestCase, Description("No authorization header present.")]
        public void NoAuthHeader()
        {
            XUserTestSoapClient client=new XUserTestSoapClient();
            client.AllowAuthHeaderToBeAdded=false;

            UserEditor user=UserEditor.CreateNew();
            UserKey origKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyResetVerbose(user.Puid, client);
            });

            UserKey newKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            XUserTestUtil.ValidateKeysAreSame(origKey, newKey);
        }

        [TestCase, Description("XAuthdata contains no claims.")]
        public void NoClaims()
        {
            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[0]);

            UserEditor user=UserEditor.CreateNew();
            UserKey origKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyResetVerbose(user.Puid, client);
            });

            UserKey newKey=XUserTestUtil.PopulateUserKeyFromUserEditor(user);
            XUserTestUtil.ValidateKeysAreSame(origKey, newKey);
        }

        [TestCase, Description("XAuthdata contains the wrong user in the claim.")]
        public void WrongUserInClaim()
        {
            UserEditor userForCall=UserEditor.CreateNew();
            UserEditor userForClaim=UserEditor.CreateNew();
            UserKey origKeyCall=XUserTestUtil.PopulateUserKeyFromUserEditor(userForCall);
            UserKey origKeyClaim=XUserTestUtil.PopulateUserKeyFromUserEditor(userForClaim);

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(userForClaim.Puid)});

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                UserKeyResetVerbose(userForCall.Puid, client);
            });

            UserKey newKeyCall=XUserTestUtil.PopulateUserKeyFromUserEditor(userForCall);
            XUserTestUtil.ValidateKeysAreSame(origKeyCall, newKeyCall);
            UserKey newKeyClaim=XUserTestUtil.PopulateUserKeyFromUserEditor(userForClaim);
            XUserTestUtil.ValidateKeysAreSame(origKeyClaim, newKeyClaim);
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

            byte []origKey=mach.GetEncryptedKey();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                UserKeyResetVerbose(mach.Id);
            },
                "Value does not fall within the expected range");

            byte []newKey=mach.GetEncryptedKey();
            ValueCheck.TestAll("Machine Key was not changed", origKey, newKey);
        }
    }
}
