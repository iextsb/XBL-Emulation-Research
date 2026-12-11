using System;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Diagnostics;
using xonline.common.config;

namespace XDSTest
{
    /// <summary>
    /// Test XDS feature: UDP Reflection Request  
    /// 
    /// SimpleReflection    Simple reflection request
    /// MultiPayloadSize    Multiple packet sizes
    /// MinPayloadSize      Minimum payload size (no payload) reflection request
    /// MaxPayloadSize      Maximum payload size (max UDP packet size - headers) reflection request
    /// LargerPacketSize    Larger packet size
    /// TooBigPayloadSize   Too big payload sizes
    /// TooSmallPacketSize  Too small packet size
    /// TooBigPacketSize    Too big payload size
    /// RandomData          Random data
    /// BadProtocol         Bad protocol version
    /// BadRequestType      Bad request type
    ///
    /// </summary>

    [TestGroup, Owner("johnmcp"), TestFrequency("Daily"), TestCasePriority(2), EnvRequirement("XDS")]
    public class FuncReflection : TestNode
    {
        // Expected: success
        [TestCase, Description("Simple reflection request"), TestCasePriority(1)]
        class SimpleReflection : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                bool bAllPassed = true;
                
                req.SetPayload(1);
                bAllPassed &= req.SendRecvVerify(k_TimeoutLong);
                req.SetPayload(128);
                bAllPassed &= req.SendRecvVerify(k_TimeoutLong);
                req.SetPayload(1000);
                bAllPassed &= req.SendRecvVerify(k_TimeoutLong);

                if (bAllPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: success
        [TestCase, Description("Minimum payload size (no payload) reflection request"), TestCasePriority(1)]
        class MinPayloadSize : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 0); 
                if (req.SendRecvVerify(k_TimeoutQuick))
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: success
        [TestCase, Description("Maximum payload size (max UDP packet size - headers) reflection request"), TestCasePriority(1)]
        class MaxPayloadSize : XDSTestBase
        {
            protected override void Execute()
            {
                // Request and reply packets have to match sizes, so the biggest payload we can send depends on which
                // one of those is larger
                int maxPacketSize = Math.Max(CReflectionRequest.PacketSize, CReflectionReply.PacketSize);
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, k_MaxUdpPayload - maxPacketSize); 
                if (req.SendRecvVerify(k_TimeoutQuick))
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: success
        [TestCase, Description("Larger packet size"), TestCasePriority(1)]
        class LargerPacketSize : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                bool bAllPassed = true;

                req.SetPayload(128);
                req._returnPacketSize++;
                bAllPassed &= req.SendRecvVerify(k_TimeoutQuick);
                req._returnPacketSize = (ushort)k_MaxUdpPayload;
                bAllPassed &= req.SendRecvVerify(k_TimeoutQuick);

                req.SetPayload(0);
                req._returnPacketSize++;
                bAllPassed &= req.SendRecvVerify(k_TimeoutQuick);
                req._returnPacketSize = (ushort)k_MaxUdpPayload;
                bAllPassed &= req.SendRecvVerify(k_TimeoutQuick);

                if (bAllPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;

            }
        }
        
        // Expected: failure
        [TestCase, Description("Too big payload sizes")]
        class TooBigPayloadSize : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                int maxPacketSize = Math.Max(CReflectionRequest.PacketSize, CReflectionReply.PacketSize);
                bool bAnyPassed = false;
                
                req.SetPayload(k_MaxUdpPayload - maxPacketSize + 1);
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);
                req.SetPayload(k_MaxUdpPayload);
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);
                req.SetPayload(k_MaxUdpPayload+1);
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);
                //req.SetPayload(100000);
                //bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);
                //req.SetPayload(100000000);
                //bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                if (!bAnyPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        
        // Expected: failure
        [TestCase, Description("Too small packet size")]
        class TooSmallPacketSize : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                bool bAnyPassed = false;

                req._returnPacketSize--;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req.SetPayload(0);
                req._returnPacketSize--;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                if (!bAnyPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;

            }
        }

        // Expected: failure
        [TestCase, Description("Too big packet size")]
        class TooBigPacketSize : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                int maxPacketSize = Math.Max(CReflectionRequest.PacketSize, CReflectionReply.PacketSize);
                bool bAnyPassed = false;
                
                req.SetPayload(k_MaxUdpPayload - maxPacketSize);
                req._returnPacketSize++;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req.SetPayload(128);
                req._returnPacketSize = (ushort)(k_MaxUdpPayload + 1);
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                if (!bAnyPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: failure
        [TestCase, Description("Random data")]
        class RandomData : XDSTestBase
        {
            protected override void Execute()
            {
                IPEndPoint host = Global.XEnv.GetVirtualInterface(VirtualInterface.xds);
                byte[] packet;
                byte[] reply;
                System.Random rand = new System.Random();
                for (int i = 0; i < 5; i++)
                {
                    packet = new byte[rand.Next(k_MaxUdpPayload)];
                    rand.NextBytes(packet);
                    reply = SimpleUdp.SendRecv(packet, host, k_TimeoutQuick);
                    if (reply != null)
                    {
                        this.ResultCode = TEST_RESULTS.FAILED;
                        return;
                    }
                }
                this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: failure
        // It seems XDS will ignore all protocol versions except for 1
        [TestCase, Description("Bad protocol version")]
        class BadProtocol : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128); 
                bool bAnyPassed = false;

                req._protocolVersion = 0;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req._protocolVersion = 2;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                // Sanity check, make sure this still passes
                req._protocolVersion = 1;
                bAnyPassed |= !req.SendRecvVerify(k_TimeoutQuick);

                if (!bAnyPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // Expected: failure
        // It seems XDS will ignore all request types except SAMEIPPORT.
        [TestCase, Description("Bad request type")]
        class BadRequestType : XDSTestBase
        {
            protected override void Execute()
            {
                CReflectionRequest req = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128); 
                bool bAnyPassed = false;

                req._requestType = (ushort)XDS_REQUEST_TYPES.SAMEIP_DIFFERENTPORT;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req._requestType = (ushort)XDS_REQUEST_TYPES.DIFFERENTIP_SAMEPORT;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req._requestType = (ushort)XDS_REQUEST_TYPES.ICMP;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);
                
                req._requestType = (ushort)XDS_REQUEST_TYPES.LOG;
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                req._requestType = 5;  // max defined is 4
                bAnyPassed |= req.SendRecvVerify(k_TimeoutQuick);

                // Sanity check, make sure this still passes
                req._requestType = (ushort)XDS_REQUEST_TYPES.SAMEIPPORT;
                bAnyPassed |= !req.SendRecvVerify(k_TimeoutQuick);

                if (!bAnyPassed)
                    this.ResultCode = TEST_RESULTS.PASSED;
            }
        }
    
    }
}
