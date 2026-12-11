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
    /// <summary> Test for calling the LookupConsoleIdsByMachinePuids. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupConsoleIdsByMachinePuids: TestNode
    {
        #region Helpers

        /// <summary> Calls the LookupConsoleIdsByMachinePuids API and returns its result object. </summary>
        public static MachinePuidInfo[] LookupConsoleIdsVerbose(ulong []machinePuidList)
        {
            Global.RO.Debug("Calling LookupConsoleIdsByMachinePuids: ConsoleIdList={"+StringUtils.MakeCommaSeparatedList(machinePuidList)+"}");
            MachinePuidInfo []ret=new XMachineSoapClient().LookupConsoleIdsByMachinePuids(machinePuidList);

            Global.RO.Debug("LookupMachinePuidsByConsoleIds returned: ");
            foreach (MachinePuidInfo info in ret)
            {
                Global.RO.Debug("ConsoleId={0} MachinePuid={1}",
                                    info.ConsoleId,
                                    (Puid)info.MachinePuid);
            }
            return ret;
        }

        /// <summary> Creates a specified number of machines and returns a dictionary containing them, keyed by PUID. </summary>
        public static Dictionary<ulong, MachineEditor> CreateMachines(int machinesToCreate, out ulong []machinePuids)
        {
            machinePuids=new ulong[machinesToCreate];
            if (machinesToCreate<0)
            {
                throw new ArgumentException("Can't create negative machines! What in the world are you doing?");
            }

            Dictionary<ulong, MachineEditor> machineIds=new Dictionary<ulong, MachineEditor>();

            for (int k=0; k<machinesToCreate; ++k)
            {
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                machinePuids[k]=mach.Id;
                machineIds.Add(mach.Id, mach);
            }
            return machineIds;
        }

        /// <summary> Compares a MachineEditor object containing expected (test generated) values against an API result object. </summary>
        public static void ValidateConsoleIdsResults(MachinePuidInfo []results, Dictionary<ulong, MachineEditor> machines)
        {
            ValueCheck.Test("The count obtained from the server was different from what was expected.", machines.Count, results.Length);
            foreach (MachinePuidInfo info in results)
            {
                ValueCheck.ContainsKey("We obtained an unexpected console id in the result:", machines, info.MachinePuid);
                ValidateMachinePuidInfo(info, machines[info.MachinePuid]);
            }
        }

        /// <summary> Makes sure the machine puid matches, and that the secondary info matches as well. </summary>
        public static void ValidateMachinePuidInfo(MachinePuidInfo info, MachineEditor machine)
        {
            string machineName=string.Format("0x{0:X}", machine.Id);
            ValueCheck.Test("Machine Puid for machine "+machineName, machine.Id, info.MachinePuid);
            ValueCheck.Test("ConsoleId for machine"+machineName, machine.ConsoleId, info.ConsoleId);
        }
        #endregion helpers

        // --

        #region LookupConsoleIdsByMachinePuid test cases.
        [TestCase, Description("Different ConsoleId counts to look up in a single request."), TestCasePriority(1)]
        [CompoundCase("0", 0)]
        [CompoundCase("1", 1)]
        [CompoundCase("5", 5)]
        [CompoundCase("25", 25)]
        [CompoundCase("100", 100)]
        public void LookupConsoleIds(TestNode self)
        {
            int machineCount=Convert.ToInt32(self.MyValues[0]);
            ulong []machinePuids;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(machineCount, out machinePuids);

            MachinePuidInfo []res=LookupConsoleIdsVerbose(machinePuids);

            ValidateConsoleIdsResults(res, machines);
        }

        [TestCase, Description("Ask for an existing and a non-existing console id."), TestCasePriority(1)]
        public void LookupMachineIdsMixedExistance(TestNode self)
        {
            ulong []machinePuids;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(1, out machinePuids);

            MachinePuidInfo []res=LookupConsoleIdsVerbose(new ulong[]{456, machinePuids[0], 123});

            ValidateConsoleIdsResults(res, machines);
        }

        [TestCase, Description("Duplicate console ids!"), TestCasePriority(1)]
        [CompoundCase("0", 0)]
        [CompoundCase("1", 1)]
        [CompoundCase("5", 5)]
        [CompoundCase("15", 15)] //More makes XMacs shake its fist at me for spamming.
        public void LookupDuplicates(TestNode self)
        {
            int dupeCount=Convert.ToInt32(self.MyValues[0]);
            ulong[] machinePuids;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(1, out machinePuids);

            for (int k=0; k<dupeCount; ++k)
            {
                MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machines[machinePuids[0]].ConsoleId));
            }

            MachinePuidInfo []res=LookupConsoleIdsVerbose(machinePuids);

            ValidateConsoleIdsResults(res, machines);
        }

        [TestCase, Description("Invalid machine ids"), TestCasePriority(2)]
        [CompoundCase("Zero", ulong.MinValue)]
        [CompoundCase("Medium", unchecked((ulong)long.MinValue))]
        [CompoundCase("Huge", ulong.MaxValue)]
        public void LookupInvalidConsoleId(TestNode self)
        {
            ulong inputNumber=(ulong)self.MyValues[0];

            MachinePuidInfo []res=LookupConsoleIdsVerbose(new ulong[]{inputNumber});

            ValueCheck.Test("Number of results returned", 0, res.Length);
        }

        [TestCase, Description("Look up a banned machine id, as well as normal ones and make sure they all show up."), TestCasePriority(2)]
        public void LookupBannedMachineId()
        {
            ulong []machinePuids;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(4, out machinePuids);

            ulong []machinePuidsToBan=new ulong[2];
            machinePuidsToBan[0]=machinePuids[0];
            machinePuidsToBan[1]=machinePuids[3];

            BanMachinePuids.BanMachinePuidsVerbose(machinePuidsToBan, 0x80000001, DateTime.UtcNow, DateTime.MaxValue);
            MachinePuidInfo []res=LookupConsoleIdsVerbose(machinePuids);

            ValidateConsoleIdsResults(res, machines);
        }

        [TestCase, Description("Look up a null console id. Negative case."), TestCasePriority(2)]
        public void NullMachinePuid()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupConsoleIdsVerbose(null);}, "Null array:");
        }

        [TestCase, Description("Look up a banned machine id, as well as normal ones and make sure they all show up."), TestCasePriority(2)]
        public void LegacyMachine()
        {
            MachineEditor mach=MachineEditor.CreateLegacyXbox360();
            MachinePuidInfo []res=LookupConsoleIdsVerbose(new ulong[]{mach.Id});
            ValueCheck.Test("Number of results returned", 1, res.Length);
            ValidateMachinePuidInfo(res[0], mach);
        }

        [TestCase, Description("Look for a PC console id through a machine puid."), TestCasePriority(2)]
        public void LookupConsoleIdsPC(TestNode self)
        {
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            MachineEditor mach=MachineEditor.FromId(puid);

            MachinePuidInfo []ret=LookupConsoleIdsVerbose(new ulong[]{puid});
            ValueCheck.Test("Number of results returned", 1, ret.Length);
            ValidateMachinePuidInfo(ret[0], mach);
        }

        [TestCase, Description("Phone test case."), TestCasePriority(2)]
        public void LookupPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachinePuidInfo []res=LookupConsoleIdsVerbose(new ulong[]{puid});
            ValueCheck.Test("Number of results returned", 1, res.Length);
            ValidateMachinePuidInfo(res[0], MachineEditor.FromId(puid));
        }
        #endregion LookupMachinePuidsByConsoleId test cases.
    }
}
