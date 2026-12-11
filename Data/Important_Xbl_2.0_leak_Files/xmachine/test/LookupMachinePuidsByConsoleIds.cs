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
    /// <summary> Tests for calling the LookupMachinePuidsByConsoleIds API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachinePuidsByConsoleIds: TestNode
    {
        /// <summary> This returns a dictionary keyed by machine puid containing a count of machinesToCreate new machines. </summary>
        public static Dictionary<ulong, MachineEditor> CreateMachines(int machinesToCreate, out string []consoleIds)
        {
            consoleIds=new string[machinesToCreate];

            if (machinesToCreate<0)
            {
                throw new Exception("Can't create negative machines! What in the world are you doing.");
            }

            Dictionary<ulong, MachineEditor> machineIds=new Dictionary<ulong, MachineEditor>();

            for (int k=0; k<machinesToCreate; ++k)
            {
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                consoleIds[k]=mach.ConsoleId;
                machineIds.Add(mach.Id, mach);
            }
            return machineIds;
        }

        /// <summary> Calls the LookupMachinePuids API and returns its result object. </summary>
        public static ConsoleIdInfo[] LookupMachinePuidsByConsoleIdsVerbose(string []consoleIdList)
        {
            Global.RO.Debug("Calling LookupMachinePuidsByConsoleIds: ConsoleIdList={"+StringUtils.MakeCommaSeparatedList(consoleIdList)+"}");
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidsByConsoleIds(consoleIdList);

            Global.RO.Debug("LookupMachinePuidsByConsoleIds returned:");
            foreach (ConsoleIdInfo info in ret)
            {
                Global.RO.Debug("Id={0} Secondary=0x{1} Puid={2}",
                                    info.ConsoleId,
                                    String.Join("", Array.ConvertAll(info.SecondaryIdentifier, (u => u.ToString("X2")))),
                                    (Puid)info.MachinePuid);
            }
            return ret;
        }

        /// <summary> Compares a machineeditor object containing expected (test generated) values against an API result object. </summary>
        public static void ValidateMachinePuidsResults(ConsoleIdInfo[] results, Dictionary<ulong, MachineEditor> machines)
        {
            ValueCheck.Test("The count obtained from the server was different from what was expected.", machines.Keys.Count, results.Length);
            foreach (ConsoleIdInfo info in results)
            {
                ValueCheck.ContainsKey("We obtained an unexpected machine puid in the result:", machines, info.MachinePuid);
                ValidateConsoleInfoObject(info, machines[info.MachinePuid]);
            }
        }

        /// <summary> Makes sure the machine puid matches, and that the secondary info matches as well. </summary>
        public static void ValidateConsoleInfoObject(ConsoleIdInfo info, MachineEditor machine)
        {
            byte []certHash=machine.CertHash;
            if (certHash==null)
            {
                certHash=new byte[20]; //Initialize array to all zeroes to match the value used for legacy machines
            }

            ValueCheck.Test("Machine Puid mismatch between what we expected and what was returned.", machine.Id, info.MachinePuid);
            ValueCheck.Test("ConsoleId mismatch between what we expected and what was returned.", machine.ConsoleId, info.ConsoleId);
            ValueCheck.TestAll("SecondaryIdentifier did not match what was expected.", certHash, info.SecondaryIdentifier);
        }

        // --

        [TestCase, Description("Different ConsoleId counts to look up in a single request."), TestCasePriority(1)]
        [CompoundCase("0", 0)]
        [CompoundCase("1", 1)]
        [CompoundCase("5", 5)]
        [CompoundCase("25", 25)]
        [CompoundCase("100", 100)]
        public void LookupMachineIds(TestNode self)
        {
            int machineCount=Convert.ToInt32(self.MyValues[0]);
            string []consoleIds;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(machineCount, out consoleIds);

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(consoleIds);

            ValidateMachinePuidsResults(res, machines);
        }

        [TestCase, Description("Ask for an existing and a non-existing console id."), TestCasePriority(1)]
        public void LookupMachineIdsMixedExisting(TestNode self)
        {
            string []consoleIds;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(1, out consoleIds);

            string fakeCid0=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string fakeCid1=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{fakeCid0, consoleIds[0], fakeCid1});

            ValidateMachinePuidsResults(res, machines);
        }

        [TestCase, Description("Duplicate console ids!"), TestCasePriority(1)]
        [CompoundCase("0", 0)]
        [CompoundCase("1", 1)]
        [CompoundCase("5", 5)]
        [CompoundCase("15", 15)] //More makes XMacs shake its fist at me for spamming.
        public void LookupDuplicates(TestNode self)
        {
            int dupeCount=Convert.ToInt32(self.MyValues[0]);
            string []consoleIds;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(1, out consoleIds);

            for (int k=0; k<dupeCount; ++k)
            {
                 MachineEditor dupeN=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(consoleIds[0]));
                 machines.Add(dupeN.Id, dupeN);
            }

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(consoleIds);

            ValidateMachinePuidsResults(res, machines);
        }

        [TestCase, Description("Invalid console ids"), TestCasePriority(2)]
        [CompoundCase("InvalidString", "!@!@#@!#",          "Invalid ConsoleId")]
        [CompoundCase("LongString",    "aaaaaaaaaaaaaaaaa", "Invalid ConsoleId")]
        [CompoundCase("360Zero",       "XE.0",              "Invalid ConsoleId")]
        [CompoundCase("360Negative",   "XE.-01111111119",   "Invalid Checksum for ConsoleId")]
        [CompoundCase("360BadSum",     "XE.111111111112",   "Invalid Checksum for ConsoleId")]
        [CompoundCase("PCZero",        "PC.0",              "Invalid ConsoleId")]
        [CompoundCase("X1Zero",        "SN.0",              "Invalid ConsoleId")]
        [CompoundCase("Zero",          "0",                 "Invalid ConsoleId")]
        [CompoundCase("Negative",      "-1",                "Invalid ConsoleId")]
        public void LookupInvalidConsoleId(TestNode self)
        {
            string inputString=(string)self.MyValues[0];
            string expectedFailure=(string)self.MyValues[1];

            ConsoleIdInfo []res=null;

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{inputString});}, expectedFailure);
        }

        [TestCase, Description("Invalid console ids"), TestCasePriority(2)]
        [CompoundCase("PCNegative", "PC.-01111111119")]
        [CompoundCase("X1Negative", "SN.-01111111119")]
        [CompoundCase("X1Normal",   "SN.111111111111")]
        public void LookupInvalidConsoleIdNonFailure(TestNode self)
        {
            string inputString=(string)self.MyValues[0];
            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{inputString});
            ValueCheck.Test("Obtained a different count of results from LookupMachinePuidsByConsoleIds:", 0, res.Length);
            //TODO: Should these really be non-failures?  At least it is returning 0 results though...
        }

        [TestCase, Description("Look up a banned console id, as well as normal ones and make sure they all show up."), TestCasePriority(1)]
        public void LookupBannedConsoleId()
        {
            string []consoleIds;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(4, out consoleIds);

            string []consoleIdsToBan=new string[2];
            consoleIdsToBan[0]=consoleIds[0];
            consoleIdsToBan[1]=consoleIds[3]; //Ban #1 and #4.

            BanConsoleIds.BanConsoleIdsVerbose(consoleIdsToBan, 0x80000001, DateTime.UtcNow);
            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(consoleIds);

            ValidateMachinePuidsResults(res, machines);
        }

        [TestCase, Description("Look up a null console id. Negative case."), TestCasePriority(2)]
        public void NullConsoleId()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdsVerbose(null);}, "Null array");
        }

        [TestCase, Description("Look up a legary machine id."), TestCasePriority(2)]
        public void LegacyMachine()
        {
            MachineEditor mach=MachineEditor.CreateLegacyXbox360();

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{mach.ConsoleId});

            ValueCheck.Test("Number of results returned by the server", 1, res.Length);
            ValidateConsoleInfoObject(res[0], mach);
        }

        [TestCase, Description("Look for a PC machine puid through its console id."), TestCasePriority(2)]
        public void LookupIdsPC(TestNode self)
        {
            //Voucher A is 1:1 voucher->Machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            MachineEditor mach=MachineEditor.FromId(puid);

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{mach.ConsoleId});

            ValueCheck.Test("Number of results returned by the server", 1, res.Length);
            ValidateConsoleInfoObject(res[0], mach);
        }

        [TestCase, Description("Phone test case"), TestCasePriority(2)]
        public void LookupPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachineEditor mach=MachineEditor.FromId(puid);

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdsVerbose(new string[]{mach.ConsoleId});

            ValueCheck.Test("Number of results returned by the server", 1, res.Length);
            ValidateConsoleInfoObject(res[0], mach);
        }
    }
}
