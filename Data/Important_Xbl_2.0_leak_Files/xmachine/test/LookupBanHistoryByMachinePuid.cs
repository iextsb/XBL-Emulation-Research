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
    /// <summary> Test for calling the LookupBanHistoryByMachinePuid API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupBanHistoryByMachinePuid: TestNode
    {
        public static string MachineBanHistoryInfoStringer(MachineBanHistoryInfo info)
        {
            return "MachineBanHistoryInfo(MachinePuid="+string.Format("0x{0:X}", info.MachinePuid)+" EntryDate="+info.EntryDate+" ReasonCode="+string.Format("0x{0:X}", info.ReasonCode)+" BanStart="+info.BanStart+" BanEnd="+info.BanEnd+")";
        }

        public static string MachineBanHistoryInfoStringer(object info)
        {
            if (info is MachineBanHistoryInfo)
            {
                return MachineBanHistoryInfoStringer((MachineBanHistoryInfo)info);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(info);
            }
        }

        public static bool MachineBanHistoryInfoEquals(MachineBanHistoryInfo left, MachineBanHistoryInfo right)
        {
            return left.MachinePuid==right.MachinePuid &&
                System.Math.Abs((left.EntryDate-right.EntryDate).TotalMilliseconds)<10 &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.BanStart-right.BanStart).TotalMilliseconds)<10 &&
                System.Math.Abs((left.BanEnd-right.BanEnd).TotalMilliseconds)<10;
        }

        public static MachineBanHistoryInfo[] LookupBanHistoryByMachinePuidVerbose(Puid machinePuid, DateTime ?since)
        {
            Global.RO.Debug("Calling LookupBanHistoryByMachinePuid: MachinePuid="+machinePuid+", Since="+since);
            MachineBanHistoryInfo[] ret=new XMachineSoapClient().LookupBanHistoryByMachinePuid(machinePuid, since);
            Global.RO.Debug("LookupBanHistoryByMachinePuid returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", MachineBanHistoryInfoStringer));
            return ret;
        }

        public static void VerifyBanHistory(Puid puid, System.DateTime ?expectedSince, MachineBanHistoryInfo[] gottenResults)
        {
            //lookup the actual rows in the db and convert them into MachineBanHistoryInfo, then verify that set matches the result set passed in
            List<MachineBanHistoryInfo> expectedResults=new List<MachineBanHistoryInfo>();
            MachineEditor.MachineBanHistory []allHistories=MachineEditor.FromId(puid).GetAllMachineBanHistories();
            foreach (MachineEditor.MachineBanHistory mbh in allHistories)
            {
                if (expectedSince==null || mbh.ChangeTime>expectedSince)
                {
                    MachineBanHistoryInfo hi=new MachineBanHistoryInfo();
                    hi.MachinePuid=puid;
                    hi.EntryDate=mbh.ChangeTime;
                    hi.ReasonCode=unchecked((uint)mbh.ReasonCode);
                    hi.BanStart=mbh.StartDate;
                    hi.BanEnd=mbh.EndDate;
                    expectedResults.Add(hi);
                }
            }

            Global.RO.Debug(expectedResults.Count+" results expected (based on db).");
            ValueCheck.TestAllUnordered("MachineBanHistoryInfo", expectedResults, gottenResults, MachineBanHistoryInfoEquals, MachineBanHistoryInfoStringer);
        }

        // -----

        [TestGroup]
        public class Xbox360: TestNode
        {
            [TestCase, Description("Machine has no bans, ask since forever."), BVT]
            public void NoBansSinceForever()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Machine has one ban, ask since forever."), BVT]
            public void OneBanSinceForever()
            {
                //create machine and ban
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, System.DateTime.UtcNow, System.DateTime.MaxValue);

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Machine has a mixture of bans and unbans for various reasons.")]
            public void MixedBansAndUnbansSinceForever()
            {
                //create machine and ban
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, System.DateTime.UtcNow, System.DateTime.MaxValue);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000002, System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0), System.DateTime.UtcNow+new System.TimeSpan(7, 0, 0, 0));
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000003, System.DateTime.UtcNow-new System.TimeSpan(3, 0, 0, 0), System.DateTime.MaxValue);

                UnbanMachinePuids.UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001);

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, System.DateTime.UtcNow+new System.TimeSpan(1, 0, 0, 0), System.DateTime.MaxValue);

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Machine has a mixture of bans happening at different change times.")]
            public void MixedBansAndUnbansSinceSpecific()
            {
                //create machine and ban
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, System.DateTime.UtcNow, System.DateTime.MaxValue);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000002, System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0), System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(5000); //sleep 5 before we add the other row so we can ask for just this time range

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000003, System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0), System.DateTime.MaxValue);

                //call the ban api and verify
                System.DateTime ?since=System.DateTime.UtcNow-new System.TimeSpan(0, 0, 4);
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Pass a puid that is not a valid flatform type")]
            public void BadPuidPlatform()
            {
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupBanHistoryByMachinePuidVerbose(0x12345, null);}, "Invalid puid:0x0000000000012345");
            }

            [TestCase, Description("Pass a puid that is not a valid flatform type")]
            public void NonexistantPuid()
            {
                ulong puid=MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupBanHistoryByMachinePuidVerbose(puid, null);}, "Invalid puid:"+string.Format("0x{0:X16}", puid));
            }

            [TestCase, Description("Pass a puid that is not a valid flatform type")]
            public void InvalidSQLDate()
            {
                ulong puid=XMachineTestUtil.CreateXbox360Machine();
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupBanHistoryByMachinePuidVerbose(puid, System.DateTime.MinValue);}, "Invalid since:");
            }
        }; //class Xbox360

        [TestGroup]
        public class PC: TestNode
        {
            [TestCase, Description("Machine has no bans, ask since forever.")]
            public void NoBansSinceForever()
            {
                //create machine
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Machine has one ban, ask since forever.")]
            public void OneBanSinceForever()
            {
                //create machine and ban
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, System.DateTime.UtcNow, System.DateTime.MaxValue);

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }
        } //class PC

        [TestGroup]
        public class Phone: TestNode
        {
            [TestCase, Description("Machine has no bans, ask since forever.")]
            public void NoBansSinceForever()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }

            [TestCase, Description("Machine has one ban, ask since forever.")]
            public void OneBanSinceForever()
            {
                //create machine and ban
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, System.DateTime.UtcNow, System.DateTime.MaxValue);

                //call the ban api and verify
                System.DateTime ?since=null;
                MachineBanHistoryInfo []ret=LookupBanHistoryByMachinePuidVerbose(puid, since);
                VerifyBanHistory(puid, since, ret);
            }
        } //class Phone
    }; //class LookupBanHistoryByMachinePuid
}
