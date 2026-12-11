using System;
using System.Collections.Generic;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupUserHistoryByMachinePuid: TestNode
    {
        public static UserMachineHistoryDetails[] LookupUserHistoryByMachinePuidVerbose(Puid machinePuid, System.DateTime ?sinceLastSignin)
        {
            Global.RO.Debug("Calling LookupUserHistoryByMachinePuid: MachinePuid="+machinePuid+", SinceLastSignin="+sinceLastSignin);
            UserMachineHistoryDetails []ret=new XMachineSoapClient().LookupUserHistoryByMachinePuid((ulong)machinePuid, sinceLastSignin);
            Global.RO.Debug("LookupUserHistoryByMachinePuid returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", HistoryCommon.UserMachineHistoryDetailsStringer));
            return ret;
        }

        public static void ComputeAndVerifyUserMachineHistoryDetails(Puid machinePuid, System.DateTime ?sinceLastSignin, UserMachineHistoryDetails []gottenResults)
        {
            //lookup the actual rows in the db and convert them into a UserMachineHistoryDetails that contains the expected result
            UserMachineHistoryEditor []allHistories=UserMachineHistoryEditor.FromMachineId(machinePuid);
            List<UserMachineHistoryDetails> expectedResults=new List<UserMachineHistoryDetails>();
            foreach (UserMachineHistoryEditor entry in allHistories)
            {
                if (sinceLastSignin==null || (entry.LastSignin!=null ? entry.LastSignin>=sinceLastSignin : entry.LastSeen>=sinceLastSignin))
                {
                    UserMachineHistoryDetails newExpected=new UserMachineHistoryDetails();
                    newExpected.MachinePuid=machinePuid;
                    newExpected.UserPuid=entry.UserPuid;
                    newExpected.IpAddress=entry.IPAddress;
                    newExpected.FirstSignin=(entry.FirstSignin!=null ? (System.DateTime)entry.FirstSignin : (System.DateTime)entry.FirstSeen);
                    newExpected.LastSignin=(entry.LastSignin!=null ? (System.DateTime)entry.LastSignin : (System.DateTime)entry.LastSeen);
                    newExpected.LastSignout=(entry.LastSignout!=null ? (System.DateTime)entry.LastSignout : (System.DateTime)entry.LastSeen);
                    newExpected.DaysSeen=entry.DaysSeen;
                    newExpected.FriendlyName=entry.FriendlyName;
                    newExpected.TrustLevel=entry.TrustLevel;
                    expectedResults.Add(newExpected);
                }
            }

            //Verify
            HistoryCommon.VerifyUserMachineHistoryDetails(expectedResults.ToArray(), gottenResults);
        }

        public static void CallAndVerify(Puid machinePuid, System.DateTime ?since)
        {
            UserMachineHistoryDetails []ret=LookupUserHistoryByMachinePuidVerbose(machinePuid, since);
            ComputeAndVerifyUserMachineHistoryDetails(machinePuid, since, ret);
        }

        public static UserMachineHistoryEditor GenerateHistoryLog(ulong machinePuid, ulong userPuid, string ip, int daysSeen, string friendlyName, int trustLevel, System.DateTime ?deprecatedFirstSeen, System.DateTime ?deprecatedLastSeen, System.DateTime ?firstSignin, System.DateTime ?lastSignin, System.DateTime ?lastSignout)
        {
            UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(userPuid, machinePuid);
            umh.IPAddress=ip;
            umh.DaysSeen=daysSeen;
            umh.FriendlyName=friendlyName;
            umh.TrustLevel=trustLevel;
            umh.FirstSeen=(deprecatedFirstSeen!=null?(System.DateTime)deprecatedFirstSeen:System.DateTime.Parse("2006-01-01")); //column is not nullable, null for these just means use an old date as default
            umh.LastSeen=(deprecatedLastSeen!=null?(System.DateTime)deprecatedLastSeen:System.DateTime.Parse("2006-02-02")); //column is not nullable, null for these just means use an old date as default
            umh.FirstSignin=firstSignin;
            umh.LastSignin=lastSignin;
            umh.LastSignout=lastSignout;
            return umh;
        }

        // -----

        [TestCase, Description("One simple row is placed only in the relevent database.")]
        [CompoundCase("NoDate",          null)]
        [CompoundCase("WithEarlierDate", -1)]
        [CompoundCase("WithLaterDate",   +1)]
        public void SimpleOneRow(TestNode self)
        {
            int ?dateOffset=(self.MyValues[0]==null?(int?)null:(int?)(int)self.MyValues[0]);

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            System.DateTime now=System.DateTime.UtcNow;
            GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, null, null, now, null);

            System.DateTime ?sinceDate=(dateOffset==null?(System.DateTime?)null:now+new System.TimeSpan(0, (int)dateOffset, 0));
            CallAndVerify(mach.Id, sinceDate);
        }

        [TestCase, Description("Three simple rows are placed in the database with different dates.")]
        [CompoundCase("WithDate HitNone",  2019)]
        [CompoundCase("WithDate HitOne",   2017)]
        [CompoundCase("WithDate HitTwo",   2015)]
        [CompoundCase("WithDate HitThree", 2013)]
        [CompoundCase("WithDate HitFour",  2011)]
        [CompoundCase("NoDate HitFour",    null)]
        public void FourRowsDifferentLastSigninDates(TestNode self)
        {
            int ?yearToPass=(self.MyValues[0]==null?(int?)null:(int?)(int)self.MyValues[0]);

            UserEditor userA=UserEditor.CreateNew();
            UserEditor userB=UserEditor.CreateNew();
            UserEditor userC=UserEditor.CreateNew();
            UserEditor userD=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            GenerateHistoryLog(mach.Id, userA.Puid, "1.2.3.1", 9, "BigBox", 1,  null, System.DateTime.Parse("2012-01-01"), null, null,                                null);
            GenerateHistoryLog(mach.Id, userB.Puid, "1.2.3.2", 8, "BigBox", -1, null, System.DateTime.Parse("2014-01-01"), null, null,                                null);
            GenerateHistoryLog(mach.Id, userC.Puid, "1.2.3.3", 7, "FunBox", 0,  null, System.DateTime.Parse("2014-01-01"), null, System.DateTime.Parse("2016-01-01"), null);
            GenerateHistoryLog(mach.Id, userD.Puid, "1.2.3.4", 6, "HitBox", 1,  null, System.DateTime.Parse("2014-01-01"), null, System.DateTime.Parse("2018-01-01"), null);

            System.DateTime ?sinceDate=(yearToPass!=null?(System.DateTime?)new System.DateTime((int)yearToPass, 1, 1):(System.DateTime?)null);
            CallAndVerify(mach.Id, sinceDate);
        }

        [TestCase, Description("No rows for the machine.")]
        [CompoundCase("NoDate",       false)]
        [CompoundCase("WithDate",     true)]
        public void NoRows(TestNode self)
        {
            bool passDate=(bool)self.MyValues[0];

            MachineEditor mach=MachineEditor.CreateNew();

            System.DateTime ?sinceDate=(passDate?(System.DateTime?)System.DateTime.UtcNow:(System.DateTime?)null);
            CallAndVerify(mach.Id, sinceDate);
        }

        [TestGroup]
        public class VariousValuesInDB: TestNode
        {
            //User puids have a foreign key constraint in UODB for the table this API hits.

            [TestCase, Description("Various machine puids.")]
            [CompoundCase("0x{0:X}", (ulong)0)]
            [CompoundCase("0x{0:X}", (ulong)1)]
            [CompoundCase("0x{0:X}", (ulong)0xffffffffffffffff)]
            [CompoundCase("0x{0:X}", (ulong)0xffed000000000000)]
            [CompoundCase("0x{0:X}", (ulong)0xfa00000000000000)]
            public void MachinePuid(TestNode self)
            {
                ulong machinePuid=(ulong)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();

                GenerateHistoryLog(machinePuid, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, null, null, null, null);

                CallAndVerify(machinePuid, null);
            }

            [TestCase, Description("Weird IP addresses.")]
            [CompoundCase("EmptyString", "")]
            [CompoundCase("null", null)]
            [CompoundCase("{0}", "Not.An.IP.Addr")]
            [CompoundCase("{0}", "Woops")]
            [CompoundCase("SingleDot", ".")]
            [CompoundCase("{0}", "999.999.999.999")]
            [CompoundCase("{0}", "0.0.0.0")]
            [CompoundCase("{0}", "100.002.003.0004")]
            public void IPAddress(TestNode self)
            {
                string ipAddress=(string)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                GenerateHistoryLog(mach.Id, user.Puid, ipAddress, 3, "FunBox", 1, null, null, null, null, null);

                CallAndVerify(mach.Id, null);
            }

            [TestCase, Description("Various days seen.")]
            [CompoundCase("{0}", 0)]
            [CompoundCase("{0}", 1)]
            [CompoundCase("{0}", -1)]
            [CompoundCase("{0}", 255)]
            [CompoundCase("{0}", 65535)]
            [CompoundCase("{0}", int.MaxValue)]
            [CompoundCase("{0}", int.MinValue)]
            public void DaysSeen(TestNode self)
            {
                int daysSeen=(int)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", daysSeen, "FunBox", 1, null, null, null, null, null);

                CallAndVerify(mach.Id, null);
            }

            [TestCase, Description("Various friendly names.")]
            [CompoundCase("null",        null)]
            [CompoundCase("EmptyString", "")]
            [CompoundCase("1Char",       "X")]
            [CompoundCase("Normal",      "Bob's Machine")]
            [CompoundCase("WeirdChars",  "!@#$%^&*(){}`~[ ]=+/?-_;:|\\")]
            [CompoundCase("MaxLength", "M234567890123456789012345678901234567890123456789012345678901234")]
            public void FriendlyName(TestNode self)
            {
                string friendlyName=(string)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, friendlyName, 1, null, null, null, null, null);

                CallAndVerify(mach.Id, null);
            }

            [TestCase, Description("Various trust levels.")]
            [CompoundCase("{0}", 0)]
            [CompoundCase("{0}", 1)]
            [CompoundCase("{0}", -1)]
            [CompoundCase("{0}", 255)]
            [CompoundCase("{0}", 65535)]
            [CompoundCase("{0}", int.MaxValue)]
            [CompoundCase("{0}", int.MinValue)]
            public void TrustLevel(TestNode self)
            {
                int trustLevel=(int)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", trustLevel, null, null, null, null, null);

                CallAndVerify(mach.Id, null);
            }

            [TestCase, Description("Various values for the deprecated first seen column with the newer date columns all null.")]
            public class FirstSeen: TestNode
            {
                protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
                {
                    instances.Add(new CompoundCaseAttribute("MaxSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MaxValue));
                    instances.Add(new CompoundCaseAttribute("MinSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue));
                    instances.Add(new CompoundCaseAttribute("CurrentDateTime", System.DateTime.UtcNow));
                }

                public override void Run()
                {
                    System.DateTime timestamp=(System.DateTime)MyValues[0];

                    UserEditor user=UserEditor.CreateNew();
                    MachineEditor mach=MachineEditor.CreateNew();

                    GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, timestamp, null, null, null, null);

                    CallAndVerify(mach.Id, null);
                }
            }

            [TestCase, Description("Various values for the deprecated last seen column with the newer date columns all null.")]
            public class LastSeen: TestNode
            {
                protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
                {
                    instances.Add(new CompoundCaseAttribute("MaxSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MaxValue));
                    instances.Add(new CompoundCaseAttribute("MinSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue));
                    instances.Add(new CompoundCaseAttribute("CurrentDateTime", System.DateTime.UtcNow));
                }

                public override void Run()
                {
                    System.DateTime timestamp=(System.DateTime)MyValues[0];

                    UserEditor user=UserEditor.CreateNew();
                    MachineEditor mach=MachineEditor.CreateNew();

                    GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, timestamp, null, null, null);

                    CallAndVerify(mach.Id, null);
                }
            }

            [TestCase, Description("Various values for the first signin column.")]
            public class FirstSignin: TestNode
            {
                protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
                {
                    instances.Add(new CompoundCaseAttribute("MaxSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MaxValue));
                    instances.Add(new CompoundCaseAttribute("MinSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue));
                    instances.Add(new CompoundCaseAttribute("CurrentDateTime", System.DateTime.UtcNow));
                }

                public override void Run()
                {
                    System.DateTime timestamp=(System.DateTime)MyValues[0];

                    UserEditor user=UserEditor.CreateNew();
                    MachineEditor mach=MachineEditor.CreateNew();

                    GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, null, timestamp, null, null);

                    CallAndVerify(mach.Id, null);
                }
            }

            [TestCase, Description("Various values for the last signin column.")]
            public class LastSignin: TestNode
            {
                protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
                {
                    instances.Add(new CompoundCaseAttribute("MaxSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MaxValue));
                    instances.Add(new CompoundCaseAttribute("MinSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue));
                    instances.Add(new CompoundCaseAttribute("CurrentDateTime", System.DateTime.UtcNow));
                }

                public override void Run()
                {
                    System.DateTime timestamp=(System.DateTime)MyValues[0];

                    UserEditor user=UserEditor.CreateNew();
                    MachineEditor mach=MachineEditor.CreateNew();

                    GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, null, null, timestamp, null);

                    CallAndVerify(mach.Id, null);
                }
            }

            [TestCase, Description("Various values for the last signout column.")]
            public class LastSignout: TestNode
            {
                protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
                {
                    instances.Add(new CompoundCaseAttribute("MaxSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MaxValue));
                    instances.Add(new CompoundCaseAttribute("MinSqlDateTime", (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue));
                    instances.Add(new CompoundCaseAttribute("CurrentDateTime", System.DateTime.UtcNow));
                }

                public override void Run()
                {
                    System.DateTime timestamp=(System.DateTime)MyValues[0];

                    UserEditor user=UserEditor.CreateNew();
                    MachineEditor mach=MachineEditor.CreateNew();

                    GenerateHistoryLog(mach.Id, user.Puid, "1.2.3.4", 3, "FunBox", 1, null, null, null, null, timestamp);

                    CallAndVerify(mach.Id, null);
                }
            }
        }

        [TestCase, Description("There are 1000 rows for a single machine to be returned.")]
        public void OneThousandRows(TestNode self)
        {
            MachineEditor mach=MachineEditor.CreateNew();

            for (int i=0; i<1000; ++i)
            {
                UserEditor user=UserEditor.CreateNew();
                UserMachineHistoryEditor umh=UserMachineHistoryEditor.CreateOrUseExisting(user.Puid, mach.Id);
            }

            CallAndVerify(mach.Id, null);
        }
    }
}
