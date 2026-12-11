using System;
using System.Collections.Generic;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    /// <summary> Test for calling the LookupMachinePuidByConsoleIdAndXuid. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachinePuidByConsoleIdAndXuid: TestNode
    {
        /// <summary> Creates a machine and links it with a user. </summary>
        public static MachineEditor CreateMachineAndUser(ref ulong machinePuid, ref ulong xuid, bool haveHistory, bool isDuplicated)
        {
            MachineEditor mach=CreateMachine(ref machinePuid);
            UserEditor user=CreateUser(ref xuid);

            if (isDuplicated && mach.Exists)
            {
                MachineEditor dupeMachine=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId)); //Just give it a dupe.

                if (haveHistory && user.Exists)
                {
                    UserMachineHistoryEditor ed=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, dupeMachine.Id);
                    ed.FirstSeen=DateTime.UtcNow.AddDays(-31); //A month ago.
                    ed.LastSeen=DateTime.UtcNow.AddDays(-30); //A month ago.
                }
            }

            if (haveHistory)
            {
                UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            }
            else
            {
                if (user.Exists)
                {
                    //Give him sumfin to sit there.
                    MachineEditor junkMachine=CreateMachine(ref machinePuid);
                    UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, junkMachine.Id);
                    if (isDuplicated && junkMachine.Exists)
                    {
                        XMachineTestUtil.CreateDuplicateXbox360Machine(junkMachine.ConsoleId); //Give it a dupe.
                    }
                }
            }

            machinePuid=mach.Id;
            xuid=user.Puid;

            return mach;
        }

        /// <summary> Just creates an xbox360 machine or loads it if the specified machinePuid is non-zero. </summary>
        public static MachineEditor CreateMachine(ref ulong machinePuid)
        {
            MachineEditor mach;

            if (machinePuid==0)
            {
                mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            }
            else
            {
                mach=MachineEditor.FromId(machinePuid);
            }

            return mach;
        }

        /// <summary> Creates a user or loads if if the puid is non-zero. </summary>
        public static UserEditor CreateUser(ref ulong puid)
        {
            UserEditor user;

            if (puid==0)
            {
                user=UserEditor.CreateNew();
            }
            else
            {
                user=UserEditor.FromPuid(puid);
            }

            return user;
        }

        /// <summary> Calls the LookupMachinePuidByConsoleIdAndXuid API and returns its result object.  It should be noted that despite the API returning an array, it should never be the case that the API returns more than one result.  It may return 0 results though. </summary>
        public static ConsoleIdInfo[] LookupMachinePuidByConsoleIdAndXuidVerbose(string consoleId, ulong userXuid)
        {
            Global.RO.Debug("Calling LookupMachinePuidByConsoleIdAndXuid: ConsoleId="+consoleId+" UserXuid="+string.Format("0x{0:X}", userXuid));
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidByConsoleIdAndXuid(consoleId, userXuid);

            Global.RO.Debug("LookupMachinePuidByConsoleIdAndXuid returned:");
            foreach (ConsoleIdInfo info in ret)
            {
                Global.RO.Debug("Id={0} Secondary=0x{1} Puid={2}",
                                    info.ConsoleId,
                                    String.Join("", Array.ConvertAll(info.SecondaryIdentifier, (u => u.ToString("X2")))),
                                    (Puid)info.MachinePuid);
            }
            return ret;
        }

        /// <summary> Compares a MachineEditor object containing expected values against an API result object. </summary>
        public static void ValidateMachinePuidsResults(ConsoleIdInfo []results, MachineEditor machine, bool expectReturn)
        {
            if (expectReturn)
            {
                ValueCheck.Test("The count obtained from the server was different from what was expected.", 1, results.Length);
                ValidateConsoleInfoObject(results[0], machine);
            }
            else
            {
                ValueCheck.Test("The count obtained from the server was different from what was expected.", 0, results.Length);
            }
        }

        /// <summary> Makes sure the machine puid matches, and that the secondary info matches as well. </summary>
        public static void ValidateConsoleInfoObject(ConsoleIdInfo info, MachineEditor machine)
        {
            byte []certHash=machine.CertHash;
            if (certHash==null)
            {
                certHash=new byte[20]; //Initialize array to all zeroes to match response for legacy machines that don't have a secondary id stored yet
            }

            ValueCheck.Test("Machine Puid mismatch between what we expected and what was returned.", machine.Id, info.MachinePuid);
            ValueCheck.Test("ConsoleId mismatch between what we expected and what was returned.", machine.ConsoleId, info.ConsoleId);
            ValueCheck.TestAll("SecondaryIdentifier did not match what was expected.", certHash, info.SecondaryIdentifier);
        }

        // --

        [TestCase, Description("Different ConsoleId counts to look up in a single request."), TestCasePriority(1)]
        [CompoundCase("UserNotExists_MachineNotExists_HistoryNotExists",       false, false, false, false)]
        [CompoundCase("UserNotExists_MachineNotExists_HistoryNotExists_Duped", false, false, false, true)]
        [CompoundCase("UserNotExists_MachineExists_HistoryNotExists",          false, true,  false, false)]
        [CompoundCase("UserNotExists_MachineExists_HistoryNotExists_Duped",    false, true,  false, true)]
        [CompoundCase("UserExists_MachineNotExists_HistoryNotExists",          true,  false, false, false)]
        [CompoundCase("UserExists_MachineNotExists_HistoryExists",             true,  false, true,  false)]
        [CompoundCase("UserExists_MachineNotExists_HistoryExists_Duped",       true,  false, true,  true)]
        [CompoundCase("UserExists_MachineNotExists_HistoryNotExists_Duped",    true,  false, false, true)]
        [CompoundCase("UserExists_MachineExists_HistoryNotExists",             true,  true,  false, false)]
        [CompoundCase("UserExists_MachineExists_HistoryNotExists_Duped",       true,  true,  false, true)]
        [CompoundCase("UserExists_MachineExists_HistoryExists",                true,  true,  true,  false)]
        [CompoundCase("UserExists_MachineExists_HistoryExists_Duped",          true,  true,  true,  true)]
        public void LookupMachineAndXuid(TestNode self)
        {
            bool userExists=(bool)self.MyValues[0];
            bool machineExists=(bool)self.MyValues[1];
            bool historyExists=(bool)self.MyValues[2];
            bool dupeExists=(bool)self.MyValues[3];
            bool expectReturn=(machineExists && !dupeExists) || (machineExists && dupeExists && userExists && historyExists);
            ulong xuid=0;
            ulong machinePuid=0;
            string consoleId="";

            if (!userExists)
            {
                xuid=UserEditor.AllocatePuid();
            }

            if (!machineExists)
            {
                machinePuid=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
            }

            MachineEditor machine=CreateMachineAndUser(ref machinePuid, ref xuid, historyExists, dupeExists);

            if (machine.Exists)
            {
                consoleId=machine.ConsoleId;
            }
            else
            {
                consoleId=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            }

            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(consoleId, xuid);

            ValidateMachinePuidsResults(res, machine, expectReturn);
        }

        [TestCase, Description("Invalid console ids"), TestCasePriority(2)]
        [CompoundCase("InvalidString", "!@!@#@!#"         , "Invalid ConsoleId:")]
        [CompoundCase("LongString",    "aaaaaaaaaaaaaaaaa", "Invalid ConsoleId:")]
        [CompoundCase("360Zero",       "XE.0"             , "Invalid ConsoleId:")]
        [CompoundCase("360Negative",   "XE.-01111111119"  , "Invalid Checksum for ConsoleId:")]
        [CompoundCase("360BadSum",     "XE.111111111112"  , "Invalid Checksum for ConsoleId:")]
        [CompoundCase("PCZero",        "PC.0"             , "Invalid ConsoleId:")]
        [CompoundCase("X1Zero",        "SN.0"             , "Invalid ConsoleId:")]
        [CompoundCase("Zero",          "0"                , "Invalid ConsoleId:")]
        [CompoundCase("Negative",      "-1"               , "Invalid ConsoleId:")]
        public void LookupInvalidConsoleId(TestNode self)
        {
            string inputString=(string)self.MyValues[0];
            string expectedFailure=(string)self.MyValues[1];
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidByConsoleIdAndXuidVerbose(inputString, 2);}, expectedFailure);
        }

        [TestCase, Description("Invalid console ids.  TODO: Investigate why these tests are separate.  Is there a service bug here?"), TestCasePriority(2)]
        [CompoundCase("PCNegative", "PC.-01111111119")]
        [CompoundCase("X1Negative", "SN.-01111111119")]
        public void LookupInvalidConsoleIdNonFailure(TestNode self)
        {
            string inputString=(string)self.MyValues[0];
            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(inputString, 2);
            ValueCheck.Test("Obtained a different count of results back:", 0, res.Length);
        }

        [TestCase, Description("Look up a banned machine id and make sure it shows up."), TestCasePriority(2)]
        public void LookupBannedMachineId()
        {
            ulong xuid=0;
            ulong machinePuid=0;
            MachineEditor machine=CreateMachineAndUser(ref machinePuid, ref xuid, true, false);

            BanConsoleIds.BanConsoleIdsVerbose(new string[]{machine.ConsoleId}, 0x80000001, DateTime.UtcNow);
            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(machine.ConsoleId, xuid);

            ValidateMachinePuidsResults(res, machine, true);
        }

        [TestCase, Description("Look up a null console id."), TestCasePriority(2)]
        public void NullConsoleId()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidByConsoleIdAndXuidVerbose(null, 2);}, "Null ConsoleId");
        }

        [TestCase, Description("Look up a legacy machine which has no secondary identifier."), TestCasePriority(2)]
        public void LegacyMachine()
        {
            MachineEditor mach=MachineEditor.CreateLegacyXbox360();
            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(mach.ConsoleId, 2);
            ValidateConsoleInfoObject(res[0], mach);
        }

        [TestCase, Description("Look up a pc machine id with a pc console id and xuid. This should be invalid."), TestCasePriority(2)]
        public void LookupPC()
        {
            //Voucher A is 1:1 voucher->Machine
            //Creating this stuff is overkill since it is blocked at the consoleId validation level, but whatevs it's cheap.
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            MachineEditor mach=MachineEditor.FromId(puid);

            ulong xuid=0;
            CreateMachineAndUser(ref puid, ref xuid, true, false);

            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(mach.ConsoleId, xuid);
            ValidateMachinePuidsResults(res, mach, true);
        }

        [TestCase, Description("Phone test case."), TestCasePriority(2)]
        public void LookupPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachineEditor mach=MachineEditor.FromId(puid);
            ConsoleIdInfo []res=LookupMachinePuidByConsoleIdAndXuidVerbose(mach.ConsoleId, 2);

            ValidateMachinePuidsResults(res, mach, true);
        }
    }
}
