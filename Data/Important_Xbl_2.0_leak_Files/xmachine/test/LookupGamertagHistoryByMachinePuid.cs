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
    public class LookupGamertagHistoryByMachinePuid: DoubleWriteTestGroup
    {
        public static GamertagHistory LookupGamertagHistoryByMachinePuidVerbose(Puid machinePuid, Puid? userPuid, DateTime? since, bool details)
        {
            Global.RO.Debug("Calling LookupGamertagHistoryByMachinePuid: MachinePuid="+machinePuid+", UserPuid="+userPuid+", Since="+since+", Details="+details);
            GamertagHistory ret=new XMachineSoapClient().LookupGamertagHistoryByMachinePuid((ulong)machinePuid, (ulong?)userPuid, since, details);
            Global.RO.Debug("LookupGamertagHistoryByMachinePuid returned: "+HistoryCommon.GamertagHistoryStringer(ret));
            return ret;
        }

        public static void ComputeAndVerifyGamertagHistory(Puid machinePuid, Puid? userPuid, System.DateTime ?since, bool details, GamertagHistory gottenResult, bool isSecMHDB)
        {
            //lookup the actual rows in the db and convert them into a GamertagHistory that contains the expected result
            GamertagHistory expectedResult=new GamertagHistory();

            MachineGamertagHistoryEditor.MachineGamertagHistoryEntry []allHistories=MachineGamertagHistoryEditor.FromMachinePuid(machinePuid, isSecMHDB).GetAllHistory();
            HashSet<ulong> uniqueUsers=new HashSet<ulong>();
            int totalEntries=0;
            System.DateTime ?first=null;
            System.DateTime ?last=null;
            List<GamertagHistoryDetails> detailsExpectedInResult=new List<GamertagHistoryDetails>();
            foreach (MachineGamertagHistoryEditor.MachineGamertagHistoryEntry entry in allHistories)
            {
                if (since==null || entry.TimeStamp>=since)
                {
                    if (userPuid==null || userPuid==entry.UserPuid)
                    {
                        ++totalEntries;

                        if (first==null || first>entry.TimeStamp)
                        {
                            first=entry.TimeStamp;
                        }

                        if (last==null || last<entry.TimeStamp)
                        {
                            last=entry.TimeStamp;
                        }

                        if (!uniqueUsers.Contains(entry.UserPuid))
                        {
                            uniqueUsers.Add(entry.UserPuid);
                        }

                        if (details)
                        {
                            GamertagHistoryDetails detail=new GamertagHistoryDetails();
                            detail.MachinePuid=machinePuid;
                            detail.UserPuid=entry.UserPuid;
                            detail.IpAddress=entry.IpAddress;
                            detail.Timestamp=entry.TimeStamp;
                            detail.HResult=entry.Hr;
                            detail.Reason=entry.Reason;
                            detail.OldGamertag=entry.OldGamertag;
                            detail.NewGamertag=entry.NewGamertag;
                            detailsExpectedInResult.Add(detail);
                        }
                    }
                }
            }

            expectedResult.Total=totalEntries;
            expectedResult.Unique=uniqueUsers.Count;
            expectedResult.First=first;
            expectedResult.Last=last;
            expectedResult.Details=detailsExpectedInResult.ToArray();
            if (!details)
            {
                expectedResult.Details=null;
            }

            //Verify
            HistoryCommon.VerifyGamertagHistory(expectedResult, gottenResult);
        }

        public static void CallAndVerify(Puid machinePuid, Puid? userPuid, System.DateTime ?since, bool details, bool isSecMHDB)
        {
            GamertagHistory ret=LookupGamertagHistoryByMachinePuidVerbose(machinePuid, userPuid, since, details);
            ComputeAndVerifyGamertagHistory(machinePuid, userPuid, since, details, ret, isSecMHDB);
        }

        // -----

        [TestCase, Description("One simple row is placed only in the relevent database.")]
        [CompoundCase("NoUserPuid NoDate NoDetails",       false, false, false)]
        [CompoundCase("WithUserPuid NoDate NoDetails",     true,  false, false)]
        [CompoundCase("NoUserPuid WithDate NoDetails",     false, true,  false)]
        [CompoundCase("WithUserPuid WithDate NoDetails",   true,  true,  false)]
        [CompoundCase("NoUserPuid NoDate WithDetails",     false, false, true)]
        [CompoundCase("WithUserPuid NoDate WithDetails",   true,  false, true)]
        [CompoundCase("NoUserPuid WithDate WithDetails",   false, true,  true)]
        [CompoundCase("WithUserPuid WithDate WithDetails", true,  true,  true)]
        public void SimpleOneRow(TestNode self)
        {
            bool useSecMHDB=!IsDoubleWrite(self);
            bool passUserPuid=(bool)self.MyValues[0];
            bool passPastDate=(bool)self.MyValues[1];
            bool passDetailsFlag=(bool)self.MyValues[2];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecMHDB));

            ulong ?userPuid=(passUserPuid?(ulong?)user.Puid:(ulong?)null);
            System.DateTime ?sinceDate=(passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(mach.Id, userPuid, sinceDate, passDetailsFlag, useSecMHDB);
        }

        [TestCase, Description("Two simple rows are placed in the database with different dates.")]
        [CompoundCase("NoUserPuid NoDate NoDetails",           false, null, false)]
        [CompoundCase("NoUserPuid DateAfterAll NoDetails",     false, 0,    false)]
        [CompoundCase("NoUserPuid DateAfterOne NoDetails",     false, 2,    false)]
        [CompoundCase("NoUserPuid DateAfterTwo NoDetails",     false, 4,    false)]
        [CompoundCase("WithUserPuid NoDate NoDetails",         true,  null, false)]
        [CompoundCase("WithUserPuid DateAfterAll NoDetails",   true,  0,    false)]
        [CompoundCase("WithUserPuid DateAfterOne NoDetails",   true,  2,    false)]
        [CompoundCase("WithUserPuid DateAfterTwo NoDetails",   true,  4,    false)]
        [CompoundCase("NoUserPuid NoDate WithDetails",         false, null, true)]
        [CompoundCase("NoUserPuid DateAfterAll WithDetails",   false, 0,    true)]
        [CompoundCase("NoUserPuid DateAfterOne WithDetails",   false, 2,    true)]
        [CompoundCase("NoUserPuid DateAfterTwo WithDetails",   false, 4,    true)]
        [CompoundCase("WithUserPuid NoDate WithDetails",       true,  null, true)]
        [CompoundCase("WithUserPuid DateAfterAll WithDetails", true,  0,    true)]
        [CompoundCase("WithUserPuid DateAfterOne WithDetails", true,  2,    true)]
        [CompoundCase("WithUserPuid DateAfterTwo WithDetails", true,  4,    true)]
        public void TwoRowsDifferentDates(TestNode self)
        {
            System.DateTime now=System.DateTime.UtcNow;
            bool useSecMHDB=!IsDoubleWrite(self);
            bool passUserPuid=(bool)self.MyValues[0];
            System.TimeSpan ?dateMod=(self.MyValues[1]==null?(System.TimeSpan?)null:(System.TimeSpan?)new System.TimeSpan(0, 0, (int)self.MyValues[1]));
            bool passDetailsFlag=(bool)self.MyValues[2];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", now-new System.TimeSpan(0, 0, 1), 0x80000007, "OldyA", "NewyA", 1, useSecMHDB));
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "4.3.2.1", now-new System.TimeSpan(0, 0, 3), 0x80000006, "OldyB", "NewyB", 2, useSecMHDB));

            ulong ?userPuid=(passUserPuid?(ulong?)user.Puid:(ulong?)null);
            System.DateTime ?sinceDate=(dateMod!=null?(System.DateTime?)(now-(System.TimeSpan)dateMod):(System.DateTime?)null);
            CallAndVerify(mach.Id, userPuid, sinceDate, passDetailsFlag, useSecMHDB);
        }

        [TestCase, Description("Three simple rows spanning two users are placed only in the relevent database.")]
        [CompoundCase("NoUserPuid NoDate NoDetails",         null, null, false)]
        [CompoundCase("UserA NoDate NoDetails",              0,    null, false)]
        [CompoundCase("UserB NoDate NoDetails",              1,    null, false)]
        [CompoundCase("NoUserPuid DateAfterOne NoDetails",   null, 2,    false)]
        [CompoundCase("UserA DateAfterOne NoDetails",        0,    2,    false)]
        [CompoundCase("UserB DateAfterOne NoDetails",        1,    2,    false)]
        [CompoundCase("NoUserPuid DateAfterTwo NoDetails",   null, 4,    false)]
        [CompoundCase("UserA DateAfterTwo NoDetails",        0,    4,    false)]
        [CompoundCase("UserB DateAfterTwo NoDetails",        1,    4,    false)]
        [CompoundCase("NoUserPuid NoDate WithDetails",       null, null, true)]
        [CompoundCase("UserA NoDate WithDetails",            0,    null, true)]
        [CompoundCase("UserB NoDate WithDetails",            1,    null, true)]
        [CompoundCase("NoUserPuid DateAfterOne WithDetails", null, 2,    true)]
        [CompoundCase("UserA DateAfterOne WithDetails",      0,    2,    true)]
        [CompoundCase("UserB DateAfterOne WithDetails",      1,    2,    true)]
        [CompoundCase("NoUserPuid DateAfterTwo WithDetails", null, 4,    true)]
        [CompoundCase("UserA DateAfterTwo WithDetails",      0,    4,    true)]
        [CompoundCase("UserB DateAfterTwo WithDetails",      1,    4,    true)]
        public void ThreeRowsTwoUsersDifferentDates(TestNode self)
        {
            System.DateTime now=System.DateTime.UtcNow;
            bool useSecMHDB=!IsDoubleWrite(self);
            int ?passUserPuid=(self.MyValues[0]!=null?(int)self.MyValues[0]:(int?)null);
            System.TimeSpan ?dateMod=(self.MyValues[1]==null?(System.TimeSpan?)null:(System.TimeSpan?)new System.TimeSpan(0, 0, (int)self.MyValues[1]));
            bool passDetailsFlag=(bool)self.MyValues[2];

            UserEditor []users=new UserEditor[]{UserEditor.CreateNew(), UserEditor.CreateNew()};
            MachineEditor mach=MachineEditor.CreateNew();

            MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(users[0].Puid, mach.Id, "1.2.3.1", now-new System.TimeSpan(0, 0, 1), 0x80000007, "OldyA", "NewyC", 1, useSecMHDB));
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(users[0].Puid, mach.Id, "1.2.3.2", now-new System.TimeSpan(0, 0, 5), 0x80000006, "OldyA", "NewyD", 2, useSecMHDB));
            mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(users[1].Puid, mach.Id, "1.2.3.3", now-new System.TimeSpan(0, 0, 3), 0x80000005, "OldyB", "NewyE", 3, useSecMHDB));

            ulong ?userPuid=(passUserPuid!=null?users[(int)passUserPuid].Puid:(ulong?)null);
            System.DateTime ?sinceDate=(dateMod!=null?(System.DateTime?)(now-(System.TimeSpan)dateMod):(System.DateTime?)null);
            CallAndVerify(mach.Id, userPuid, sinceDate, passDetailsFlag, useSecMHDB);
        }

        [TestCase, Description("No rows for the machine.")]
        [CompoundCase("NoUserPuid NoDate NoDetails",       false, false, false)]
        [CompoundCase("WithUserPuid NoDate NoDetails",     true,  false, false)]
        [CompoundCase("NoUserPuid WithDate NoDetails",     false, true,  false)]
        [CompoundCase("NoUserPuid NoDate WithDetails",     false, false, true)]
        [CompoundCase("WithUserPuid WithDate WithDetails", true,  true,  true)]
        public void NoRows(TestNode self)
        {
            bool useSecMHDB=!IsDoubleWrite(self);
            bool passUserPuid=(bool)self.MyValues[0];
            bool passPastDate=(bool)self.MyValues[1];
            bool passDetailsFlag=(bool)self.MyValues[2];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            ulong ?userPuid=(passUserPuid?(ulong?)user.Puid:(ulong?)null);
            System.DateTime ?sinceDate=(passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(mach.Id, userPuid, sinceDate, passDetailsFlag, useSecMHDB);
        }

        [TestGroup]
        public class WeirdValuesInDB: TestNode
        {
            //Machine puids have a foreign key constraint in UODB.

            [TestCase, Description("Weird user puids.")]
            [CompoundCase("0x{0:X}", (ulong)0)]
            [CompoundCase("0x{0:X}", (ulong)1)]
            [CompoundCase("0x{0:X}", (ulong)0xffffffffffffffff)]
            [CompoundCase("0x{0:X}", (ulong)0xfa00000000000000)]
            public void UserPuids(TestNode self)
            {
                bool useSecMHDB=!IsDoubleWrite(self);
                ulong userPuid=(ulong)self.MyValues[0];

                MachineEditor mach=MachineEditor.CreateNew();

                MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(userPuid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecMHDB));

                CallAndVerify(mach.Id, userPuid, null, true, useSecMHDB);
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
                bool useSecMHDB=!IsDoubleWrite(self);
                string ipAddress=(string)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, ipAddress, System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecMHDB));

                CallAndVerify(mach.Id, null, null, true, useSecMHDB);
            }

            [TestCase, Description("Different reasons.")]
            [CompoundCase("{0}", (byte)0)]
            [CompoundCase("{0}", (byte)1)]
            [CompoundCase("Max", (byte)99)]
            public void Reasons(TestNode self)
            {
                bool useSecMHDB=!IsDoubleWrite(self);
                byte reason=(byte)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", reason, useSecMHDB));

                CallAndVerify(mach.Id, null, null, true, useSecMHDB);
            }

            [TestCase, Description("Weird gamertags.")]
            [CompoundCase("EmptyString", "")]
            [CompoundCase("null", null)]
            [CompoundCase("MaxSize", "STFU0123456789AB")]
            //[CompoundCase("NullChar", "\0")]  //This is just a little too evil.  Requires some unusually bad data to be placed in the database manually.
            public void Gamertags(TestNode self)
            {
                bool useSecMHDB=!IsDoubleWrite(self);
                string gamertags=(string)self.MyValues[0];

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "123.234.120.210", System.DateTime.UtcNow, 0x80000007, gamertags, gamertags, 1, useSecMHDB));

                CallAndVerify(mach.Id, null, null, true, useSecMHDB);
            }
        }

        [TestCase, Description("There are 1000 rows for a single machine to be returned.")]
        public void OneThousandRows(TestNode self)
        {
            bool useSecMHDB=!IsDoubleWrite(self);

            UserEditor user=UserEditor.CreateNew();
            MachineEditor mach=MachineEditor.CreateNew();

            MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
            for (int i=0; i<1000; ++i)
            {
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0x80000007, "Oldy"+i, "Newy"+(i+1), (byte)(i%10+1), useSecMHDB));
            }

            CallAndVerify(mach.Id, null, null, true, useSecMHDB);
        }

        [TestCase, Description("Tests for what happens to older clients when another value is added in the future.")]
        public class ReasonEnumIsExpandedInTheFuture: TestNode
        {
            public override void PreRun()
            {
                //Add a "future" value to the database to simulate what will happen when a new reason is added in the future.
                WebstoreDB.ExecuteSQLNonQuery(xonline.common.config.ConfigUtil.SecMachineHistoryWebstoreApp, "if ((select count(*) from t_history_reason where ti_reason=128)=0) begin insert into t_history_reason (ti_reason, vc_friendly_name) values (128, 'Test Future Value') end", null);

                //In the future when this data is migrated out of UODB completely, delete this copy:
                UodbWS.ExecuteSQLNonQuery("if ((select count(*) from t_history_reason where ti_reason=128)=0) begin insert into t_history_reason (ti_reason, vc_friendly_name) values (128, 'Test Future Value') end", null);
            }

            public override void Run()
            {
                bool useSecMHDB=!IsDoubleWrite(this);

                UserEditor user=UserEditor.CreateNew();
                MachineEditor mach=MachineEditor.CreateNew();

                MachineGamertagHistoryEditor mghe=MachineGamertagHistoryEditor.FromMachinePuid(mach.Id, useSecMHDB);
                mghe.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 128, useSecMHDB));

                CallAndVerify(mach.Id, null, null, true, useSecMHDB);
            }
        }
    }
}
