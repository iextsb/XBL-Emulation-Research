using System;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Diagnostics;
 
namespace XDSTest
{
    /// <summary>
    /// Test XDS feature: ICMP Port Unreachable Request 
    /// 
    /// Unfortunately, using the UDP/IP stack, it is impossible to distinguish between 
    /// success and failue in our tests.  ICMP Port Unreachable is not passed up to the 
    /// UDP stack, so we can't detect whether we receive one or not.  I'd like to wrap
    /// RawNic in a C# object so we could use it..
    /// 
    /// Currently, this suite of tests will result in:
    /// 3
    /// successful ICMP Port Unreachable packets to be returned.  
    /// Count 'em with PerfMon or NetMon.
    /// </summary>

    [TestGroup, Owner("johnmcp"), TestFrequency("Daily"), TestCasePriority(2), EnvRequirement("XDS")]
    public class FuncICMP : TestNode
    {
        [TestGroupSetup]
        public void Setup()
        {
        }

        // Expected: success
        // Returned ICMP packets: 1
        [TestCase, Description("Simple ICMP request"), TestCasePriority(1)]
        class SimpleICMP_CheckReply : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutLong))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    if (req2.SendRecvVerify(k_TimeoutLong))
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }

        // Expected: success
        // Returned ICMP packets: 2
        [TestCase, Description("Send larger request packets than what is necessary"), TestCasePriority(1)]
        class LargerPacketSize_CheckReply : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutICMP))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    bool bAllPassed = true;

                    req2._packetsize++;
                    bAllPassed &= req2.SendRecvVerify(k_TimeoutICMP);

                    req2._packetsize = (uint)k_MaxUdpPayload;
                    bAllPassed &= req2.SendRecvVerify(k_TimeoutICMP);

                    if (bAllPassed)
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }

        // Expected: failure
        // Returned ICMP packets: 0
        [TestCase, Description("Make requests with invalid signatures")]
        class BadSignature : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutICMP))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    bool bAnyPassed = false;
                    System.Random rand = new System.Random();
                    int i;

                    for (i = 0; i < req2._signature.Length; i++)
                    {
                        req2._signature[i] = 0;
                    }
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    for (i = 0; i < req2._signature.Length; i++)
                    {
                        req2._signature[i] = 255;
                    }
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    rand.NextBytes(req2._signature);
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    rand.NextBytes(req2._signature);
                    req2._timestamp = 0;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    rand.NextBytes(req2._signature);
                    req2._timestamp = 1;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    if (!bAnyPassed)
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }

        // Expected: failue
        // Returned ICMP packets: 0
        [TestCase, Description("Make requests with invalid timestamps")]
        class BadTimestamp : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutICMP))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    bool bAnyPassed = false;

                    req2._timestamp = 0;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    req2._timestamp = 0xFFFFFFFFFFFFFFFF;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    System.Random rand = new System.Random();
                    req2._timestamp = (ulong)rand.Next();
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    if (!bAnyPassed)
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }

        // Expected: failue
        // Returned ICMP packets: 0
        [TestCase, Description("Make requests with invalid packet sizes")]
        class BadPacketSize : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutICMP))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    bool bAnyPassed = false;

                    req2._packetsize--;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    req2._packetsize = (uint)(k_MaxUdpPayload + 1);
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    if (!bAnyPassed)
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }

        // Expected: failue
        // Returned ICMP packets: 0
        [TestCase, Description("Make requests with invalid protocol versions")]
        class BadProtocol : XDSTestBase
        {
            protected override void Execute()
            {
                // Make reflection request first
                CReflectionRequest req1 = new CReflectionRequest(128); 
                if (req1.SendRecvVerify(k_TimeoutICMP))
                {
                    // Now we can make the ICMP request
                    CICMPRequest req2 = new CICMPRequest(req1.reply);
                    bool bAnyPassed = false;

                    req2._protocolVersion = 0;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    req2._protocolVersion = 2;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    req2._protocolVersion = 0xFFFF;
                    bAnyPassed |= req2.SendRecvVerify(k_TimeoutICMP);

                    if (!bAnyPassed)
                    {
                        this.ResultCode = TEST_RESULTS.PASSED;
                    }
                }
            }
        }



        


    }
}
