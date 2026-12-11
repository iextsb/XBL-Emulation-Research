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
    /// <summary> Tests for calling the LookupConsoleBansByMachinePuids API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupConsoleBansByMachinePuids: TestNode
    {
        /// <summary> Calls the LookupConsoleBansByMachinePuids API and returns its ConsoleBanInfo objects. </summary>
        public static ConsoleBanInfo[] LookupConsoleBansByMachinePuidsVerbose(ulong[] puidList)
        {
            Global.RO.Debug("Calling LookupConsoleBansByMachinePuids: ConsoleIdList={"+StringUtils.MakeCommaSeparatedList(puidList)+"}");
            ConsoleBanInfo []ret=new XMachineSoapClient().LookupConsoleBansByMachinePuids(puidList);

            Global.RO.Debug("ConsoleBanInfos returned: ");
            foreach (ConsoleBanInfo cbi in ret)
            {
                Global.RO.Debug("ConsoleId={0} BanStart={1} BanEnd={2} Reason={3}",
                                    cbi.ConsoleId,
                                    cbi.BanStart,
                                    cbi.BanEnd,
                                    cbi.ReasonCode
                                    );
            }
            return ret;
        }

        /// <summary> Compares a ConsoleBanStatus object containing expected (test generated) values against an API result object. </summary>
        public static void ValidateBanInfoResults(ConsoleBanInfo []results, ConsoleBanEditor.ConsoleBanStatus []expectedResults)
        {
            List<ConsoleBanEditor.ConsoleBanStatus> obtainedResults=new List<ConsoleBanEditor.ConsoleBanStatus>();

            foreach (ConsoleBanInfo consoleInfo in results)
            {
                obtainedResults.Add(new ConsoleBanEditor.ConsoleBanStatus(consoleInfo.ConsoleId, (int)consoleInfo.ReasonCode, consoleInfo.BanStart));
            }

            ValueCheck.Test("The counts of results differed from what was expected.", expectedResults.Length, results.Length);
            foreach (ConsoleBanEditor.ConsoleBanStatus expectedResult in expectedResults)
            {
                bool found=false;
                foreach (ConsoleBanInfo info in results)
                {
                    if (info.ConsoleId==expectedResult.ConsoleId)
                    {
                        ValueCheck.Test("Invalid ban start time:", expectedResult.StartDate, info.BanStart);
                        ValueCheck.Test("Invalid ban end time:", DateTime.MaxValue, info.BanEnd);
                        ValueCheck.Test("Invalid reason code:", (uint)expectedResult.ReasonCode, info.ReasonCode);
                        found=true;
                    }
                }

                if (!found)
                {
                    throw new UnexpectedTestResultException("We could not find a ban for console with console id: "+expectedResult.ConsoleId);
                }
            }
        }

        /// <summary> This returns an array of ConsoleBanStatus objects containing expected results after calling LookupBansByConsoleId. </summary>
        public static ConsoleBanEditor.ConsoleBanStatus[] CreateMachine(bool ban, bool dupe, bool unban, DateTime banStart, uint reason, out ulong machinePuid)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            if (dupe)
            {
                XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId);
            }

            if (ban)
            {
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, reason, banStart);
            }

            if (unban)
            {
                UnbanConsoleIds.UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0); //All reasons.
            }

            machinePuid=mach.Id;
            return ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
        }

        [TestCase, Description("Looking up some bans. Different combinations of duped, existing, banned and unbanned states."), TestCasePriority(1)]
        [CompoundCase("NotExists_NotBanned_NotDuped_NotUnbanned", false, false, false, false)]
        [CompoundCase("Exists_NotBanned_NotDuped_NotUnbanned",    true,  false, false, false)]
        [CompoundCase("Exists_NotBanned_Duped_NotUnbanned",       true,  false, true,  false)]
        [CompoundCase("Exists_Banned_NotDuped_NotUnbanned",       true,  true,  false, false)]
        [CompoundCase("Exists_Banned_NotDuped_Unbanned",          true,  true,  false, true)]
        [CompoundCase("Exists_Banned_Duped_NotUnbanned",          true,  true,  true,  false)]
        [CompoundCase("Exists_Banned_Duped_Unbanned",             true,  true,  true,  true)]
        public void LookupConsoleBans(TestNode self)
        {
            ConsoleBanEditor.ConsoleBanStatus[] expectedResults;
            bool machineExists=(bool)self.MyValues[0];
            bool consoleBanned=(bool)self.MyValues[1];
            bool consoleDuped=(bool)self.MyValues[2];
            bool consoleUnbanned=(bool)self.MyValues[3];
            ulong machinePuid;

            DateTime now=DateTime.UtcNow;
            expectedResults=CreateMachine(consoleBanned, consoleDuped, consoleUnbanned, now, 0x80000001, out machinePuid);

            if (!machineExists)
            {
                machinePuid=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
            }

            ConsoleBanInfo []res=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{machinePuid});

            ValidateBanInfoResults(res, expectedResults);
        }

        [TestCase, Description("Looking up multiple bans."), TestCasePriority(1)]
        [CompoundCase("1", 1)]
        [CompoundCase("2", 2)]
        [CompoundCase("10", 10)]
        [CompoundCase("100", 100)]
        public void LookupMultipleConsoleBans(TestNode self)
        {
            List<ConsoleBanEditor.ConsoleBanStatus> expectedResults=new List<ConsoleBanEditor.ConsoleBanStatus>();
            List<ulong> machineIds=new List<ulong>();
            int banCount=(int)self.MyValues[0];

            for (int k=0; k<banCount; ++k)
            {
                ulong machinePuid;
                expectedResults.AddRange(CreateMachine(true, false, false, DateTime.UtcNow, 0x80000001, out machinePuid));
                machineIds.Add(machinePuid);
            }

            ConsoleBanInfo []res=LookupConsoleBansByMachinePuidsVerbose(machineIds.ToArray());

            ValidateBanInfoResults(res, expectedResults.ToArray());
        }

        [TestCase, Description("Expired ban"), TestCasePriority(1)]
        public void LookupExpiredBan()
        {
            DateTime banStart=DateTime.UtcNow.AddDays(-600);
            DateTime banEnd=DateTime.UtcNow.AddDays(-300);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            ConsoleBanInfo []res=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValidateBanInfoResults(res, ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans());
        }

        [TestCase, Description("Expired ban"), TestCasePriority(1)]
        public void LookupFutureBan()
        {
            DateTime banStart=DateTime.UtcNow.AddDays(300);
            DateTime banEnd=DateTime.UtcNow.AddDays(600);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            ConsoleBanInfo []res=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValidateBanInfoResults(res, ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans());
        }

        [TestCase, Description("Null console id array"), TestCasePriority(2)]
        public void LookupBansNull(TestNode self)
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupConsoleBansByMachinePuidsVerbose(null);}, "Null array");
        }

        [TestCase, Description("Empty console id array"), TestCasePriority(2)]
        public void LookupBansEmptyArray(TestNode self)
        {
            ConsoleBanInfo []ret=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{});
            ValueCheck.Test("Number of results returned", 0, ret.Length);
        }

        [TestCase, Description("Phone test case."), TestCasePriority(2)]
        public void LookupPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachineEditor mach=MachineEditor.FromId(puid);
            ConsoleBanInfo []res=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{mach.Id});

            ValidateBanInfoResults(res, ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans());
        }

        [TestCase, Description("Look for a PC console id ban"), TestCasePriority(2)]
        public void LookupConsoleBansPC(TestNode self)
        {
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte[] voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);
            ulong puidA=XMachineTestUtil.CreatePCMachine(voucherA);
            string cidA=MachineEditor.FromId(puidA).ConsoleId;

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHashA});

            List<ConsoleBanEditor.ConsoleBanStatus> banList=new List<ConsoleBanEditor.ConsoleBanStatus>();
            banList.Add(new ConsoleBanEditor.ConsoleBanStatus(cidA, unchecked((int)0x8015190d), DateTime.UtcNow));

            ConsoleBanInfo[] res=LookupConsoleBansByMachinePuidsVerbose(new ulong[]{puidA});
            ValidateBanInfoResults(res, ConsoleBanEditor.FromConsoleId(cidA).GetAllConsoleBans());
        }
    }
}
