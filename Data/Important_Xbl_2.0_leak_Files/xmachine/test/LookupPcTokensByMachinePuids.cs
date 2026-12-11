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
    /// <summary> Tests for LookupPcTokenByMachinePuids. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupPcTokensByMachinePuid: TestNode
    {
        public static PcTokenInfo MakePcTokenInfo(ulong machinePuid, byte []voucherHash)
        {
            PcTokenInfo r=new PcTokenInfo();
            r.MachinePuid=machinePuid;
            r.VoucherHash=voucherHash;
            return r;
        }

        public static string PcTokenInfoStringer(PcTokenInfo result)
        {
            return "PcTokenInfo(MachinePuid="+string.Format("0x{0:X}", result.MachinePuid)+" VoucherHash=0x"+Hexer.tohex(result.VoucherHash)+")";
        }

        public static string PcTokenInfoStringer(object result)
        {
            if (result is PcTokenInfo)
            {
                return PcTokenInfoStringer((PcTokenInfo)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static bool PcTokenInfoEquals(PcTokenInfo left, PcTokenInfo right)
        {
            if (left.MachinePuid!=right.MachinePuid)
            {
                return false;
            }

            if (left.VoucherHash.Length!=right.VoucherHash.Length)
            {
                return false;
            }

            for (int i=0; i<left.VoucherHash.Length; ++i)
            {
                if (left.VoucherHash[i]!=right.VoucherHash[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static PcTokenInfo[] LookupPcTokensByMachinePuidsVerbose(Puid []machineList)
        {
            Global.RO.Debug("Calling LookupPcTokensByMachinePuids: MachineList={"+StringUtils.MakeCommaSeparatedList(machineList)+"}");
            PcTokenInfo []ret;
            if (machineList!=null)
            {
                ret=new XMachineSoapClient().LookupPcTokensByMachinePuids(System.Array.ConvertAll(machineList, u=>(ulong)(u)));
            }
            else
            {
                ret=new XMachineSoapClient().LookupPcTokensByMachinePuids(null);
            }
            Global.RO.Debug("LookupPcTokensByMachinePuids returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", PcTokenInfoStringer));
            return ret;
        }

        public static PcTokenInfo[] LookupPcTokensByMachinePuidsVerbose(ulong []machineList)
        {
            return LookupPcTokensByMachinePuidsVerbose(System.Array.ConvertAll(machineList, u=>(Puid)(u)));
        }

        // -----

        [TestCase, Description("Does a lookup of one PC machine."), BVT]
        public void OneVoucherHasOneMachine()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{puid});
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[]{MakePcTokenInfo(puid, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Lookup multiple puids at once.")]
        [CompoundCase("7", 7)]
        [CompoundCase("Max", 100)]
        public void LookupMultiple(TestNode self)
        {
            //create vouchers and machines.  we do this directly here because hitting passport for 100 tickets is not desirable.
            int createCount=(int)self.MyValues[0];

            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);
            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);

            ulong []puids=new ulong[createCount];
            for (int i=0; i<createCount; ++i)
            {
                if (0==(i&1))
                {
                    puids[i]=MachineEditor.CreateOrUseExistingPCName(voucherA, (ulong)i, MachineEditor.GetCachedPassportId()).Id;
                }
                else
                {
                    puids[i]=MachineEditor.CreateOrUseExistingPCName(voucherB, (ulong)i, MachineEditor.GetCachedPassportId()).Id;
                }
            }

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(puids);

            PcTokenInfo []expectedRet=new PcTokenInfo[createCount];
            for (int i=0; i<createCount; ++i)
            {
                expectedRet[i]=MakePcTokenInfo(puids[i], (0==(i&1)?voucherHashA:voucherHashB));
            }

            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", expectedRet, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Attempt to lookup more than the API can handle at once.")]
        public void LookupTooMany()
        {
            //create machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();

            List<ulong> puids=new List<ulong>();

            Global.RO.Debug("Creating 500 machines...");
            for (int i=0; i<500; ++i)
            {
                puids.Add(MachineEditor.CreateOrUseExistingPCName(voucher, (ulong)i, MachineEditor.GetCachedPassportId()).Id);
            }

            //call the ban api and verify the return
            XMachineTestUtil.ExecuteCallExpecting404(delegate{LookupPcTokensByMachinePuidsVerbose(puids.ToArray());});
        }

        [TestCase, Description("Does a lookup of nothing.")]
        public void LookupNone()
        {
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[0]);
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[0], ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Voucher has several machines associated with it.")]
        [CompoundCase("Lookup One", 1)]
        [CompoundCase("Lookup All", 3)]
        public void OneVoucherHasSeveralMachines(TestNode self)
        {
            //create one voucher and several machines from it
            int lookupCount=(int)self.MyValues[0];
            const int machineCount=3;

            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                puids[i]=XMachineTestUtil.CreatePCMachine(voucher);
            }

            //call api
            ulong []lookupPuids=new ulong[lookupCount];
            for (int i=0; i<lookupCount; ++i)
            {
                lookupPuids[i]=puids[i];
            }

            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(lookupPuids);

            //verify return
            PcTokenInfo []expectedRet=new PcTokenInfo[lookupCount];
            for (int i=0; i<lookupCount; ++i)
            {
                expectedRet[i]=MakePcTokenInfo(puids[i], voucherHash);
            }

            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", expectedRet, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Several vouchers, mixed number of machines from each voucher.  Lookup several at once")]
        public void SeveralVouchersSeveralMachines()
        {
            //create vouchers and machines
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);
            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            string voucherC=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashC=TokendbWS.GetHashForPanoramaVoucher(voucherC);

            ulong puidA0=XMachineTestUtil.CreatePCMachine(voucherA);
            ulong puidB0=XMachineTestUtil.CreatePCMachine(voucherB);
            ulong puidB1=XMachineTestUtil.CreatePCMachine(voucherB);
            ulong puidC0=XMachineTestUtil.CreatePCMachine(voucherC);
            ulong puidC1=XMachineTestUtil.CreatePCMachine(voucherC);
            ulong puidC2=XMachineTestUtil.CreatePCMachine(voucherC);

            //call api and verify return
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{puidA0, puidB1, puidC0, puidC1});

            PcTokenInfo []expectedRet=new PcTokenInfo[]{
                MakePcTokenInfo(puidA0, voucherHashA),
                MakePcTokenInfo(puidB1, voucherHashB),
                MakePcTokenInfo(puidC0, voucherHashC),
                MakePcTokenInfo(puidC1, voucherHashC)};

            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", expectedRet, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Pass duplicates of some puids to lookup.")]
        public void DuplicatePuidsInParameter()
        {
            //create voucher and machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puidA=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidB=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidC=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{puidA, puidA, puidC, puidB, puidC, puidA});
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[]{MakePcTokenInfo(puidA, voucherHash), MakePcTokenInfo(puidB, voucherHash), MakePcTokenInfo(puidC, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Passes null for the puids parameter.")]
        public void NullParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupPcTokensByMachinePuidsVerbose((Puid[])null);}, "Null array: machinePuids");
        }

        [TestCase, Description("Pass some puids in the right range for a PC but that don't actually exist.")]
        public void NonexistantPuidsInParameter()
        {
            //create voucher and machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puidReal=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidFakeA=0xfb00ffff12345678;
            ulong puidFakeB=0xfb00f00f98765432;

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{puidFakeA, puidReal, puidFakeB});
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[]{MakePcTokenInfo(puidReal, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Pass somepuids in the wrong range for a PC.")]
        public void InvalidPuidsInParameter()
        {
            //create voucher and machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puidReal=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidFakeA=0x0000ffff12345678;
            ulong puidFakeB=0xfffff00f98765432;

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{puidFakeA, puidReal, puidFakeB});
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[]{MakePcTokenInfo(puidReal, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Pass a machine puid from a different platform.")]
        [CompoundCase("Xbox360", MachineType.Xbox360)]
        [CompoundCase("Phone", MachineType.Phone)]
        public void WrongPlatform(TestNode self)
        {
            //create machine
            MachineType mtype=(MachineType)self.MyValues[0];
            MachineEditor mach=MachineEditor.CreateNew(mtype);

            //call api and verify
            PcTokenInfo []ret=LookupPcTokensByMachinePuidsVerbose(new ulong[]{mach.Id});

            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[0], ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }
    }
}
