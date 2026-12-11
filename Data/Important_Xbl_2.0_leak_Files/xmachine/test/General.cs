using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1), Description("General tests for XMachine not particuraly related to any API.")]
    public class General: TestNode
    {
        [TestCase]
        public void UseClientForMultipleCalls()
        {
            ulong puid=MachineEditor.CreateNew(MachineType.Xbox360).Id;
            XMachineSoapClient client=new XMachineSoapClient();
            client.TestConnection("Hello");
            client.LookupConsoleIdsByMachinePuids(new ulong[]{puid});

            string ret=client.TestConnection("World");
            ValueCheck.Test("Second TestConnection call return", "World", ret);
        }
    } //class General
}
