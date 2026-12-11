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
    class MachineTrustLevelSet: TestNode
    {
        public static void MachineTrustLevelSetVerbose(ulong userPuid, ulong machinePuid, MachineTrustLevel trustLevel, XUserTestSoapClient client)
        {
            if (client==null)
            {
                client=new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling MachineTrustLevelSet: userPuid="+string.Format("0x{0:X}", userPuid)+" machinePuid="+string.Format("0x{0:X}", machinePuid)+" trustLevel="+trustLevel);
            client.MachineTrustLevelSet(userPuid, true, machinePuid, true, trustLevel, true);
            Global.RO.Debug("MachineTrustLevelSet returned.");
        }

        public static void MachineTrustLevelSetVerbose(ulong userPuid, ulong machinePuid, MachineTrustLevel trustLevel)
        {
            MachineTrustLevelSetVerbose(userPuid, machinePuid, trustLevel, null);
        }

        // --

        [TestCase, Description("Valid mainline case.  Auth with internal claim.  Updating an existing history record.  Demoting trust can be done with the internal claim.")]
        public void MainlineInternalClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            umh.TrustLevel=1;

            MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Untrusted);

            ValueCheck.Test("Machine trust level in DB", 0, umh.TrustLevel);
        }

        [TestCase, Description("Valid mainline case.  Auth with user claim.  Updating an existing history record.  Demoting trust can be done with only a user claim (does not require a machine claim)")]
        public void MainlineUserClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            umh.TrustLevel=1;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(user.Puid)});

            MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Untrusted, client);

            ValueCheck.Test("Machine trust level in DB", 0, umh.TrustLevel);
        }

        [TestCase, Description("User does not have an existing history entry.  XUser should create one in that case.")]
        public void NoPreviousHistory()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted);

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(user.Puid, mach.Id);
            ValueCheck.Test("History entry was created", true, umh.Exists);
            ValueCheck.Test("Machine trust level in DB", 1, umh.TrustLevel);
            ValueCheck.TestDifferent("HashBucket for new history entry", 0, umh.HashBucket);
        }

        [TestCase, Description("Create history for different machine platforms.")]
        [CompoundCase("{0}", MachineType.Xbox360)]
        [CompoundCase("{0}", MachineType.PC)]
        [CompoundCase("{0}", MachineType.Phone)]
        public void Platforms(TestNode self)
        {
            MachineType mtype=(MachineType)self.MyValues[0];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew(mtype);
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);

            MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted);

            ValueCheck.Test("Machine trust level in DB", 1, umh.TrustLevel);
        }

        [TestCase, Description("Attempt to set various trust levels.")]
        [CompoundCase("{0}", MachineTrustLevel.Trusted)]
        [CompoundCase("{0}", MachineTrustLevel.Untrusted)]
        public void ValidTrustLevels(TestNode self)
        {
            MachineTrustLevel level=(MachineTrustLevel)self.MyValues[0];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            umh.TrustLevel=999; //just need something different than the tests will ever set, so we can validate that it changed

            MachineTrustLevelSetVerbose(user.Puid, mach.Id, level);

            int levelAsInt=XUserTestUtil.TranslateSoapEnumTrustLevel(level);
            ValueCheck.Test("Machine trust level in DB", levelAsInt, umh.TrustLevel);
        }

        [TestCase, Description("Attempt to set various invalid trust levels.")]
        [CompoundCase("{0}", MachineTrustLevel.Unknown)] //Valid enum, but you may not set your machine to unknown.  Unknown was a temporary transitional state.
        public void InvalidTrustLevels(TestNode self)
        {
            MachineTrustLevel level=(MachineTrustLevel)self.MyValues[0];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            umh.TrustLevel=999; //just need something different than the tests will ever set, so we can validate that it changed

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                MachineTrustLevelSetVerbose(user.Puid, mach.Id, level);
            },
                "Invalid trust level");

            ValueCheck.Test("Machine trust level in DB", 999, umh.TrustLevel);
        }

        [TestCase, Description("Promoting a machine to trusted requires either an internal claim or a user+machine claim.")]
        [CompoundCase("InternalClaim",    false, false, false, true)]
        [CompoundCase("UserClaim",        true,  true,  false, false)]
        [CompoundCase("MachineClaim",     true,  false, true,  false)]
        [CompoundCase("UserMachineClaim", true,  true,  true,  true)]
        public void TrustPromotion(TestNode self)
        {
            bool replaceClaims=(bool)self.MyValues[0]; //default is internal claim unless we replace it
            bool includeUserClaim=(bool)self.MyValues[1];
            bool includeMachineClaim=(bool)self.MyValues[2];
            bool shouldWork=(bool)self.MyValues[3];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            umh.TrustLevel=0;

            XUserTestSoapClient client=new XUserTestSoapClient();
            if (replaceClaims)
            {
                System.Collections.Generic.List<Microsoft.IdentityModel.Claims.Claim> claimsList=new System.Collections.Generic.List<Microsoft.IdentityModel.Claims.Claim>();

                if (includeUserClaim)
                {
                    claimsList.Add(AuthTestHelper.MakeUserPuidClaim(user.Puid));
                }

                if (includeMachineClaim)
                {
                    claimsList.Add(AuthTestHelper.MakeMachinePuidClaim(mach.Id));
                }

                client.ReplaceXAuthdataClaims(claimsList.ToArray());
            }

            if (shouldWork)
            {
                MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted, client);
                ValueCheck.Test("Machine trust level in DB", 1, umh.TrustLevel);
            }
            else
            {
                try
                {
                    MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted, client);
                    throw new UnexpectedTestResultException("Request unexpectedly succeeded.");
                }
                catch (System.Net.WebException e)
                {
                    Global.RO.Debug("Got expected exception: "+e.Message);
                }
                catch (System.Web.Services.Protocols.SoapException e)
                {
                    Global.RO.Debug("Got expected exception: "+e.Message);
                }

                ValueCheck.Test("Machine trust level in DB", 0, umh.TrustLevel);
            }
        }

        [TestCase, Description("User does not exist.  Should fail.")]
        public void UserDoesNotExist()
        {
            ulong userPuid=UserEditor.AllocatePuid();
            MachineEditor mach=MachineEditor.CreateNew();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                MachineTrustLevelSetVerbose(userPuid, mach.Id, MachineTrustLevel.Trusted);
            },
                "Error setting trust level for user");

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(userPuid, mach.Id);
            ValueCheck.Test("History entry was created", false, umh.Exists);
        }

        [TestCase, Description("Machine does not exist.  There is no foreign key constraint for machine, so it is allowed.")]
        public void MachineDoesNotExist()
        {
            UserEditor user=UserEditor.CreateNew();
            ulong machPuid=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);

            MachineTrustLevelSetVerbose(user.Puid, machPuid, MachineTrustLevel.Trusted);

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(user.Puid, machPuid);
            ValueCheck.Test("History entry was created", true, umh.Exists);
            ValueCheck.Test("Machine trust level in DB", 1, umh.TrustLevel);
        }

        [TestCase, Description("No authorization header is provided.")]
        public void NoAuthHeader()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            int originalTrust=umh.TrustLevel;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.AllowAuthHeaderToBeAdded=false;

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted, client);
            });

            ValueCheck.Test("Machine trust level in DB", originalTrust, umh.TrustLevel);
        }

        [TestCase, Description("No claims in the xauthdata.")]
        public void NoClaims()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            int originalTrust=umh.TrustLevel;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[0]);

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                MachineTrustLevelSetVerbose(user.Puid, mach.Id, MachineTrustLevel.Trusted, client);
            });

            ValueCheck.Test("Machine trust level in DB", originalTrust, umh.TrustLevel);
        }

        [TestCase, Description("XAuthdata contains the wrong user in the claim.")]
        public void WrongUserInClaim()
        {
            UserEditor userForCall=UserEditor.CreateNew();
            UserEditor userForClaim=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            UserMachineHistoryEditor umhCall=UserMachineHistoryEditor.CreateOrUseExisting(userForCall.Puid, mach.Id);
            UserMachineHistoryEditor umhClaim=UserMachineHistoryEditor.CreateOrUseExisting(userForClaim.Puid, mach.Id);

            int originalTrustCall=umhCall.TrustLevel;
            int originalTrustClaim=umhClaim.TrustLevel;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(userForClaim.Puid)});

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                MachineTrustLevelSetVerbose(userForCall.Puid, mach.Id, MachineTrustLevel.Trusted, client);
            });

            ValueCheck.Test("Machine trust level in DB for call user", originalTrustCall, umhCall.TrustLevel);
            ValueCheck.Test("Machine trust level in DB for claim user", originalTrustClaim, umhClaim.TrustLevel);
        }
    }
}