using System;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.server.xmachine.fd.soap;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LogRecoveryHistory: DoubleWriteTestGroup
    {
        public static void LogRecoveryHistoryVerbose(RecoveryHistoryDetails rhd)
        {
            Global.RO.Debug("Calling LogRecoveryHistory: rhd="+HistoryCommon.RecoveryHistoryDetailsStringer(rhd));
            new XMachineSoapClient().LogRecoveryHistory(rhd);
            Global.RO.Debug("LogRecoveryHistory returned.");
        }

        public class CallAndVerifier: LogAccumulatorAndCaller<RecoveryHistoryDetails, MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry>
        {
            public override MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry ConvertCallTypeToDbType(RecoveryHistoryDetails log)
            {
                return new MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry
                {
                    UserPuid    =log.UserPuid,
                    MachinePuid =log.MachinePuid,
                    IpAddress   =log.IpAddress,
                    TimeStamp   =log.Timestamp,
                    Hr          =log.HResult,
                    PassportPuid=log.PassportPuid,
                    Reason      =(byte)log.Reason,
                    HashBucket  =-1 //recomputed later to be correct
                };
            }

            public override MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry[] GetActualRowsFromDb(ulong machinePuid, bool hitSecHistoryDbInsteadOfUodb)
            {
                return MachineRecoveryHistoryEditor.FromMachinePuid(machinePuid, hitSecHistoryDbInsteadOfUodb).GetAllHistory();
            }

            public override ulong GetMachinePuid(RecoveryHistoryDetails log)
            {
                return log.MachinePuid;
            }

            public override ulong GetMachinePuid(MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry log)
            {
                return log.MachinePuid;
            }

            public override void SetHashBucket(MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry log, short bucket)
            {
                log.HashBucket=bucket;
            }
        }

        public static ulong RandomPuid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
        }

        public static RecoveryHistoryDetails GenerateDetails(ulong? userPuid, ulong? machinePuid, string ip, System.DateTime timestamp, uint hr, byte reason, ulong passportPuid)
        {
            if (userPuid==null)
            {
                userPuid=UserEditor.CreateNew().Puid;
            }

            if (machinePuid==null)
            {
                machinePuid=MachineEditor.CreateNew().Id;
            }

            return new RecoveryHistoryDetails
            {
                UserPuid=userPuid.Value,
                MachinePuid=machinePuid.Value,
                IpAddress=ip,
                Timestamp=timestamp,
                HResult=hr,
                Reason=reason,
                PassportPuid=passportPuid
            };
        }

        // --

        [TestCase, Description("One simple row with all fields present as normal values.")]
        public void SimpleMainline(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid()));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for UserPuid.")]
        [CompoundCase("0x{0:X}", (ulong)0)]
        [CompoundCase("0x{0:X}", (ulong)1)]
        [CompoundCase("0x{0:X}", (ulong)0xABCD000012340000)]
        [CompoundCase("0x{0:X}", (ulong)0xFFFFFFFFFFFFFFFF)]
        public void VariousUserPuids(TestNode self)
        {
            ulong userPuid=(ulong)self.MyValues[0];

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(userPuid, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid()));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for MachinePuid.")]
        [CompoundCase("0x{0:X}", (ulong)0,                  "MachinePuid is invalid: 0x0000000000000000")]
        [CompoundCase("0x{0:X}", (ulong)1,                  "MachinePuid is invalid: 0x0000000000000001")]
        [CompoundCase("0x{0:X}", (ulong)0xABCD000012340000, "MachinePuid is invalid: 0xABCD000012340000")]
        [CompoundCase("0x{0:X}", (ulong)0xFFFFFFFFFFFFFFFF, "MachinePuid is invalid: 0xFFFFFFFFFFFFFFFF")]
        [CompoundCase("0x{0:X}", (ulong)0xFFED0000FFFFFFFF, "MachinePuid is invalid: 0xFFED0000FFFFFFFF")]
        [CompoundCase("0x{0:X}", (ulong)0xFA000000F0000000, "MachinePuid is invalid on lookup: 0xFA000000F0000000")]
        public void VariousInvalidMachinePuids(TestNode self)
        {
            ulong machinePuid=(ulong)self.MyValues[0];
            string expectedSoapError=(string)self.MyValues[1];

            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid()));
                },
                expectedSoapError);

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("One simple row with all fields present as normal values for different platforms.")]
        [CompoundCase("{0}", MachineType.Xbox1)]
        [CompoundCase("{0}", MachineType.Xbox360)]
        [CompoundCase("{0}", MachineType.PC)]
        [CompoundCase("{0}", MachineType.Phone)]
        public void VariousValidMachinePuids(TestNode self)
        {
            MachineType mtype=(MachineType)self.MyValues[0];
            ulong mpuid=MachineEditor.CreateNew(mtype).Id;

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, mpuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid()));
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
            string ip=(string)self.MyValues[0];

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, null, ip, System.DateTime.UtcNow, 0x80000000, 1, RandomPuid()));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for Timestamp.")]
        public class VariousTimestamps: TestNode
        {
            protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
            {
                instances.Add(new CompoundCaseAttribute("MaxDotNetDateTime", System.DateTime.MaxValue,                                   null));
                instances.Add(new CompoundCaseAttribute("MinDotNetDateTime", System.DateTime.MinValue,                                   "Invalid timestamp:1/1/0001"));
                instances.Add(new CompoundCaseAttribute("MinSqlDateTime",    (System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue, null));
            }

            public override void Run()
            {
                System.DateTime timestamp=(System.DateTime)MyValues[0];
                string expectedSoapError=(string)MyValues[1];

                RecoveryHistoryDetails rhd=GenerateDetails(null, null, "1.2.3.4", timestamp, 0x80000000, 1, RandomPuid());

                CallAndVerifier cav=new CallAndVerifier();
                if (expectedSoapError==null)
                {
                    cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd);
                }
                else
                {
                    XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                        {
                            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd);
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
            uint hresult=(uint)self.MyValues[0];

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, hresult, 1, RandomPuid()));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for Reason.")]
        [CompoundCase("0x{0:X}", (byte)0)]
        [CompoundCase("0x{0:X}", (byte)1)]
        [CompoundCase("Max", (byte)99)]
        public void VariousValidReasons(TestNode self)
        {
            byte reason=(byte)self.MyValues[0];

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid()));
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Values for Reason that are not in t_history_reasons.")]
        [CompoundCase("0x{0:X}", (byte)255)] //passes through protocol but isn't valid
        public void VariousInvalidReasons(TestNode self)
        {
            byte reason=(byte)self.MyValues[0];

            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid()));
                },
                "HistoryReason is invalid");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for PassportPuid.")]
        [CompoundCase("PassportPuid=0x{0:X}", (ulong)0xffffffffffffffff)]
        [CompoundCase("PassportPuid=0x{0:X}", (ulong)0x7777777777777777)]
        public void VariousValidPassportPuids(TestNode self)
        {
            ulong ppp=(self.MyValues[0]==null?RandomPuid():(ulong)self.MyValues[0]);

            RecoveryHistoryDetails rhd=GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, ppp);

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd);
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for PassportPuid.")]
        [CompoundCase("PassportPuid=0x{0:X}", (ulong)0)]
        public void VariousInvalidPassportPuids(TestNode self)
        {
            ulong ppp=(self.MyValues[0]==null?RandomPuid():(ulong)self.MyValues[0]);

            RecoveryHistoryDetails rhd=GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, ppp);

            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd);
                },
                "PassportPuid is invalid");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Calls log multiple times with the same machine puid.")]
        public void LogMultiple(TestNode self)
        {
            ulong machinePuid=MachineEditor.CreateNew().Id;
            ulong []userPuid=new ulong[]{UserEditor.CreateNew().Puid, UserEditor.CreateNew().Puid};

            CallAndVerifier cav=new CallAndVerifier();
            for (int i=0; i<10; ++i)
            {
                cav.CallAndAccumulate(LogRecoveryHistoryVerbose, GenerateDetails(userPuid[i%2], machinePuid, "1.2.3."+i, System.DateTime.UtcNow-new System.TimeSpan(0, 0, i), (uint)i*10+10, (byte)i, RandomPuid()));
            }
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Calls log twice with the same machine puid, using the same timestamp for both calls.")]
        [CompoundCase("SameData", true)]
        [CompoundCase("DifferentData", false)]
        public void LogTwoSameMachinesSameTime(TestNode self)
        {
            bool isDataTheSame=(bool)self.MyValues[0];

            ulong machinePuid=MachineEditor.CreateNew().Id;
            System.DateTime now=System.DateTime.UtcNow;
            RecoveryHistoryDetails rhd1=GenerateDetails(null, machinePuid, "1.2.3.4", now, 0x80000000, 1, RandomPuid());
            RecoveryHistoryDetails rhd2=rhd1;

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd1);

            if (!isDataTheSame)
            {
                rhd2=GenerateDetails(null, machinePuid, "1.2.3.5", now, 0x80000001, 2, RandomPuid());
            }

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(LogRecoveryHistoryVerbose, rhd2);}, "existing log record found");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Pass null for the only parameter.")]
        public void PassNull(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogRecoveryHistoryVerbose, null);
                },
                "Null parameter: RecoveryHistoryDetails");

            cav.Verify(IsDoubleWrite(self));
        }
    }
}
