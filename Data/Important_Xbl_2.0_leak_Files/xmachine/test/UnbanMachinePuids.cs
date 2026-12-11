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
    /// <summary> Tests for calling the UnbanMachinePuids. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class UnbanMachinePuids : TestNode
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

        public static MachinePuidResult[] UnbanMachinePuidsVerbose(Puid []machineList, uint reasonCode)
        {
            Global.RO.Debug("Calling UnbanMachinePuids: MachineList={"+StringUtils.MakeCommaSeparatedList(machineList)+"}, ReasonCode="+reasonCode);
            MachinePuidResult[] ret;
            if (machineList!=null)
            {
                ret=new XMachineSoapClient().UnbanMachinePuids(System.Array.ConvertAll(machineList, u=>(ulong)(u)), reasonCode);
            }
            else
            {
                ret=new XMachineSoapClient().UnbanMachinePuids(null, reasonCode);
            }
            Global.RO.Debug("UnbanMachinePuids returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", MachinePuidResultStringer));
            return ret;
        }

        public static MachinePuidResult[] UnbanMachinePuidsVerbose(ulong []machineList, uint reasonCode)
        {
            return UnbanMachinePuidsVerbose(System.Array.ConvertAll(machineList, u=>(Puid)(u)), reasonCode);
        }

        //same as default .Equals, but this allows for 5 second time differences rather than 10ms.
        public static bool MachineBanStatusEqualsLeniently(MachineEditor.MachineBanStatus left, MachineEditor.MachineBanStatus right)
        {
            return left.MachineId==right.MachineId &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.StartDate-right.StartDate).TotalMilliseconds)<DATE_COMPARISON_LENIENCY_MS &&
                System.Math.Abs((left.EndDate-right.EndDate).TotalMilliseconds)<DATE_COMPARISON_LENIENCY_MS &&
                left.HashBucket==right.HashBucket;
        }

        const int DATE_COMPARISON_LENIENCY_MS=4000;
        const int BAN_UNBAN_DELAY=DATE_COMPARISON_LENIENCY_MS+2000;

        // -----

        [TestGroup, AsyncGroup(1, 0), AsyncThreadCount(8)]
        public class Xbox360: TestNode
        {
            [TestCase, Description("Ban a machine by puid then call unban on it."), BVT]
            public void UnbanOneMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

                //ban
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //unban and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals);

                //verify ban tables in db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

                //verify tgt revocation and key reset
                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDate, mach.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKey, mach.GetEncryptedKey());
            }

            [TestCase, Description("Call unban on a machine that's not banned.")]
            public void UnbanOneMachineNotBanned()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

                System.Threading.Thread.Sleep(250); //to spread apart the key reset date of now apart from the time of the call which should reset it

                //unban and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals);

                //verify ban tables in db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);

                //It doesn't really matter whether or not the tgt is revoked and key reset in this case.  It happens that it is.
                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDate, mach.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKey, mach.GetEncryptedKey());
            }

            [TestCase, Description("Ban a machine for two reasons, then call unban for one of the reasons.")]
            public void BanOneMachineTwoReasonsUnbanOneReason()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //ban
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, banStart, System.DateTime.MaxValue);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000002, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //unban and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals);

                //verify ban tables in db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000002), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Call unban on nothing.")]
            public void UnbanNone()
            {
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[0], 0x80000001);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[0], ret, MachinePuidResultEquals);
            }

            [TestCase, Description("Ban a machine for two reasons, then call unban with the special case \"all\" reason.")]
            public void SpecialUnbanAllOneMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

                //ban
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001, banStart, System.DateTime.MaxValue);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000002, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //unban and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals);

                //verify ban tables in db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000002), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Calls unban on on puid in the valid range but for a machine that doesn't exist.")]
            public void MachineDoesNotExistSpecificReason()
            {
                //create machine
                ulong validPuid=0xfa0010108080fffe;

                //call the ban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{validPuid}, 0x80000001);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(validPuid, 0x80004005)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);
            }

            [TestCase, Description("Calls unban on on puid in the valid range but for a machine that doesn't exist.")]
            public void MachineDoesNotExistSpecialAllReason()
            {
                //create machine
                ulong validPuid=0xfa0010108080fffd;

                //call the ban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{validPuid}, 0);

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(validPuid, 0x80004005)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);
            }

            [TestCase, Description("Calls unban on more than one machine at once.")]
            [CompoundCase("7", 7)]
            [CompoundCase("Max", 100)]
            public void UnbanMultipleMachines(TestNode self)
            {
                int numberToBan=(int)self.MyValues[0];

                //create machines
                List<MachinePuidResult> expectedRet=new List<MachinePuidResult>();
                List<ulong> puidsToUnban=new List<ulong>();

                for (int i=0; i<numberToBan; ++i)
                {
                    puidsToUnban.Add(XMachineTestUtil.CreateXbox360Machine());
                    expectedRet.Add(MakeMachinePuidResult(puidsToUnban[i], 0));
                }

                ulong puidNotUnbanned=XMachineTestUtil.CreateXbox360Machine();

                //ban them all
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(puidsToUnban.ToArray(), 0x80000001, banStart, System.DateTime.MaxValue);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puidNotUnbanned}, 0x80000001, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //unban and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(puidsToUnban.ToArray(), 0);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet.ToArray(), ret, MachinePuidResultEquals);

                //verify ban tables in db
                foreach (ulong puid in puidsToUnban)
                {
                    MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, banEnd)};
                    ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
                }

                MachineEditor.MachineBanStatus []machineBansForBanned=MachineEditor.FromId(puidNotUnbanned).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBansForBanned=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puidNotUnbanned, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB for a banned machine", expectedMachineBansForBanned, machineBansForBanned);
            }

            [TestCase, Description("Attempt to unban more machines than the API can handle at once.")]
            public void UnbanTooMany()
            {
                //create machines
                List<ulong> puidsToUnban=new List<ulong>();

                Global.RO.Debug("Creating 500 machines...");
                for (int i=0; i<500; ++i)
                {
                    MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
                    puidsToUnban.Add(mach.Id);
                }

                //call the ban api and verify the return
                XMachineTestUtil.ExecuteCallExpecting404(delegate{UnbanMachinePuidsVerbose(puidsToUnban.ToArray(), 0x80000001);});
            }

            [TestCase, Description("Creates a machine, bans it, calls ban on it along with some invalid ones, then verifies the tables.")]
            public void MixedValidInvalidPlatforms()
            {
                //create machine
                ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{0x12345, validPuid, 0xffffffedcba98765};

                //ban the valid one
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{validPuid}, 0x80000001, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(puids, 0x80000001);}, "Invalid platform type");

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(validPuid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a machine, bans it, calls ban on it along with some invalid ones, then verifies the tables.")]
            public void MixedValidInvalidPuids()
            {
                //create machine
                ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{0xfa00ffedcba98764, validPuid, 0xfa00ffedcba98765};

                //ban the valid one
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{validPuid}, 0x80000001, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(puids, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                MachinePuidResult []expectedReturn=new MachinePuidResult[]{MakeMachinePuidResult(0xfa00ffedcba98764, 0x80004005), MakeMachinePuidResult(validPuid, 0), MakeMachinePuidResult(0xfa00ffedcba98765, 0x80004005)};
                ValueCheck.TestAllUnordered("Puid errors returned", expectedReturn, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(validPuid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Pass null for the machine puids paramater.")]
            public void NullPuidsParameter()
            {
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose((Puid[])null, 0x80000001);}, "Null array: machinePuids");
            }

            [TestCase, Description("Creates a couple machines, calls unban with duplicate puids, then verifies the tables.")]
            public void DuplicatePuidsInParameter()
            {
                //create machine
                ulong validPuid0=XMachineTestUtil.CreateXbox360Machine();
                ulong validPuid1=XMachineTestUtil.CreateXbox360Machine();
                ulong []puids=new ulong[]{validPuid0, validPuid0, validPuid1};

                //ban them
                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{validPuid0, validPuid1}, 0x80000001, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(puids, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                MachinePuidResult []expectedReturn=new MachinePuidResult[]{MakeMachinePuidResult(validPuid0, 0), MakeMachinePuidResult(validPuid1, 0)};
                ValueCheck.TestAllUnordered("Puid errors returned", expectedReturn, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(validPuid0).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid0, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

                actualMachineBans=MachineEditor.FromId(validPuid1).GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(validPuid1, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a machine, creates an expired ban for it, then verifies the tables.")]
            public void UnbanExpiredBan()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //ban
                System.DateTime banStart=System.DateTime.UtcNow-new System.TimeSpan(9, 0, 0, 0);
                System.DateTime banOriginalEnd=banStart+new System.TimeSpan(3, 0, 0, 0);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, banOriginalEnd);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001);
                System.DateTime callEndTime=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), banStart, banOriginalEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a machine, creates a future ban for it, then verifies the tables.")]
            public void UnbanFutureBan()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //ban
                System.DateTime banStart=System.DateTime.UtcNow+new System.TimeSpan(9, 0, 0, 0);
                System.DateTime banOriginalEnd=banStart+new System.TimeSpan(3, 0, 0, 0);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001, banStart, banOriginalEnd);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x80000001);
                System.DateTime callEndTime=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x80000001), callEndTime, callEndTime)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a machine, calls unban on it with an invalid code.")]
            public void InvalidBanCode()
            {
                //create machine
                ulong puid=XMachineTestUtil.CreateXbox360Machine();

                //call the unban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(new ulong[]{puid}, 13);}, "Invalid ReasonCode");

                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Unban an old-style xbox360 machine that has not yet been migrated to the new name lookup table.")]
            public void LegacyMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.CreateLegacyXbox360();

                //ban them directly
                System.DateTime banStart=System.DateTime.UtcNow;
                mach.BanMachine(unchecked((int)0x80000001), banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(mach.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates two consoles that share the same console id, puid bans on both puids, then unbans one and verifies the tables.")]
            public void UnbanDuplicateConsole()
            {
                //create machines
                MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

                //ban both
                System.DateTime banStart=System.DateTime.UtcNow;
                machA.BanMachine(unchecked((int)0x80000001), banStart, System.DateTime.MaxValue);
                machB.BanMachine(unchecked((int)0x80000001), banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call API and verify return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{machB.Id}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(machB.Id, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify DB
                MachineEditor.MachineBanStatus []actualMachineBans=machA.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(machA.Id, unchecked((int)0x80000001), banStart, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

                actualMachineBans=machB.GetAllMachineBans();
                expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(machB.Id, unchecked((int)0x80000001), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Verify the history tables are being written to correctly.")]
            public void History()
            {
                //create machine
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                ulong puid1=XMachineTestUtil.CreateXbox360Machine();

                //call the ban api on both for reason 1, then on one for reason 2
                System.DateTime banStart=System.DateTime.UtcNow;
                System.DateTime banEnd=System.DateTime.MaxValue;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x80000001, banStart, banEnd);
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid0}, 0x80000002, banStart, banEnd);
                System.DateTime banChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the unban api on both for reason 1
                UnbanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x80000001);
                System.DateTime unban0Time=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the unban api on one again for reason 2
                UnbanMachinePuidsVerbose(new ulong[]{puid0}, 0x80000002);
                System.DateTime unban1Time=System.DateTime.UtcNow;

                //verify the db for machine0
                MachineEditor.MachineBanHistory []actualHistories0=MachineEditor.FromId(puid0).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedHistories0=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid0, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid0, banChangeTime, unchecked((int)0x80000002), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid0, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time),
                    new MachineEditor.MachineBanHistory(puid0, unban1Time, unchecked((int)0x80000002), unban1Time, unban1Time)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistories0, actualHistories0, MachineBanHistoryEquals2S);
                ValueCheck.Test("ConsoleBanHistory rows for machine0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puid0).ConsoleId).GetAllConsoleBanHistories().Length);

                //verify the db for machine1
                MachineEditor.MachineBanHistory []actualHistories1=MachineEditor.FromId(puid1).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedHistories1=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid1, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid1, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistories1, actualHistories1, MachineBanHistoryEquals2S);
                ValueCheck.Test("ConsoleBanHistory rows for machine1", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puid1).ConsoleId).GetAllConsoleBanHistories().Length);
            }
        }; //class Xbox360


        [TestGroup, AsyncGroup(1, 0), AsyncThreadCount(3)]
        public class PC
        {
            [TestCase, Description("Creates a machine, bans it, then calls unban on it, then verifies the tables."), BVT]
            public void UnbanOne()
            {
                //create voucher and machine and ban it
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
                System.DateTime banStart=System.DateTime.UtcNow;

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                UnbanPcTokens.VerifyUnbanned(puid, voucherHash, banStart, banEnd);
            }

            [TestCase, Description("Creates several machines, bans them, calls unban on them, then verifies the tables.")]
            public void UnbanMultiple()
            {
                int createCount=5;

                //create vouchers and machines and ban them.  we do this directly here because hitting passport for 100 tickets is not desirable.
                string []vouchers=new string[createCount];
                byte [][]voucherHashes=new byte [createCount][];
                ulong []puids=new ulong[createCount];

                for (int i=0; i<createCount; ++i)
                {
                    vouchers[i]=XMachineTestUtil.CreateUnlimitedPCVoucher();
                    voucherHashes[i]=TokendbWS.GetHashForPanoramaVoucher(vouchers[i]);
                    puids[i]=MachineEditor.CreateOrUseExistingPCName(vouchers[i], (ulong)i, MachineEditor.GetCachedPassportId()).Id;
                }

                BanPcTokens.BanPcTokensVerbose(voucherHashes);
                System.DateTime banStart=System.DateTime.UtcNow;

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call api and verify
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(puids, 0x8015190D);
                System.DateTime banEnd=System.DateTime.UtcNow;

                MachinePuidResult []expectedRet=new MachinePuidResult[createCount];
                for (int i=0; i<createCount; ++i)
                {
                    expectedRet[i]=MakeMachinePuidResult(puids[i], 0);
                }

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify db
                for (int i=0; i<createCount; ++i)
                {
                    UnbanPcTokens.VerifyUnbanned(puids[0], voucherHashes[i], banStart, banEnd);
                }
            }

            [TestCase, Description("Creates multiple machines from the same voucher, bans the voucher and machines, calls unban on one machine (which should unban the voucher and all other machines), then verifies the tables.")]
            public void OneVoucherMultipleMachines()
            {
                //create voucher and machines and ban them
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid0=XMachineTestUtil.CreatePCMachine(voucher);
                ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);
                ulong puid2=XMachineTestUtil.CreatePCMachine(voucher);

                BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
                System.DateTime banStart=System.DateTime.UtcNow;

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the ban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{puid0}, 0x8015190D);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid0, 0), MakeMachinePuidResult(puid1, 0), MakeMachinePuidResult(puid2, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                UnbanPcTokens.VerifyUnbanned(puid0, voucherHash, banStart, banEnd);
                UnbanPcTokens.VerifyUnbanned(puid1, voucherHash, banStart, banEnd);
                UnbanPcTokens.VerifyUnbanned(puid2, voucherHash, banStart, banEnd);
            }

            [TestCase, Description("Creates a machine, bans it, calls ban on it with a reason other than the only reason PC may currently be banned for, then verifies the tables.")]
            public void BadPcBanReason()
            {
                //create voucher and machine and ban them
                string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
                byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

                BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
                System.DateTime banStart=System.DateTime.UtcNow;

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the ban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x80151337);}, "PC Bans must be for Reason 0x8015190D");

                //verify the db
                UnbanPcTokens.VerifyStillBanned(puid, voucherHash, banStart);
            }
        }; //class PC


        [TestGroup, AsyncGroup(1, 0), AsyncThreadCount(8)]
        public class Phone
        {
            [TestCase, Description("Creates a machine, bans it, then calls unban on it, then verifies the tables."), BVT]
            public void UnbanOne()
            {
                //create machine and ban it
                ulong puid=XMachineTestUtil.CreatePhoneMachine();

                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify the return
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("Puid errors returned", new MachinePuidResult[]{MakeMachinePuidResult(puid, 0)}, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify the db
                MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x8015190D), banStart, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates several machines, bans them, calls unban on them, then verifies the tables.")]
            public void UnbanMultiple()
            {
                int createCount=5;

                //create machines and ban them
                ulong []puids=new ulong[createCount];

                for (int i=0; i<createCount; ++i)
                {
                    puids[i]=XMachineTestUtil.CreatePhoneMachine();
                }

                System.DateTime banStart=System.DateTime.UtcNow;
                BanMachinePuids.BanMachinePuidsVerbose(puids, 0x8015190D, banStart, System.DateTime.MaxValue);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call api and verify
                MachinePuidResult []ret=UnbanMachinePuidsVerbose(puids, 0x8015190D);
                System.DateTime banEnd=System.DateTime.UtcNow;

                MachinePuidResult []expectedRet=new MachinePuidResult[createCount];
                for (int i=0; i<createCount; ++i)
                {
                    expectedRet[i]=MakeMachinePuidResult(puids[i], 0);
                }

                ValueCheck.TestAllUnordered("Puid errors returned", expectedRet, ret, MachinePuidResultEquals, MachinePuidResultStringer);

                //verify db
                for (int i=0; i<createCount; ++i)
                {
                    MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puids[i]).GetAllMachineBans();
                    MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puids[i], unchecked((int)0x8015190D), banStart, banEnd)};
                    ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
                }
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
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D);}, "Mixed PlatformType");
            }

            [TestCase]
            public void Xbox360AndPhone()
            {
                //create machines
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                ulong puid1=XMachineTestUtil.CreatePhoneMachine();

                //call api
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D);}, "Mixed PlatformType");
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
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanMachinePuidsVerbose(new ulong[]{puid0, puid1}, 0x8015190D);}, "Mixed PlatformType");
            }
        }; //class Mixed
    }
}
