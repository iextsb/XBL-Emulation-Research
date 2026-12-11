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
    /// <summary> Tests for calling the IsConsoleIdAndSCodeBanned API. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class IsConsoleIdAndSCodeBanned: TestNode
    {
        /// <summary> Calls the IsConsoleIdAndSCodeBanned API and returns its result. </summary>
        public static bool IsConsoleIdAndSCodeBannedVerbose(string consoleId, byte[] secondaryIdentifier)
        {
            Global.RO.Debug("Calling IsConsoleIdAndSCodeBanned: ConsoleId{"+consoleId+"} SecondaryIdentifier{"+((xonline.common.utilities2.Blob)secondaryIdentifier).ToString()+"}");
            bool ret=new XMachineSoapClient().IsConsoleIdAndSCodeBanned(consoleId, secondaryIdentifier);
            Global.RO.Debug("IsConsoleIdAndSCodeBanned returned: "+ret.ToString());
            return ret;
        }

        /// <summary> This returns a bool indicating whether or not a console is expected to be banned depending on what the method set up for testing. </summary>
        public static bool CreateMachine(bool ban, bool dupe, bool unban, DateTime banStart, uint reason, out string consoleId, out byte[] secondaryId)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            if (dupe)
            {
                XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId);
            }

            if (ban)
            {
                BanMachinePuids.BanMachinePuidsVerbose(new ulong[]{mach.Id}, reason, banStart.AddHours(-1), DateTime.MaxValue);
            }

            if (unban)
            {
                UnbanMachinePuids.UnbanMachinePuidsVerbose(new ulong[]{mach.Id}, 0);
            }

            consoleId=mach.ConsoleId;
            secondaryId=mach.CertHash;
            DateTime now=DateTime.UtcNow;

            if (unban)
            {
                System.Threading.Thread.Sleep(5000); //avoid clock skew causing server to report that it's still banned when it's not
            }

            //Banned, not unbanned, within the correct time range (not in the future), and without an outstanding dupe.
            return (ban && !unban && banStart<now);
        }

        [TestCase, Description("Checking for some bans. Different combinations of duped, existing, banned and unbanned states."), TestCasePriority(1)]
        [CompoundCase("NotExists_NotBanned_NotDuped_NotUnbanned", false, false, false, false)]
        [CompoundCase("Exists_NotBanned_NotDuped_NotUnbanned", true, false, false, false)]
        [CompoundCase("Exists_NotBanned_Duped_NotUnbanned", true, false, true, false)]
        [CompoundCase("Exists_Banned_NotDuped_NotUnbanned", true, true, false, false)]
        [CompoundCase("Exists_Banned_NotDuped_Unbanned", true, true, false, true)]
        [CompoundCase("Exists_Banned_Duped_NotUnbanned", true, true, true, false)]
        [CompoundCase("Exists_Banned_Duped_Unbanned", true, true, true, true)]
        public void IsConsoleBanned(TestNode self)
        {
            bool consoleExists=(bool)self.MyValues[0];
            bool consoleBanned=(bool)self.MyValues[1];
            bool consoleDuped=(bool)self.MyValues[2];
            bool consoleUnbanned=(bool)self.MyValues[3];
            string consoleId;
            byte[] secondaryId;

            DateTime now=DateTime.UtcNow;
            bool expectedResult=CreateMachine(consoleBanned, consoleDuped, consoleUnbanned, now, 0x80000001, out consoleId, out secondaryId);

            if (!consoleExists)
            {
                consoleId="XE.019194218869";
            }

            bool res=IsConsoleIdAndSCodeBannedVerbose(consoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(secondaryId));

            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", expectedResult, res);
        }

        [TestCase, Description("Invalid console ids"), TestCasePriority(2)]
        [CompoundCase("InvalidString", "!@!@#@!#")]
        [CompoundCase("LongString", "aaaaaaaaaaaaaaaaa")]
        [CompoundCase("360Zero", "XE.0")]
        [CompoundCase("360Negative", "XE.-01111111119")]
        [CompoundCase("PCZero", "PC.0")]
        [CompoundCase("PCNegative", "PC.-01111111119")]
        [CompoundCase("X1Zero", "SN.0")]
        [CompoundCase("X1Negative", "SN.-01111111119")]
        [CompoundCase("Zero", "0")]
        [CompoundCase("Negative", "-1")]
        public void LookupBansInvalidConsoleIds(TestNode self)
        {
            string id=(string)self.MyValues[0];
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            bool res=IsConsoleIdAndSCodeBannedVerbose(id, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);            
        }

        [TestCase, Description("Expired ban"), TestCasePriority(1)]
        public void LookupFutureBan()
        {
            bool expectedResult=false; //Has not yet happened.
            DateTime banStart=DateTime.UtcNow.AddDays(300);
            DateTime banEnd=DateTime.UtcNow.AddDays(600);

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));

            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", expectedResult, res);
        }

        [TestCase, Description("Null console id array"), TestCasePriority(2)]        
        public void NullConsoleId(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            bool res=IsConsoleIdAndSCodeBannedVerbose(null, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));

            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Hash too long."), TestCasePriority(2)]
        public void LookupMachineIdHashTooLong(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            //Full certhash is too long and wrong.
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, mach.CertHash);
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Invalid hash."), TestCasePriority(1)]
        public void LookupMachineIdInvalidHash(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            byte[] truncatedIdReversed=LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash);
            Array.Reverse(truncatedIdReversed); //Unlikely that we'll just happen to get a checksum on the reverse.

            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, truncatedIdReversed);
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Ask for a valid console id but a non-existent hash."), TestCasePriority(1)]
        public void LookupMachineIdsNonExistingHash(TestNode self)
        {
            //Create 2 machines
            DateTime banStart=DateTime.UtcNow.AddHours(-1);
            DateTime banEnd=DateTime.MaxValue;

            MachineEditor mach=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);
            MachineEditor mach2=LookupMachineBansByConsoleIds.CreateBanned360(banStart, banEnd);

            //Send console id 1 and cert hash 2 which should fail to find anything.
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach2.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Send a null cert hash and expect true because at least one in a pile is banned."), TestCasePriority(1)]
        public void LookupMachineIdsNullHash(TestNode self)
        {
            //Create 2 machines, ban 1
            DateTime banStart=DateTime.UtcNow.AddHours(-1);
            DateTime banEnd=DateTime.MaxValue;

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId));

            //Let's check all cases before banning.
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach2.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, null);
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            //Let's ban one now.
            BanMachinePuids.BanMachinePuidsVerbose(new ulong[] { mach.Id }, 0x80000001, banStart, banEnd); //1 year ban.

            //And now try again. Now only the explicit case on the unbanned certhash should return false
            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", true, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach2.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, null);
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", true, res);
        }

        [TestCase, Description("Various invalid zeros."), TestCasePriority(1)]
        public void LookupMachineIdsZeroHash(TestNode self)
        {
            //Create 2 machines, ban 1
            DateTime banStart=DateTime.UtcNow.AddHours(-1);
            DateTime banEnd=DateTime.MaxValue;

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            MachineEditor mach2=MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId));

            //Let's check all cases before banning.
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach2.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, new byte[] { 0x00 });
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            //Let's ban one now.
            BanMachinePuids.BanMachinePuidsVerbose(new ulong[] { mach.Id }, 0x80000001, banStart, banEnd); //1 year ban.

            //And now try again. Now only the explicit case on the unbanned certhash should return false
            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", true, res);

            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach2.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            //this one used to work.  it was a nasty hack that never should have made it out the door.  that condition has since been corrected.
            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, new byte[] { 0x00 });
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);

            //this should not work either
            res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, new byte[] { 0x00, 0x00 });
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Look for a PC machine puid through its console id."), TestCasePriority(2)]
        public void IsPCBanned(TestNode self)
        {
            //Voucher A is 1:1 voucher->Machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte[] voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);

            MachineEditor mach=MachineEditor.FromId(puid);

            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("Phone test case"), TestCasePriority(2)]
        public void IsPhoneBanned(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachineEditor mach=MachineEditor.FromId(puid);

            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryID(mach.CertHash));
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }

        [TestCase, Description("All FF bytes in the hash."), TestCasePriority(2)]
        public void LookupIdsMaxCertHash(TestNode self)
        {
            byte[] max=new byte[8];

            for (int k=0; k < max.Length; k++)
                max[k]=Byte.MaxValue;

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            bool res=IsConsoleIdAndSCodeBannedVerbose(mach.ConsoleId, max);
            ValueCheck.Test("Obtained different results from IsConsoleIdAndSCodeBanned:", false, res);
        }
    }
}
