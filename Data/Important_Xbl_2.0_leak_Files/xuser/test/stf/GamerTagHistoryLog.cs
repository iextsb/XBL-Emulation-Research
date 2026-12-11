using System;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;

using xonline.common.config;
using xonline.xuser.soap;

namespace XUserTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class GamertagHistoryLog : GreaterDoubleWriteTestGroup
    {
        public static void GamertagHistoryLogVerbose(GamertagHistoryDetails gthd, XUserTestSoapClient client)
        {
            if (client == null)
            {
                client = new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling GamertagHistoryLog: gthd=" + HistoryCommon.GamertagHistoryDetailsStringer(gthd));
            client.GamertagHistoryLog(gthd);
            Global.RO.Debug("GamertagHistoryLog returned.");
        }

        public static void GamertagHistoryLogVerbose(GamertagHistoryDetails gthd)
        {
            GamertagHistoryLogVerbose(gthd, null);
        }

        public class CallAndVerifier : LogAccumulatorAndCaller<GamertagHistoryDetails, UserGamertagHistoryEditor.UserGamertagHistoryEntry>
        {
            public override UserGamertagHistoryEditor.UserGamertagHistoryEntry ConvertCallTypeToDbType(GamertagHistoryDetails log)
            {
                return new UserGamertagHistoryEditor.UserGamertagHistoryEntry
                {
                    UserPuid    = log.UserPuid,
                    MachinePuid = HistoryCommon.TruncateXboxComMachinePuid(log.MachinePuid),
                    IpAddress   = log.IpAddress,
                    TimeStamp   = log.Timestamp,
                    Hr          = log.Result,
                    OldGamertag = log.OldGamertag,
                    NewGamertag = log.NewGamertag,
                    Reason      = (byte)log.Reason,
                    HashBucket  = -1 //recomputed later to be correct
                };
            }

            public override UserGamertagHistoryEditor.UserGamertagHistoryEntry[] GetActualRowsFromDb(ulong userPuid, bool hitSecHistoryDbInsteadOfUodb)
            {
                return UserGamertagHistoryEditor.FromUserPuid(userPuid, hitSecHistoryDbInsteadOfUodb).GetAllHistory();
            }

            public override ulong GetUserPuid(GamertagHistoryDetails log)
            {
                return log.UserPuid;
            }

            public override ulong GetUserPuid(UserGamertagHistoryEditor.UserGamertagHistoryEntry log)
            {
                return log.UserPuid;
            }

            public override void SetHashBucket(UserGamertagHistoryEditor.UserGamertagHistoryEntry log, short bucket)
            {
                log.HashBucket = bucket;
            }
        }

        //Get a unique puid in the correct range but no actual user created for it
        public static ulong AllocateUserPuid()
        {
            return UserEditor.AllocatePuid();
        }

        //create a user and return their puid
        public static ulong GenerateUserPuid()
        {
            return UserEditor.CreateNew().Puid;
        }

        public static ulong GenerateMachinePuid()
        {
            return MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
        }

        public static GamertagHistoryDetails GenerateDetails(ulong userPuid, ulong? machinePuid, string ip, System.DateTime timestamp, uint hr, byte reason, string oldGamertag, string newGamertag)
        {
            UserEditor user = null;

            if (newGamertag == "_" || oldGamertag == "_")
            {
                user = UserEditor.CreateNew();
            }

            // The underscore is just a signal character to use the auto generated gamertag so that we can still pass in null when we want to.
            if (newGamertag == "_")
            {
                newGamertag = user.Gamertag;
            }

            if (oldGamertag == "_")
            {
                string baseGt = newGamertag;
                if (baseGt == null || baseGt.Length < 5)
                {
                    baseGt = user.Gamertag;
                }

                oldGamertag = baseGt.Substring(0, baseGt.Length-4) + "_old";
                if (oldGamertag.Length > 15)
                {
                    oldGamertag = oldGamertag.Substring(oldGamertag.Length-15, 15);
                }
            }

            return new GamertagHistoryDetails
            {
                UserPuid = userPuid,
                MachinePuid = machinePuid,
                IpAddress = ip,
                Timestamp = timestamp,
                Result = hr,
                Reason = reason,
                OldGamertag = oldGamertag,
                NewGamertag = newGamertag,
            };
        }

        // --

        [TestCase, Description("One simple row with all fields present as normal values.")]
        public void SimpleMainline(TestNode self)
        {
            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for MachinePuid that are invalid platforms.")]
        [CompoundCase("0x{0:X}", (ulong)0,                  "MachinePuid is invalid")]
        [CompoundCase("0x{0:X}", (ulong)1,                  "MachinePuid is invalid")]
        [CompoundCase("0x{0:X}", (ulong)0xABCD000012340000, "MachinePuid is invalid")]
        [CompoundCase("0x{0:X}", (ulong)0xFFFFFFFFFFFFFFFF, "MachinePuid is invalid")]
        public void VariousInvalidMachinePuids(TestNode self)
        {
            ulong ?machinePuid = (self.MyValues[0]==null?(ulong?)null:(ulong?)(ulong)self.MyValues[0]);
            string expectedSoapError = (string)self.MyValues[1];

            CallAndVerifier cav = new CallAndVerifier();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
                },
                expectedSoapError);

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for MachinePuid that are valid.  XUser only validates the range, not that the machine exists.")]
        [CompoundCase("{0}", MachineType.Xbox1)]
        [CompoundCase("{0}", MachineType.Xbox360)]
        [CompoundCase("{0}", MachineType.PC)]
        [CompoundCase("{0}", MachineType.Phone)]
        [CompoundCase("XboxComZero", (ulong)0xffed000000000000)]
        [CompoundCase("XboxComNonzero", (ulong)0xffed0000ffffffff)]
        [CompoundCase("null",    null)]
        public void VariousValidMachinePuids(TestNode self)
        {
            ulong ?machinePuid;
            if (self.MyValues[0] == null)
            {
                machinePuid = null;
            }
            else if (self.MyValues[0] is MachineType)
            {
                machinePuid = MachineEditor.AllocateMachinePuid((MachineType)self.MyValues[0]);
            }
            else
            {
                machinePuid = (ulong)self.MyValues[0];
            }

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for UserPuid.")]
        [CompoundCase("0x{0:X}",    (ulong)0,                  "UserPuid is invalid")]
        [CompoundCase("0x{0:X}",    (ulong)1,                  "UserPuid is invalid")]
        [CompoundCase("0x{0:X}",    (ulong)0xFFFFFFFFFFFFFFFF, "UserPuid is invalid")]
        [CompoundCase("ValidRange", null,                      "UserPuid is invalid")]
        public void VariousInvalidUserPuids(TestNode self)
        {
            ulong userPuid = (self.MyValues[0]!=null?(ulong)self.MyValues[0]:AllocateUserPuid());
            string expectedSoapError = (string)self.MyValues[1];

            CallAndVerifier cav = new CallAndVerifier();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(userPuid, GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
                },
                expectedSoapError);

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for IpAddress.")]
        [CompoundCase("EmptyString", "")]
        [CompoundCase("null", null)]
        [CompoundCase("{0}", "Not.An.IP.Addy")]
        [CompoundCase("{0}", "Woops")]
        [CompoundCase("SingleDot", ".")]
        [CompoundCase("{0}", "999.999.999.999")]
        [CompoundCase("{0}", "0.0.0.0")]
        [CompoundCase("{0}", "100.002.003.0004")]
        public void VariousIPAddress(TestNode self)
        {
            string ip = (string)self.MyValues[0];

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), ip, System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for Timestamp.")]
        public class VariousTimestamps : TestNode
        {
            protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
            {
                instances.Add(new CompoundCaseAttribute("MaxDotNetDateTime", System.DateTime.MaxValue,                                   null));
                instances.Add(new CompoundCaseAttribute("MinDotNetDateTime", System.DateTime.MinValue,                                   "Invalid timestamp:1/1/0001"));
                instances.Add(new CompoundCaseAttribute("MinSqlDateTime",    (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue, null));
            }

            public override void Run()
            {
                System.DateTime timestamp = (System.DateTime)MyValues[0];
                string expectedSoapError = (string)MyValues[1];

                GamertagHistoryDetails ghd = GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", timestamp, 0x80000000, 1, "_", "_");

                CallAndVerifier cav = new CallAndVerifier();
                if (expectedSoapError == null)
                {
                    cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd);
                }
                else
                {
                    XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                        {
                            cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd);
                        },
                        expectedSoapError);
                }
                cav.Verify(IsDoubleWrite(this));
            }
        }

        [TestCase, Description("Various values for HResult.")]
        [CompoundCase("0x{0:X}", (uint)0)]
        [CompoundCase("0x{0:X}", (uint)1)]
        [CompoundCase("0x{0:X}", (uint)0x7fffffff)]
        [CompoundCase("0x{0:X}", (uint)0x80000000)]
        [CompoundCase("0x{0:X}", (uint)0xffffffff)]
        public void VariousHResults(TestNode self)
        {
            uint hresult = (uint)self.MyValues[0];

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, hresult, 1, "_", "_"));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for Reason.")]
        [CompoundCase("0x{0:X}", (byte)0)]
        [CompoundCase("0x{0:X}", (byte)1)]
        [CompoundCase("Max", (byte)99)]
        public void VariousValidReasons(TestNode self)
        {
            byte reason = (byte)self.MyValues[0];

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, "_", "_"));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Values for Reason that are not in t_history_reasons.")]
        [CompoundCase("0x{0:X}", (byte)255)] //passes through protocol but isn't valid
        public void VariousInvalidReasons(TestNode self)
        {
            byte reason = (byte)self.MyValues[0];

            CallAndVerifier cav = new CallAndVerifier();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, "_", "_"));
                },
                "HistoryReason is invalid");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for OldGamertag and NewGamertag.")]
        [CompoundCase("OldGamertag=EmptyString",    "",                 "_",                 null)]
        [CompoundCase("OldGamertag=null",           null,               "_",                 null)]
        [CompoundCase("OldGamertag=MaxValid",      "STFU0123456789A",   "_",                 null)]
        [CompoundCase("OldGamertag=MaxInvalid",    "STFU0123456789AB",  "_",                 null)] //Technically this is also invalid.  However it does fit in the DB... so it was decided to just accept it anyways for now.
        [CompoundCase("OldGamertag=BiggerThanMax", "STFU0123456789ABC", "_",                 "Gamertag too long")]
        [CompoundCase("OldGamertag=LineBreak",      "\n",               "_",                 null)]
        [CompoundCase("NewGamertag=EmptyString",    "_",                "",                  null)]
        [CompoundCase("NewGamertag=null",           "_",                null,                null)]
        [CompoundCase("NewGamertag=MaxValid",       "_",                "STFU0123456789A",   null)]
        [CompoundCase("NewGamertag=MaxInvalid",     "_",                "STFU0123456789AB",  null)] //Technically this is also invalid.  However it does fit in the DB... so it was decided to just accept it anyways for now.
        [CompoundCase("NewGamertag=BiggerThanMax",  "_",                "STFU0123456789ABC", "Gamertag too long")]
        [CompoundCase("BothGamertag=null",          null,               null,                "cannot be null")]
        [CompoundCase("OldGamertag=NewGamertag",    "SameOldAndNew",    "SameOldAndNew",     "NewGamertag and OldGamertag cannot be equal")]
        public void VariousGamertags(TestNode self)
        {
            string gamertagOld = (string)self.MyValues[0];
            string gamertagNew = (string)self.MyValues[1];
            string expectedSoapError = (string)self.MyValues[2];

            GamertagHistoryDetails ghd = GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, gamertagOld, gamertagNew);

            CallAndVerifier cav = new CallAndVerifier();
            if (expectedSoapError == null)
            {
                cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd);
            }
            else
            {
                XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                    {
                        cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd);
                    },
                    expectedSoapError);
            }
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Calls log multiple times with the same user puid.")]
        public void LogMultiple(TestNode self)
        {
            ulong []machinePuid = new ulong[]{GenerateMachinePuid(), GenerateMachinePuid()};
            ulong userPuid = GenerateUserPuid();

            CallAndVerifier cav = new CallAndVerifier();
            for (int i=0; i<10; ++i)
            {
                cav.CallAndAccumulate(GamertagHistoryLogVerbose, GenerateDetails(userPuid, machinePuid[i%2], "1.2.3."+i, System.DateTime.UtcNow-new System.TimeSpan(0, 0, i), (uint)i*10+10, (byte)i, "_", "_"));
            }
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Calls log twice with the same user puid, using the same timestamp for both calls.")]
        [CompoundCase("SameData", true)]
        [CompoundCase("DifferentData", false)]
        public void LogTwoSameUsersSameTime(TestNode self)
        {
            bool isDataTheSame = (bool)self.MyValues[0];

            ulong userPuid = GenerateUserPuid();
            ulong machinePuid = GenerateMachinePuid();
            System.DateTime now = System.DateTime.UtcNow;
            GamertagHistoryDetails ghd1 = GenerateDetails(userPuid, machinePuid, "1.2.3.4", now, 0x80000000, 1, "_", "_");
            GamertagHistoryDetails ghd2 = ghd1;

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd1);

            if (!isDataTheSame)
            {
                ghd2=GenerateDetails(userPuid, machinePuid, "1.2.3.5", now, 0x80000001, 2, "_", "_");
            }

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(GamertagHistoryLogVerbose, ghd2);}, "existing log record found");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Pass null for the only parameter.")]
        public void PassNull(TestNode self)
        {
            CallAndVerifier cav = new CallAndVerifier();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(GamertagHistoryLogVerbose, null);
                },
                "Null parameter: GamertagHistoryDetails");

            cav.Verify(IsDoubleWrite(self));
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

            ulong userPuid = GenerateUserPuid();
            ulong machinePuid = GenerateMachinePuid();
            GamertagHistoryDetails ghd = GenerateDetails(userPuid, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_");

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
                    client.ReplaceXAuthdataClaims(new Microsoft.IdentityModel.Claims.Claim[]{AuthTestHelper.MakeUserPuidClaim(userPuid)});
                }
            }

            XUserTestUtil.ExecuteCallExpecting403(delegate{GamertagHistoryLogVerbose(ghd, client);});
        }
    }
}
