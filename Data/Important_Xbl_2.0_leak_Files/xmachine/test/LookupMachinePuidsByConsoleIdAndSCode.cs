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
    /// <summary> Tests for calling the LookupMachinePuidsByConsoleIdAndSCode. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class LookupMachinePuidsByConsoleIdAndSCode: TestNode
    {
        /// <summary> This returns a dictionary keyed by machine puid containing a count of machinesToCreate new machines. </summary>
        public static Dictionary<ulong, MachineEditor> CreateMachines(int machinesToCreate, out string []consoleIds)
        {
            consoleIds=new string[machinesToCreate];
            if (machinesToCreate<0)
            {
                throw new ArgumentException("Can't create negative machines! What in the world are you doing.");
            }

            Dictionary<ulong, MachineEditor> machineIds=new Dictionary<ulong, MachineEditor>();

            for (int k=0; k<machinesToCreate; ++k)
            {
                MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
                consoleIds[k]=mach.ConsoleId;
                machineIds.Add(mach.Id, mach);
            }
            return machineIds;
        }

        /// <summary> Gets the truncated secondary id. This is the one that will be presented to the user in the dashboard. It is calculated off of the full  cert hash. </summary>
        public static byte[] GetTruncatedSecondaryID(byte []secondaryIdentifier)
        {
            if (secondaryIdentifier==null)
            {
                return null;
            }

            byte []truncId=GetTruncatedSecondaryIDSilent(secondaryIdentifier);
            byte lowNibble=(byte)(truncId[7]&0x0F);
            byte highNibble=(byte)(truncId[7]&0xF0);

            Global.RO.Debug("Debug id: SecondaryIdentifier=0x{4}, Checksum={0}, High Nibble={1}, Low Nibble={2}, TruncatedSecondaryIdentifier={3}",
                truncId[7], highNibble, lowNibble, (xonline.common.utilities2.Blob)truncId, (xonline.common.utilities2.Blob)secondaryIdentifier);

            return truncId;
        }

        public static byte[] GetTruncatedSecondaryIDSilent(byte []secondaryIdentifier)
        {
            if (secondaryIdentifier==null)
            {
                return null;
            }

            byte []truncId=new byte[8];

            byte lowNibble=0, highNibble=0;
            for (int k=0; k<7; ++k)
            {
                lowNibble+=(byte)(secondaryIdentifier[k]&0x0F);
                lowNibble&=0x0F;

                highNibble+=(byte)(secondaryIdentifier[k]&0xF0);
                highNibble&=0xF0;

                truncId[k]=secondaryIdentifier[k];
            }

            truncId[7]=(byte)(lowNibble|highNibble);
            return truncId;
        }

        /// <summary> Calls the LookupMachinePuidsByConsoleIdAndSCode API and returns its result object. Note that SCode is the truncated secondary identifier. </summary>
        public static ConsoleIdInfo[] LookupMachinePuidsByConsoleIdAndSCodeVerbose(string consoleId, byte []sCode)
        {
            Global.RO.Debug("Calling LookupMachinePuidsByConsoleIdAndSCode: ConsoleId{"+consoleId+"} SCode{"+((xonline.common.utilities2.Blob)sCode).ToString()+"}");
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidsByConsoleIdAndSCode(consoleId, sCode);

            Global.RO.Debug("LookupMachinePuidsByConsoleIdAndSCode returned:");
            foreach (ConsoleIdInfo info in ret)
            {
                Global.RO.Debug("ConsoleId={0} SecondaryId=0x{1} Puid={2}",
                                    info.ConsoleId,
                                    String.Join("", Array.ConvertAll(info.SecondaryIdentifier, (u => u.ToString("X2")))),
                                    (Puid)info.MachinePuid);
            }
            return ret;
        }

        /// <summary> Compares a dictionary of machineeditor objects containing expected values against an API result object. </summary>
        public static void ValidateMachinePuidsResults(ConsoleIdInfo []results, Dictionary<ulong, MachineEditor> machines)
        {
            ValueCheck.Test("The count obtained from the server was different from what was expected.", machines.Keys.Count, results.Length);
            foreach (ConsoleIdInfo info in results)
            {
                ValueCheck.ContainsKey("We obtained an unexpected machine id in the result:", machines, info.MachinePuid);
                ValidateConsoleInfoObject(info, machines[info.MachinePuid]);
            }
        }

        /// <summary> Compares a machineeditor object containing expected values against an API result object. </summary>
        public static void ValidateMachinePuidsResult(ConsoleIdInfo []results, MachineEditor machine)
        {
            ValueCheck.Test("The count obtained from the server was different from what was expected.", 1, results.Length);
            ValidateConsoleInfoObject(results[0], machine);
        }

        /// <summary> Makes sure the machine puid matches, and that the secondary info matches as well. </summary>
        public static void ValidateConsoleInfoObject(ConsoleIdInfo info, MachineEditor machine)
        {
            byte []certHash=machine.CertHash;
            if (certHash==null)
            {
                certHash=new byte[20]; //Initialize array to all zeroes to match what the api will return in the case of legacy xbox360 machines
            }

            ValueCheck.Test("Machine Puid mismatch between what we expected and what was returned.", machine.Id, info.MachinePuid);
            ValueCheck.Test("ConsoleId mismatch between what we expected and what was returned.", machine.ConsoleId, info.ConsoleId);
            ValueCheck.TestAll("SecondaryIdentifier did not match what was expected.", certHash, info.SecondaryIdentifier);
        }

        // --

        [TestCase, Description("Basic test that pinpoints a single machine."), TestCasePriority(1)]
        public void LookupMachineId(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, GetTruncatedSecondaryID(mach.CertHash));

            ValidateMachinePuidsResult(res, mach);
        }

        [TestCase, Description("Hash too long."), TestCasePriority(2)]
        public void LookupMachineIdHashTooLong(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            //Full certhash is too long and wrong.
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, mach.CertHash);}, "scode must be 8 bytes");
        }

        [TestCase, Description("Hash too short."), TestCasePriority(2)]
        [CompoundCase("{0} bytes", 0)]
        [CompoundCase("{0} bytes", 1)]
        [CompoundCase("{0} bytes", 2)]
        [CompoundCase("{0} bytes", 7)]
        public void LookupMachineIdHashTooShort(TestNode self)
        {
            int bytesToUse=(int)self.MyValues[0];

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            byte []secondaryId=new byte[bytesToUse];
            System.Array.Copy(mach.CertHash, 0, secondaryId, 0, bytesToUse);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, secondaryId);}, "scode must be 8 bytes");
        }

        [TestCase, Description("Invalid hash."), TestCasePriority(1)]
        public void LookupMachineIdInvalidHash(TestNode self)
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            byte []truncatedId=GetTruncatedSecondaryID(mach.CertHash);
            truncatedId[7]=(byte)~truncatedId[7];

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, truncatedId);}, "SecondaryId Failed Checksum");
        }

        [TestCase, Description("Ask for a valid console id but a non-existent hash for that console id."), TestCasePriority(1)]
        public void LookupMachineIdsNonExistingHash(TestNode self)
        {
            //Create 2 machines
            int machineCount=2;
            string []consoleIds;
            Dictionary<ulong, MachineEditor> machines=CreateMachines(machineCount, out consoleIds);

            //Get the 2nd one to be the source of your hash.
            MachineEditor mach=MachineEditor.FromName(consoleIds[1]);

            //Send console id 1 and cert hash 2 which should fail to find anything.
            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdAndSCodeVerbose(consoleIds[0], GetTruncatedSecondaryID(mach.CertHash));

            ValidateMachinePuidsResults(res, new Dictionary<ulong, MachineEditor>());
        }

        [TestCase, Description("Duplicate console ids!"), TestCasePriority(1)]
        [CompoundCase("0", 0)]
        [CompoundCase("1", 1)]
        [CompoundCase("5", 5)]
        [CompoundCase("15", 15)] //More makes XMacs shake its fist at me for spamming.
        public void LookupDuplicates(TestNode self)
        {
            int dupeCount=Convert.ToInt32(self.MyValues[0]);
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            for (int k=0; k<dupeCount; ++k)
            {
                MachineEditor.FromId(XMachineTestUtil.CreateDuplicateXbox360Machine(mach.ConsoleId));
            }

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, GetTruncatedSecondaryID(mach.CertHash));

            ValidateMachinePuidsResult(res, mach);
        }

        [TestCase, Description("Invalid console ids"), TestCasePriority(2)]
        [CompoundCase("InvalidString", "!@!@#@!#",          "Invalid ConsoleId")]
        [CompoundCase("LongString",    "aaaaaaaaaaaaaaaaa", "Invalid ConsoleId")]
        [CompoundCase("360Zero",       "XE.0",              "Invalid ConsoleId")]
        [CompoundCase("360Negative",   "XE.-01111111119",   "Invalid Checksum for ConsoleId")]
        [CompoundCase("360BadSum",     "XE.111111111112",   "Invalid Checksum for ConsoleId")]
        [CompoundCase("PCZero",        "PC.0",              "Invalid ConsoleId")]
        [CompoundCase("PCNegative",    "PC.-01111111119",   "Invalid Non-Xbox360 ConsoleId")]
        [CompoundCase("X1Zero",        "SN.0",              "Invalid ConsoleId")]
        [CompoundCase("X1Negative",    "SN.-01111111119",   "Invalid Non-Xbox360 ConsoleId")]
        [CompoundCase("X1Normal",      "SN.111111111111",   "Invalid Non-Xbox360 ConsoleId")]
        [CompoundCase("Zero",          "0",                 "Invalid ConsoleId")]
        [CompoundCase("Negative",      "-1",                "Invalid ConsoleId")]
        public void LookupInvalidConsoleId(TestNode self)
        {
            string inputString=(string)self.MyValues[0];
            string expectedFailure=(string)self.MyValues[1];

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(inputString, GetTruncatedSecondaryID(mach.CertHash));}, expectedFailure);
        }

        [TestCase, Description("Look up a banned machine id."), TestCasePriority(2)]
        public void LookupBannedMachineId()
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());

            BanConsoleIds.BanConsoleIdsVerbose(new string[]{mach.ConsoleId}, 0x80000001, DateTime.UtcNow.AddHours(-1));
            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, GetTruncatedSecondaryID(MachineEditor.FromName(mach.ConsoleId).CertHash));

            ValidateMachinePuidsResult(res, mach);
        }

        [TestCase, Description("Look up a null console id."), TestCasePriority(2)]
        public void NullConsoleId()
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(null, GetTruncatedSecondaryID(mach.CertHash));}, "null consoleid");
        }

        [TestCase, Description("Look up a null console id."), TestCasePriority(2)]
        public void NullCertHash()
        {
            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, new byte[]{});}, "scode must be 8 bytes");
        }

        [TestCase, Description("Look up a legacy machine.  It should not be found."), TestCasePriority(2)]
        [CompoundCase("Zero SecondaryId",    true)]
        [CompoundCase("Nonzero SecondaryId", false)]
        public void LegacyMachine(TestNode self)
        {
            bool useZeroSid=(bool)self.MyValues[0];

            MachineEditor mach=MachineEditor.CreateLegacyXbox360();
            byte []scode=new byte[8];

            if (!useZeroSid)
            {
                scode=GetTruncatedSecondaryID(MachineEditor.CreateNew().CertHash);
                ValueCheck.Test("Test code is busted", false, scode==null);
            }

            ConsoleIdInfo []res=LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, scode);

            if (useZeroSid) //zero code should match legacy
            {
                ValidateMachinePuidsResult(res, mach);
            }
            else //specific code should return 0 results
            {
                ValidateMachinePuidsResults(res, new Dictionary<ulong, MachineEditor>());
            }
        }

        [TestCase, Description("Look for a PC machine."), TestCasePriority(2)]
        public void LookupIdsPC(TestNode self)
        {
            //Voucher A is 1:1 voucher->Machine
            string voucher=XMachineTestUtil.CreateUnlimitedPCVoucher();
            byte []voucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
            ulong puid=XMachineTestUtil.CreatePCMachine(voucher);
            MachineEditor mach=MachineEditor.FromId(puid);
            byte []emptySCode=new byte[8];

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, emptySCode);}, "Invalid Non-Xbox360 ConsoleId");
        }

        [TestCase, Description("Phone test case."), TestCasePriority(2)]
        public void LookupPhone(TestNode self)
        {
            ulong puid=XMachineTestUtil.CreatePhoneMachine();
            MachineEditor mach=MachineEditor.FromId(puid);
            byte []emptySCode=new byte[8];

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, emptySCode);}, "Invalid Non-Xbox360 ConsoleId");
        }

        [TestCase, Description("All FF bytes in the hash."), TestCasePriority(2)]
        public void LookupIdsMaxCertHash(TestNode self)
        {
            byte []max=new byte[8];

            for (int k=0; k<max.Length; ++k)
                max[k]=Byte.MaxValue;

            MachineEditor mach=MachineEditor.FromId(XMachineTestUtil.CreateXbox360Machine());
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{LookupMachinePuidsByConsoleIdAndSCodeVerbose(mach.ConsoleId, max);}, "SecondaryId Failed Checksum");
        }
    }
}
