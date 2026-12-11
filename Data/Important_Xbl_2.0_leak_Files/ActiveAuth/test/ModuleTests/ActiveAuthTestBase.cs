using System;
using System.Net;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace PirateSGTest
{
    /// <summary>
    /// TestGroup base for PirateSG tests.
    /// </summary>
    public class ActiveAuthTestBaseGroup: TestNode
    {
        //test URIs for auth checks.  They key is the service policy name, and the value is a test url that requires it.
        public static Dictionary<string,string> TESTURI_AUTH=new Dictionary<string,string>();

        //policies that have dos (key is just a name, value is the path)
        public static Dictionary<string,string> TESTURI_DOS=new Dictionary<string,string>();

        public const string TEST_URI_REQUIRES_XUID = "/AAIFDReflector/test/xuid/requires";
        public const string TEST_URI_REQUIRES_XUID_INVALID = "/AAIFDReflector/test/xuid/requires/bad";

        public const string TEST_URI_THROTTLE_HL_0 = "/AAIFDReflector/test/throttle/hl0";
        public const string TEST_URI_THROTTLE_TH_0 = "/AAIFDReflector/test/throttle/th0";
        public const string TEST_URI_THROTTLE_HL_10_TH_4 = "/AAIFDReflector/test/throttle/hl10/th4";
        public const string TEST_URI_THROTTLE_HL_10_TH_4_STRESS = "/AAIFDReflector/test/stress/throttle10by4";
        public const string TEST_URI_THROTTLE_HL_20_TH_6 = "/AAIFDReflector/test/throttle/hl20/th6";
        public const string TEST_URI_THROTTLE_HL_1_TH_10 = "/AAIFDReflector/test/throttle/hl1/th10";

        //another simple non-auth policy
        public static readonly string TESTURI_NONE="/AAIFDReflector/test/simple2";

        //a very long lengthed policy
        public static readonly string TESTURI_LONG126="/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/len126";
        public static readonly string TESTURI_LONG127="/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lenn127";
        public static readonly string TESTURI_LONG128="/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lennn128";

        //static constructor - init constants lists
        static ActiveAuthTestBaseGroup()
        {
            //auth policies (setup in ActiveAuthSuite.cs)
            TESTURI_AUTH.Add("NONE","/AAIFDReflector/test/simple"); //special case - NONE means no authentication required
            TESTURI_AUTH.Add("SSL","/AAIFDReflector/test/ssl");
            //TESTURI_AUTH.Add("MBI_KEY_OLD","/AAIFDReflector/test/passport/mbikeyold"); //this one should not work for aa after all
            TESTURI_AUTH.Add("MBI","/AAIFDReflector/test/passport/mbi");
            TESTURI_AUTH.Add("LBI","/AAIFDReflector/test/passport/lbi");
            TESTURI_AUTH.Add("HBI","/AAIFDReflector/test/passport/hbi");
            TESTURI_AUTH.Add("HBI_60SECTEST","/AAIFDReflector/test/passport/hbi_60sectest");
            TESTURI_AUTH.Add("MBI_SSL","/AAIFDReflector/test/passport/mbissl");
            //TESTURI_AUTH.Add("LBI_SSL","/AAIFDReflector/test/passport/lbissl");
            //TESTURI_AUTH.Add("HBI_SSL","/AAIFDReflector/test/passport/hbissl");

            //dos policies (setup in ActiveAuthSuite.cs)
            TESTURI_DOS.Add("NODOS","/AAIFDReflector/test/dos/nodos");
            TESTURI_DOS.Add("NOAUTH","/AAIFDReflector/test/dos/noauth");
            TESTURI_DOS.Add("AUTH","/AAIFDReflector/test/dos/auth");
            TESTURI_DOS.Add("SSL","/AAIFDReflector/test/dos/ssl");

            // add policies that I want to be able to look up later
            ThrottleHistoryTracker.TEST_POLICIES.Add(TEST_URI_THROTTLE_HL_10_TH_4,
                new ActiveAuthHttpConfig.PolicyEntry(TEST_URI_THROTTLE_HL_10_TH_4, true, "LBI", false, false, false, true, 10, 4));
            ThrottleHistoryTracker.TEST_POLICIES.Add(TEST_URI_THROTTLE_HL_10_TH_4_STRESS,
                new ActiveAuthHttpConfig.PolicyEntry(TEST_URI_THROTTLE_HL_10_TH_4_STRESS, true, "MBI", false, false, false, true, 10, 4));
            ThrottleHistoryTracker.TEST_POLICIES.Add(TEST_URI_THROTTLE_HL_20_TH_6,
                new ActiveAuthHttpConfig.PolicyEntry(TEST_URI_THROTTLE_HL_20_TH_6, true, "LBI", false, false, false, true, 20, 6));
            ThrottleHistoryTracker.TEST_POLICIES.Add(TEST_URI_THROTTLE_HL_1_TH_10,
                new ActiveAuthHttpConfig.PolicyEntry(TEST_URI_THROTTLE_HL_1_TH_10, true, "LBI", false, false, false, true, 1, 10));
        }
    };

    /// <summary>
    /// Test base for PirateSG tests.
    /// </summary>
    abstract public class ActiveAuthTestBase: TestBase
    {
    }

    /// <summary>
    /// An exception in the module tests.
    /// </summary>
    public class ModuleTestException : Exception
    {
        public ModuleTestException (string message) : base(message) { }
        public ModuleTestException (string message, params object[] args) : base(string.Format(message, args)) { }
    }
}
