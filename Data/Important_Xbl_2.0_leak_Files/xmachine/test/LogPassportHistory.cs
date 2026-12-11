using System;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.server.xmachine.fd.soap;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LogPassportHistory: DoubleWriteTestGroup
    {
        public static void LogPassportHistoryVerbose(PassportHistoryDetails phd)
        {
            Global.RO.Debug("Calling LogPassportHistory: phd="+HistoryCommon.PassportHistoryDetailsStringer(phd));
            new XMachineSoapClient().LogPassportHistory(phd);
            Global.RO.Debug("LogPassportHistory returned.");
        }

        public class CallAndVerifier: LogAccumulatorAndCaller<PassportHistoryDetails, MachinePassportHistoryEditor.MachinePassportHistoryEntry>
        {
            public override MachinePassportHistoryEditor.MachinePassportHistoryEntry ConvertCallTypeToDbType(PassportHistoryDetails log)
            {
                return new MachinePassportHistoryEditor.MachinePassportHistoryEntry
                {
                    UserPuid   =log.UserPuid,
                    MachinePuid=log.MachinePuid,
                    IpAddress  =log.IpAddress,
                    TimeStamp  =log.Timestamp,
                    Hr         =log.HResult,
                    OldPassport=log.OldPassportPuid,
                    NewPassport=log.NewPassportPuid,
                    Reason     =(byte)log.Reason,
                    HashBucket =-1 //recomputed later to be correct
                };
            }

            public override MachinePassportHistoryEditor.MachinePassportHistoryEntry[] GetActualRowsFromDb(ulong machinePuid, bool hitSecHistoryDbInsteadOfUodb)
            {
                return MachinePassportHistoryEditor.FromMachinePuid(machinePuid, hitSecHistoryDbInsteadOfUodb).GetAllHistory();
            }

            public override ulong GetMachinePuid(PassportHistoryDetails log)
            {
                return log.MachinePuid;
            }

            public override ulong GetMachinePuid(MachinePassportHistoryEditor.MachinePassportHistoryEntry log)
            {
                return log.MachinePuid;
            }

            public override void SetHashBucket(MachinePassportHistoryEditor.MachinePassportHistoryEntry log, short bucket)
            {
                log.HashBucket=bucket;
            }
        }

        public static ulong RandomPuid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
        }

        public static PassportHistoryDetails GenerateDetails(ulong? userPuid, ulong? machinePuid, string ip, System.DateTime timestamp, uint hr, byte reason, ulong ?oldPassportPuid, ulong ?newPassportPuid)
        {
            if (userPuid==null)
            {
                userPuid=UserEditor.CreateNew().Puid;
            }

            if (machinePuid==null)
            {
                machinePuid=MachineEditor.CreateNew().Id;
            }

            return new PassportHistoryDetails
            {
                UserPuid=userPuid.Value,
                MachinePuid=machinePuid.Value,
                IpAddress=ip,
                Timestamp=timestamp,
                HResult=hr,
                Reason=reason,
                OldPassportPuid=oldPassportPuid,
                NewPassportPuid=newPassportPuid
            };
        }

        // --

        [TestCase, Description("One simple row with all fields present as normal values.")]
        public void SimpleMainline(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(userPuid, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
                    cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, mpuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, null, ip, System.DateTime.UtcNow, 0x80000000, 1, RandomPuid(), RandomPuid()));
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

                PassportHistoryDetails phd=GenerateDetails(null, null, "1.2.3.4", timestamp, 0x80000000, 1, RandomPuid(), RandomPuid());

                CallAndVerifier cav=new CallAndVerifier();
                if (expectedSoapError==null)
                {
                    cav.CallAndAccumulate(LogPassportHistoryVerbose, phd);
                }
                else
                {
                    XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                        {
                            cav.CallAndAccumulate(LogPassportHistoryVerbose, phd);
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
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, hresult, 1, RandomPuid(), RandomPuid()));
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
            cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid(), RandomPuid()));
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
                    cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, RandomPuid(), RandomPuid()));
                },
                "HistoryReason is invalid");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for OldPassportPuid and NewPassportPuid.")]
        [CompoundCase("OldPassportPuid=0x{0:X}",   (ulong)0,           (ulong)777)]
        [CompoundCase("OldPassportPuid=0x{0:X}",   0xffffffffffffffff, (ulong)777)]
        [CompoundCase("OldPassportPuid=null",      null,               (ulong)777)]
        [CompoundCase("NewPassportPuid=0x{1:X}",   (ulong)777,         (ulong)0)]
        [CompoundCase("NewPassportPuid=0x{1:X}",   (ulong)777,         0xffffffffffffffff)]
        [CompoundCase("NewPassportPuid=null",      (ulong)777,         null)]
        public void VariousPassportPuids(TestNode self)
        {
            ulong ?pppOld=(self.MyValues[0]==null?(ulong?)null:(ulong?)(ulong)self.MyValues[0]);
            ulong ?pppNew=(self.MyValues[1]==null?(ulong?)null:(ulong?)(ulong)self.MyValues[1]);

            PassportHistoryDetails phd=GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, pppOld, pppNew);

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogPassportHistoryVerbose, phd);
            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Various values for OldPassportPuid and NewPassportPuid where both are the same.")]
        [CompoundCase("0x{0:X}", (ulong)0)]
        [CompoundCase("0x{0:X}", 0xffffffffffffffff)]
        [CompoundCase("Random",  null)]
        public void PassportPuidsSame(TestNode self)
        {
            ulong ppp=(self.MyValues[0]==null?RandomPuid():(ulong)self.MyValues[0]);

            PassportHistoryDetails phd=GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, ppp, ppp);

            CallAndVerifier cav=new CallAndVerifier();
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(LogPassportHistoryVerbose, phd);}, "NewPassportPuid cannot be equal to OldPassportPuid");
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
                cav.CallAndAccumulate(LogPassportHistoryVerbose, GenerateDetails(userPuid[i%2], machinePuid, "1.2.3."+i, System.DateTime.UtcNow-new System.TimeSpan(0, 0, i), (uint)i*10+10, (byte)i, RandomPuid(), RandomPuid()));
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
            PassportHistoryDetails phd1=GenerateDetails(null, machinePuid, "1.2.3.4", now, 0x80000000, 1, RandomPuid(), RandomPuid());
            PassportHistoryDetails phd2=phd1;

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogPassportHistoryVerbose, phd1);

            if (!isDataTheSame)
            {
                phd2=GenerateDetails(null, machinePuid, "1.2.3.5", now, 0x80000001, 2, RandomPuid(), RandomPuid());
            }

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(LogPassportHistoryVerbose, phd2);}, "existing log record found");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Pass null for the only parameter.")]
        public void PassNull(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogPassportHistoryVerbose, null);
                },
                "Null parameter: PassportHistoryDetails");

            cav.Verify(IsDoubleWrite(self));
        }
    }
}
