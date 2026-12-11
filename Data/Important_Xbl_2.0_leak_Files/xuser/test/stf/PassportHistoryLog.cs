using System;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;

using xonline.common.config;
using xonline.xuser.soap;

namespace XUserTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class PassportHistoryLog : GreaterDoubleWriteTestGroup
    {
        public static void PassportHistoryLogVerbose(PassportHistoryDetails gthd, XUserTestSoapClient client)
        {
            if (client == null)
            {
                client = new XUserTestSoapClient();
            }

            Global.RO.Debug("Calling PassportHistoryLog: gthd=" + HistoryCommon.PassportHistoryDetailsStringer(gthd));
            client.PassportHistoryLog(gthd);
            Global.RO.Debug("PassportHistoryLog returned.");
        }

        public static void PassportHistoryLogVerbose(PassportHistoryDetails gthd)
        {
            PassportHistoryLogVerbose(gthd, null);
        }

        public class CallAndVerifier : LogAccumulatorAndCaller<PassportHistoryDetails, UserPassportHistoryEditor.UserPassportHistoryEntry>
        {
            public override UserPassportHistoryEditor.UserPassportHistoryEntry ConvertCallTypeToDbType(PassportHistoryDetails log)
            {
                return new UserPassportHistoryEditor.UserPassportHistoryEntry
                {
                    UserPuid    = log.UserPuid,
                    MachinePuid = HistoryCommon.TruncateXboxComMachinePuid(log.MachinePuid),
                    IpAddress   = log.IpAddress,
                    TimeStamp   = log.Timestamp,
                    Hr          = log.Result,
                    OldPassport = log.OldPassportPuid,
                    NewPassport = log.NewPassportPuid,
                    Reason      = (byte)log.Reason,
                    HashBucket  = -1 //recomputed later to be correct
                };
            }

            public override UserPassportHistoryEditor.UserPassportHistoryEntry[] GetActualRowsFromDb(ulong userPuid, bool hitSecHistoryDbInsteadOfUodb)
            {
                return UserPassportHistoryEditor.FromUserPuid(userPuid, hitSecHistoryDbInsteadOfUodb).GetAllHistory();
            }

            public override ulong GetUserPuid(PassportHistoryDetails log)
            {
                return log.UserPuid;
            }

            public override ulong GetUserPuid(UserPassportHistoryEditor.UserPassportHistoryEntry log)
            {
                return log.UserPuid;
            }

            public override void SetHashBucket(UserPassportHistoryEditor.UserPassportHistoryEntry log, short bucket)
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

        public static ulong RandomPuid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
        }

        public static PassportHistoryDetails GenerateDetails(ulong userPuid, ulong? machinePuid, string ip, System.DateTime timestamp, uint hr, byte reason, ulong ?oldPassportPuid, ulong ?newPassportPuid)
        {
            return new PassportHistoryDetails
            {
                UserPuid = userPuid,
                MachinePuid = machinePuid,
                IpAddress = ip,
                Timestamp = timestamp,
                Result = hr,
                Reason = reason,
                OldPassportPuid = oldPassportPuid,
                NewPassportPuid = newPassportPuid,
            };
        }

        // --

        [TestCase, Description("One simple row with all fields present as normal values.")]
        public void SimpleMainline(TestNode self)
        {
            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
                    cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
                },
                expectedSoapError);

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for MachinePuid that are valid.  XUser only validates the range, not that the machine exists.")]
        [CompoundCase("{0}",            MachineType.Xbox1)]
        [CompoundCase("{0}",            MachineType.Xbox360)]
        [CompoundCase("{0}",            MachineType.PC)]
        [CompoundCase("{0}",            MachineType.Phone)]
        [CompoundCase("XboxComZero",    (ulong)0xffed000000000000)]
        [CompoundCase("XboxComNonzero", (ulong)0xffed0000ffffffff)]
        [CompoundCase("null",           null)]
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
            cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
                    cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(userPuid, GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), ip, System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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

                PassportHistoryDetails ghd = GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", timestamp, 0x80000000, 1, RandomPuid(), RandomPuid());

                CallAndVerifier cav = new CallAndVerifier();
                if (expectedSoapError == null)
                {
                    cav.CallAndAccumulate(PassportHistoryLogVerbose, ghd);
                }
                else
                {
                    XUserTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(PassportHistoryLogVerbose, ghd);}, expectedSoapError);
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
            cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, hresult, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid(), RandomPuid()));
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
                    cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid(), RandomPuid()));
                },
                "HistoryReason is invalid");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for OldPassportPuid and NewPassportPuid.")]
        [CompoundCase("OldPassportPuid=0x{0:X}",   (ulong)0,           null,               null)]
        [CompoundCase("OldPassportPuid=0x{0:X}",   0xffffffffffffffff, null,               null)]
        [CompoundCase("NewPassportPuid=0x{1:X}",   null,               (ulong)0,           null)]
        [CompoundCase("NewPassportPuid=0x{1:X}",   null,               0xffffffffffffffff, null)]
        [CompoundCase("BothNull",                  null,               null,               "NewPassportPuid cannot be equal to OldPassportPuid")]
        [CompoundCase("BothSame",                  0xffffffffffffffff, 0xffffffffffffffff, "NewPassportPuid cannot be equal to OldPassportPuid")]
        public void VariousPassportPuids(TestNode self)
        {
            ulong ?pppOld = (self.MyValues[0]==null?(ulong?)null:(ulong)self.MyValues[0]);
            ulong ?pppNew = (self.MyValues[1]==null?(ulong?)null:(ulong)self.MyValues[1]);
            string expectedSoapError = (string)self.MyValues[2];

            PassportHistoryDetails phd = GenerateDetails(GenerateUserPuid(), GenerateMachinePuid(), "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, pppOld, pppNew);

            CallAndVerifier cav = new CallAndVerifier();
            if (expectedSoapError == null)
            {
                cav.CallAndAccumulate(PassportHistoryLogVerbose, phd);
            }
            else
            {
                XUserTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(PassportHistoryLogVerbose, phd);}, expectedSoapError);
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
                cav.CallAndAccumulate(PassportHistoryLogVerbose, GenerateDetails(userPuid, machinePuid[i%2], "1.2.3."+i, System.DateTime.UtcNow-new System.TimeSpan(0, 0, i), (uint)i*10+10, (byte)i, RandomPuid(), RandomPuid()));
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
            PassportHistoryDetails ghd1 = GenerateDetails(userPuid, machinePuid, "1.2.3.4", now, 0x80000000, 1, RandomPuid(), RandomPuid());
            PassportHistoryDetails ghd2 = ghd1;

            CallAndVerifier cav = new CallAndVerifier();
            cav.CallAndAccumulate(PassportHistoryLogVerbose, ghd1);

            if (!isDataTheSame)
            {
                ghd2=GenerateDetails(userPuid, machinePuid, "1.2.3.5", now, 0x80000001, 2, RandomPuid(), RandomPuid());
            }

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(PassportHistoryLogVerbose, ghd2);}, "existing log record found");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Pass null for the only parameter.")]
        public void PassNull(TestNode self)
        {
            CallAndVerifier cav = new CallAndVerifier();

            XUserTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(PassportHistoryLogVerbose, null);
                },
                "Null parameter: PassportHistoryDetails");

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
            PassportHistoryDetails ghd = GenerateDetails(userPuid, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid());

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

            XUserTestUtil.ExecuteCallExpecting403(delegate{PassportHistoryLogVerbose(ghd, client);});
        }
    }
}
