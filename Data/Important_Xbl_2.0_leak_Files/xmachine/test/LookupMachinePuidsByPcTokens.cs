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
    /// <summary> Test for calling the LookupMachinePuidsByPcTokens API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachinePuidsByPcTokens: TestNode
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
            return "PcTokenInfo(MachinePuid="+string.Format("0x{0:X}", result.MachinePuid)+" VoucherHash="+VoucherHashStringer(result.VoucherHash)+")";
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

        public static string VoucherHashStringer(byte []vh)
        {
            return "0x"+Hexer.tohex(vh);
        }

        public static string VoucherHashStringer(object vh)
        {
            if (vh is byte[])
            {
                return VoucherHashStringer((byte[])vh);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(vh);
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

        public static PcTokenInfo[] LookupMachinePuidsByPcTokensVerbose(byte [][]info)
        {
            Global.RO.Debug("Calling LookupMachinePuidsByPcTokens: VoucherHash={"+StringUtils.MakeDeliminatorSeparatedList(info, ", ", VoucherHashStringer)+"}");
            PcTokenInfo []ret=new XMachineSoapClient().LookupMachinePuidsByPcTokens(info);
            Global.RO.Debug("LookupMachinePuidsByPcTokens returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", PcTokenInfoStringer));
            return ret;
        }

        // -----

        [TestCase, Description("Does a lookup of one voucher that has one machine associated with it."), BVT]
        public void OneVoucherHasOneMachine()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHash});
            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", new PcTokenInfo[]{MakePcTokenInfo(puid, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Does a lookup of one voucher which has multiple machines associated with it.")]
        public void OneVoucherHasMultipleMachines()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puidA=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidB=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puidC=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHash});
            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", new PcTokenInfo[]{MakePcTokenInfo(puidA, voucherHash), MakePcTokenInfo(puidB, voucherHash), MakePcTokenInfo(puidC, voucherHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Does a lookup of one voucher that has no machines associated with it.")]
        public void OneVoucherHasNoMachine()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            //call api and verify
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHash});
            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", new PcTokenInfo[0], ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Lookup multiple vouchers at once.")]
        [CompoundCase("7", 7)]
        [CompoundCase("100", 100)]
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
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB});

            PcTokenInfo []expectedRet=new PcTokenInfo[createCount];
            for (int i=0; i<createCount; ++i)
            {
                expectedRet[i]=MakePcTokenInfo(puids[i], (0==(i&1)?voucherHashA:voucherHashB));
            }

            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", expectedRet, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Attempt to lookup more than the API can handle at once.")]
        public void LookupTooMany()
        {
            List<byte[]> hashList=new List<byte[]>();

            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            XMachineTestUtil.CreatePCMachine(voucher);

            for (int k=0; k<500; ++k)
            {
                hashList.Add(voucherHash);
            }

            //call the api and verify the return
            XMachineTestUtil.ExecuteCallExpecting404(delegate{LookupMachinePuidsByPcTokensVerbose(hashList.ToArray());});
        }

        [TestCase, Description("Does a lookup of nothing.")]
        public void LookupNone()
        {
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{});
            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", new PcTokenInfo[0], ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Pass duplicates of some vouchers to lookup.")]
        public void DuplicateVouchersInParameter()
        {
            //create voucher and machines
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherAHash=TokendbWS.GetHashForPanoramaVoucher(voucherA);
            ulong puidA=XMachineTestUtil.CreatePCMachine(voucherA);

            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherBHash=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            ulong puidB=XMachineTestUtil.CreatePCMachine(voucherB);

            //call api and verify
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherAHash, voucherAHash, voucherBHash, voucherBHash});
            ValueCheck.TestAllUnordered("LookupPcTokensByMachinePuids return", new PcTokenInfo[]{MakePcTokenInfo(puidA, voucherAHash), MakePcTokenInfo(puidB, voucherBHash)}, ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Passes null for the puids parameter.")]
        public void NullParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByPcTokensVerbose((byte[][])null);}, "Null array");
        }

        [TestCase, Description("Pass some vouchers in the right range for a PC but that don't actually exist.")]
        public void NonexistantVouchersInParameter()
        {
            //create voucher and machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            Array.Reverse(voucherHash);

            //call api and verify
            PcTokenInfo []ret=LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHash});
            ValueCheck.TestAllUnordered("LookupMachinePuidsByPcTokens return", new PcTokenInfo[0], ret, PcTokenInfoEquals, PcTokenInfoStringer);
        }

        [TestCase, Description("Pass a voucher has with less than 20 bytes.")]
        public void InvalidVoucherInParameter()
        {
            //create voucher and machines
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=new byte[10];

            //all FF
            for (int k=0; k<voucherHash.Length; ++k)
            {
                voucherHash[k]=Byte.MaxValue;
            }
            ulong puidReal=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByPcTokensVerbose(new byte[][]{voucherHash});}, "Token Hashes must be 20 bytes long");
        }
    }
}
