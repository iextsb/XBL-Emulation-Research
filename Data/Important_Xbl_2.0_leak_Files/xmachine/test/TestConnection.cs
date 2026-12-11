using System;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    /// <summary> Tests the connection to XMachine by echoing a string back. </summary>
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class TestConnection: TestNode
    {
        public static string TestConnectionVerbose(string inputMessage)
        {
            Global.RO.Debug("Calling TestConnection: InputMessage="+inputMessage);
            string ret=new XMachineSoapClient().TestConnection(inputMessage);
            Global.RO.Debug("TestConnection returned: "+ret);
            return ret;
        }

        // -----

        //Tests
        [TestCase, Description("Simple small string.")]
        public void Simple()
        {
            string ret=TestConnectionVerbose("Rar");
            ValueCheck.Test("TestConnection return", "Rar", ret);
        }

        [TestCase, Description("Long string.")]
        public void Long()
        {
            string s="";
            for (int i=0; i<50; ++i)
            {
                s+="abcdefghijklmnopqrstuvwxyz";
            }

            string ret=TestConnectionVerbose(s);
            ValueCheck.Test("TestConnection return", s, ret);
        }

        [TestCase, Description("Pass in an empty string.")]
        public void EmptyString()
        {
            string ret=TestConnectionVerbose("");
            ValueCheck.Test("TestConnection return", "", ret);
        }

        [TestCase, Description("Pass in null.")]
        public void Null()
        {
            string ret=TestConnectionVerbose(null);
            ValueCheck.Test("TestConnection return", (string)null, ret);
        }
    }
}
