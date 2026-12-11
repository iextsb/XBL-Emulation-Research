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
    /// <summary> Test for calling the BanConsoleIds. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class BanConsoleIds: TestNode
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

        public static void VerifyOneMachineOneConsoleBanRow(string cid, ulong puid, uint reason, System.DateTime startDate)
        {
            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(cid, unchecked((int)reason), startDate)};
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)reason), startDate, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
        }

        public static ConsoleIdResult[] BanConsoleIdsVerbose(string []consoleList, uint reasonCode, DateTime banStart)
        {
            Global.RO.Debug("Calling BanConsoleIds: ConsoleList={"+StringUtils.MakeCommaSeparatedList(consoleList)+"}, ReasonCode="+string.Format("0x{0:X}",reasonCode)+" BanStart="+banStart);
            ConsoleIdResult[] ret=new XMachineSoapClient().BanConsoleIds(consoleList, reasonCode, banStart);
            Global.RO.Debug("BanConsoleIds returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", ConsoleIdResultStringer));
            return ret;
        }

        // -----

        [TestGroup]
        public class Xbox360: TestNode
        {
            [TestCase, Description("Creates a console, calls ban on it, then verifies the tables."), BVT]
            public void BanOneExisting()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Calls ban for a valid console id that hasn't been created yet, then verifies the tables."), BVT]
            public void BanOneNotExisting()
            {
                //create machine
                string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{cid}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(cid, unchecked((int)0x80000001), now)};
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

                ValueCheck.Test("MachinePuid exists", 0, UodbWS.ExecuteSQLSelectCount("select count(*) from t_machines where vc_serial_num='"+cid+"'"));
            }

            [TestCase, Description("Creates a console, calls ban on it explicitely as uppercase, then verifies the tables.")]
            public void BanOneUppercase()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId.ToUpper()}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Creates a console, calls ban on it explicitely as lowercase, then verifies the tables.")]
            public void BanOneLowercase()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId.ToLower()}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer); //NOTE: We expect all return values to be upper case.

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Creates a console, calls ban on it and a non-existing but valid one, then verifies the tables.")]
            public void MixedExistingAndNonExisting()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId, cid}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0), MakeConsoleIdResult(cid, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);

                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(cid, unchecked((int)0x80000001), now)};
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);
            }

            [TestCase, Description("Creates multiple machines, calls ban on them, then verifies the tables.")]
            [CompoundCase("7", 7)]
            [CompoundCase("Max", 100)]
            public void BanMany(TestNode self)
            {
                int numberToBan=(int)self.MyValues[0];

                //create machines
                List<MachineEditor> machsToBan=new List<MachineEditor>();
                List<string> cidsToBan=new List<string>();

                for (int i=0; i<numberToBan; ++i)
                {
                    machsToBan.Add(MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine()));
                    cidsToBan.Add(machsToBan[i].ConsoleId);
                }

                MachineEditor machNotBanned=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(cidsToBan.ToArray(), 0x80000001, now);

                ConsoleIdResult []expectedRet=new ConsoleIdResult[machsToBan.Count];
                for (int i=0; i<machsToBan.Count; ++i)
                {
                    expectedRet[i]=MakeConsoleIdResult(machsToBan[i].ConsoleId, 0);
                }

                ValueCheck.TestAllUnordered("BanConsoleIds return", expectedRet, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                foreach (MachineEditor machBanned in machsToBan)
                {
                    VerifyOneMachineOneConsoleBanRow(machBanned.ConsoleId, machBanned.Id, 0x80000001, now);
                }

                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBansForNotBanned=ConsoleBanEditor.FromConsoleId(machNotBanned.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBansForNotBanned=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBansForNotBanned, actualConsoleBansForNotBanned);

                MachineEditor.MachineBanStatus []machineBansForNotBanned=machNotBanned.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBansForNotBanned=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB for a NOT banned machine", expectedMachineBansForNotBanned, machineBansForNotBanned);
            }

            [TestCase, Description("Attempt to ban more consoles than the API can handle at once.")]
            public void BanTooMany()
            {
                //create machines
                List<string> cidsToBan=new List<string>();

                Global.RO.Debug("Creating 500 machines...");
                for (int i=0; i<500; ++i)
                {
                    MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
                    cidsToBan.Add(mach.ConsoleId);
                }

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpecting404(delegate{BanConsoleIdsVerbose(cidsToBan.ToArray(), 0x80000001, now);});

                //verify the db
                foreach (string cid in cidsToBan)
                {
                    ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
                    ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[0];
                    ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, actualConsoleBans);
                }
            }

            [TestCase, Description("Calls ban on no consoles.")]
            public void BanNone()
            {
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[0], 0x80000001, now);

                ValueCheck.TestAllUnordered("Values returned", new ConsoleIdResult[0], ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
            }

            [TestCase, Description("Calls ban passing null for console ID.")]
            public void BanNullConsoleIDsParameter()
            {
                System.DateTime now=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(null, 0x80000001, now);}, "Null array: consoleIds");
            }

            [TestCase, Description("Valid console IDs, but one entry in array is null.")]
            public void BanNullConsoleIdInArray()
            {
                //create machine
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, null, mach1.ConsoleId}, 0x80000001, now);}, "Null element in: consoleIds");

                //verify the db
                foreach (MachineEditor mach in new MachineEditor[]{mach0, mach1})
                {
                    ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
                    ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[0];
                    ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, actualConsoleBans);
                }
            }

            [TestCase, Description("Ban a list of mostly invalid console IDs with one valid one mixed in.")]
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

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(cids, 0x80000001, now);}, "Invalid ConsoleId");

                //verify the db
                string []expectedNoEntries=new string[]{totallyInvalid0, totallyInvalid1, totallyInvalid2, totallyInvalid3, almostValid0, almostValid1, almostValid2, mach.ConsoleId};
                foreach (string cid in expectedNoEntries)
                {
                    ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans0=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
                    ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans0=new ConsoleBanEditor.ConsoleBanStatus[0];
                    ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans0, actualConsoleBans0);
                }
            }

            [TestCase, Description("Creates a machine, calls ban on it with an invalid code.")]
            public void InvalidBanCode()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban api and verify the return
                System.DateTime banStart=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 13, banStart);}, "Invalid ReasonCode");

                //verify the db
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, actualConsoleBans);
            }

            [TestCase, Description("Same console ID is passed twice in the parameter.")]
            public void DuplicateConsoleIDsInParameter()
            {
                //create machine
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach0.ConsoleId.ToUpper(), mach0.ConsoleId.ToLower(), mach1.ConsoleId}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach0.ConsoleId, 0), MakeConsoleIdResult(mach1.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                foreach (MachineEditor mach in new MachineEditor[]{mach0, mach1})
                {
                    VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
                }
            }

            [TestCase, Description("Re-ban a machine for the same reason but various different time spans.")]
            [CompoundCase("Past",    -5)]
            [CompoundCase("Present", 0)]
            [CompoundCase("Future",  +5)]
            public void BanOneTwiceSameReasonVariousTimes(TestNode self)
            {
                //figure out the dates
                int offset=(int)self.MyValues[0];
                System.DateTime ban1Start=System.DateTime.UtcNow;
                System.DateTime ban2Start=ban1Start+new System.TimeSpan(offset, 0, 0, 0);

                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the API with the first time
                BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, ban1Start);

                //call the API with the second time and verify return
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, ban2Start);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                System.DateTime expectedStartTime=ban1Start;
                if (ban2Start<ban1Start)
                {
                    expectedStartTime=ban2Start;
                }

                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, expectedStartTime);
            }

            [TestCase, Description("Re-ban a batch of machines for the same reason but different times than their original ban.")]
            public void BanSeveralTwiceSameReasonDifferentTimes()
            {
                //create machines
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //ban them the first time
                System.DateTime now=System.DateTime.UtcNow;
                BanConsoleIdsVerbose(new string[]{mach0.ConsoleId}, 0x80000001, now-new System.TimeSpan(5, 0, 0, 0));
                BanConsoleIdsVerbose(new string[]{mach1.ConsoleId}, 0x80000001, now);
                BanConsoleIdsVerbose(new string[]{mach2.ConsoleId}, 0x80000001, now+new System.TimeSpan(5, 0, 0, 0));

                //ban them the second time and verify the return
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach1.ConsoleId, mach2.ConsoleId}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach0.ConsoleId, 0), MakeConsoleIdResult(mach1.ConsoleId, 0), MakeConsoleIdResult(mach2.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify console bans in the db
                ConsoleBanEditor.ConsoleBanStatus []consoleBans0=ConsoleBanEditor.FromConsoleId(mach0.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []consoleBans1=ConsoleBanEditor.FromConsoleId(mach1.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []consoleBans2=ConsoleBanEditor.FromConsoleId(mach2.ConsoleId).GetAllConsoleBans();

                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans0=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(mach0.ConsoleId, unchecked((int)0x80000001), now-new System.TimeSpan(5, 0, 0, 0))};
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans1=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(mach1.ConsoleId, unchecked((int)0x80000001), now)};
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans2=new ConsoleBanEditor.ConsoleBanStatus[]{new ConsoleBanEditor.ConsoleBanStatus(mach2.ConsoleId, unchecked((int)0x80000001), now)};

                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans0, consoleBans0);
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans1, consoleBans1);
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans2, consoleBans2);

                //verify machine bans in the db
                MachineEditor.MachineBanStatus []machineBans0=mach0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans1=mach1.GetAllMachineBans();
                MachineEditor.MachineBanStatus []machineBans2=mach2.GetAllMachineBans();

                MachineEditor.MachineBanStatus []expectedMachineBans0=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0x80000001), now-new System.TimeSpan(5, 0, 0, 0), System.DateTime.MaxValue)};
                MachineEditor.MachineBanStatus []expectedMachineBans1=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0x80000001), now, System.DateTime.MaxValue)};
                MachineEditor.MachineBanStatus []expectedMachineBans2=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(mach2.Id, unchecked((int)0x80000001), now, System.DateTime.MaxValue)};

                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans0, machineBans0);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans1, machineBans1);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans2, machineBans2);
            }

            [TestCase, Description("Creates a machine, calls ban on it with a past date, then verifies the tables.")]
            public void BanPast()
            {
                System.DateTime startDate=System.DateTime.UtcNow+new System.TimeSpan(-10, 0, 0, 0);

                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban api and verify the return
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, startDate);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, startDate);
            }

            [TestCase, Description("Creates a machine, calls ban on it with an invalid date.")]
            public void InvalidDate()
            {
                System.DateTime banStart=System.DateTime.MinValue; //not convertible to a SQL time

                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, banStart);}, "Invalid BanStart");

                //verify the db
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans0=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans0=new ConsoleBanEditor.ConsoleBanStatus[0];
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans0, actualConsoleBans0);

                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Calls ban on one console several times with different reasons.")]
            public void BanOneDifferentReasons()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call API several times
                System.DateTime ban0Start=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0xFFFF0001, ban0Start);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                System.DateTime ban1Start=System.DateTime.UtcNow;
                ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0xFFFF0002, ban1Start);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                System.DateTime ban2Start=System.DateTime.UtcNow;
                ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0xFFFF0003, ban2Start);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans=new ConsoleBanEditor.ConsoleBanStatus[]{
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0xFFFF0001), ban0Start),
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0xFFFF0002), ban1Start),
                    new ConsoleBanEditor.ConsoleBanStatus(mach.ConsoleId, unchecked((int)0xFFFF0003), ban2Start)};
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans, actualConsoleBans);

                MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
                MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0xFFFF0001), ban0Start, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0xFFFF0002), ban1Start, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach.Id, unchecked((int)0xFFFF0003), ban2Start, System.DateTime.MaxValue)};
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
            }

            [TestCase, Description("Creates several machines, calls ban on them a couple times for different reasons, then verifies the tables.")]
            public void BanSeveralDifferentReasons()
            {
                //create machines
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                //call the ban the first time on the machines
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach0.ConsoleId}, 0xFFFF0001, now+new System.TimeSpan(5, 0, 0, 0));
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach0.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                ret=BanConsoleIdsVerbose(new string[]{mach1.ConsoleId}, 0xFFFF0002, now);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach1.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //call the ban api on all the machines and verify return
                ret=BanConsoleIdsVerbose(new string[]{mach0.ConsoleId, mach1.ConsoleId, mach2.ConsoleId}, 0xFFFF0003, now);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach0.ConsoleId, 0), MakeConsoleIdResult(mach1.ConsoleId, 0), MakeConsoleIdResult(mach2.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db for console bans
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans0=ConsoleBanEditor.FromConsoleId(mach0.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans1=ConsoleBanEditor.FromConsoleId(mach1.ConsoleId).GetAllConsoleBans();
                ConsoleBanEditor.ConsoleBanStatus []actualConsoleBans2=ConsoleBanEditor.FromConsoleId(mach2.ConsoleId).GetAllConsoleBans();

                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans0=new ConsoleBanEditor.ConsoleBanStatus[]{
                    new ConsoleBanEditor.ConsoleBanStatus(mach0.ConsoleId, unchecked((int)0xFFFF0001), now+new System.TimeSpan(5, 0, 0, 0)),
                    new ConsoleBanEditor.ConsoleBanStatus(mach0.ConsoleId, unchecked((int)0xFFFF0003), now)};
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans1=new ConsoleBanEditor.ConsoleBanStatus[]{
                    new ConsoleBanEditor.ConsoleBanStatus(mach1.ConsoleId, unchecked((int)0xFFFF0002), now),
                    new ConsoleBanEditor.ConsoleBanStatus(mach1.ConsoleId, unchecked((int)0xFFFF0003), now)};
                ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBans2=new ConsoleBanEditor.ConsoleBanStatus[]{
                    new ConsoleBanEditor.ConsoleBanStatus(mach2.ConsoleId, unchecked((int)0xFFFF0003), now)};

                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans0, actualConsoleBans0);
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans1, actualConsoleBans1);
                ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBans2, actualConsoleBans2);

                //verify the db for machine bans
                MachineEditor.MachineBanStatus []actualMachineBans0=mach0.GetAllMachineBans();
                MachineEditor.MachineBanStatus []actualMachineBans1=mach1.GetAllMachineBans();
                MachineEditor.MachineBanStatus []actualMachineBans2=mach2.GetAllMachineBans();

                MachineEditor.MachineBanStatus []expectedMachineBans0=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0xFFFF0001), now+new System.TimeSpan(5, 0, 0, 0), System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach0.Id, unchecked((int)0xFFFF0003), now, System.DateTime.MaxValue)};
                MachineEditor.MachineBanStatus []expectedMachineBans1=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0xFFFF0002), now, System.DateTime.MaxValue),
                    new MachineEditor.MachineBanStatus(mach1.Id, unchecked((int)0xFFFF0003), now, System.DateTime.MaxValue)};
                MachineEditor.MachineBanStatus []expectedMachineBans2=new MachineEditor.MachineBanStatus[]{
                    new MachineEditor.MachineBanStatus(mach2.Id, unchecked((int)0xFFFF0003), now, System.DateTime.MaxValue)};

                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans0, actualMachineBans0);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans1, actualMachineBans1);
                ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans2, actualMachineBans2);
            }

            [TestCase, Description("Ban an old-style xbox360 machine that has not yet been migrated to the new name lookup table.")]
            public void LegacyMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.CreateLegacyXbox360();

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, now);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Creates two consoles that share the same console id then call ban on the console id, then verifies the tables.")]
            public void BanDuplicateConsole()
            {
                //create machines
                MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{machA.ConsoleId}, 0x80000001, now);
                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(machA.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(machA.ConsoleId, machA.Id, 0x80000001, now);
                VerifyOneMachineOneConsoleBanRow(machB.ConsoleId, machB.Id, 0x80000001, now);
            }

            [TestCase, Description("Creates a console, adds a console ban row but not a machine ban row, then calls ban on it.")]
            public void BanOneWithExistingConsoleBanRow()
            {
                //create machine and add the row
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime now=System.DateTime.UtcNow;
                ConsoleBanEditor.FromConsoleId(mach.ConsoleId).BanConsole(unchecked((int)0x80000001), now);

                //call API and verify return
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Creates a console, adds a machine ban row but not a console ban row, then calls ban on it.")]
            public void BanOneWithExistingMachineBanRow()
            {
                //create machine and add the row
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

                System.DateTime now=System.DateTime.UtcNow;
                mach.BanMachine(unchecked((int)0x80000001), now, System.DateTime.MaxValue);

                //call API and verify return
                ConsoleIdResult []ret=BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, now);

                ValueCheck.TestAllUnordered("BanConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB
                VerifyOneMachineOneConsoleBanRow(mach.ConsoleId, mach.Id, 0x80000001, now);
            }

            [TestCase, Description("Verify the history tables are being written to correctly.")]
            public void History()
            {
                //create machine
                ulong puid0=XMachineTestUtil.CreateXbox360Machine();
                string cid0=MachineEditor.FromId(puid0).ConsoleId;
                ulong puid1=XMachineTestUtil.CreateXbox360Machine();
                string cid1=MachineEditor.FromId(puid1).ConsoleId;

                //call the ban api on both for reason 1
                System.DateTime ban0Start=System.DateTime.UtcNow;
                System.DateTime ban0End=System.DateTime.MaxValue;
                BanConsoleIdsVerbose(new string[]{cid0, cid1}, 0x80000001, ban0Start);
                System.DateTime ban0ChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the ban api on one again for reason 1, later date
                System.DateTime ban1Start=System.DateTime.UtcNow+new System.TimeSpan(3, 0, 0, 0);
                System.DateTime ban1End=System.DateTime.MaxValue;
                BanConsoleIdsVerbose(new string[]{cid0}, 0x80000001, ban1Start);
                System.DateTime ban1ChangeTime=System.DateTime.UtcNow;
                System.Threading.Thread.Sleep(3000);

                //call the ban api on the other for reason 2
                System.DateTime ban2Start=System.DateTime.UtcNow;
                System.DateTime ban2End=System.DateTime.MaxValue;
                BanConsoleIdsVerbose(new string[]{cid1}, 0x80000002, ban2Start);
                System.DateTime ban2ChangeTime=System.DateTime.UtcNow;

                //verify the db for machine0
                MachineEditor.MachineBanHistory []actualMachineHistories0=MachineEditor.FromId(puid0).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedMachineHistories0=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid0, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new MachineEditor.MachineBanHistory(puid0, ban1ChangeTime, unchecked((int)0x80000001), ban1Start, ban1End)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedMachineHistories0, actualMachineHistories0, MachineBanHistoryEquals2S);

                ConsoleBanEditor.ConsoleBanHistory []actualConsoleHistories0=ConsoleBanEditor.FromConsoleId(cid0).GetAllConsoleBanHistories();
                ConsoleBanEditor.ConsoleBanHistory []expectedConsoleHistories0=new ConsoleBanEditor.ConsoleBanHistory[]{
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new ConsoleBanEditor.ConsoleBanHistory(cid0, ban1ChangeTime, unchecked((int)0x80000001), ban1Start, ban1End)};
                ValueCheck.TestAllUnordered("ConsoleBanHistory rows", expectedConsoleHistories0, actualConsoleHistories0, ConsoleBanHistoryEquals2S);

                //verify the db for machine1
                MachineEditor.MachineBanHistory []actualMachineHistories1=MachineEditor.FromId(puid1).GetAllMachineBanHistories();
                MachineEditor.MachineBanHistory []expectedMachineHistories1=new MachineEditor.MachineBanHistory[]{
                    new MachineEditor.MachineBanHistory(puid1, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new MachineEditor.MachineBanHistory(puid1, ban2ChangeTime, unchecked((int)0x80000002), ban2Start, ban2End)};
                ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedMachineHistories1, actualMachineHistories1, MachineBanHistoryEquals2S);

                ConsoleBanEditor.ConsoleBanHistory []actualConsoleHistories1=ConsoleBanEditor.FromConsoleId(cid1).GetAllConsoleBanHistories();
                ConsoleBanEditor.ConsoleBanHistory []expectedConsoleHistories1=new ConsoleBanEditor.ConsoleBanHistory[]{
                    new ConsoleBanEditor.ConsoleBanHistory(cid1, ban0ChangeTime, unchecked((int)0x80000001), ban0Start, ban0End),
                    new ConsoleBanEditor.ConsoleBanHistory(cid1, ban2ChangeTime, unchecked((int)0x80000002), ban2Start, ban2End)};
                ValueCheck.TestAllUnordered("ConsoleBanHistory rows", expectedConsoleHistories1, actualConsoleHistories1, ConsoleBanHistoryEquals2S);
            }
        }; //class Xbox360

        [TestCase, Description("Attempt to ban a PC console ID.  It should not work.")]
        public void PcConsoleId()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            string cid=MachineEditor.FromId(puid).ConsoleId;

            //call the ban api and verify the return
            System.DateTime banStart=System.DateTime.UtcNow;
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(new string[]{cid}, 0x8015190D, banStart);}, "Invalid Non-Xbox360 ConsoleId: PC.");

            //verify the db
            BanPcTokens.VerifyNotBanned(puid, voucherHash);
        }

        [TestCase, Description("Attempt to ban a Phone console ID.  It should not work.")]
        public void PhoneConsoleId()
        {
            //create machine
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            string cid=MachineEditor.FromId(puid).ConsoleId;

            //call the ban api and verify the return
            System.DateTime banStart=System.DateTime.UtcNow;
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanConsoleIdsVerbose(new string[]{cid}, 0x8015190D, banStart);}, "Invalid Non-Xbox360 ConsoleId: WM.");

            //verify the db
            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(cid).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans);
        }
    }
}
