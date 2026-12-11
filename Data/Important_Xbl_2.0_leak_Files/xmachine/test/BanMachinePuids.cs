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
    /// <summary> Test for calling the BanMachinePuids. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class BanMachinePuids : TestNode
    {
        public static MachinePuidResult MakeMachinePuidResult(ulong machinePuid, UInt32 result)
        {
            MachinePuidResult r=new MachinePuidResult();
            r.MachinePuid = machinePuid;
            r.Result      = result;
            return r;
        }

        public static string MachinePuidResultStringer(MachinePuidResult result)
        {
            return "MachinePuidResult(MachinePuid="+string.Format("0x{0:X}", result.MachinePuid)+" Result="+string.Format("0x{0:X}", result.Result)+")";
        }

        public static string MachinePuidResultStringer(object result)
        {
            if (result is MachinePuidResult)
            {
                return MachinePuidResultStringer((MachinePuidResult)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static bool MachinePuidResultEquals(MachinePuidResult left, MachinePuidResult right)
        {
            return left.MachinePuid==right.MachinePuid &&
                left.Result==right.Result;
        }

        public static bool MachineBanHistoryEquals2S(MachineEditor.MachineBanHistory left, MachineEditor.MachineBanHistory right)
        {
            return left.MachineId==right.MachineId &&
                System.Math.Abs((left.ChangeTime-right.ChangeTime).TotalMilliseconds)<2000 &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.StartDate-right.StartDate).TotalMilliseconds)<2000 &&
                (System.Math.Abs((left.EndDate-right.EndDate).TotalMilliseconds)<2000 || (left.EndDate.Year==9999 && System.Math.Abs((left.EndDate-right.EndDate).TotalHours)<=24)) &&
                left.HashBucket==right.HashBucket;
        }

        public static MachinePuidResult[] BanMachinePuidsVerbose(Puid []machineList, uint reasonCode, DateTime banStart, DateTime banEnd)
        {
            Global.RO.Debug("Calling BanMachinePuids: MachineList={"+StringUtils.MakeCommaSeparatedList(machineList)+"}, ReasonCode="+reasonCode+" BanStart="+banStart+" BanEnd="+banEnd);
            MachinePuidResult[] ret;
            if (machineList!=null)
            {
                ret=new XMachineSoapClient().BanMachinePuids(System.Array.ConvertAll(machineList, u=>(ulong)(u)), reasonCode, banStart, banEnd);
            }
            else
            {
                ret=new XMachineSoapClient().BanMachinePuids(null, reasonCode, banStart, banEnd);
            }
            Global.RO.Debug("BanMachinePuids returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", MachinePuidResultStringer));
            return ret;
        }

        public static MachinePuidResult[] BanMachinePuidsVerbose(ulong []machineList, uint reasonCode, DateTime banStart, DateTime banEnd)
        {
            return BanMachinePuidsVerbose(System.Array.ConvertAll(machineList, u=>(Puid)(u)), reasonCode, banStart, banEnd);
        }

        // -----

        [TestGroup]
        public class Xbox360: TestNode
        {
            [TestCase, Description("Creates a machine, calls ban on it, then verifies the tables."), BVT]
            public void BanOne()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(machineEdit.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);
            }

            [TestCase, Description("Creates multiple machines, calls ban on them, then verifies the tables.")]
            [CompoundCase("7", 7)]
            [CompoundCase("Max", 100)]
            public void BanMany(TestNode self)
            {
                int numberToBan=(int)self.MyValues[0];

                //create machines
                List<MachinePuidResult> expectedRet=new List<MachinePuidResult>();
                List<ulong> puidsToBan=new List<ulong>();

                for (int i=0; i<numberToBan; ++i)
                {
                    puidsToBan.Add(XMachineTestUtil.CreateXbox360Machine());
                    expectedRet.Add(MakeMachinePuidResult(puidsToBan[i], 0));
                }

                ulong puidNotBanned=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(puidsToBan.ToArray(), 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                foreach (ulong puidBanned in puidsToBan)
                {
                    MachineEditor machineEditBanned=MachineEditor.FromId(puidBanned);
                    MachineEditor.MachineBanStatus []machineBansForBanned=machineEditBanned.GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBansForBanned=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puidBanned, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                    ValueCheck.TestAllUnordered("MachineBan rows in DB for a banned machine", expectedMachineBansForBanned, machineBansForBanned);
                }

                MachineEditor machineEditNotBanned=MachineEditor.FromId(puidNotBanned);
                MachineEditor.MachineBanStatus []machineBansForNotBanned=machineEditNotBanned.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBansForNotBanned=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB for a NOT banned machine", expectedMachineBansForNotBanned, machineBansForNotBanned);
            }

            [TestCase, Description("Attempt to ban more machines than the API can handle at once.")]
            public void BanTooMany()
            {
                //create machines
                List<ulong> puidsToBan=new List<ulong>();

                Global.RO.Debug("Creating 500 machines...");
                for (int i=0; i<500; ++i)
                {
                    MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
                    puidsToBan.Add(mach.Id);
                }

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpecting404(delegate{BanMachinePuidsVerbose(puidsToBan.ToArray(), 0x80000001, banStart, System.DateTime.MaxValue);});

                //verify the db
                foreach (ulong puidBanned in puidsToBan)
                {
                    MachineEditor machineEditBanned=MachineEditor.FromId(puidBanned);
                    MachineEditor.MachineBanStatus []actualMachineBans=machineEditBanned.GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                    ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
                }
            }

            [TestCase, Description("Calls ban on no machines.")]
            public void BanNone()
            {
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[0], 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[0], ret, MachinePuidResultEquals, MachinePuidResultStringer);
            }

            [TestCase, Description("Calls ban on on puid in the valid range but for a machine that doesn't exist.")]
            public void MachineDoesNotExist()
            {
                //create machine
                ulong validPuid=0xfa0010108080ffff;

                //call the ban api and verify the return
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{validPuid}, 0x80000001, System.DateTime.UtcNow, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(validPuid, 0x80004005)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(validPuid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it along with some invalid ones, then verifies the tables.")]
            public void MixedValidInvalidPlatform()
            {
                //create machine
                ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{0x12345, validPuid, 0xffffffedcba98765};

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(puids, 0x80000001, banStart, System.DateTime.MaxValue);}, "Invalid platform type");

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(validPuid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=MachineEditor.FromId(0x12345).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=MachineEditor.FromId(0xffffffedcba98765).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it along with some invalid ones, then verifies the tables.")]
            public void MixedValidInvalidPuids()
            {
                //create machine
                ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{0xfa00ffedcba98764, validPuid, 0xfa00ffedcba98765};

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(puids, 0x80000001, banStart, System.DateTime.MaxValue);

                MachinePuidResult []expectedReturn=new MachinePuidResult[]{MakeMachinePuidResult(0xfa00ffedcba98764, 0x80004005), MakeMachinePuidResult(validPuid, 0), MakeMachinePuidResult(0xfa00ffedcba98765, 0x80004005)};
                ValueCheck.TestAllUnordered("Puid errors returned", expectedReturn, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(validPuid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=MachineEditor.FromId(0x12345).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=MachineEditor.FromId(0xfa00ffedcba98765).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Pass null for the machine puids paramater.")]
            public void NullPuidsParameter()
            {
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose((Puid[])null, 0x80000001, banStart, System.DateTime.MaxValue);}, "Null array: machinePuids");
            }

            [TestCase, Description("Creates a couple machines, calls ban with duplicate puids, then verifies the tables.")]
            public void DuplicatePuidsInParameter()
            {
                //create machine
                ulong validPuid0=XMachineTestUtil.CreateXbox360Machine();
                ulong validPuid1=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{validPuid0, validPuid0, validPuid1};

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(puids, 0x80000001, banStart, System.DateTime.MaxValue);

                MachinePuidResult []expectedReturn=new MachinePuidResult[]{MakeMachinePuidResult(validPuid0, 0), MakeMachinePuidResult(validPuid1, 0)};
                ValueCheck.TestAllUnordered("Puid errors returned", expectedReturn, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(validPuid0).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid0, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=MachineEditor.FromId(validPuid1).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid1, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Re-ban machines for the same reason but various different time spans for the two different bans in conjuction with the current time.")]
            //                                                 Ban1     Ban2     Expect
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -9, -8,  -9, -8)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -9, -6,  -9, -6)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -7, -3,  -7, -3)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -6, -4,  -6, -4)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -4, -2,  -4, -2)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -2, -1,  -2, -1)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  -1, +1,  -1, +1)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -7, -3,  +1, +2,  +1, +2)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, -5,  -5, -5,  -5, -5)]

            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  -9, -8,  -9, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  -6, -4,  -6, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  -4, -3,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  -1, +1,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  +3, +4,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  +4, +6,  -5, +6)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -5, +5,  +8, +9,  -5, +9)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +0, +0,  +0, +0,  +0, +0)] //timing will make this impossible to really pull off, but leaving the case here regardless

            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  -2, -1,  -2, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  -1, +1,  -1, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +1, +2,  +1, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +2, +4,  +2, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +3, +7,  +3, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +4, +6,  +3, +7)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +6, +9,  +3, +9)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +8, +9,  +3, +9)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +7,  +5, +5,  +3, +7)]

            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -9, -8,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -6, -4,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -4, -3,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  -1, +1,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +3, +4,  -5, +5,  -5, +5)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +4, +6,  -5, +5,  -5, +6)]
            [CompoundCase("Ban1={0} to {1}, Ban2={2} to {3}",  +8, +9,  -5, +5,  -5, +9)]
            public void BanOneMachineTwiceSameReasonVariousTimes(TestNode self)
            {
                //figure out the date ranges
                int ban1StartOffset=(int)self.MyValues[0];
                int ban1EndOffset=(int)self.MyValues[1];
                int ban2StartOffset=(int)self.MyValues[2];
                int ban2EndOffset=(int)self.MyValues[3];
                int expectedBanStartOffset=(int)self.MyValues[4];
                int expectedBanEndOffset=(int)self.MyValues[5];

                System.DateTime now=System.DateTime.UtcNow;
                System.DateTime ban1Start=now+new System.TimeSpan(ban1StartOffset, 0, 0, 0);
                System.DateTime ban1End=now+new System.TimeSpan(ban1EndOffset, 0, 0, 0);
                System.DateTime ban2Start=now+new System.TimeSpan(ban2StartOffset, 0, 0, 0);
                System.DateTime ban2End=now+new System.TimeSpan(ban2EndOffset, 0, 0, 0);
                System.DateTime expectedBanStart=now+new System.TimeSpan(expectedBanStartOffset, 0, 0, 0);
                System.DateTime expectedBanEnd=now+new System.TimeSpan(expectedBanEndOffset, 0, 0, 0);

                //create machine and set up the initial ban row for it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                Global.RO.Debug("Adding machine puid ban to db: 0x80000001, "+ban1Start+" through "+ban1End);
                mach.BanMachine(unchecked((int)0x80000001), ban1Start, ban1End);

                //call the ban api and verify the return
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, ban2Start, ban2End);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), expectedBanStart, expectedBanEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Bans several machines with different times for the same reason, then ban them all in a batch for a the same reason and a different range.")]
            public void BanSeveralTwiceSameReasonDifferentTimes()
            {
                //create machines
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //ban them the first time
                System.DateTime now=System.DateTime.UtcNow;
                BanMachinePuidsVerbose(new ulong[]{mach0.Id}, 0x80000001, now-new System.TimeSpan(5, 0, 0, 0), System.DateTime.MaxValue);
                BanMachinePuidsVerbose(new ulong[]{mach1.Id}, 0x80000001, now, now+new System.TimeSpan(50, 0, 0, 0));
                BanMachinePuidsVerbose(new ulong[]{mach2.Id}, 0x80000001, now, now+new System.TimeSpan(5, 0, 0, 0));

                //ban them the second time and verify the return
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{mach0.Id, mach1.Id, mach2.Id}, 0x80000001, now, now+new System.TimeSpan(10, 0, 0, 0));

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach0.Id, 0), MakeMachinePuidResult(mach1.Id, 0), MakeMachinePuidResult(mach2.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []machineBans0=mach0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans1=mach1.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans2=mach2.GetAllMachineBans();

                MachineEditor.MachineBanStatus []expectedMachineBans0=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0x80000001), now-new System.TimeSpan(5, 0, 0, 0), System.DateTime.MaxValue)};
                MachineEditor.MachineBanStatus []expectedMachineBans1=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0x80000001), now, now+new System.TimeSpan(50, 0, 0, 0))};
                MachineEditor.MachineBanStatus []expectedMachineBans2=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach2.Id, unchecked((int)0x80000001), now, now+new System.TimeSpan(10, 0, 0, 0))};

                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans0, machineBans0);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans1, machineBans1);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans2, machineBans2);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a past date, then verifies the tables.")]
            [CompoundCase("StartPast", 3)]
            [CompoundCase("StartAndEndPast", -1)]
            public void BanPast(TestNode self)
            {
                System.DateTime startDate=System.DateTime.UtcNow+new System.TimeSpan(-10, 0, 0, 0);
                System.DateTime endDate=System.DateTime.UtcNow+new System.TimeSpan((int)self.MyValues[0], 0, 0, 0);

                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify the return
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, startDate, endDate);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), startDate, endDate)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a date.")]
            [CompoundCase("BadStart",       1,    9999, "Invalid BanStart")]
            [CompoundCase("BadEnd",         9999, 1,    "BanEnd:1/1/0001 12:00:00 AM < BanStart:1/1/9999 12:00:00 AM")]
            [CompoundCase("BadStartBadEnd", 1,    2,    "Invalid BanStart")]
            [CompoundCase("EndBeforeStart", 2110, 2100, "BanEnd:1/1/2100 12:00:00 AM < BanStart:1/1/2110 12:00:00 AM")]
            public void InvalidDates(TestNode self)
            {
                System.DateTime banStart=new System.DateTime((int)self.MyValues[0], 1, 1);
                System.DateTime banEnd=new System.DateTime((int)self.MyValues[1], 1, 1);
                string expectedError=(string)self.MyValues[2];

                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, banEnd);}, expectedError);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it with an invalid code.")]
            public void InvalidBanCode()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid}, 13, banStart, System.DateTime.MaxValue);}, "Invalid ReasonCode");

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it several times with different reasons each time, then verifies the tables.")]
            public void BanOneDifferentReasons()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api and verify return
                System.DateTime now=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0xFFFF0001, now-new System.TimeSpan(10, 0, 0, 0), now+new System.TimeSpan(20, 0, 0, 0));
                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //call the ban api and verify return
                ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0xFFFF0002, now+new System.TimeSpan(10, 0, 0, 0), System.DateTime.MaxValue);
                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //call the ban api and verify return
                ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0xFFFF0003, now, now+new System.TimeSpan(10, 0, 0, 0));
                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();

                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(puid, unchecked((int)0xFFFF0001), now-new System.TimeSpan(10, 0, 0, 0), now+new System.TimeSpan(20, 0, 0, 0)),
                    new MachineEditor.MachineBanStatus(puid, unchecked((int)0xFFFF0002), now+new System.TimeSpan(10, 0, 0, 0), System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(puid, unchecked((int)0xFFFF0003), now, now+new System.TimeSpan(10, 0, 0, 0))};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates several machines, calls ban on them a couple times for different reasons, then verifies the tables.")]
            public void BanSeveralDifferentReasons()
            {
                //create machines and set up initial ban rows
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime now=System.DateTime.UtcNow;
                Global.RO.Debug("Adding machine puid ban to db: 0xFFFF0001, "+now+" through "+(now+new System.TimeSpan(5, 0, 0, 0)));
                mach0.BanMachine(unchecked((int)0xFFFF0001), now, now+new System.TimeSpan(5, 0, 0, 0));
                Global.RO.Debug("Adding machine puid ban to db: 0xFFFF0002, "+now+" through "+System.DateTime.MaxValue);
                mach1.BanMachine(unchecked((int)0xFFFF0002), now, System.DateTime.MaxValue);

                //call the ban api on all the machines and verify return
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{mach0.Id, mach1.Id, mach2.Id}, 0xFFFF0003, now, now+new System.TimeSpan(20, 0, 0, 0));

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach0.Id, 0), MakeMachinePuidResult(mach1.Id, 0), MakeMachinePuidResult(mach2.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []machineBans0=mach0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans1=mach1.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans2=mach2.GetAllMachineBans();

                MachineEditor.MachineBanStatus []expectedMachineBans0=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0xFFFF0001), now, now+new System.TimeSpan(5, 0, 0, 0)),
                    new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0xFFFF0003), now, now+new System.TimeSpan(20, 0, 0, 0))};
                MachineEditor.MachineBanStatus []expectedMachineBans1=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0xFFFF0002), now, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0xFFFF0003), now, now+new System.TimeSpan(20, 0, 0, 0))};
                MachineEditor.MachineBanStatus []expectedMachineBans2=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach2.Id, unchecked((int)0xFFFF0003), now, now+new System.TimeSpan(20, 0, 0, 0))};

                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans0, machineBans0);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans1, machineBans1);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans2, machineBans2);
            }

            [TestCase, Description("Ban an old-style xbox360 machine that has not yet been migrated to the new name lookup table.")]
            public void LegacyMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.CreateLegacyXbox360();

                //call the api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates two consoles that share the same console id, calls ban on the puid for one, then verifies the tables.")]
            public void BanOneDuplicateConsole()
            {
                //create machines
                MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

                //call API and verify return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{machA.Id}, 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(machA.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify DB
                MachineEditor.MachineBanStatus []actualMachineBans=machA.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(machA.Id, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                actualMachineBans=machB.GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Verify the history tables are being written to correctly.")]
            public void History()
            {
                //create machine
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                ulong puid1=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api on both for reason 1
                System.DateTime ban0Start=System.DateTime.UtcNow;
                System.DateTime ban0End=System.DateTime.UtcNow+new System.TimeSpan(5, 0, 0, 0);
                BanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x80000001, ban0Start, ban0End);
                System.DateTime ban0ChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the ban api on one again for reason 1, later date
                System.DateTime ban1Start=System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0);
                System.DateTime ban1End=System.DateTime.MaxValue;
                BanMachinePuidsVerbose(new ulong[]{puid0}, 0x80000001, ban1Start, ban1End);
                System.DateTime ban1ChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the ban api on the other for reason 2
                System.DateTime ban2Start=System.DateTime.UtcNow;
                System.DateTime ban2End=System.DateTime.MaxValue;
                BanMachinePuidsVerbose(new ulong[]{puid1}, 0x80000002, ban2Start, ban2End);
                System.DateTime ban2ChangeTime=System.DateTime.UtcNow;

                //verify the db for machine0
                MachineEditor.MachineBanHistory []actualHistories0=MachineEditor.FromId(puid0).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedHistories0=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid0, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new MachineEditor.MachineBanHistory(puid0, ban1ChangeTime, unchecked((int)0x80000001), ban1Start, ban1End)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistories0, actualHistories0, MachineBanHistoryEquals2S);
                ValueCheck.Test("ConsoleBanHistory rows for machine0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puid0).ConsoleId).GetAllConsoleBanHistories().Length);

                //verify the db for machine1
                MachineEditor.MachineBanHistory []actualHistories1=MachineEditor.FromId(puid1).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedHistories1=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid1, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new MachineEditor.MachineBanHistory(puid1, ban2ChangeTime, unchecked((int)0x80000002), ban2Start, ban2End)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistories1, actualHistories1, MachineBanHistoryEquals2S);
                ValueCheck.Test("ConsoleBanHistory rows for machine1", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puid1).ConsoleId).GetAllConsoleBanHistories().Length);
            }
        }; //class Xbox360


        [TestGroup]
        public class PC
        {
            [TestCase, Description("Creates a machine, calls ban on it, then verifies the tables."), BVT]
            public void BanOne()
            {
                //create voucher and machine
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                BanPcTokens.VerifySimpleBanRows(puid, voucherHash);
            }

            [TestCase, Description("Creates several machines, calls ban on them, then verifies the tables.")]
            public void BanMultiple()
            {
                int createCount=5;

                //create vouchers and machines.  we do this directly here because hitting passport for 100 tickets is not desirable.
                string []vouchers=new string[createCount];
                byte [][]voucherHashes=new byte [createCount][];
                ulong []puids=new ulong[createCount];

                for (int i=0; i<createCount; ++i)
                {
                    vouchers[i]=XMachineTestUtil.CreateUnlimitedPCVoucher();
                    voucherHashes[i]=TokendbWS.GetHashForPanoramaVoucher(vouchers[i]);
                    puids[i]=MachineEditor.CreateOrUseExistingPCName(vouchers[i], (ulong)i, MachineEditor.GetCachedPassportId()).Id;
                }

                //call api and verify
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(puids, 0x8015190D, banStart, System.DateTime.MaxValue);

                MachinePuidResult []expectedRet=new MachinePuidResult[createCount];
                for (int i=0; i<createCount; ++i)
                {
                    expectedRet[i]=MakeMachinePuidResult(puids[i], 0);
                }

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify db
                for (int i=0; i<createCount; ++i)
                {
                    BanPcTokens.VerifySimpleBanRows(puids[i], voucherHashes[i]);
                }
            }

            [TestCase, Description("Creates multiple machines from the same voucher, calls ban on one machine (which should ban the voucher and all other machines), then verifies the tables.")]
            public void OneVoucherMultipleMachines()
            {
                //create voucher and machines
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid0=XMachineTestUtil.CreatePCMachine(voucher);
                ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);
                ulong puid2=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid0}, 0x8015190D, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid0, 0), MakeMachinePuidResult(puid1, 0), MakeMachinePuidResult(puid2, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                BanPcTokens.VerifySimpleBanRows(puid0, voucherHash);
                BanPcTokens.VerifySimpleBanRows(puid1, voucherHash);
                BanPcTokens.VerifySimpleBanRows(puid2, voucherHash);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a reason other than the only reason PC may currently be banned for, then verifies the tables.")]
            public void BadPcBanReason()
            {
                //create voucher and machine
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid}, 0x80151337, banStart, System.DateTime.MaxValue);}, "PC Bans must be for Reason 0x8015190D");

                //verify the db
                BanPcTokens.VerifyNotBanned(puid, voucherHash);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a start time in the future which is not allowed for PCs, then verifies the tables.")]
            public void FutureBan()
            {
                //create voucher and machine
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow+new System.TimeSpan(7, 0, 0, 0);
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, banStart, System.DateTime.MaxValue);}, "PC Bans must start before now");

                //verify the db
                BanPcTokens.VerifyNotBanned(puid, voucherHash);
            }

            [TestCase, Description("Creates a machine, calls ban on it with an end time that is not the end of time which is not allowed for PCs, then verifies the tables.")]
            public void TemporaryBan()
            {
                //create voucher and machine
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, banStart, banStart+new System.TimeSpan(5, 0, 0, 0));}, "PC Bans must be permanent");

                //verify the db
                BanPcTokens.VerifyNotBanned(puid, voucherHash);
            }
        }; //class PC


        [TestGroup]
        public class Phone
        {
            [TestCase, Description("Creates a machine, calls ban on it, then verifies the tables."), BVT]
            public void BanOne()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(machineEdit.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);
            }

            [TestCase, Description("Creates several machines, calls ban on them, then verifies the tables.")]
            public void BanMultiple()
            {
                int createCount=5;

                //create machines
                ulong []puids=new ulong[createCount];

                for (int i=0; i<createCount; ++i)
                {
                    puids[i]=XMachineTestUtil.CreatePhoneMachine();
                }

                //call api and verify
                System.DateTime banStart=System.DateTime.UtcNow;
                MachinePuidResult []ret=BanMachinePuidsVerbose(puids, 0x80000001, banStart, System.DateTime.MaxValue);

                MachinePuidResult []expectedRet=new MachinePuidResult[createCount];
                for (int i=0; i<createCount; ++i)
                {
                    expectedRet[i]=MakeMachinePuidResult(puids[i], 0);
                }

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify db
                for (int i=0; i<createCount; ++i)
                {
                    MachineEditor machineEdit=MachineEditor.FromId(puids[i]);
                    MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puids[i], unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                    ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
                }
            }

            [TestCase, Description("Creates a machine, calls ban on it with a start time in the future, then verifies the tables.")]
            public void FutureBan()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow+new System.TimeSpan(7, 0, 0, 0);
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, System.DateTime.MaxValue);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a start and end date in the past, then verifies the tables.")]
            public void ExpiredBan()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow-new System.TimeSpan(7, 0, 0, 0);
                System.DateTime banEnd=System.DateTime.UtcNow-new System.TimeSpan(5, 0, 0, 0);
                MachinePuidResult []ret=BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, banEnd);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor machineEdit=MachineEditor.FromId(puid);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }
        }; //class Phone


        [TestGroup]
        public class Mixed
        {
            [TestCase]
            public void Xbox360AndPC()
            {
                //create machines
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();

                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);

                //call api
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D, banStart, System.DateTime.MaxValue);}, "Mixed PlatformType");

                //verify the db
                BanPcTokens.VerifyNotBanned(puid1, voucherHash);

                MachineEditor machineEdit0=MachineEditor.FromId(puid0);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase]
            public void Xbox360AndPhone()
            {
                //create machines
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                ulong puid1=XMachineTestUtil.CreatePhoneMachine();

                //call api
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D, banStart, System.DateTime.MaxValue);}, "Mixed PlatformType");

                //verify the db
                foreach (ulong puid in new ulong[]{puid0, puid1})
                {
                    MachineEditor machineEdit=MachineEditor.FromId(puid);
                    MachineEditor.MachineBanStatus []actualMachineBans=machineEdit.GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                    ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
                }
            }

            [TestCase]
            public void PCAndPhone()
            {
                //create machines
                ulong puid0=XMachineTestUtil.CreatePhoneMachine();

                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);

                //call api
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D, banStart, System.DateTime.MaxValue);}, "Mixed PlatformType");

                //verify the db
                BanPcTokens.VerifyNotBanned(puid1, voucherHash);

                MachineEditor machineEdit0=MachineEditor.FromId(puid0);
                MachineEditor.MachineBanStatus []actualMachineBans=machineEdit0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }
        }; //class Mixed
    } //class BanMachinePuids
}
