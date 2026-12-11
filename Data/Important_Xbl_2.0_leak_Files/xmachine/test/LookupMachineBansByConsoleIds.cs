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
    /// <summary> Tests for calling the LookupMachineBansByConsoleIds API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachineBansByConsoleIds: TestNode
    {
        /// <summary> Calls the LookupMachineBansByConsoleIds API and returns its result object. </summary>
        public static MachineBanInfo[] LookupMachineBansByConsoleIdsVerbose(string []consoleIdList)
        {
            Global.RO.Debug("Calling LookupMachineBansByConsoleIds: consoleIdList={"+StringUtils.MakeCommaSeparatedList(consoleIdList)+"}");
            MachineBanInfo []ret=new XMachineSoapClient().LookupMachineBansByConsoleIds(consoleIdList);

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

        public static string MachineBanInfoStringer(MachineBanInfo result)
        {
            return "MachineBanInfo(MachinePuid="+string.Format("0x{0:X}", result.MachinePuid)+" ConsoleId="+result.ConsoleId+" ReasonCode="+string.Format("0x{0:X}", result.ReasonCode)+" BanStart="+result.BanStart+" BanEnd="+result.BanEnd+")";
        }

        public static string MachineBanInfoStringer(object result)
        {
            if (result is MachineBanInfo)
            {
                return MachineBanInfoStringer((MachineBanInfo)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static bool MachineBanInfoEquals(MachineBanInfo left, MachineBanInfo right)
        {
            return left.MachinePuid==right.MachinePuid &&
                left.ConsoleId==right.ConsoleId &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.BanStart-right.BanStart).TotalMilliseconds)<10 &&
                System.Math.Abs((left.BanEnd-right.BanEnd).TotalMilliseconds)<10;
        }

        public static MachineEditor CreateBanned360(DateTime banStart, DateTime banEnd)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, banStart, banEnd);
            return mach;
        }

        /// <summary> Compares a MachineBanStatus object containing expected values against an API result object. </summary>
        public static void ValidateBanInfoResults(MachineBanInfo []results, MachineEditor.MachineBanStatus []expectedResults)
        {
            List<MachineBanInfo> realExpectedResults=new List<MachineBanInfo>();
            foreach (MachineEditor.MachineBanStatus mbs in expectedResults)
            {
                MachineBanInfo mbi=new MachineBanInfo();
                mbi.MachinePuid=mbs.MachineId;
                mbi.ConsoleId=MachineEditor.FromId(mbs.MachineId).ConsoleId;
                mbi.ReasonCode=unchecked((uint)mbs.ReasonCode);
                mbi.BanStart=mbs.StartDate;
                mbi.BanEnd=mbs.EndDate;
                realExpectedResults.Add(mbi);
            }

            ValueCheck.TestAllUnordered("MachineBanInfo returned", realExpectedResults, results, MachineBanInfoEquals, MachineBanInfoStringer);
        }

        /// <summary> This returns an array of MachineBanStatus objects containing expected results after calling LookupMachineBansByMachinePuids. </summary>
        public static MachineEditor.MachineBanStatus[] CreateMachine(bool ban, bool dupe, bool unban, DateTime banStart, uint reason, out string consoleId)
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

            consoleId=mach.ConsoleId;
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

            string consoleId;

            DateTime now=DateTime.UtcNow;
            expectedResults=CreateMachine(machineBanned, machineDuped, machineUnbanned, now, 0x80000001, out consoleId);

            if (!machineExists)
            {
                consoleId=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            }

            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{consoleId});

            ValidateBanInfoResults(res, expectedResults);
        }

        [TestCase, Description("Looking up some bans. In this case both the original and dupe are banned."), TestCasePriority(1)]
        public void LookupDoubleMachineBans(TestNode self)
        {
            List<MachineEditor.MachineBanStatus> expectedBanList=new List<MachineEditor.MachineBanStatus>();

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            MachineEditor dupe=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId));

            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{mach.ConsoleId});

            expectedBanList.AddRange(mach.GetAllMachineBans());
            expectedBanList.AddRange(dupe.GetAllMachineBans());

            ValidateBanInfoResults(res, expectedBanList.ToArray());
        }

        [TestCase, Description("Looking up multiple bans."), TestCasePriority(1)]
        [CompoundCase("1", 1)]
        [CompoundCase("2", 2)]
        [CompoundCase("10", 10)]
        [CompoundCase("100", 100)]
        public void LookupMultipleMachineBans(TestNode self)
        {
            List<MachineEditor.MachineBanStatus> expectedResults=new List<MachineEditor.MachineBanStatus>();
            List<string> machineIds=new List<string>();
            int banCount=(int)self.MyValues[0];

            for (int k=0; k<banCount; ++k)
            {
                string consoleId;
                DateTime now=DateTime.UtcNow;
                expectedResults.AddRange(CreateMachine(true, false, false, now, 0x80000001, out consoleId));
                machineIds.Add(consoleId);
            }

            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(machineIds.ToArray());

            ValidateBanInfoResults(res, expectedResults.ToArray());
        }

        [TestCase, Description("Null machinePuid array"), TestCasePriority(2)]
        public void LookupMachineBansNull(TestNode self)
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachineBansByConsoleIdsVerbose(null);}, "Null array:");
        }

        [TestCase, Description("Empty machinePuid array"), TestCasePriority(2)]
        public void LookupMachineBansEmptyArray(TestNode self)
        {
            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{});
        }

        [TestCase, Description("Expired ban"), TestCasePriority(1)]
        public void LookupExpiredBan()
        {
            //600 days ago he got banned, 300 days ago unbanned.
            DateTime banStart=DateTime.UtcNow.AddDays(-600);
            DateTime banEnd=DateTime.UtcNow.AddDays(-300);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{mach.ConsoleId});
            ValidateBanInfoResults(res, mach.GetAllMachineBans());
        }

        [TestCase, Description("Pending ban"), TestCasePriority(1)]
        public void LookupFutureBan()
        {
            //This ban hasn't happened yet.
            DateTime banStart=DateTime.UtcNow.AddDays(300);
            DateTime banEnd=DateTime.UtcNow.AddDays(600);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{mach.ConsoleId});
            ValidateBanInfoResults(res, mach.GetAllMachineBans());
        }

        [TestCase, Description("Look for a PC machine ban"), TestCasePriority(2)]
        public void LookupBansPC(TestNode self)
        {
            //create voucher + machine and bans it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte[] voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            string cid=MachineEditor.FromId(puid).ConsoleId;

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});

            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{cid});

            ValidateBanInfoResults(res, MachineEditor.FromId(puid).GetAllMachineBans());
        }

        [TestCase, Description("Look for a PC machine ban"), TestCasePriority(2)]
        public void LookupBansPhone(TestNode self)
        {
            //create voucher + machine and bans it
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            string cid=MachineEditor.FromId(puid).ConsoleId;

            BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, DateTime.UtcNow, DateTime.MaxValue);

            MachineBanInfo []res=LookupMachineBansByConsoleIdsVerbose(new string[]{cid});
            ValidateBanInfoResults(res, MachineEditor.FromId(puid).GetAllMachineBans());
        }
    }
}
