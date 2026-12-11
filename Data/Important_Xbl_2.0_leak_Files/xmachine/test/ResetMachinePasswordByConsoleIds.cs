using System;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    /// <summary> Tests for ResetMachinePasswordByConsoleIds. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class ResetMachinePasswordByConsoleIds: TestNode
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

        public static ConsoleIdResult[] ResetMachinePasswordByConsoleIdsVerbose(string []consoleList)
        {
            Global.RO.Debug("Calling ResetMachinePasswordByConsoleIds: ConsoleList={"+StringUtils.MakeCommaSeparatedList(consoleList)+"}");
            ConsoleIdResult[] ret=new XMachineSoapClient().ResetMachinePasswordByConsoleIds(consoleList);
            Global.RO.Debug("ResetMachinePasswordByConsoleIds returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", ConsoleIdResultStringer));
            return ret;
        }

        // -----

        [TestGroup]
        public class Xbox360: TestNode
        {
            [TestCase, Description("Calls reset on one machine."), BVT]
            public void ResetOne()
            {
                //create machine
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify return
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(new string[]{mach.ConsoleId});

                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify tgt reset date and actual key reset in db
                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDate, mach.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKey, mach.GetEncryptedKey());
            }

            [TestCase, Description("Calls reset on multiple machine.")]
            [CompoundCase("7", 7)]
            [CompoundCase("Max", 100)]
            public void ResetMultiple(TestNode self)
            {
                int count=(int)self.MyValues[0];

                //create machines and build expectations
                MachineEditor []machs=new MachineEditor[count];
                string []cids=new string[count];
                ConsoleIdResult []expectedRet=new ConsoleIdResult[count];
                System.DateTime []origResetDates=new System.DateTime[count];
                byte [][]origEncryptedKeys=new byte[count][];

                for (int i=0; i<count; ++i)
                {
                    machs[i]=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                    cids[i]=machs[i].ConsoleId;
                    expectedRet[i]=MakeConsoleIdResult(cids[i], 0);
                    origResetDates[i]=machs[i].ResetDate;
                    origEncryptedKeys[i]=machs[i].GetEncryptedKey();
                }

                MachineEditor machNotReset=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDateNotReset=machNotReset.ResetDate;
                byte []origEncryptedKeyNotReset=machNotReset.GetEncryptedKey();

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify return
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(cids);

                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", expectedRet, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify tgt reset date and actual key reset in db
                for (int i=0; i<count; ++i)
                {
                    ValueCheck.TestDifferent("Machine Key Reset Date", origResetDates[i], machs[i].ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                    ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKeys[i], machs[i].GetEncryptedKey());
                }

                ValueCheck.Test("Machine Key Reset Date", origResetDateNotReset, machNotReset.ResetDate, new System.TimeSpan(0, 0, 0, 0, 1));
                ValueCheck.TestAll("Machine Encrypted Key", origEncryptedKeyNotReset, machNotReset.GetEncryptedKey());
            }

            [TestCase, Description("Calls reset on more entries than can be handled.")]
            public void ResetTooMany()
            {
                int count=500;

                //create machines and build expectations
                MachineEditor []machs=new MachineEditor[count];
                string []cids=new string[count];
                System.DateTime []origResetDates=new System.DateTime[count];
                byte [][]origEncryptedKeys=new byte[count][];

                Global.RO.Debug("Creating "+count+" machines...");
                for (int i=0; i<count; ++i)
                {
                    machs[i]=MachineEditor.CreateNew(MachineType.Xbox360);
                    cids[i]=machs[i].ConsoleId;
                    origResetDates[i]=machs[i].ResetDate;
                    origEncryptedKeys[i]=machs[i].GetEncryptedKey();
                }

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify return
                XMachineTestUtil.ExecuteCallExpecting404(delegate{ResetMachinePasswordByConsoleIdsVerbose(cids);});

                //verify tgt reset date and actual key reset in db
                for (int i=0; i<count; ++i)
                {
                    ValueCheck.Test("Machine Key Reset Date", origResetDates[i], machs[i].ResetDate, new System.TimeSpan(0, 0, 0, 0, 1));
                    ValueCheck.TestAll("Machine Encrypted Key", origEncryptedKeys[i], machs[i].GetEncryptedKey());
                }
            }

            [TestCase, Description("Calls reset on a console that doesn't exist machine.")]
            public void ResetConsoleDoesNotExist()
            {
                string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);


                //call the api and verify return
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(new string[]{cid});

                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid, 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
            }

            [TestCase, Description("Calls reset on no machines.")]
            public void ResetNone()
            {
                //call the api and verify return
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(new string[0]);

                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", new ConsoleIdResult[0], ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
            }

            [TestCase, Description("Calls reset passing null for console ID.")]
            public void ResetNullConsoleIDsParameter()
            {
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{ResetMachinePasswordByConsoleIdsVerbose(null);}, "Null array: consoleIds");
            }

            [TestCase, Description("Valid console IDs, but one entry in array is null.")]
            public void ResetNullConsoleIdInArray()
            {
                //create machine
                MachineEditor mach0=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate0=mach0.ResetDate;
                byte []origEncryptedKey0=mach0.GetEncryptedKey();

                MachineEditor mach1=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate1=mach1.ResetDate;
                byte []origEncryptedKey1=mach1.GetEncryptedKey();

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify the return
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{ResetMachinePasswordByConsoleIdsVerbose(new string[]{mach0.ConsoleId, null, mach1.ConsoleId});}, "Null element in: consoleIds");

                //verify the db
                ValueCheck.Test("Machine Key Reset Date", origResetDate0, mach0.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestAll("Machine Encrypted Key", origEncryptedKey0, mach0.GetEncryptedKey());

                ValueCheck.Test("Machine Key Reset Date", origResetDate1, mach1.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestAll("Machine Encrypted Key", origEncryptedKey1, mach1.GetEncryptedKey());
            }

            [TestCase, Description("Ban a list of mostly invalid console IDs with one valid one mixed in.")]
            public void InvalidConsoleIDs()
            {
                //create one valid machine and some invalid strings for others
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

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

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{ResetMachinePasswordByConsoleIdsVerbose(cids);}, "Invalid ConsoleId");

                //verify the db
                ValueCheck.Test("Machine Key Reset Date", origResetDate, mach.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestAll("Machine Encrypted Key", origEncryptedKey, mach.GetEncryptedKey());
            }

            [TestCase, Description("Reset an old-style xbox360 machine that has not yet been migrated to the new name lookup table.")]
            public void LegacyMachine()
            {
                //create machine
                MachineEditor mach=MachineEditor.CreateLegacyXbox360();
                System.DateTime origResetDate=mach.ResetDate;
                byte []origEncryptedKey=mach.GetEncryptedKey();

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call the api and verify the return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(new string[]{mach.ConsoleId});
                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(mach.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify the db
                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDate, mach.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKey, mach.GetEncryptedKey());
            }

            [TestCase, Description("Creates two consoles that share the same console id then call reset on the console id, then verifies the tables.")]
            public void ResetDuplicateConsole()
            {
                //create machines
                MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

                System.DateTime origResetDateA=machA.ResetDate;
                byte []origEncryptedKeyA=machA.GetEncryptedKey();

                System.DateTime origResetDateB=machB.ResetDate;
                byte []origEncryptedKeyB=machB.GetEncryptedKey();

                System.Threading.Thread.Sleep(50); //seperate creation time from reset time by a more measurable amount

                //call API and verify return
                System.DateTime now=System.DateTime.UtcNow;
                ConsoleIdResult []ret=ResetMachinePasswordByConsoleIdsVerbose(new string[]{machA.ConsoleId});
                ValueCheck.TestAllUnordered("ResetMachinePasswordByConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(machA.ConsoleId, 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);

                //verify DB, both should have been reset
                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDateA, machA.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKeyA, machA.GetEncryptedKey());

                ValueCheck.TestDifferent("Machine Key Reset Date", origResetDateB, machB.ResetDate, new System.TimeSpan(0, 0, 0, 0, 20));
                ValueCheck.TestNotAll("Machine Encrypted Key", origEncryptedKeyB, machB.GetEncryptedKey());
            }
        }; //class Xbox360
    }
}
