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
    /// <summary> Test for calling the UnbanPcTokens. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1), AsyncGroup(1, 0), AsyncThreadCount(3)]
    public class UnbanPcTokens: TestNode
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

        public static void VerifyUnbanned(ulong puid, byte []voucherHash, System.DateTime startTime, System.DateTime endTime)
        {
            MachineEditor mach=MachineEditor.FromId(puid);

            MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x8015190D), startTime, endTime)};
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

            ConsoleBanEditor.ConsoleBanStatus []actualConsoleBanStatus=ConsoleBanEditor.FromConsoleId(mach.ConsoleId).GetAllConsoleBans();
            ConsoleBanEditor.ConsoleBanStatus []expectedConsoleBanStatus=new ConsoleBanEditor.ConsoleBanStatus[0];
            ValueCheck.TestAllUnordered("ConsoleBan rows in DB", expectedConsoleBanStatus, actualConsoleBanStatus);

            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 0, ve.Status); //0=active, 1=disabled, 2=banned
        }

        public static void VerifyStillBanned(ulong puid, byte []voucherHash, System.DateTime startTime)
        {
            MachineEditor mach=MachineEditor.FromId(puid);

            //there should be one machine ban row, no console ban row, and the voucher status should be banned
            MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[]{new MachineEditor.MachineBanStatus(puid, unchecked((int)0x8015190D), startTime, System.DateTime.MaxValue)};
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

        const int DATE_COMPARISON_LENIENCY_MS=4000;
        const int BAN_UNBAN_DELAY=DATE_COMPARISON_LENIENCY_MS+2000;
        const ulong PANORAMA_VOUCHER_OFFER_ID=0x585207D10FF00001;

        public static PcTokenBanResult[] UnbanPcTokensVerbose(byte [][]tokenHashes)
        {
            Global.RO.Debug("Calling UnbanPcTokens: VoucherHashes={"+StringUtils.MakeDeliminatorSeparatedList(tokenHashes, ", ", ByteArrayStringer)+"}");
            PcTokenBanResult[] ret=new XMachineSoapClient().UnbanPcTokens(tokenHashes);
            Global.RO.Debug("UnbanPcTokens returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", PcTokenBanResultStringer));
            return ret;
        }

        // -----

        [TestCase, Description("Unban a PC voucher that has one machine created from it."), BVT]
        public void UnbanOne()
        {
            //create voucher and machine and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banEnd=System.DateTime.UtcNow;

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifyUnbanned(puid, voucherHash, banStart, banEnd);
        }

        [TestCase, Description("Unban a PC token that doesn't have any machines created from it.")]
        public void BanTokenWithoutMachines()
        {
            //create voucher and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 0, ve.Status); //0=active, 1=disabled, 2=banned
        }

        [TestCase, Description("Unban a PC voucher that has several machines created from it.")]
        public void UnbanTokenWithSeveralMachines()
        {
            //create voucher and machine and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid0=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puid1=XMachineTestUtil.CreatePCMachine(voucher);
            ulong puid2=XMachineTestUtil.CreatePCMachine(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banEnd=System.DateTime.UtcNow;

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifyUnbanned(puid0, voucherHash, banStart, banEnd);
            VerifyUnbanned(puid1, voucherHash, banStart, banEnd);
            VerifyUnbanned(puid2, voucherHash, banStart, banEnd);
        }

        [TestCase, Description("Unban a PC voucher that is not banned.")]
        public void UnbanNotBanned()
        {
            //create voucher and machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            //call api to unban verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            MachineEditor mach=MachineEditor.FromId(puid);

            MachineEditor.MachineBanStatus []actualMachineBans=mach.GetAllMachineBans();
            MachineEditor.MachineBanStatus []expectedMachineBans=new MachineEditor.MachineBanStatus[0];
            ValueCheck.TestAllUnordered("MachineBan rows in DB", expectedMachineBans, actualMachineBans, MachineBanStatusEqualsLeniently);

            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucher hash 0x"+Hexer.tohex(voucherHash), 0, ve.Status); //0=active, 1=disabled, 2=banned
        }

        [TestCase, Description("Unban multiple voucher hashes at once.")]
        [CompoundCase("7", 7)]
        [CompoundCase("Max", 100)]
        public void UnbanMultiple(TestNode self)
        {
            //create vouchers and machines then ban them.  we do this creation directly here because hitting passport for 100 tickets is not desirable.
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

            BanPcTokens.BanPcTokensVerbose(voucherHashes);
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify
            PcTokenBanResult []ret=UnbanPcTokensVerbose(voucherHashes);
            System.DateTime banEnd=System.DateTime.UtcNow;

            PcTokenBanResult []expectedRet=new PcTokenBanResult[createCount];
            for (int i=0; i<createCount; ++i)
            {
                expectedRet[i]=MakePcTokenBanResult(voucherHashes[i], 0);
            }

            ValueCheck.TestAllUnordered("UnbanPcTokens return", expectedRet, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            for (int i=0; i<createCount; ++i)
            {
                VerifyUnbanned(puids[i], voucherHashes[i], banStart, banEnd);
            }
        }

        [TestCase, Description("Attempt to unban more than the API can handle at once.")]
        public void UnbanTooMany()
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
            XMachineTestUtil.ExecuteCallExpecting404(delegate{UnbanPcTokensVerbose(voucherHashes);});
        }

        [TestCase, Description("Unban no PC vouchers.")]
        public void UnbanNone()
        {
            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{});

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[0], ret, PcTokenBanResultEquals, PcTokenBanResultStringer);
        }

        [TestCase, Description("Attempt to unban a voucher that doesn't exist.")]
        public void VoucherDoesNotExist()
        {
            //create voucher
            string voucher="QJKXB-12345-WOOPS-NOTTT-EXIST";
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);

            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherHash});

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(voucherHash, 0x80004005)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor ve=VoucherEditor.FromHash(voucherHash, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Voucher exists now", false, ve.Exists);
        }

        [TestCase, Description("Unban a PC voucher with one byte missing that has one machine created from it.")]
        public void VoucherTooShort()
        {
            //create voucher and machine and ban it 
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            byte []badVoucherHash=new byte[19];
            System.Array.Copy(voucherHash, badVoucherHash, 19);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanPcTokensVerbose(new byte[][]{badVoucherHash});}, "Token Hashes must be 20 bytes long");

            //verify db
            VerifyStillBanned(puid, voucherHash, banStart);
        }

        [TestCase, Description("Unban a PC voucher with one byte extra that has one machine created from it.")]
        public void VoucherTooLong()
        {
            //create voucher and machine and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            byte []badVoucherHash=new byte[21];
            System.Array.Copy(voucherHash, badVoucherHash, 20);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanPcTokensVerbose(new byte[][]{badVoucherHash});}, "Token Hashes must be 20 bytes long");

            //verify db
            VerifyStillBanned(puid, voucherHash, banStart);
        }

        [TestCase, Description("Unban a PC voucher with one byte wrong that has one machine created from it.")]
        [CompoundCase("Start", 0)]
        [CompoundCase("End", 19)]
        public void VoucherBadByte(TestNode self)
        {
            int byteToTwiddle=(int)self.MyValues[0];

            //create voucher and machine and ban it
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHash});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            byte []badVoucherHash=new byte[20];
            System.Array.Copy(voucherHash, badVoucherHash, 20);
            badVoucherHash[byteToTwiddle]=(byte)~badVoucherHash[byteToTwiddle];

            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{badVoucherHash});

            ValueCheck.TestAllUnordered("UnbanPcTokens return", new PcTokenBanResult[]{MakePcTokenBanResult(badVoucherHash, 0x80004005)}, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VerifyStillBanned(puid, voucherHash, banStart);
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

            //ban the valid ones
            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB, voucherHashC});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            PcTokenBanResult []ret=UnbanPcTokensVerbose(new byte[][]{voucherInvalidHashD, voucherHashA, voucherHashB, voucherHashC, voucherInvalidHashE});
            System.DateTime banEnd=System.DateTime.UtcNow;

            PcTokenBanResult []expectedRet=new PcTokenBanResult[]{
                MakePcTokenBanResult(voucherHashA, 0),
                MakePcTokenBanResult(voucherHashB, 0),
                MakePcTokenBanResult(voucherHashC, 0),
                MakePcTokenBanResult(voucherInvalidHashD, 0x80004005),
                MakePcTokenBanResult(voucherInvalidHashE, 0x80004005)};

            ValueCheck.TestAllUnordered("UnbanPcTokens return", expectedRet, ret, PcTokenBanResultEquals, PcTokenBanResultStringer);

            //verify db
            VoucherEditor veA=VoucherEditor.FromHash(voucherHashA, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucherA", 0, veA.Status); //0=active, 1=disabled, 2=banned

            VerifyUnbanned(puidB0, voucherHashB, banStart, banEnd);

            VerifyUnbanned(puidC0, voucherHashC, banStart, banEnd);
            VerifyUnbanned(puidC1, voucherHashC, banStart, banEnd);

            VoucherEditor veD=VoucherEditor.FromHash(voucherInvalidHashD, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("VoucherD exists now", false, veD.Exists);

            VoucherEditor veE=VoucherEditor.FromHash(voucherInvalidHashE, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("VoucherE exists now", false, veE.Exists);
        }

        [TestCase, Description("Pass null to the voucher hash list parameter.")]
        public void NullParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanPcTokensVerbose(null);}, "Null array: pcTokens");
        }

        [TestCase, Description("Pass null for one of the vouchers in the list, the others are valid.")]
        public void NullVoucherInArray()
        {
            //create vouchers and machines and ban them
            string voucherA=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashA=TokendbWS.GetHashForPanoramaVoucher(voucherA);

            string voucherB=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHashB=TokendbWS.GetHashForPanoramaVoucher(voucherB);
            ulong puidB0=XMachineTestUtil.CreatePCMachine(voucherB);

            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB});
            System.DateTime banStart=System.DateTime.UtcNow;

            System.Threading.Thread.Sleep(BAN_UNBAN_DELAY); //seperate the ban and unban by more than leniency time

            //call api and verify return
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{UnbanPcTokensVerbose(new byte[][]{voucherHashA, null, voucherHashB});}, "Null element in: pcTokens");

            //verify db
            VoucherEditor veA=VoucherEditor.FromHash(voucherHashA, PANORAMA_VOUCHER_OFFER_ID);
            ValueCheck.Test("Status of voucherA", 2, veA.Status); //0=active, 1=disabled, 2=banned

            VerifyStillBanned(puidB0, voucherHashB, banStart);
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
            BanPcTokens.BanPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB});
            System.DateTime banTime=System.DateTime.UtcNow;
            System.Threading.Thread.Sleep(3000);

            //call the unban api on both vouchers
            UnbanPcTokensVerbose(new byte[][]{voucherHashA, voucherHashB});
            System.DateTime unban0Time=System.DateTime.UtcNow;
            System.Threading.Thread.Sleep(3000);

            //call the unban api again on only the second voucher
            UnbanPcTokensVerbose(new byte[][]{voucherHashB});
            System.DateTime unban1Time=System.DateTime.UtcNow;

            //verify the db for machineA0
            MachineEditor.MachineBanHistory []actualHistoriesA0=MachineEditor.FromId(puidA0).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesA0=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidA0, banTime, unchecked((int)0x8015190D), banTime, System.DateTime.MaxValue),
                new MachineEditor.MachineBanHistory(puidA0, unban0Time, unchecked((int)0x8015190D), unban0Time, unban0Time)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesA0, actualHistoriesA0, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineA0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidA0).ConsoleId).GetAllConsoleBanHistories().Length);

            //verify the db for machineA1
            MachineEditor.MachineBanHistory []actualHistoriesA1=MachineEditor.FromId(puidA1).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesA1=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidA1, banTime, unchecked((int)0x8015190D), banTime, System.DateTime.MaxValue),
                new MachineEditor.MachineBanHistory(puidA1, unban0Time, unchecked((int)0x8015190D), unban0Time, unban0Time)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesA1, actualHistoriesA1, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineA1", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidA1).ConsoleId).GetAllConsoleBanHistories().Length);

            //verify the db for machineB0
            MachineEditor.MachineBanHistory []actualHistoriesB0=MachineEditor.FromId(puidB0).GetAllMachineBanHistories();
            MachineEditor.MachineBanHistory []expectedHistoriesB0=new MachineEditor.MachineBanHistory[]{
                new MachineEditor.MachineBanHistory(puidB0, banTime, unchecked((int)0x8015190D), banTime, System.DateTime.MaxValue),
                new MachineEditor.MachineBanHistory(puidB0, unban0Time, unchecked((int)0x8015190D), unban0Time, unban0Time),
                new MachineEditor.MachineBanHistory(puidB0, unban1Time, unchecked((int)0x8015190D), unban1Time, unban1Time)};
            ValueCheck.TestAllUnordered("MachineBanHistory rows", expectedHistoriesB0, actualHistoriesB0, MachineBanHistoryEquals2S);
            ValueCheck.Test("ConsoleBanHistory rows for machineB0", 0, ConsoleBanEditor.FromConsoleId(MachineEditor.FromId(puidB0).ConsoleId).GetAllConsoleBanHistories().Length);
        }
    }; //class UnbanPcTokens
}
