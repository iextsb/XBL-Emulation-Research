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
    /// <summary> Test for calling the BanPcTokens. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class BanPcTokens: TestNode
    {
        public static PcTokenBanResult MakePcTokenBanResult(byte []voucherHash, uint result)
        {
            PcTokenBanResult r=new PcTokenBanResult();
            r.VoucherHash=voucherHash;
            r.Result=result;
            return r;
        }

        public static string PcTokenBanResultStringer(PcTokenBanResult result)
        {
            return "PcTokenBanResult(VoucherHash=0x"+Hexer.tohex(result.VoucherHash)+" Result="+string.Format("0x{0:X}", result.Result)+")";
        }

        public static string PcTokenBanResultStringer(object result)
        {
            if (result is PcTokenBanResult)
            {
                return PcTokenBanResultStringer((PcTokenBanResult)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static string ByteArrayStringer(byte[] ba)
        {
            return "0x"+Hexer.tohex(ba);
        }

        public static string ByteArrayStringer(object ba)
        {
            if (ba is byte[])
            {
                return ByteArrayStringer((byte[])ba);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(ba);
            }
        }

        public static bool PcTokenBanResultEquals(PcTokenBanResult left, PcTokenBanResult right)
        {
            if (left.Result!=right.Result)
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

        public static bool MachineBanHistoryEquals2S(MachineEditor.MachineBanHistory left, MachineEditor.MachineBanHistory right)
        {
            return left.MachineId==right.MachineId &&
                System.Math.Abs((left.ChangeTime-right.ChangeTime).TotalMilliseconds)<2000 &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.StartDate-right.StartDate).TotalMilliseconds)<2000 &&
                (System.Math.Abs((left.EndDate-right.EndDate).TotalMilliseconds)<2000 || (left.EndDate.Year==9999 && System.Math.Abs((left.EndDate-right.EndDate).TotalHours)<=24)) &&
                left.HashBucket==right.HashBucket;
        }

        public static void VerifyNotBanned(ulong puid, byte []voucherHash)
        {
            MachineEditor mach=MachineEditor.FromId(puid);

            MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 0, ve.Status); //0=active, 1=disabled, 2=banned
        }

        public static void VerifySimpleBanRows(ulong puid, byte []voucherHash)
        {
            MachineEditor mach=MachineEditor.FromId(puid);

            //there should be one machine ban row, no console ban row, and the voucher status should be banned
            MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x8015190D), System.DateTime.UtcNow, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 2, ve.Status); //0=active, 1=disabled, 2=banned
        }

        //same as default .Equals, but this allows for 5 second time differences rather than 10ms.
        public static bool MachineBanStatusEqualsLeniently(MachineEditor.MachineBanStatus left, MachineEditor.MachineBanStatus right)
        {
            return left.MachineId==right.MachineId &&
                left.ReasonCode==right.ReasonCode &&
                System.Math.Abs((left.StartDate-right.StartDate).TotalMilliseconds)<DATE_COMPARISON_LENIENCY_MS &&
                System.Math.Abs((left.EndDate-right.EndDate).TotalMilliseconds)<DATE_COMPARISON_LENIENCY_MS &&
                left.HashBucket==right.HashBucket;
        }

        const int DATE_COMPARISON_LENIENCY_MS=5000;
        const ulong PANORAMA_VOUCHER_OFFER_ID=0x585207D10FF00001;
        const string LIMITED_PC_VOUCHER="#############################";

        public static PcTokenBanResult[] BanPcTokensVerbose(byte [][]tokenHashes)
        {
            Global.RO.Debug("Calling BanPcTokens: VoucherHashes={"+StringUtils.MakeDeliminatorSeparatedList(tokenHashes, ", ", ByteArrayStringer)+"}");
            PcTokenBanResult[] ret=new XMachineSoapClient().BanPcTokens(tokenHashes);
            Global.RO.Debug("BanPcTokens returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", PcTokenBanResultStringer));
            return ret;
        }

        // -----

        [TestCase, Description("Ban a PC voucher that has one machine created from it."), BVT]
        public void BanOne()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifySimpleBanRows(puid, voucherHash);
        }

        [TestCase, Description("Ban a PC token that doesn't have any machines created from it.")]
        public void BanTokenWithoutMachines()
        {
            //create voucher
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 2, ve.Status); //0=active, 1=disabled, 2=banned
        }

        [TestCase, Description("Ban a PC voucher that has several machines created from it.")]
        public void BanTokenWithSeveralMachines()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid0=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puid2=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifySimpleBanRows(puid0, voucherHash);
            VerifySimpleBanRows(puid1, voucherHash);
            VerifySimpleBanRows(puid2, voucherHash);
        }

        [TestCase, Description("Ban a PC voucher that has already been banned.")]
        public void BanTwice()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //first ban
            BanPcTokensVerbose(new byte[][]{voucherHash});

            //call api to ban again and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifySimpleBanRows(puid, voucherHash);
        }

        [TestCase, Description("Ban multiple voucher hashes at once.")]
        [CompoundCase("7", 7)]
        [CompoundCase("Max", 100)]
        public void BanMultiple(TestNode self)
        {
            //create vouchers and machines.  we do this directly here because hitting passport for 100 tickets is not desirable.
            int createCount=(int)self.MyValues[0];

            string []vouchers=new string[createCount];
            byte [][]voucherHashes=new byte [createCount][];
            ulong []puids=new ulong[createCount];

            for (int i=0; i<createCount; ++i)
            {
                vouchers[i]=XMachineTestUtil.CreateUnlimitedPCVoucher();
                voucherHashes[i]=TokendbWS.GetHashForPanoramaVoucher(vouchers[i]);
                puids[i]=MachineEditor.CreateOrUseExistingPCName(vouchers[i], (ulong)i, MachineEditor.GetCachedPassportId()).Id;
            }

            //call api and verify
            PcTokenBanResult []ret=BanPcTokensVerbose(voucherHashes);

            PcTokenBanResult []expectedRet=new PcTokenBanResult[createCount];
            for (int i=0; i<createCount; ++i)
            {
                expectedRet[i]=MakePcTokenBanResult(voucherHashes[i], 0);
            }

            ValueCheck.TestAllUnordered("BanPcTokens return", expectedRet, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            for (int i=0; i<createCount; ++i)
            {
                VerifySimpleBanRows(puids[i], voucherHashes[i]);
            }
        }

        [TestCase, Description("Attempt to ban more than the API can handle at once.")]
        public void BanTooMany()
        {
            //create vouchers
            string []vouchers=new string[500];
            byte [][]voucherHashes=new byte [500][];

            Global.RO.Debug("Creating 500 machines...");
            for (int i=0; i<500; ++i)
            {
                vouchers[i]=XMachineTestUtil.CreateUnlimitedPCVoucher();
                voucherHashes[i]=TokendbWS.GetHashForPanoramaVoucher(vouchers[i]);
            }

            //call the ban api and verify the return
            XMachineTestUtil.ExecuteCallExpecting404(delegate{BanPcTokensVerbose(voucherHashes);});
        }

        [TestCase, Description("Ban no PC vouchers.")]
        public void BanNone()
        {
            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[0], ret, PcTokenBanResultEquals, PcTokenBanResultStringer);
        }

        [TestCase, Description("Attempt to ban a voucher that doesn't exist.")]
        public void VoucherDoesNotExist()
        {
            //create voucher
            string voucher="XXYYZ-12345-WOOPS-NOTTT-EXIST";
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0x80004005)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Voucher exists now", false, ve.Exists);
        }

        [TestCase, Description("Ban a PC voucher with one byte missing that has one machine created from it.")]
        public void VoucherTooShort()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify return
            byte []badVoucherHash=new byte[19];
            System.Array.Copy(voucherHash, badVoucherHash, 19);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanPcTokensVerbose(new byte[][]{badVoucherHash});}, "Token Hashes must be 20 bytes long");

            //verify db
            VerifyNotBanned(puid, voucherHash);
        }

        [TestCase, Description("Ban a PC voucher with one byte extra that has one machine created from it.")]
        public void VoucherTooLong()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify return
            byte []badVoucherHash=new byte[21];
            System.Array.Copy(voucherHash, badVoucherHash, 20);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanPcTokensVerbose(new byte[][]{badVoucherHash});}, "Token Hashes must be 20 bytes long");

            //verify db
            VerifyNotBanned(puid, voucherHash);
        }

        [TestCase, Description("Ban a PC voucher with one byte wrong that has one machine created from it.")]
        [CompoundCase("Start", 0)]
        [CompoundCase("End", 19)]
        public void VoucherBadByte(TestNode self)
        {
            int byteToTwiddle=(int)self.MyValues[0];

            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api and verify return
            byte []badVoucherHash=new byte[20];
            System.Array.Copy(voucherHash, badVoucherHash, 20);
            badVoucherHash[byteToTwiddle]=(byte)~badVoucherHash[byteToTwiddle];

            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{badVoucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(badVoucherHash, 0x80004005)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifyNotBanned(puid, voucherHash);
        }

        [TestCase, Description("Some vouchers are valid, others are not.")]
        public void MixedValidInvalid()
        {
            //create vouchers and machines
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);

            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            ulong puidB0=XMachineTestUtil.CreatePCMachine(voucherB);

            string voucherC=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashC=TokendbWS.GetHashForPanoramaVoucher(voucherC);
            ulong puidC0=XMachineTestUtil.CreatePCMachine(voucherC);
            ulong puidC1=XMachineTestUtil.CreatePCMachine(voucherC);

            string voucherInvalidD="QXYYZ-12345-WOOPS-NOTTT-EXIST";
            byte []voucherInvalidHashD=TokendbWS.GetHashForPanoramaVoucher(voucherInvalidD);
            string voucherInvalidE="QXVVK-12345-WOOPS-NOTTT-EXIST";
            byte []voucherInvalidHashE=TokendbWS.GetHashForPanoramaVoucher(voucherInvalidE);

            //call api and verify return
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherInvalidHashD, voucherHashA, voucherHashB, voucherHashC, voucherInvalidHashE});

            PcTokenBanResult []expectedRet=new PcTokenBanResult[]{
                MakePcTokenBanResult(voucherHashA, 0),
                MakePcTokenBanResult(voucherHashB, 0),
                MakePcTokenBanResult(voucherHashC, 0),
                MakePcTokenBanResult(voucherInvalidHashD, 0x80004005),
                MakePcTokenBanResult(voucherInvalidHashE, 0x80004005)};

            ValueCheck.TestAllUnordered("BanPcTokens return", expectedRet, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor veA=VoucherEditor.FromHash(voucherHashA, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucherA", 2, veA.Status); //0=active, 1=disabled, 2=banned

            VerifySimpleBanRows(puidB0, voucherHashB);

            VerifySimpleBanRows(puidC0, voucherHashC);
            VerifySimpleBanRows(puidC1, voucherHashC);

            VoucherEditor veD=VoucherEditor.FromHash(voucherInvalidHashD, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("VoucherD exists now", false, veD.Exists);

            VoucherEditor veE=VoucherEditor.FromHash(voucherInvalidHashE, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("VoucherE exists now", false, veE.Exists);
        }

        [TestCase, Description("Pass null to the voucher hash list parameter.")]
        public void NullParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanPcTokensVerbose(null);}, "Null array: pcTokens");
        }

        [TestCase, Description("Pass null for one of the vouchers in the list, the others are valid.")]
        public void NullVoucherInArray()
        {
            //create vouchers and machines
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);

            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            ulong puidB0=XMachineTestUtil.CreatePCMachine(voucherB);

            //call api and verify return
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{BanPcTokensVerbose(new byte[][]{voucherHashA, null, voucherHashB});}, "Null element in: pcTokens");

            //verify db
            VoucherEditor veA=VoucherEditor.FromHash(voucherHashA, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucherA", 0, veA.Status); //0=active, 1=disabled, 2=banned

            VoucherEditor veB=VoucherEditor.FromHash(voucherHashB, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucherB", 0, veB.Status); //0=active, 1=disabled, 2=banned
        }

        [TestCase, Description("We should not be allowed to ban the limited PC voucher.")]
        public void BanLimitedPCVoucher()
        {
            //create voucher and machine
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(LIMITED_PC_VOUCHER); //Note that Xmacs uses something completely different for the voucher hash stored in t_pc_accounts.
            ulong puid=XMachineTestUtil.CreatePCMachine(LIMITED_PC_VOUCHER);

            //call api and verify return.  We'll treat this just like trying to ban a voucher that doesn't exist.
            PcTokenBanResult []ret=BanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("BanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0x80004005)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db.  Note that there is no real voucher associated with this machine.
            MachineEditor.MachineBanStatus []actualMachineBans=MachineEditor.FromId(puid).GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puid).ConsoleId).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);
        }

        [TestCase, Description("Verify the history tables are being written to correctly.")]
        public void History()
        {
            //create vouchers and machines
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);
            ulong puidA0=XMachineTestUtil.CreatePCMachine(voucherA);
            ulong puidA1=XMachineTestUtil.CreatePCMachine(voucherA);

            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            ulong puidB0=XMachineTestUtil.CreatePCMachine(voucherB);

            //call the ban api on both vouchers
            BanPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB});
            System.DateTime ban0Time=System.DateTime.UtcNow;
            System.Threading.Thread.Sleep(3000);

            //call the ban api again on only the second voucher
            BanPcTokensVerbose(new byte[][]{voucherHashB});
            System.DateTime ban1Time=System.DateTime.UtcNow;

            //verify the db for machineA0
            MachineEditor.MachineBanHistory []actualHistoriesA0=MachineEditor.FromId(puidA0).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesA0=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidA0, ban0Time, unchecked((int)0x8015190D), ban0Time, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesA0, actualHistoriesA0, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineA0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidA0).ConsoleId).GetAllConsoleBanHistories().Length);

            //verify the db for machineA1
            MachineEditor.MachineBanHistory []actualHistoriesA1=MachineEditor.FromId(puidA1).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesA1=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidA1, ban0Time, unchecked((int)0x8015190D), ban0Time, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesA1, actualHistoriesA1, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineA1", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidA1).ConsoleId).GetAllConsoleBanHistories().Length);

            //verify the db for machineB0
            MachineEditor.MachineBanHistory []actualHistoriesB0=MachineEditor.FromId(puidB0).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesB0=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidB0, ban0Time, unchecked((int)0x8015190D), ban0Time, System.DateTime.MaxValue),
                new MachineEditor.MachineBanHistory(puidB0, ban1Time, unchecked((int)0x8015190D), ban1Time, System.DateTime.MaxValue)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesB0, actualHistoriesB0, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineB0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidB0).ConsoleId).GetAllConsoleBanHistories().Length);
        }
    }; //class BanPcTokens
}
