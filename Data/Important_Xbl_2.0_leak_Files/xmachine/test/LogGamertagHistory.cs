using System;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;

using xonline.common.config;
using xonline.server.xmachine.fd.soap;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LogGamertagHistory: DoubleWriteTestGroup
    {
        public static void LogGamertagHistoryVerbose(GamertagHistoryDetails gthd)
        {
            Global.RO.Debug("Calling LogGamertagHistory: gthd="+HistoryCommon.GamertagHistoryDetailsStringer(gthd));
            new XMachineSoapClient().LogGamertagHistory(gthd);
            Global.RO.Debug("LogGamertagHistory returned.");
        }

        public class CallAndVerifier: LogAccumulatorAndCaller<GamertagHistoryDetails, MachineGamertagHistoryEditor.MachineGamertagHistoryEntry>
        {
            public override MachineGamertagHistoryEditor.MachineGamertagHistoryEntry ConvertCallTypeToDbType(GamertagHistoryDetails log)
            {
                return new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry
                {
                    UserPuid   =log.UserPuid,
                    MachinePuid=log.MachinePuid,
                    IpAddress  =log.IpAddress,
                    TimeStamp  =log.Timestamp,
                    Hr         =log.HResult,
                    OldGamertag=log.OldGamertag,
                    NewGamertag=log.NewGamertag,
                    Reason     =(byte)log.Reason,
                    HashBucket =-1 //recomputed later to be correct
                };
            }

            public override MachineGamertagHistoryEditor.MachineGamertagHistoryEntry[] GetActualRowsFromDb(ulong machinePuid, bool hitSecHistoryDbInsteadOfUodb)
            {
                return MachineGamertagHistoryEditor.FromMachinePuid(machinePuid, hitSecHistoryDbInsteadOfUodb).GetAllHistory();
            }

            public override ulong GetMachinePuid(GamertagHistoryDetails log)
            {
                return log.MachinePuid;
            }

            public override ulong GetMachinePuid(MachineGamertagHistoryEditor.MachineGamertagHistoryEntry log)
            {
                return log.MachinePuid;
            }

            public override void SetHashBucket(MachineGamertagHistoryEditor.MachineGamertagHistoryEntry log, short bucket)
            {
                log.HashBucket=bucket;
            }
        }

        public static GamertagHistoryDetails GenerateDetails(ulong? userPuid, ulong? machinePuid, string ip, System.DateTime timestamp, uint hr, byte reason, string oldGamertag, string newGamertag)
        {
            UserEditor user=null;

            if (userPuid==null || newGamertag=="_" || oldGamertag=="_")
            {
                user=UserEditor.CreateNew();
            }

            if (userPuid==null)
            {
                userPuid=user.Puid;
            }

            if (machinePuid==null)
            {
                machinePuid=MachineEditor.CreateNew().Id;
            }

            // The underscore is just a signal character to use the auto generated gamertag so that we can still pass in null when we want to.
            if (newGamertag=="_")
            {
                newGamertag=user.Gamertag;
            }

            if (oldGamertag=="_")
            {
                string baseGt=newGamertag;
                if (baseGt==null || baseGt.Length<5)
                {
                    baseGt=user.Gamertag;
                }

                oldGamertag=baseGt.Substring(0, baseGt.Length-4)+"_old";
                if (oldGamertag.Length>15)
                {
                    oldGamertag=oldGamertag.Substring(oldGamertag.Length-15, 15);
                }
            }

            return new GamertagHistoryDetails
            {
                UserPuid=userPuid.Value,
                MachinePuid=machinePuid.Value,
                IpAddress=ip,
                Timestamp=timestamp,
                HResult=hr,
                Reason=reason,
                OldGamertag=oldGamertag,
                NewGamertag=newGamertag,
            };
        }

        // --

        [TestCase, Description("One simple row with all fields present as normal values.")]
        public void SimpleMainline(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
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
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(userPuid, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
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
                    cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, machinePuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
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
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, mpuid, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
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
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, null, ip, System.DateTime.UtcNow, 0x80000000, 1, "_", "_"));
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

                GamertagHistoryDetails ghd=GenerateDetails(null, null, "1.2.3.4", timestamp, 0x80000000, 1, "_", "_");

                CallAndVerifier cav=new CallAndVerifier();
                if (expectedSoapError==null)
                {
                    cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd);
                }
                else
                {
                    XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                        {
                            cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd);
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
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, hresult, 1, "_", "_"));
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
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, "_", "_"));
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
                    cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, reason, "_", "_"));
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
        [CompoundCase("BothGamertag=null",          null,               null,                "NewGamertag and OldGamertag cannot both be null")]
        [CompoundCase("OldGamertag=NewGamertag",    "SameOldAndNew",    "SameOldAndNew",     "NewGamertag and OldGamertag cannot be equal")]
        public void VariousGamertags(TestNode self)
        {
            string gamertagOld=(string)self.MyValues[0];
            string gamertagNew=(string)self.MyValues[1];
            string expectedSoapError=(string)self.MyValues[2];

            GamertagHistoryDetails ghd=GenerateDetails(null, null, "1.2.3.4", System.DateTime.UtcNow, 0x80000000, 0, gamertagOld, gamertagNew);

            CallAndVerifier cav=new CallAndVerifier();
            if (expectedSoapError==null)
            {
                cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd);
            }
            else
            {
                XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                    {
                        cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd);
                    },
                    expectedSoapError);
            }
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
                cav.CallAndAccumulate(LogGamertagHistoryVerbose, GenerateDetails(userPuid[i%2], machinePuid, "1.2.3."+i, System.DateTime.UtcNow-new System.TimeSpan(0, 0, i), (uint)i*10+10, (byte)i, "_", "_"));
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
            GamertagHistoryDetails ghd1=GenerateDetails(null, machinePuid, "1.2.3.4", now, 0x80000000, 1, "_", "_");
            GamertagHistoryDetails ghd2=ghd1;

            CallAndVerifier cav=new CallAndVerifier();
            cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd1);

            if (!isDataTheSame)
            {
                ghd2=GenerateDetails(null, machinePuid, "1.2.3.5", now, 0x80000001, 2, "_", "_");
            }

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{cav.CallAndAccumulate(LogGamertagHistoryVerbose, ghd2);}, "existing log record found");

            cav.Verify(IsDoubleWrite(self));
        }

        [TestCase, Description("Pass null for the only parameter.")]
        public void PassNull(TestNode self)
        {
            CallAndVerifier cav=new CallAndVerifier();

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate
                {
                    cav.CallAndAccumulate(LogGamertagHistoryVerbose, null);
                },
                "Null parameter: GamertagHistoryDetails");

            cav.Verify(IsDoubleWrite(self));
        }
    }
}
