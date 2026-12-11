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
    /// <summary> Tests for the VerifyXbox360ConsoleIds api. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class VerifyXbox360ConsoleIds : TestNode
    {
        public static ConsoleIdResult MakeConsoleIdResult(string consoleId, uint result)
        {
            ConsoleIdResult r=new ConsoleIdResult();
            r.ConsoleId=consoleId;
            r.Result=result;
            return r;
        }

        public static string ConsoleIdResultStringer(ConsoleIdResult result)
        {
            return "ConsoleIdResult(ConsoleId="+result.ConsoleId+" Result="+string.Format("0x{0:X}", result.Result)+")";
        }

        public static string ConsoleIdResultStringer(object result)
        {
            if (result is ConsoleIdResult)
            {
                return ConsoleIdResultStringer((ConsoleIdResult)result);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(result);
            }
        }

        public static bool ConsoleIdResultEquals(ConsoleIdResult left, ConsoleIdResult right)
        {
            return left.ConsoleId==right.ConsoleId && left.Result==right.Result;
        }

        public static ConsoleIdResult[] VerifyXbox360ConsoleIdsVerbose(string []consoleList)
        {
            Global.RO.Debug("Calling VerifyXbox360ConsoleIds: ConsoleList={"+StringUtils.MakeCommaSeparatedList(consoleList)+"}");
            ConsoleIdResult []ret=new XMachineSoapClient().VerifyXbox360ConsoleIds(consoleList);
            Global.RO.Debug("VerifyXbox360ConsoleIds returned: "+StringUtils.MakeDeliminatorSeparatedList(ret, ", ", ConsoleIdResultStringer));
            return ret;
        }

        // -----

        [TestCase, Description("Pass one valid console ID."), BVT]
        public void OneValid()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass one valid console ID explicitely as upper case.")]
        public void OneValidUpperCase()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360).ToUpper();

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass one valid console ID explicitely as lower case.")]
        public void OneValidLowerCase()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360).ToLower();

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a bad prefix.")]
        public void BadPrefix()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid="XX"+cid.Substring(2, 13);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a prefix for a non-xbox360 platform.")]
        [CompoundCase("Xbox1", MachineType.Xbox1)]
        [CompoundCase("PC", MachineType.PC)]
        [CompoundCase("Phone", MachineType.Phone)]
        public void PrefixWrongPlatfrom(TestNode self)
        {
            MachineType mt=(MachineType)self.MyValues[0];
            string cid=MachineEditor.GenerateRandomConsoleID(mt);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a without a prefix.")]
        public void NoPrefix()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(2, 13);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a without a seperator.")]
        public void NoSeperator()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(0, 2)+cid.Substring(3, 12);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a without a prefix or seperator.")]
        public void NoPrefixNoSeperator()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(3, 12);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a with an incorrect a seperator.")]
        public void WrongSeperator()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(0, 2)+" "+cid.Substring(3, 12);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix has the wrong checksum digit.")]
        public void BadSuffixChecksum()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(0, 14)+(cid[14]=='0'?"9":"0");

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix is missing.")]
        public void MissingSuffixChecksum()
        {
            string cid="XE.01111111111"; //intentionally, the checksum digit should be 0 here except it's gone from the end

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix is missing.")]
        public void MissingSuffix()
        {
            string cid=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            cid=cid.Substring(0, 3);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix is too short.")]
        public void SuffixTooShort()
        {
            string cid="xe.011114"; //this is picked such that the last digit would be a correct checksum

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix is too long.")]
        public void SuffixTooLong()
        {
            string cid="XE.0111111111111"; //this is picked such that the last digit would be a correct checksum

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Valid except that the suffix has bad characters in it.")]
        [CompoundCase("{0}", "XE.O11111111110")]
        [CompoundCase("{0}", "XE.01111111111O")]
        [CompoundCase("{0}", "XE.............")]
        [CompoundCase("{0}", "XE.#$%^(*-'\"Q!\\")]
        public void BadCharsInSuffix(TestNode self)
        {
            string cid=(string)self.MyValues[0];

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a suffix with a negative number")]
        public void NegativeSuffix()
        {
            string cid="XE.-01111111119";

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass a suffix with a hex number")]
        public void HexSuffix()
        {
            string cid="XE.0x00423A35CF"; //001111111119 as hex, padded

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass multiple valid console IDs.")]
        public void MultipleValid()
        {
            string cid0=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string cid1=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string cid2=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cid0, cid1, cid2});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cid0.ToUpper(), 0), MakeConsoleIdResult(cid1.ToUpper(), 0), MakeConsoleIdResult(cid2.ToUpper(), 0)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass the maximum allowed valid console IDs.")]
        public void MaxValid()
        {
            string []cids=new string[100];
            for (int i=0; i<100; ++i)
            {
                cids[i]=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            }

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(cids);

            ConsoleIdResult []expectedRet=new ConsoleIdResult[100];
            for (int i=0; i<100; ++i)
            {
                expectedRet[i]=MakeConsoleIdResult(cids[i].ToUpper(), 0);
            }

            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", expectedRet, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass more than the maximum allowed valid console IDs.")]
        public void TooMany()
        {
            Global.RO.Debug("Creating 500 machines...");
            string []cids=new string[500];
            for (int i=0; i<500; ++i)
            {
                cids[i]=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            }

            XMachineTestUtil.ExecuteCallExpecting404(delegate{VerifyXbox360ConsoleIdsVerbose(cids);});
        }

        [TestCase, Description("Pass an empty list.")]
        public void PassNone()
        {
            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[0]);
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[0], ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass multiple console IDs, some of which are valid, some are duplicates.")]
        public void MixedValidAndInvalid()
        {
            string cidValid0=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string cidValid1=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string cidBad0="WTF.BAD.CONSOLE";
            string cidBad1="BAD.WTF.CONSOLE";

            ConsoleIdResult []ret=VerifyXbox360ConsoleIdsVerbose(new string[]{cidValid0, cidBad0, cidValid0.ToLower(), cidValid1, cidBad0.ToLower(), cidBad1});
            ValueCheck.TestAllUnordered("VerifyXbox360ConsoleIds return", new ConsoleIdResult[]{MakeConsoleIdResult(cidValid0.ToUpper(), 0), MakeConsoleIdResult(cidValid1.ToUpper(), 0), MakeConsoleIdResult(cidBad0.ToUpper(), 0x80004005), MakeConsoleIdResult(cidBad1.ToUpper(), 0x80004005)}, ret, ConsoleIdResultEquals, ConsoleIdResultStringer);
        }

        [TestCase, Description("Pass null for one of the console IDs in the array.")]
        public void NullArrayEntry()
        {
            string cid0=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);
            string cid1=MachineEditor.GenerateRandomConsoleID(MachineType.Xbox360);

            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{VerifyXbox360ConsoleIdsVerbose(new string[]{cid0, null, cid1});}, "Null element in: consoleIds");
        }

        [TestCase, Description("Pass null for console IDs.")]
        public void NullParameter()
        {
            XMachineTestUtil.ExecuteCallExpectingSoapError(delegate{VerifyXbox360ConsoleIdsVerbose(null);}, "Null array: consoleIds");
        }
    }; //class VerifyXbox360ConsoleIds
}
