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
    public class GamertagHistoryGetByGamertag : GreaterDoubleWriteTestGroup
    {
        public static GamertagHistory GamertagHistoryGetByGamertagVerbose(string gamertag, DateTime? since, bool details, XUserTestSoapClient client)
        {
            if (client == null)
            {
                client = new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling GamertagHistoryGetByGamertag: Gamertag=" + gamertag + ", Since=" + since + ", Details=" + details);
            GamertagHistory ret = client.GamertagHistoryGetByGamertag(gamertag, since, true, details, true);
            Global.RO.Debug("GamertagHistoryGetByGamertag returned: " + HistoryCommon.GamertagHistoryStringer(ret));
            return ret;
        }

        public static GamertagHistory GamertagHistoryGetByGamertagVerbose(string gamertag, DateTime? since, bool details)
        {
            return GamertagHistoryGetByGamertagVerbose(gamertag, since, details, null);
        }

        public static void ComputeAndVerifyGamertagHistory(string gamertag, System.DateTime ?since, bool details, GamertagHistory gottenResult, bool isSecMHDB)
        {
            //lookup the actual rows in the db and convert them into a GamertagHistory that contains the expected result
            GamertagHistory expectedResult = new GamertagHistory();

            UserGamertagHistoryEditor.UserGamertagHistoryEntry []allHistories = UserGamertagHistoryEditor.GetAllHistoryForGamertag(gamertag, isSecMHDB);
            HashSet<ulong> uniqueUsers = new HashSet<ulong>();
            int totalEntries = 0;
            System.DateTime ?first = null;
            System.DateTime ?last = null;
            List<GamertagHistoryDetails> detailsExpectedInResult = new List<GamertagHistoryDetails>();
            foreach (UserGamertagHistoryEditor.UserGamertagHistoryEntry entry in allHistories)
            {
                if (since == null || entry.TimeStamp >= since)
                {
                    if ((entry.OldGamertag != null && (gamertag.ToLower() == entry.OldGamertag.ToLower())) ||
                        (entry.NewGamertag != null && (gamertag.ToLower() == entry.NewGamertag.ToLower())))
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

                        if (!uniqueUsers.Contains(entry.UserPuid))
                        {
                            uniqueUsers.Add(entry.UserPuid);
                        }

                        if (details)
                        {
                            GamertagHistoryDetails detail = new GamertagHistoryDetails();
                            detail.MachinePuid = entry.MachinePuid;
                            detail.UserPuid = entry.UserPuid;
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
            expectedResult.Unique = uniqueUsers.Count;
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

        public static void CallAndVerify(string gamertag, System.DateTime ?since, bool details, bool isSecMHDB)
        {
            GamertagHistory ret = GamertagHistoryGetByGamertagVerbose(gamertag, since, details);

            if (gamertag == null)
            {
                throw new UnexpectedTestResultException("Call unexpectedly succeeded with gamertag was null.");
            }

            ComputeAndVerifyGamertagHistory(gamertag, since, details, ret, isSecMHDB);
        }

        // -----

        [TestCase, Description("One simple row is placed only in the relevent database.")]
        [CompoundCase("NoDate NoDetails MatchOld",     false, false, false)]
        [CompoundCase("WithDate NoDetails MatchOld",   true,  false, false)]
        [CompoundCase("NoDate WithDetails MatchOld",   false, true,  false)]
        [CompoundCase("WithDate WithDetails MatchOld", true,  true,  false)]
        [CompoundCase("NoDate NoDetails MatchNew",     false, false, true)]
        [CompoundCase("WithDate NoDetails MatchNew",   true,  false, true)]
        [CompoundCase("NoDate WithDetails MatchNew",   false, true,  true)]
        [CompoundCase("WithDate WithDetails MatchNew", true,  true,  true)]
        public void SimpleOneRow(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            bool passPastDate = (bool)self.MyValues[0];
            bool passDetailsFlag = (bool)self.MyValues[1];
            bool matchOnNewGamertag = (bool)self.MyValues[2];

            UserEditor userA = UserEditor.CreateNew();
            UserEditor userB = UserEditor.CreateNew();
            UserEditor userC = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(userA.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userA.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, userB.Gamertag, userC.Gamertag, 1, useSecUHDB));

            string gamertagToPass = (matchOnNewGamertag ? userC.Gamertag : userB.Gamertag);
            System.DateTime ?sinceDate = (passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(gamertagToPass, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Do a lookup for a gamertag that has no history.")]
        [CompoundCase("NoDate NoDetails",     false, false)]
        [CompoundCase("WithDate NoDetails",   true,  false)]
        [CompoundCase("NoDate WithDetails",   false, true)]
        [CompoundCase("WithDate WithDetails", true,  true)]
        public void NoMatch(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            bool passPastDate = (bool)self.MyValues[0];
            bool passDetailsFlag = (bool)self.MyValues[1];

            UserEditor user = UserEditor.CreateNew();

            System.DateTime ?sinceDate = (passPastDate?(System.DateTime?)(System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0, 0)):(System.DateTime?)null);
            CallAndVerify(user.Gamertag, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Two simple rows are placed in the database with different dates.")]
        [CompoundCase("MatchOld NoDate NoDetails",         false, null, false)]
        [CompoundCase("MatchOld DateAfterAll NoDetails",   false, 0,    false)]
        [CompoundCase("MatchOld DateAfterOne NoDetails",   false, 2,    false)]
        [CompoundCase("MatchOld DateAfterTwo NoDetails",   false, 4,    false)]
        [CompoundCase("MatchNew NoDate NoDetails",         true,  null, false)]
        [CompoundCase("MatchNew DateAfterAll NoDetails",   true,  0,    false)]
        [CompoundCase("MatchNew DateAfterOne NoDetails",   true,  2,    false)]
        [CompoundCase("MatchNew DateAfterTwo NoDetails",   true,  4,    false)]
        [CompoundCase("MatchOld NoDate WithDetails",       false, null, true)]
        [CompoundCase("MatchOld DateAfterAll WithDetails", false, 0,    true)]
        [CompoundCase("MatchOld DateAfterOne WithDetails", false, 2,    true)]
        [CompoundCase("MatchOld DateAfterTwo WithDetails", false, 4,    true)]
        [CompoundCase("MatchNew NoDate WithDetails",       true,  null, true)]
        [CompoundCase("MatchNew DateAfterAll WithDetails", true,  0,    true)]
        [CompoundCase("MatchNew DateAfterOne WithDetails", true,  2,    true)]
        [CompoundCase("MatchNew DateAfterTwo WithDetails", true,  4,    true)]
        public void TwoRowsDifferentDates(TestNode self)
        {
            System.DateTime now = System.DateTime.UtcNow;
            bool useSecUHDB = !IsDoubleWrite(self);
            bool matchOnNewGamertag = (bool)self.MyValues[0];
            System.TimeSpan ?dateMod = (self.MyValues[1]==null?(System.TimeSpan?)null:(System.TimeSpan?)new System.TimeSpan(0, 0, (int)self.MyValues[1]));
            bool passDetailsFlag = (bool)self.MyValues[2];

            UserEditor userA = UserEditor.CreateNew();
            UserEditor userB = UserEditor.CreateNew();
            UserEditor userC = UserEditor.CreateNew();
            MachineEditor mach = MachineEditor.CreateNew();

            UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(userA.Puid, useSecUHDB);
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userA.Puid, mach.Id, "1.2.3.4", now-new System.TimeSpan(0, 0, 1), 0x80000007, userA.Gamertag, userC.Gamertag, 1, useSecUHDB));
            ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userA.Puid, mach.Id, "4.3.2.1", now-new System.TimeSpan(0, 0, 3), 0x80000006, userC.Gamertag, userB.Gamertag, 2, useSecUHDB));

            string gamertagToPass = (matchOnNewGamertag ? userB.Gamertag : userA.Gamertag);
            System.DateTime ?sinceDate = (dateMod!=null?(System.DateTime?)(now-(System.TimeSpan)dateMod):(System.DateTime?)null);
            CallAndVerify(gamertagToPass, sinceDate, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Three simple rows spanning two users are placed only in the relevent database.")]
        [CompoundCase("{0}Match NoDetails DifferentMachines",   0, false, true)]
        [CompoundCase("{0}Match NoDetails DifferentMachines",   1, false, true)]
        [CompoundCase("{0}Match NoDetails DifferentMachines",   2, false, true)]
        [CompoundCase("{0}Match NoDetails DifferentMachines",   3, false, true)]
        [CompoundCase("{0}Match WithDetails DifferentMachines", 0, true,  true)]
        [CompoundCase("{0}Match WithDetails DifferentMachines", 1, true,  true)]
        [CompoundCase("{0}Match WithDetails DifferentMachines", 2, true,  true)]
        [CompoundCase("{0}Match WithDetails DifferentMachines", 3, true,  true)]
        [CompoundCase("{0}Match WithDetails SameMachine",       0, true,  false)]
        [CompoundCase("{0}Match WithDetails SameMachine",       1, true,  false)]
        [CompoundCase("{0}Match WithDetails SameMachine",       2, true,  false)]
        [CompoundCase("{0}Match WithDetails SameMachine",       3, true,  false)]
        public void SixRowsDifferentUsers(TestNode self)
        {
            System.DateTime now = System.DateTime.UtcNow;
            bool useSecUHDB = !IsDoubleWrite(self);
            int numberMatch = (int)self.MyValues[0];
            bool passDetailsFlag = (bool)self.MyValues[1];
            bool differentMachines = (bool)self.MyValues[2];

            UserEditor userA=UserEditor.CreateNew(); //seen on 0
            UserEditor userB=UserEditor.CreateNew(); //seen on 1
            UserEditor userC=UserEditor.CreateNew(); //seen on 2
            UserEditor userD=UserEditor.CreateNew(); //seen on 3
            UserEditor userE=UserEditor.CreateNew(); //filler
            UserEditor []userMatchCountIndex = new UserEditor[]{userA, userB, userC, userD};
            MachineEditor []machs;
            if (differentMachines)
            {
                machs = new MachineEditor[]{MachineEditor.CreateNew(), MachineEditor.CreateNew(), MachineEditor.CreateNew(), MachineEditor.CreateNew(), MachineEditor.CreateNew(), MachineEditor.CreateNew()};
            }
            else
            {
                MachineEditor mach = MachineEditor.CreateNew();
                machs = new MachineEditor[]{mach, mach, mach, mach, mach, mach};
            }

            UserGamertagHistoryEditor ugheB = UserGamertagHistoryEditor.FromUserPuid(userB.Puid, useSecUHDB);
            ugheB.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userB.Puid, machs[0].Id, "1.1.1.1", now-new System.TimeSpan(0, 0, 1), 0x80000001, userB.Gamertag, userE.Gamertag, 1, useSecUHDB));

            UserGamertagHistoryEditor ugheC = UserGamertagHistoryEditor.FromUserPuid(userC.Puid, useSecUHDB);
            ugheC.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userC.Puid, machs[1].Id, "1.1.1.2", now-new System.TimeSpan(0, 0, 2), 0x80000007, userC.Gamertag, userC.Gamertag, 3, useSecUHDB));
            ugheC.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userC.Puid, machs[2].Id, "1.1.1.3", now-new System.TimeSpan(0, 0, 5), 0x80000006, userD.Gamertag, userE.Gamertag, 2, useSecUHDB));

            UserGamertagHistoryEditor ugheD = UserGamertagHistoryEditor.FromUserPuid(userD.Puid, useSecUHDB);
            ugheD.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userD.Puid, machs[3].Id, "1.1.1.4", now-new System.TimeSpan(0, 0, 1), 0x80000007, userE.Gamertag, userC.Gamertag, 1, useSecUHDB));
            ugheD.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userD.Puid, machs[4].Id, "1.1.1.5", now-new System.TimeSpan(0, 0, 4), 0x80000006, userD.Gamertag, null, 2, useSecUHDB));
            ugheD.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userD.Puid, machs[5].Id, "1.1.1.6", now-new System.TimeSpan(0, 0, 3), 0x80000005, null, userD.Gamertag, 3, useSecUHDB));

            CallAndVerify(userMatchCountIndex[numberMatch].Gamertag, null, passDetailsFlag, useSecUHDB);
        }

        [TestCase, Description("Pass a weird value for gamertag.")]
        [CompoundCase("null", null,                         "Gamertag cannot be null or empty")]
        [CompoundCase("EmptyString", "",                    "Gamertag cannot be null or empty")]
        [CompoundCase("TooLongString", "ThisIsJustTooLong", "Gamertag too long")]
        public void BadGamertag(TestNode self)
        {
            bool useSecUHDB = !IsDoubleWrite(self);
            string gamertagToPass = (string)self.MyValues[0];
            string expectedSoapError = (string)self.MyValues[1];

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate{CallAndVerify(gamertagToPass, null, true, useSecUHDB);}, expectedSoapError);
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
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, user.Gamertag, user.Gamertag, 1, useSecUHDB));

                CallAndVerify(user.Gamertag, null, true, useSecUHDB);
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
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, ipAddress, System.DateTime.UtcNow, 0x80000007, user.Gamertag, user.Gamertag, 1, useSecUHDB));

                CallAndVerify(user.Gamertag, null, true, useSecUHDB);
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
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow, 0x80000007, user.Gamertag, user.Gamertag, reason, useSecUHDB));

                CallAndVerify(user.Gamertag, null, true, useSecUHDB);
            }

            [TestCase, Description("Weird gamertags in the db.")]
            [CompoundCase("EmptyString", "")]
            [CompoundCase("null", null)]
            [CompoundCase("MaxSize", "STFU0123456789AB")]
            public void Gamertags(TestNode self)
            {
                bool useSecUHDB = !IsDoubleWrite(self);
                string gamertags = (string)self.MyValues[0];

                UserEditor user = UserEditor.CreateNew();
                MachineEditor mach = MachineEditor.CreateNew();

                UserGamertagHistoryEditor ughe = UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "123.234.120.210", System.DateTime.UtcNow, 0x80000007, user.Gamertag, gamertags, 1, useSecUHDB));

                CallAndVerify(user.Gamertag, null, true, useSecUHDB);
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
                ughe.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, mach.Id, "1.2.3.4", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0x80000007, user.Gamertag, user.Gamertag, (byte)(i%10+1), useSecUHDB));
            }

            CallAndVerify(user.Gamertag, null, true, useSecUHDB);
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

            XUserTestUtil.ExecuteCallExpecting403(delegate{GamertagHistoryGetByGamertagVerbose(user.Gamertag, null, true, client);});
        }
    }
}
