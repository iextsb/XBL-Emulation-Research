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
    /// <summary> Tests for calling the LookupMachineBansByMachinePuids API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachineBansByMachinePuids: TestNode
    {
        /// <summary> Calls the LookupBansByMachinePuids API and returns its result object. </summary>
        public static MachineBanInfo[] LookupMachineBansByMachinePuidsVerbose(ulong []machinePuidsList)
        {
            Global.RO.Debug("Calling LookupBansByMachinePuids: machinePuidsList={"+StringUtils.MakeCommaSeparatedList(machinePuidsList)+"}");
            MachineBanInfo []ret=new XMachineSoapClient().LookupMachineBansByMachinePuids(machinePuidsList);

            Global.RO.Debug("MachineBans returned:");
            foreach (MachineBanInfo mbi in ret)
            {
                Global.RO.Debug("MachinePuid={0} ConsoleId={1} BanStart={2} BanEnd={3} Reason={4}",
                                    mbi.MachinePuid,
                                    mbi.ConsoleId,
                                    mbi.BanStart,
                                    mbi.BanEnd,
                                    mbi.ReasonCode
                                    );
            }

            return ret;
        }

        /// <summary> This returns an array of MachineBanStatus objects containing expected results after calling LookupMachineBansByMachinePuids. </summary>
        public static MachineEditor.MachineBanStatus[] CreateMachine(bool ban, bool dupe, bool unban, DateTime banStart, uint reason, out ulong machinePuid)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            if (dupe)
            {
                XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId);
            }

            if (ban)
            {
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, reason, banStart, banStart.AddYears(1)); //1 year ban.
            }

            if (unban)
            {
                UnbanMachinePuids.UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0);
            }

            machinePuid=mach.Id;
            return MachineEditor.FromId(mach.Id).GetAllMachineBans();
        }

        [TestCase, Description("Looking up some bans. Different combinations of duped, existing, banned and unbanned states."), TestCasePriority(1)]
        [CompoundCase("NotExists_NotBanned_NotDuped_NotUnbanned", false, false, false, false)]
        [CompoundCase("Exists_NotBanned_NotDuped_NotUnbanned",    true,  false, false, false)]
        [CompoundCase("Exists_NotBanned_Duped_NotUnbanned",       true,  false, true,  false)]
        [CompoundCase("Exists_Banned_NotDuped_NotUnbanned",       true,  true,  false, false)]
        [CompoundCase("Exists_Banned_NotDuped_Unbanned",          true,  true,  false, true)]
        [CompoundCase("Exists_Banned_Duped_NotUnbanned",          true,  true,  true,  false)]
        [CompoundCase("Exists_Banned_Duped_Unbanned",             true,  true,  true,  true)]
        public void LookupMachineBans(TestNode self)
        {
            MachineEditor.MachineBanStatus []expectedResults;
            bool machineExists=(bool)self.MyValues[0];
            bool machineBanned=(bool)self.MyValues[1];
            bool machineDuped=(bool)self.MyValues[2];
            bool machineUnbanned=(bool)self.MyValues[3];

            ulong machineId;

            DateTime now=DateTime.UtcNow;
            expectedResults=CreateMachine(machineBanned, machineDuped, machineUnbanned, now, 0x80000001, out machineId);

            if (!machineExists)
            {
                machineId=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
            }

            MachineBanInfo []res=LookupMachineBansByMachinePuidsVerbose(new ulong[]{machineId});

            LookupMachineBansByConsoleIds.ValidateBanInfoResults(res, expectedResults);
        }

        [TestCase, Description("Looking up multiple bans."), TestCasePriority(1)]
        [CompoundCase("1", 1)]
        [CompoundCase("2", 2)]
        [CompoundCase("10", 10)]
        [CompoundCase("100", 100)]
        public void LookupMultipleMachineBans(TestNode self)
        {
            List<MachineEditor.MachineBanStatus> expectedResults=new List<MachineEditor.MachineBanStatus>();
            List<ulong> machineIds=new List<ulong>();
            int banCount=(int)self.MyValues[0];

            for (int k=0; k<banCount; ++k)
            {
                ulong machineId;
                DateTime now=DateTime.UtcNow;
                expectedResults.AddRange(CreateMachine(true, false, false, now+new System.TimeSpan(k, 0, 0), 0x80000001, out machineId));
                machineIds.Add(machineId);
            }

            MachineBanInfo []res=LookupMachineBansByMachinePuidsVerbose(machineIds.ToArray());

            LookupMachineBansByConsoleIds.ValidateBanInfoResults(res, expectedResults.ToArray());
        }

        [TestCase, Description("Null machinePuid array"), TestCasePriority(2)]
        public void LookupMachineBansNull(TestNode self)
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachineBansByMachinePuidsVerbose(null);}, "Null array:");
        }

        [TestCase, Description("Empty machinePuid array"), TestCasePriority(2)]
        public void LookupMachineBansEmptyArray(TestNode self)
        {
            MachineBanInfo []res=LookupMachineBansByMachinePuidsVerbose(new ulong[]{});
        }

        [TestCase, Description("Expired ban"), TestCasePriority(1)]
        public void LookupExpiredBan()
        {
            //600 days ago he got banned, 300 days ago unbanned.
            DateTime banStart=DateTime.UtcNow.AddDays(-600);
            DateTime banEnd=DateTime.UtcNow.AddDays(-300);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            MachineBanInfo []res=LookupMachineBansByMachinePuidsVerbose(new ulong[]{mach.Id});
            LookupMachineBansByConsoleIds.ValidateBanInfoResults(res, mach.GetAllMachineBans());
        }

        [TestCase, Description("Pending ban"), TestCasePriority(1)]
        public void LookupFutureBan()
        {
            //This ban hasn't happened yet.
            DateTime banStart=DateTime.UtcNow.AddDays(300);
            DateTime banEnd=DateTime.UtcNow.AddDays(600);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            MachineBanInfo []res=LookupMachineBansByMachinePuidsVerbose(new ulong[]{mach.Id});
            LookupMachineBansByConsoleIds.ValidateBanInfoResults(res, mach.GetAllMachineBans());
        }

        [TestCase, Description("Look for a PC machine ban"), TestCasePriority(2)]
        public void LookupBansPC(TestNode self)
        {
            //create voucher + machine and bans it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            string cid=MachineEditor.FromId(puid).ConsoleId;

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});

            MachineBanInfo []ret=LookupMachineBansByMachinePuidsVerbose(new ulong[]{puid});
            LookupMachineBansByConsoleIds.ValidateBanInfoResults(ret, MachineEditor.FromId(puid).GetAllMachineBans());
        }

        [TestCase, Description("Look for a PC machine ban"), TestCasePriority(2)]
        public void LookupBansPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            string cid=MachineEditor.FromId(puid).ConsoleId;

            BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, DateTime.UtcNow, DateTime.MaxValue);
            MachineBanInfo []ret=LookupMachineBansByMachinePuidsVerbose(new ulong[]{puid});
            LookupMachineBansByConsoleIds.ValidateBanInfoResults(ret, MachineEditor.FromId(puid).GetAllMachineBans());
        }
    }
}
