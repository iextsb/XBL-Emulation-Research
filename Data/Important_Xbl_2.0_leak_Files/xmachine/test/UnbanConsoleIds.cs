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
    /// <summary> Tests for calling the UnbanConsoleIds. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class UnbanConsoleIds: TestNode
    {
        public static ConsoleIdResult MakeConsoleIdResult(string consoleId, uint result)
        {
            ConsoleIdResult r=new ConsoleIdResult();
            r.ConsoleId = consoleId;
            r.Result    = result;
            return r;
        }

        public static string ConsoleIdResultStringer(ConsoleIdResult result)
        {
            return "ConsoleIdResult(ConsoleId="+result.ConsoleId+" Result="+string.Format("0x{0:X}", result.Result)+")";
        }

        public static string ConsoleIdResultStringer(object result)
        {
            if (result is ConsoleIdResult)
            {
                return ConsoleIdResultStringer((ConsoleIdResult)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static bool ConsoleIdResultEquals(ConsoleIdResult left, ConsoleIdResult right)
        {
            return left.ConsoleId==right.ConsoleId &&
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

        public static bool ConsoleBanHistoryEquals2S(ConsoleBanEditor.ConsoleBanHistory left, ConsoleBanEditor.ConsoleBanHistory right)
        {
            return left.ConsoleId==right.ConsoleId &&
                System.Math.Abs((left.ChangeTime-right.ChangeTime).TotalMilliseconds)<2000 &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.StartDate-right.StartDate).TotalMilliseconds)<2000 &&
                (System.Math.Abs((left.EndDate-right.EndDate).TotalMilliseconds)<2000 || (left.EndDate.Year==9999 && System.Math.Abs((left.EndDate-right.EndDate).TotalHours)<=24)) &&
                left.HashBucket==right.HashBucket;
        }

        public static void VerifyUnbannedMachineRow(string cid, ulong puid, uint reason, System.DateTime startDate, System.DateTime endDate)
        {
            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)reason), startDate, endDate)};
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);
        }

        public static ConsoleIdResult[] UnbanConsoleIdsVerbose(string []consoleList, uint reasonCode)
        {
            Global.RO.Debug("Calling UnbanConsoleIds: ConsoleList={"+StringUtils.MakeCommaSeparatedList(consoleList)+"}, ReasonCode="+string.Format("0x{0:X}",reasonCode));
            ConsoleIdResult[] ret=new XMachineSoapClient().UnbanConsoleIds(consoleList, reasonCode);
            Global.RO.Debug("UnbanConsoleIds returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", ConsoleIdResultStringer));
            return ret;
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
            [TestCase, Description("Creates a console, console bans it, console unbans it, then verifies the tables."), BVT]
            public void UnbanOneExisting()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Calls unban for a valid console id that hasn't been created yet but has a valid console ban, then verifies the tables."), BVT]
            public void UnbanOneNotExisting()
            {
                //generate machine id and ban it
                string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

                System.DateTime banStart=System.DateTime.UtcNow;
                ConsoleBanEditor cbe=ConsoleBanEditor.FromConsoleId(cid);
                cbe.BanConsole(unchecked((int)0x80000001), banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{cid}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=cbe.GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

                ValueCheck.Test("MachinePuid exists", 0, UodbWS.ExecuteSQLSelectCount("select count(*) from t_machines where vc_serial_num='"+cid+"'"));
            }

            [TestCase, Description("Creates a console, and calls console unban on it even though it's not banned, then verifies the tables.")]
            public void UnbanNotBanned()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001);

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
            }

            [TestCase, Description("Creates a console, bans it, calls unban on it explicitely as uppercase, then verifies the tables.")]
            public void UnbanOneUppercase()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId.ToUpper()}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Creates a console, bans it, calls unban on it explicitely as lowercase, then verifies the tables.")]
            public void BanOneLowercase()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId.ToLower()}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer); //NOTE: We expect all return values to be upper case.

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Creates a console and bans it, calls unban on it and a non-existing but valid one, then verifies the tables.")]
            public void MixedExistingAndNonExisting()
            {
                //create machine and generate an ad and ban them
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId, cid}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId, cid}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0), MakeConsoleIdResult(cid, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banStart, banEnd);

                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);
            }

            [TestCase, Description("Creates multiple machines and bans them, calls unban on them, then verifies the tables.")]
            [CompoundCase("7", 7)]
            [CompoundCase("Max", 100)]
            public void UnbanMany(TestNode self)
            {
                int numberToBan=(int)self.MyValues[0];

                //create machines
                List<MachineEditor> machs=new List<MachineEditor>();
                List<string> cids=new List<string>();
                List<ConsoleIdResult> expectedRet=new List<ConsoleIdResult>();

                for (int i=0; i<numberToBan; ++i)
                {
                    machs.Add(MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine()));
                    cids.Add(machs[i].ConsoleId);
                    expectedRet.Add(MakeConsoleIdResult(cids[i], 0));
                }

                MachineEditor machNotUnbanned=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //ban them
                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(cids.ToArray(), 0x80000001, banStart);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{machNotUnbanned.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(cids.ToArray(), 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", expectedRet.ToArray(), ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

               //verify db
               for (int i=0; i<numberToBan; ++i)
               {
                   VerifyUnbannedMachineRow(cids[i], machs[i].Id, 0x80000001, banStart, banEnd);
               }

               BanConsoleIds.VerifyOneMachineOneConsoleBanRow(machNotUnbanned.ConsoleId, machNotUnbanned.Id, 0x80000001, banStart);
            }

            [TestCase, Description("Attempt to unban more consoles than the API can handle at once.")]
            public void UnbanTooMany()
            {
                //create machines
                List<string> cidsToUnban=new List<string>();

                Global.RO.Debug("Creating 500 machines...");
                for (int i=0; i<500; ++i)
                {
                    MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
                    cidsToUnban.Add(mach.ConsoleId);
                }

                //call the api and verify the return
                XMachineTestUtil.ExecuteCallExpecting404(delegate{UnbanConsoleIdsVerbose(cidsToUnban.ToArray(), 0x80000001);});
            }

            [TestCase, Description("Calls unban on no consoles.")]
            public void UnbanNone()
            {
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[0], 0x80000001);

                ValueCheck.TestAllUnordered("Values returned", new ConsoleIdResult[0], ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
            }

            [TestCase, Description("Calls unban passing null for console ID.")]
            public void UnbanNullConsoleIDsParameter()
            {
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(null, 0x80000001);}, "Null array: consoleIds");
            }

            [TestCase, Description("Valid console IDs, but one entry in array is null.")]
            public void UnbanNullConsoleIdInArray()
            {
                //create machines and  ban them
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach1.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(new string[]{mach0.ConsoleId, null, mach1.ConsoleId}, 0x80000001);}, "Null element in: consoleIds");

                //verify the db
                foreach (MachineEditor mach in new MachineEditor[]{mach0, mach1})
                {
                    BanConsoleIds.VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, banStart);
                }
            }

            [TestCase, Description("Unban a list of mostly invalid console IDs with one valid one mixed in.")]
            public void InvalidConsoleIDs()
            {
                //create one valid machine and some invalid strings for others
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                string totallyInvalid0="";
                string totallyInvalid1=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomString(15);
                string totallyInvalid2=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomString(25);
                string totallyInvalid3="';drop table t_machine_banned_console_id; select '";
                string almostValid0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine()).ConsoleId;
                almostValid0=almostValid0.Substring(0, 14)+(almostValid0[14]=='0'?"9":"0"); // F@$%ing C# doesn't allow this: almostValid0[15]=(almostValid0[15]=='0'?'9':'0');
                string almostValid1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine()).ConsoleId+"X";
                string almostValid2=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine()).ConsoleId;
                almostValid2=almostValid2.Substring(0, 2)+" "+almostValid2.Substring(3,12); //F@$%ing C# doesn't allow this: almostValid2[2]=' ';
                string []cids=new string[]{totallyInvalid0, totallyInvalid1, totallyInvalid2, totallyInvalid3, mach.ConsoleId, almostValid0, almostValid1, almostValid2};

                //ban them
                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(cids, 0x80000001);}, "Invalid ConsoleId");

                //verify the db
                BanConsoleIds.VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, banStart);
            }

            [TestCase, Description("Same console ID is passed twice in the parameter.")]
            public void DuplicateConsoleIDsInParameter()
            {
                //create machine and ban them
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach1.ConsoleId}, 0x80000001, banStart);

                //call the api and verify the return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach0.ConsoleId.ToUpper(), mach0.ConsoleId.ToLower(), mach1.ConsoleId}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach0.ConsoleId, 0), MakeConsoleIdResult(mach1.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                VerifyUnbannedMachineRow(mach0.ConsoleId, mach0.Id, 0x80000001, banStart, banEnd);
                VerifyUnbannedMachineRow(mach1.ConsoleId, mach1.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Creates a console, console bans it in the future, then unbans it, then verifies the tables.")]
            public void UnbanFutureBan()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime banStart=System.DateTime.UtcNow+new System.TimeSpan(7, 0, 0, 0);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banEnd, banEnd);
            }

            [TestCase, Description("Creates a console and bans it for multiple reasons, then unbans one of those reasons.")]
            public void BanMultipleReasonsUnbanOneReason()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime ban1Start=System.DateTime.UtcNow;
                System.DateTime ban2Start=System.DateTime.UtcNow;
                System.DateTime ban3Start=System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0);
                System.DateTime ban4Start=System.DateTime.UtcNow-new System.TimeSpan(3, 0, 0, 0);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, ban1Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000002, ban2Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000003, ban3Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000004, ban4Start);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify returned
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000002);
                System.DateTime banEnd=System.DateTime.UtcNow;

                //verify db
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[]{
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0x80000001), ban1Start),
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0x80000003), ban3Start),
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0x80000004), ban4Start)};
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans());

                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), ban1Start, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000002), ban2Start, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000003), ban3Start, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000004), ban4Start, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, mach.GetAllMachineBans(), MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a console and bans it for multiple reasons, then unbans one of all reasons.")]
            public void BanMultipleReasonsSpecialUnbanAllReasons()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime ban1Start=System.DateTime.UtcNow;
                System.DateTime ban2Start=System.DateTime.UtcNow;
                System.DateTime ban3Start=System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0);
                System.DateTime ban4Start=System.DateTime.UtcNow-new System.TimeSpan(3, 0, 0, 0);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, ban1Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000002, ban2Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000003, ban3Start);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000004, ban4Start);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify returned
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0);
                System.DateTime banEnd=System.DateTime.UtcNow;

                //verify db
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans());

                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000001), ban1Start, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000002), ban2Start, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000003), banEnd, banEnd),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0x80000004), ban4Start, banEnd)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, mach.GetAllMachineBans(), MachineBanStatusEqualsLeniently);
            }

            [TestCase, Description("Creates a machine, calls unban on it with an invalid code.")]
            public void InvalidBanCode()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 13);}, "Invalid ReasonCode");
            }

            [TestCase, Description("Ban an old-style xbox360 machine that has not yet been migrated to the new name lookup table, then unban it.")]
            public void LegacyMachine()
            {
                //create machine and ban it
                MachineEditor mach=MachineEditor.CreateLegacyXbox360();

                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(mach.ConsoleId, mach.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Creates two consoles that share the same console id, calls ban on the console id, then calln unban and verifies the tables.")]
            public void BanDuplicateConsole()
            {
                //create machines
                MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

                //call API and verify return
                System.DateTime banStart=System.DateTime.UtcNow;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{machA.ConsoleId}, 0x80000001, banStart);

                System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

                //call the unban api and verify return
                ConsoleIdResult []ret=UnbanConsoleIdsVerbose(new string[]{machA.ConsoleId}, 0x80000001);
                System.DateTime banEnd=System.DateTime.UtcNow;

                ValueCheck.TestAllUnordered("UnbanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(machA.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyUnbannedMachineRow(machA.ConsoleId, machA.Id, 0x80000001, banStart, banEnd);
                VerifyUnbannedMachineRow(machB.ConsoleId, machB.Id, 0x80000001, banStart, banEnd);
            }

            [TestCase, Description("Verify the history tables are being written to correctly.")]
            public void History()
            {
                //create machine
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                string cid0=MachineEditor.FromId(puid0).ConsoleId;
                ulong puid1=XMachineTestUtil.CreateXbox360Machine();
                string cid1=MachineEditor.FromId(puid1).ConsoleId;

                //call the ban api on both for reason 1, then on one for reason 2
                System.DateTime banStart=System.DateTime.UtcNow;
                System.DateTime banEnd=System.DateTime.MaxValue;
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{cid0, cid1}, 0x80000001, banStart);
                BanConsoleIds.BanConsoleIdsVerbose(new string[]{cid0}, 0x80000002, banStart);
                System.DateTime banChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the unban api on both for reason 1
                UnbanConsoleIdsVerbose(new string[]{cid0, cid1}, 0x80000001);
                System.DateTime unban0Time=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the unban api on one again for reason 2
                UnbanConsoleIdsVerbose(new string[]{cid0}, 0x80000002);
                System.DateTime unban1Time=System.DateTime.UtcNow;

                //verify the db for machine0
                MachineEditor.MachineBanHistory []actualMachineHistories0=MachineEditor.FromId(puid0).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedMachineHistories0=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid0, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid0, banChangeTime, unchecked((int)0x80000002), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid0, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time),
                    new MachineEditor.MachineBanHistory(puid0, unban1Time, unchecked((int)0x80000002), unban1Time, unban1Time)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedMachineHistories0, actualMachineHistories0, MachineBanHistoryEquals2S);

                ConsoleBanEditor.ConsoleBanHistory []actualConsoleHistories0=ConsoleBanEditor.FromConsoleId(cid0).GetAllConsoleBanHistories();
                ConsoleBanEditor.ConsoleBanHistory []expectedConsoleHistories0=new ConsoleBanEditor.ConsoleBanHistory[]{
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, banChangeTime, unchecked((int)0x80000002), banStart, banEnd),
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time),
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, unban1Time, unchecked((int)0x80000002), unban1Time, unban1Time)};
                ValueCheck.TestAllUnordered("ConsoleBanHistory rows", expectedConsoleHistories0, actualConsoleHistories0, ConsoleBanHistoryEquals2S);

                //verify the db for machine1
                MachineEditor.MachineBanHistory []actualMachineHistories1=MachineEditor.FromId(puid1).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedMachineHistories1=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid1, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new MachineEditor.MachineBanHistory(puid1, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedMachineHistories1, actualMachineHistories1, MachineBanHistoryEquals2S);

                ConsoleBanEditor.ConsoleBanHistory []actualConsoleHistories1=ConsoleBanEditor.FromConsoleId(cid1).GetAllConsoleBanHistories();
                ConsoleBanEditor.ConsoleBanHistory []expectedConsoleHistories1=new ConsoleBanEditor.ConsoleBanHistory[]{
                    new ConsoleBanEditor.ConsoleBanHistory(cid1, banChangeTime, unchecked((int)0x80000001), banStart, banEnd),
                    new ConsoleBanEditor.ConsoleBanHistory(cid1, unban0Time, unchecked((int)0x80000001), unban0Time, unban0Time)};
                ValueCheck.TestAllUnordered("ConsoleBanHistory rows", expectedConsoleHistories1, actualConsoleHistories1, ConsoleBanHistoryEquals2S);
            }
        }; //class Xbox360

        [TestCase, Description("Attempt to unban a PC console ID.  It should not work.")]
        public void PcConsoleId()
        {
            //create voucher and machine and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            string cid=MachineEditor.FromId(puid).ConsoleId;

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});

            //call the unban api
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(new string[]{cid}, 0x8015190D);}, "Invalid Non-Xbox360 ConsoleId: PC.");

            //verify the db
            BanPcTokens.VerifySimpleBanRows(puid, voucherHash);
        }

        [TestCase, Description("Attempt to unban a Phone console ID.  It should not work.")]
        public void PhoneConsoleId()
        {
            //create voucher and machine and ban it
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            string cid=MachineEditor.FromId(puid).ConsoleId;

            System.DateTime banStart=System.DateTime.UtcNow;
            BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{puid}, 0x8015190D, banStart, System.DateTime.MaxValue);

            //call the unban api
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanConsoleIdsVerbose(new string[]{cid}, 0x8015190D);}, "Invalid Non-Xbox360 ConsoleId: WM.");

            //verify the db
            MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x8015190D), banStart, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
        }
    }
}
