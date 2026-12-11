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
    class MachineFriendlyNameSet: TestNode
    {
        public static void MachineFriendlyNameSetVerbose(ulong userPuid, ulong machinePuid, string friendlyName, XUserTestSoapClient client)
        {
            if (client==null)
            {
                client=new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling MachineFriendlyNameSet: userPuid="+string.Format("0x{0:X}", userPuid)+" machinePuid="+string.Format("0x{0:X}", machinePuid)+" friendlyName="+friendlyName);
            client.MachineFriendlyNameSet(userPuid, true, machinePuid, true, friendlyName);
            Global.RO.Debug("MachineFriendlyNameSet returned.");
        }

        public static void MachineFriendlyNameSetVerbose(ulong userPuid, ulong machinePuid, string friendlyName)
        {
            MachineFriendlyNameSetVerbose(userPuid, machinePuid, friendlyName, null);
        }

        // --

        [TestCase, Description("Valid mainline case.  Auth with internal claim.  Updating an existing history record with a regular name.")]
        public void MainlineInternalClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);

            string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
            MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName);

            ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
        }

        [TestCase, Description("Valid mainline case.  Auth with user claim.  Updating an existing history record with a regular name.")]
        public void MainlineUserClaim()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(user.Puid)});

            string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
            MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName, client);

            ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
        }

        [TestCase, Description("User does not have an existing history entry.  XUser should create one in that case.")]
        public void NoPreviousHistory()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
            MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName);

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(user.Puid, mach.Id);
            ValueCheck.Test("History entry was created", true, umh.Exists);
            ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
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

            string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
            MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName);

            ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
        }

        [TestCase, Description("Tests for various name lengths.")]
        [CompoundCase("Zero",        0,  true)]
        [CompoundCase("One",         1,  true)]
        [CompoundCase("MaxMinusOne", 63, true)]
        [CompoundCase("Max",         64, true)]
        [CompoundCase("MaxPlusOne",  65, false)]
        public void NameLength(TestNode self)
        {
            int nameLength=(int)self.MyValues[0];
            bool shouldWork=(bool)self.MyValues[1];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);

            string friendlyName=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(nameLength);

            if (shouldWork)
            {
                MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName);
                ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
            }
            else
            {
                string origName=umh.FriendlyName;
                XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName);
                },
                    "Invalid friendly name");

                ValueCheck.Test("Machine friendly name in DB", origName, umh.FriendlyName);
            }
        }

        [TestCase, Description("Pass null for friendly name.")]
        public void NameNull()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);

            MachineFriendlyNameSetVerbose(user.Puid, mach.Id, null);

            ValueCheck.Test("Machine friendly name in DB", (string)null, umh.FriendlyName);
        }

        [TestCase, Description("User does not exist.  Should fail.")]
        public void UserDoesNotExist()
        {
            ulong userPuid=UserEditor.AllocatePuid();
            MachineEditor mach=MachineEditor.CreateNew();

            string friendlyName=userPuid+" on "+mach.ConsoleId;
            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
            {
                MachineFriendlyNameSetVerbose(userPuid, mach.Id, friendlyName);
            },
                "Error setting friendly name for user");

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(userPuid, mach.Id);
            ValueCheck.Test("History entry was created", false, umh.Exists);
        }

        [TestCase, Description("Machine does not exist.  There is no foreign key constraint for machine, so it is allowed.")]
        public void MachineDoesNotExist()
        {
            UserEditor user=UserEditor.CreateNew();
            ulong machPuid=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);

            string friendlyName=user.Gamertag+" on "+machPuid;
            MachineFriendlyNameSetVerbose(user.Puid, machPuid, friendlyName);

            UserMachineHistoryEditor umh=UserMachineHistoryEditor.FromId(user.Puid, machPuid);
            ValueCheck.Test("History entry was created", true, umh.Exists);
            ValueCheck.Test("Machine friendly name in DB", friendlyName, umh.FriendlyName);
        }

        [TestCase, Description("No authorization header is provided.")]
        public void NoAuthHeader()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            string originalName=umh.FriendlyName;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.AllowAuthHeaderToBeAdded=false;

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
                MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName, client);
            });

            ValueCheck.Test("Machine friendly name in DB", originalName, umh.FriendlyName);
        }

        [TestCase, Description("No claims in the xauthdata.")]
        public void NoClaims()
        {
            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            string originalName=umh.FriendlyName;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[0]);

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                string friendlyName=user.Gamertag+" on "+mach.ConsoleId;
                MachineFriendlyNameSetVerbose(user.Puid, mach.Id, friendlyName, client);
            });

            ValueCheck.Test("Machine friendly name in DB", originalName, umh.FriendlyName);
        }

        [TestCase, Description("XAuthdata contains the wrong user in the claim.")]
        public void WrongUserInClaim()
        {
            UserEditor userForCall=UserEditor.CreateNew();
            UserEditor userForClaim=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            UserMachineHistoryEditor umhCall=UserMachineHistoryEditor.CreateOrUseExisting(userForCall.Puid, mach.Id);
            UserMachineHistoryEditor umhClaim=UserMachineHistoryEditor.CreateOrUseExisting(userForClaim.Puid, mach.Id);

            string origCallName=umhCall.FriendlyName;
            string origClaimName=umhClaim.FriendlyName;

            XUserTestSoapClient client=new XUserTestSoapClient();
            client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(userForClaim.Puid)});

            XUserTestUtil.ExecuteCallExpecting403(delegate
            {
                string friendlyName=userForCall.Gamertag+" on "+mach.ConsoleId;
                MachineFriendlyNameSetVerbose(userForCall.Puid, mach.Id, friendlyName, client);
            });

            ValueCheck.Test("Machine friendly name in DB for caller user puid", origCallName, umhCall.FriendlyName);
            ValueCheck.Test("Machine friendly name in DB for claim user puid", origClaimName, umhClaim.FriendlyName);
        }
    }
}
