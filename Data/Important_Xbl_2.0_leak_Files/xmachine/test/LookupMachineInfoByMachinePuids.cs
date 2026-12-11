using System;
using System.Collections.Generic;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    /// <summary> Tests for calling the LookupMachineInfoByMachinePuids. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachineInfoByMachinePuids : TestNode
    {
        public static MachineInfo MakeMachineInfo(ulong machinePuid)
        {
            MachineEditor mach=MachineEditor.FromId(machinePuid);

            MachineInfo info=new MachineInfo();
            info.MachinePuid=mach.Id;
            info.ConsoleId=mach.ConsoleId;
            info.SecondaryIdentifier=mach.CertHash??new byte[20]; //all 0's is used for machines that don't have a cert hash stored
            info.ResetDate=mach.ResetDate;
            info.CreateDate=mach.CreationDate??System.DateTime.MinValue; //note that the API treats all NULL values in the DB as minimum values
            info.FlashVersion=mach.ClientFlashVersion;
            info.FlashDate=mach.ClientFlashVersionChangedDate??System.DateTime.MinValue;
            info.ConsoleRegion=mach.ConsoleRegion;
            info.UpdateVersion=mach.ClientFlashUpdateVersion;
            info.UpdateDate=mach.ClientFlashUpdateVersionChangedDate??System.DateTime.MinValue;
            return info;
        }

        public static string MachineInfoStringer(MachineInfo info)
        {
            return "MachineInfo(MachinePuid="+string.Format("0x{0:X}", info.MachinePuid)+" ConsoleId="+info.ConsoleId+" SecondaryIdentifier=0x"+ToHexString(info.SecondaryIdentifier)+" ResetDate="+info.ResetDate+" CreateDate="+info.CreateDate+" FlashVersion="+info.FlashVersion+" FlashDate="+info.FlashDate+" ConsoleRegion="+info.ConsoleRegion+" UpdateVersion="+info.UpdateVersion+" UpdateDate="+info.UpdateDate+")";
        }

        public static string MachineInfoStringer(object info)
        {
            if (info is MachineInfo)
            {
                return MachineInfoStringer((MachineInfo)info);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(info);
            }
        }

        public static string ToHexString(byte []b)
        {
            if (b==null)
                return null;

            return Hexer.tohex(b);
        }

        public static bool MachineInfoEquals(MachineInfo left, MachineInfo right)
        {
            return
                left.MachinePuid==right.MachinePuid &&
                left.ConsoleId==right.ConsoleId &&
                ToHexString(left.SecondaryIdentifier)==ToHexString(right.SecondaryIdentifier) &&
                System.Math.Abs((left.ResetDate-right.ResetDate).TotalMilliseconds)<10 &&
                System.Math.Abs((left.CreateDate-right.CreateDate).TotalMilliseconds)<10 &&
                left.FlashVersion==right.FlashVersion &&
                System.Math.Abs((left.FlashDate-right.FlashDate).TotalMilliseconds)<10 &&
                left.ConsoleRegion==right.ConsoleRegion &&
                left.UpdateVersion==right.UpdateVersion &&
                System.Math.Abs((left.UpdateDate-right.UpdateDate).TotalMilliseconds)<10;
        }

        public static MachineInfo[] LookupMachineInfoByMachinePuidsVerbose(Puid []puids)
        {
            Global.RO.Debug("Calling LookupMachineInfoByMachinePuids: Puids={"+StringUtils.MakeCommaSeparatedList(puids)+"}");
            MachineInfo[] ret;
            if (puids!=null)
            {
                ret=new XMachineSoapClient().LookupMachineInfoByMachinePuids(System.Array.ConvertAll(puids, u=>(ulong)(u)));
            }
            else
            {
                ret=new XMachineSoapClient().LookupMachineInfoByMachinePuids(null);
            }
            Global.RO.Debug("LookupMachineInfoByMachinePuids returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", MachineInfoStringer));
            return ret;
        }

        public static MachineInfo[] LookupMachineInfoByMachinePuidsVerbose(ulong []puids)
        {
            return LookupMachineInfoByMachinePuidsVerbose(System.Array.ConvertAll(puids, u=>(Puid)(u)));
        }

        // -----

        [TestCase, Description("Does a lookup on a single valid machine in the default just-created state.")]
        [CompoundCase("{0}", MachineType.Xbox360)]
        [CompoundCase("{0}", MachineType.PC)]
        [CompoundCase("{0}", MachineType.Phone)]
        public void SingleValid(TestNode self)
        {
            //create machine
            MachineType mtype=(MachineType)self.MyValues[0];
            MachineEditor mach=MachineEditor.CreateNew(mtype);
            mach.CreationDate=System.DateTime.UtcNow-new System.TimeSpan(3, 0, 0);
            mach.ClientFlashVersion="1.2.3.4";
            mach.ClientFlashVersionChangedDate=System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0);
            mach.ClientFlashUpdateVersion="5.6.7.8";
            mach.ClientFlashUpdateVersionChangedDate=System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0);

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[]{MakeMachineInfo(mach.Id)}, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Does a lookup on a single machine with all dates possible as null.")]
        public void DatesNull()
        {
            //create machine
            MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
            mach.CreationDate=null;
            mach.ClientFlashVersion="";
            mach.ClientFlashVersionChangedDate=null;
            mach.ClientFlashUpdateVersion="";
            mach.ClientFlashUpdateVersionChangedDate=null;

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[]{MakeMachineInfo(mach.Id)}, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Does a lookup on a single machine with all dates possible as min value.")]
        public void DatesMin()
        {
            //create machine
            MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
            mach.CreationDate=(System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue;
            mach.ClientFlashVersion="0.0.0.0";
            mach.ClientFlashVersionChangedDate=(System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue;
            mach.ClientFlashUpdateVersion="0.0.0.0";
            mach.ClientFlashUpdateVersionChangedDate=(System.DateTime)System.Data.SqlTypes.SqlDateTime.MinValue;

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[]{MakeMachineInfo(mach.Id)}, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Does a lookup on a single machine with all dates possible as max value.")]
        public void DatesMax()
        {
            //create machine
            MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
            mach.CreationDate=System.DateTime.MaxValue;
            mach.ClientFlashVersion="15.15.65535.255";
            mach.ClientFlashVersionChangedDate=System.DateTime.MaxValue;
            mach.ClientFlashUpdateVersion="15.15.65535.255";
            mach.ClientFlashUpdateVersionChangedDate=System.DateTime.MaxValue;

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{mach.Id});
            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[]{MakeMachineInfo(mach.Id)}, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Run on the max supported number of puids.")]
        public void MaxValid()
        {
            //create machines
            int maxValidCount=100;
            ulong []puids=new ulong[maxValidCount];
            MachineInfo []expectedRet=new MachineInfo[maxValidCount];
            Global.RO.Debug("Creating "+maxValidCount+" machines...");
            for (int i=0; i<maxValidCount; ++i)
            {
                puids[i]=MachineEditor.CreateNew().Id;
                expectedRet[i]=MakeMachineInfo(puids[i]);
            }

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(puids);
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Attempt to lookup more machines than the API can handle at once.")]
        public void LookupTooMany()
        {
            //create machines
            List<ulong> puids=new List<ulong>();

            Global.RO.Debug("Creating 500 machines...");
            for (int i=0; i<500; ++i)
            {
                puids.Add(MachineEditor.CreateNew().Id);
            }

            //call the api and verify the return
            XMachineTestUtil.ExecuteCallExpecting404(delegate{LookupMachineInfoByMachinePuidsVerbose(puids.ToArray());});
        }

        [TestCase, Description("Calls lookup on no machines.")]
        public void LookupNone()
        {
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[0]);

            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[0], ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Calls lookup on on puid in the valid range but for a machine that doesn't exist.")]
        public void MachineDoesNotExist()
        {
            //create machine
            ulong puid=0xfa0010108080ffee;

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{puid});

            ValueCheck.TestAllUnordered("MachineInfo Returned", new MachineInfo[0], ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Creates a machine, calls lookup on it along with some invalid ones.")]
        public void MixedValidInvalidPlatform()
        {
            //create machine
            ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
            ulong []puids=new ulong[]{0x12345, validPuid, 0xffffffedcba98765};

            //call the api and verify the return
            //NOTE: This behavior is NOT consistant with the Lookup*Ban* APIs which fail with "Invalid platform type".  The server APIs should be changed to be consistant sometime...
            //XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachineInfoByMachinePuidsVerbose(puids);}, "Invalid platform type");

            //NOTE: Until this is fixed, it treats it like a normal invalid puid
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(puids);

            MachineInfo []expectedRet=new MachineInfo[]{MakeMachineInfo(validPuid)};
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Creates a machine, calls lookup on it along with some invalid ones.")]
        public void MixedValidInvalidPuids()
        {
            //create machine
            ulong validPuid=XMachineTestUtil.CreateXbox360Machine();
            ulong []puids=new ulong[]{0xfa00ffedcba98764, validPuid, 0xfa00ffedcba98765};

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(puids);

            MachineInfo []expectedRet=new MachineInfo[]{MakeMachineInfo(validPuid)};
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Pass null for the machine puids paramater.")]
        public void NullPuidsParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachineInfoByMachinePuidsVerbose((Puid[])null);}, "Null array");
        }

        [TestCase, Description("Creates a couple machines, calls lookup with duplicate puids.")]
        public void DuplicatePuidsInParameter()
        {
            //create machine
            ulong validPuid0=XMachineTestUtil.CreateXbox360Machine();
            ulong validPuid1=XMachineTestUtil.CreateXbox360Machine();
            ulong []puids=new ulong[]{validPuid0, validPuid0, validPuid1};

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(puids);

            MachineInfo []expectedRet=new MachineInfo[]{MakeMachineInfo(validPuid0), MakeMachineInfo(validPuid1)};
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Lookup an old-style xbox360 machine that has not yet been migrated to the new name lookup table.")]
        public void LegacyMachine()
        {
            //create machine
            MachineEditor mach=MachineEditor.CreateLegacyXbox360();

            //call the api and verify the return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{mach.Id});

            MachineInfo []expectedRet=new MachineInfo[]{MakeMachineInfo(mach.Id)};
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }

        [TestCase, Description("Creates two consoles that share the same console id, calls lookup on the puids for both.")]
        public void DuplicateConsole()
        {
            //create machines
            MachineEditor machA=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            MachineEditor machB=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(machA.ConsoleId));

            //call api and verify return
            MachineInfo []ret=LookupMachineInfoByMachinePuidsVerbose(new ulong[]{machA.Id, machB.Id});

            MachineInfo []expectedRet=new MachineInfo[]{MakeMachineInfo(machA.Id), MakeMachineInfo(machB.Id)};
            ValueCheck.TestAllUnordered("MachineInfo Returned", expectedRet, ret, MachineInfoEquals, MachineInfoStringer);
        }
    }
}
