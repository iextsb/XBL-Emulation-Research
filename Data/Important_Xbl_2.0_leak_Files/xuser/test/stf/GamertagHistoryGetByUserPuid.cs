using System;
using System.Collections.Generic;

using xonline.common.service;
using xonline.xuser.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

namespace XUserTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class GamertagHistoryGetByUserPuid : GreaterDoubleWriteTestGroup
    {
        public static GamertagHistory GamertagHistoryGetByUserPuidVerbose(Puid userPuid, Puid ?machinePuid, DateTime? since, bool details, XUserTestSoapClient client)
        {
            if (client == null)
            {
                client = new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling GamertagHistoryGetByUserPuid: UserPuid=" + userPuid + ", MachinePuid=" + machinePuid + ", Since=" + since + ", Details=" + details);
            GamertagHistory ret = client.GamertagHistoryGetByUserPuid((ulong)userPuid, true, (ulong?)machinePuid, true, since, true, details, true);
            Global.RO.Debug("GamertagHistoryGetByUserPuid returned: " + HistoryCommon.GamertagHistoryStringer(ret));
            return ret;
        }

        public static GamertagHistory GamertagHistoryGetByUserPuidVerbose(Puid userPuid, Puid ?machinePuid, DateTime? since, bool details)
        {
            return GamertagHistoryGetByUserPuidVerbose(userPuid, machinePuid, since, details, null);
        }

        public static void ComputeAndVerifyGamertagHistory(Puid userPuid, Puid ?machinePuid, System.DateTime ?since, bool details, GamertagHistory gottenResult, bool isSecMHDB)
        {
            //lookup the actual rows in the db and convert them into a GamertagHistory that contains the expected result
            GamertagHistory expectedResult = new GamertagHistory();

            UserGamertagHistoryEditor.UserGamertagHistoryEntry []allHistories = UserGamertagHistoryEditor.FromUserPuid(userPuid, isSecMHDB).GetAllHistory();
            HashSet<ulong?> uniqueMachines = new HashSet<ulong?>();
            int totalEntries = 0;
            System.DateTime ?first = null;
            System.DateTime ?last = null;
            List<GamertagHistoryDetails> detailsExpectedInResult = new List<GamertagHistoryDetails>();
            foreach (UserGamertagHistoryEditor.UserGamertagHistoryEntry entry in allHistories)
            {
                if (since == null || entry.TimeStamp >= since)
                {
                    if ((machinePuid == null || machinePuid == entry.MachinePuid))
                    {
                        ++totalEntries;

                        if (first == null || first > entry.TimeStamp)
                        {
                            first = entry.TimeStamp;
                        }

                        if (last == null || last < entry.TimeStamp)
                        {
                            last = entry.TimeStamp;
                        }

                        if (!uniqueMachines.Contains(entry.MachinePuid))
                        {
                            uniqueMachines.Add(entry.MachinePuid);
                        }

                        if (details)
                        {
                            GamertagHistoryDetails detail = new GamertagHistoryDetails();
                            detail.MachinePuid = entry.MachinePuid;
                            detail.UserPuid = userPuid;
                            detail.IpAddress = entry.IpAddress;
                            detail.Timestamp = entry.TimeStamp;
                            detail.Result = entry.Hr;
                            detail.Reason = entry.Reason;
                            detail.OldGamertag = entry.OldGamertag;
                            detail.NewGamertag = entry.NewGamertag;
                            detailsExpectedInResult.Add(detail);
                        }
                    }
                }
            }

            expectedResult.Total = totalEntries;
            expectedResult.Unique = uniqueMachines.Count;
            expectedResult.First = first;
            expectedResult.Last = last;
            expectedResult.Details = detailsExpectedInResult.ToArray();
            if (!details)
            {
                expectedResult.Details = null;
            }

            //Verify
            HistoryCommon.VerifyGamertagHistory(expectedResult, gottenResult);
        }

        public static void CallAndVerify(Puid userPuid, Puid ?machinePuid, System.DateTime ?since, bool details, bool isSecMHDB)
        {
            GamertagHistory ret = GamertagHistoryGetByUserPuidVerbose(userPuid, machinePuid, since, details);
            ComputeAndVerifyGamertagHistory(userPuid, machinePuid, since, details, ret, isSecMHDB);
        }

        // -----

        [TestCase, Description("One simple row is placed only in the relevent database.")]
        [CompoundCase("NoMachinePuid NoDate NoDetails",       false, false, false)]
        [CompoundCase("WithMachinePuid NoDate NoDetails",     true,  false, false)]
        [CompoundCase("NoMachinePuid WithDate NoDetails",     false, true,  false)]
        [CompoundCase("WithMachinePuid WithDate NoDetails",   true,  true,  false)]
        [CompoundCase("NoMachinePuid NoDate WithDetails",     false, false, true)]
        [CompoundCase("WithMachinePuid NoDate WithDetails",   true,  false, true)]
        [CompoundCase("NoMachinePuid WithDate WithDetails",   false, true,  true)]
        [CompoundCase("WithMachinePuid WithDate WithDetails", true,  true,  true)]
        public void SimpleOneRow(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            bool passMachinePuid = (bool)self.MyValues[0];
            bool passPastDate = (bool)self.MyValues[1];
            bool passDetailsFlag = (bool)self.MyValues[2];

            UserEditor user = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecUHDB));

            ulong ?machinePuid = (passMachinePuid?(ulong?)mach.Id:(ulong?)null);
            System.DateTime ?sinceDate = (passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(user.Puid, machinePuid, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Two simple rows are placed in the database with different dates.")]
        [CompoundCase("NoMachinePuid NoDate NoDetails",           false, null, false)]
        [CompoundCase("NoMachinePuid DateAfterAll NoDetails",     false, 0,    false)]
        [CompoundCase("NoMachinePuid DateAfterOne NoDetails",     false, 2,    false)]
        [CompoundCase("NoMachinePuid DateAfterTwo NoDetails",     false, 4,    false)]
        [CompoundCase("WithMachinePuid NoDate NoDetails",         true,  null, false)]
        [CompoundCase("WithMachinePuid DateAfterAll NoDetails",   true,  0,    false)]
        [CompoundCase("WithMachinePuid DateAfterOne NoDetails",   true,  2,    false)]
        [CompoundCase("WithMachinePuid DateAfterTwo NoDetails",   true,  4,    false)]
        [CompoundCase("NoMachinePuid NoDate WithDetails",         false, null, true)]
        [CompoundCase("NoMachinePuid DateAfterAll WithDetails",   false, 0,    true)]
        [CompoundCase("NoMachinePuid DateAfterOne WithDetails",   false, 2,    true)]
        [CompoundCase("NoMachinePuid DateAfterTwo WithDetails",   false, 4,    true)]
        [CompoundCase("WithMachinePuid NoDate WithDetails",       true,  null, true)]
        [CompoundCase("WithMachinePuid DateAfterAll WithDetails", true,  0,    true)]
        [CompoundCase("WithMachinePuid DateAfterOne WithDetails", true,  2,    true)]
        [CompoundCase("WithMachinePuid DateAfterTwo WithDetails", true,  4,    true)]
        public void TwoRowsDifferentDates(TestNode self)
        {
            System.DateTime now = System.DateTime.UtcNow;
            bool useSecUHDB = !IsDoubleWrite(self);
            bool passMachinePuid = (bool)self.MyValues[0];
            System.TimeSpan ?dateMod = (self.MyValues[1]==null?(System.TimeSpan?)null:(System.TimeSpan?)new System.TimeSpan(0, 0, (int)self.MyValues[1]));
            bool passDetailsFlag = (bool)self.MyValues[2];

            UserEditor user = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe=UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", now-new System.TimeSpan(0, 0, 1), 0x80000007, "OldyA", "NewyA", 1, useSecUHDB));
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "4.3.2.1", now-new System.TimeSpan(0, 0, 3), 0x80000006, "OldyB", "NewyB", 2, useSecUHDB));

            ulong ?machinePuid = (passMachinePuid?(ulong?)mach.Id:(ulong?)null);
            System.DateTime ?sinceDate = (dateMod!=null?(System.DateTime?)(now-(System.TimeSpan)dateMod):(System.DateTime?)null);
            CallAndVerify(user.Puid, machinePuid, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Three simple rows spanning two users are placed only in the relevent database.")]
        [CompoundCase("NoMachinePuid NoDate NoDetails",         null, null, false)]
        [CompoundCase("UserA NoDate NoDetails",                 0,    null, false)]
        [CompoundCase("UserB NoDate NoDetails",                 1,    null, false)]
        [CompoundCase("NoMachinePuid DateAfterOne NoDetails",   null, 2,    false)]
        [CompoundCase("UserA DateAfterOne NoDetails",           0,    2,    false)]
        [CompoundCase("UserB DateAfterOne NoDetails",           1,    2,    false)]
        [CompoundCase("NoMachinePuid DateAfterTwo NoDetails",   null, 4,    false)]
        [CompoundCase("UserA DateAfterTwo NoDetails",           0,    4,    false)]
        [CompoundCase("UserB DateAfterTwo NoDetails",           1,    4,    false)]
        [CompoundCase("NoMachinePuid NoDate WithDetails",       null, null, true)]
        [CompoundCase("UserA NoDate WithDetails",               0,    null, true)]
        [CompoundCase("UserB NoDate WithDetails",               1,    null, true)]
        [CompoundCase("NoMachinePuid DateAfterOne WithDetails", null, 2,    true)]
        [CompoundCase("UserA DateAfterOne WithDetails",         0,    2,    true)]
        [CompoundCase("UserB DateAfterOne WithDetails",         1,    2,    true)]
        [CompoundCase("NoMachinePuid DateAfterTwo WithDetails", null, 4,    true)]
        [CompoundCase("UserA DateAfterTwo WithDetails",         0,    4,    true)]
        [CompoundCase("UserB DateAfterTwo WithDetails",         1,    4,    true)]
        public void ThreeRowsTwoUsersDifferentDates(TestNode self)
        {
            System.DateTime now = System.DateTime.UtcNow;
            bool useSecUHDB = !IsDoubleWrite(self);
            int ?passMachinePuid = (self.MyValues[0]!=null?(int)self.MyValues[0]:(int?)null);
            System.TimeSpan ?dateMod = (self.MyValues[1]==null?(System.TimeSpan?)null:(System.TimeSpan?)new System.TimeSpan(0, 0, (int)self.MyValues[1]));
            bool passDetailsFlag = (bool)self.MyValues[2];

            UserEditor user=UserEditor.CreateNew();
            MachineEditor []machs=new MachineEditor[]{MachineEditor.CreateNew(), MachineEditor.CreateNew()};

            UserGamertagHistoryEditor ughe=UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machs[0].Id, "1.2.3.1", now-new System.TimeSpan(0, 0, 1), 0x80000007, "OldyA", "NewyC", 1, useSecUHDB));
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machs[0].Id, "1.2.3.2", now-new System.TimeSpan(0, 0, 5), 0x80000006, "OldyA", "NewyD", 2, useSecUHDB));
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machs[1].Id, "1.2.3.3", now-new System.TimeSpan(0, 0, 3), 0x80000005, "OldyB", "NewyE", 3, useSecUHDB));

            ulong ?machinePuid=(passMachinePuid!=null?machs[(int)passMachinePuid].Id:(ulong?)null);
            System.DateTime ?sinceDate=(dateMod!=null?(System.DateTime?)(now-(System.TimeSpan)dateMod):(System.DateTime?)null);
            CallAndVerify(user.Puid, machinePuid, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("No rows for the machine.")]
        [CompoundCase("NoMachinePuid NoDate NoDetails",       false, false, false)]
        [CompoundCase("WithMachinePuid NoDate NoDetails",     true,  false, false)]
        [CompoundCase("NoMachinePuid WithDate NoDetails",     false, true,  false)]
        [CompoundCase("NoMachinePuid NoDate WithDetails",     false, false, true)]
        [CompoundCase("WithMachinePuid WithDate WithDetails", true,  true,  true)]
        public void NoRows(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            bool passMachinePuid = (bool)self.MyValues[0];
            bool passPastDate = (bool)self.MyValues[1];
            bool passDetailsFlag = (bool)self.MyValues[2];

            UserEditor user = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            ulong ?machinePuid = (passMachinePuid?(ulong?)mach.Id:(ulong?)null);
            System.DateTime ?sinceDate = (passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(user.Puid, machinePuid, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestGroup]
        public class WeirdValuesInDB: TestNode
        {
            //User puids have a foreign key constraint in UODB.

            [TestCase, Description("Weird machine puids.")]
            [CompoundCase("null",    null)]
            [CompoundCase("0x{0:X}", (ulong)0)]
            [CompoundCase("0x{0:X}", (ulong)1)]
            [CompoundCase("0x{0:X}", (ulong)0xffffffffffffffff)]
            [CompoundCase("0x{0:X}", (ulong)0xfa00000000000000)]
            public void MachinePuids(TestNode self)
            {
                bool useSecUHDB = !IsDoubleWrite(self);
                ulong ?machinePuid = (self.MyValues[0]==null?(ulong?)null:(ulong?)(ulong)self.MyValues[0]);

                UserEditor user = UserEditor.CreateNew();

                UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecUHDB));

                CallAndVerify(user.Puid, machinePuid, null, true, useSecUHDB);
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
                bool useSecUHDB = !IsDoubleWrite(self);
                string ipAddress = (string)self.MyValues[0];

                UserEditor user = UserEditor.CreateNew();
                MachineEditor mach = MachineEditor.CreateNew();

                UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, ipAddress, System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", 1, useSecUHDB));

                CallAndVerify(user.Puid, null, null, true, useSecUHDB);
            }

            [TestCase, Description("Different reasons.")]
            [CompoundCase("{0}", (byte)0)]
            [CompoundCase("{0}", (byte)1)]
            [CompoundCase("Max", (byte)99)]
            public void Reasons(TestNode self)
            {
                bool useSecUHDB = !IsDoubleWrite(self);
                byte reason = (byte)self.MyValues[0];

                UserEditor user = UserEditor.CreateNew();
                MachineEditor mach = MachineEditor.CreateNew();

                UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "Oldy", "Newy", reason, useSecUHDB));

                CallAndVerify(user.Puid, null, null, true, useSecUHDB);
            }

            [TestCase, Description("Weird gamertags.")]
            [CompoundCase("EmptyString", "")]
            [CompoundCase("null", null)]
            [CompoundCase("MaxSize", "STFU0123456789AB")]
            //[CompoundCase("NullChar", "\0")]  //This is just a little too evil.  Requires some unusually bad data to be placed in the database manually.
            public void Gamertags(TestNode self)
            {
                bool useSecUHDB = !IsDoubleWrite(self);
                string gamertags = (string)self.MyValues[0];

                UserEditor user = UserEditor.CreateNew();
                MachineEditor mach = MachineEditor.CreateNew();

                UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "123.234.120.210", System.DateTime.UtcNow, 0x80000007, gamertags, gamertags, 1, useSecUHDB));

                CallAndVerify(user.Puid, null, null, true, useSecUHDB);
            }
        }

        [TestCase, Description("There are 1000 rows for a single machine to be returned.")]
        public void OneThousandRows(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);

            UserEditor user = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
            for (int i=0; i<1000; ++i)
            {
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0x80000007, "Oldy"+i, "Newy"+(i+1), (byte)(i%10+1), useSecUHDB));
            }

            CallAndVerify(user.Puid, null, null, true, useSecUHDB);
        }

        [TestCase, Description("Basic mainline test that does not put xauthdata in the http request or puts irrelevent xauthdata in the request.")]
        [CompoundCase("NoHeader",  false, false)]
        [CompoundCase("NoClaim",   true,  false)]
        [CompoundCase("UserClaim", true,  true)]
        public void XAuthData(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            bool allowHeader = (bool)self.MyValues[0];
            bool setClaim = (bool)self.MyValues[1];

            UserEditor user = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, "A", "B", 1, useSecUHDB));

            XUserTestSoapClient client = new XUserTestSoapClient();

            if (!allowHeader)
            {
                client.AllowAuthHeaderToBeAdded = allowHeader;
            }
            else
            {
                if (!setClaim)
                {
                    client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[0]);
                }
                else
                {
                    client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(user.Puid)});
                }
            }

            XUserTestUtil.ExecuteCallExpecting403(delegate{GamertagHistoryGetByUserPuidVerbose(user.Puid, mach.Id, null, true, client);});
        }
    }
}
