using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XDSTest
{

    // lohab:
    // says client will send approximately 1 big packet for every 8 small packets
    // big packet: 1364 byte payload
    // small packet: around 86 bytes

    [StressTest(Priority=1)]
    public class Reflection_64byte : XDSStressTestBase
    {
        protected override bool XdsExecute()
        {
            return DoReflection(64);
        }
    } 

    [StressTest(Priority=1)]
    public class Reflection_1394byte : XDSStressTestBase
    {
        protected override bool XdsExecute()
        {
            return DoReflection(1364);
        }
    } 

    [StressTest(Priority=1)]
    public class ICMP : XDSStressTestBase
    {
        protected override bool XdsExecute()
        {
            return DoICMP();
        }
    } 

}