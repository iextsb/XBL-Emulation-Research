using System;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace AAGatewayTests
{
    [TestGroup]
    [Ignore]
    class AASettings : TestNode
    {
        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public class VerboseHttpClient : TestBase
        {
            protected override void Execute ()
            {
                HttpClient.Verbose = true;
                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, TestFrequency("Regression"), TestCasePriority(3)]
        public class IgnoreAAModule : TestBase
        {
            protected override void Execute ()
            {
                AAGatewayTestBase.IgnoreAAModule = true;
                ResultCode = TEST_RESULTS.PASSED;
            }
        }
    }
}
