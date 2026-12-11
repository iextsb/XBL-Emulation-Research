using System;
using System.Net;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Diagnostics;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XDSTest
{
    /// <summary>
    /// Useful base functions for XDS tests
    /// </summary>
    abstract class XDSTestBase : TestBase
    {
        public static int k_MaxUdpPayload = 1472;
        public static int k_TimeoutQuick = 2000;
        public static int k_TimeoutLong = 5000;
        public static int k_TimeoutICMP = 1000;  // never expecting anything back

        protected string GenerateRandomString( int size )
        {
            string result = "";
            byte[] randData = new byte[size];
            System.Text.ASCIIEncoding asci = new System.Text.ASCIIEncoding();

            System.Random rand = new System.Random();
            
            rand.NextBytes( randData );
            result = asci.GetString( randData );
            return result;
        }
    }

    [StressInstantiate]
    public abstract class XDSStressTestBase : TestBase
    {
        public const int                        NumStoreItems       = 50;

        static public Report                    ro                  = new Report("XdsStress");
        static public Random                    rand                = new Random();
        static public KerbStoreGeneric          storeReflection     = new KerbStoreGeneric(0, NumStoreItems);
        static public KerbStoreGeneric          storeICMP           = new KerbStoreGeneric(0, NumStoreItems);
        static public object                    lockInit            = new object();
        static public bool                      bStoreInitialized   = false;

        // Cached payloads, byte[]
        static public ArrayList                 cachedPayloads      = new ArrayList(16);

//        static XDSStressTestBase()
//        {
//        }

        protected void Initialize()
        {
            lock(lockInit)
            {
                for (int i = 0; i < NumStoreItems; i++)
                {
                    CReflectionRequest refreq = new CReflectionRequest((ushort)XDS_REQUEST_TYPES.SAMEIPPORT, 128);
                    storeReflection.Add(refreq);

                    // signature and timestamp need to be filled in from the CReflectionReply packet
                    CICMPRequest icmpreq = new CICMPRequest(1, (ushort)XDS_REQUEST_TYPES.ICMP, null, 0, (uint)CICMPRequest.PacketSize);
                    storeICMP.Add(icmpreq);
                }

                bStoreInitialized = true;
            }
        }

        protected CReflectionRequest GetReflectionRequest()
        {
            if (storeReflection == null)
            {
                throw new Exception("Reflection store not properly initialized yet, this shouldn't happen");
            }
            object o = storeReflection.Get();
            if (o == null)
            {
                throw new Exception("We just retrieved a null object from storeReflection, this shouldn't happen");
            }
            return (CReflectionRequest)o;
        }        

        protected CICMPRequest GetICMPRequest()
        {
            if (storeICMP == null)
            {
                throw new Exception("ICMP store not properly initialized yet, this shouldn't happen");
            }
            object o = storeICMP.Get();
            if (o == null)
            {
                throw new Exception("We just retrieved a null object from storeICMP, this shouldn't happen");
            }
            return (CICMPRequest)o;
        }        

        protected override void Execute()
        {
            System.DateTime startTime = System.DateTime.Now;
            ResultCode = TEST_RESULTS.PASSED;

            if (!bStoreInitialized)
                Initialize();

            try
            {
                if (!XdsExecute())
                {
                    throw new UnexpectedTestResultException("Verify failed");
                }

            }
            catch (System.TimeoutException e)
            {
                ro.Warn("Timed out in {0}ms: {1}", (System.DateTime.Now-startTime).TotalMilliseconds * 1000, e.Message);
                ResultCode = TEST_RESULTS.FAILED;
            }
            catch (UnexpectedTestResultException e)
            {
                ro.Warn("Unexpected test result: {0}", e.Message);
                System.Threading.Thread.Sleep(100);
                ResultCode = TEST_RESULTS.FAILED;
            }
        }



        public bool DoReflection(int payloadSize)
        {
            bool bRetval;
            CReflectionRequest req = GetReflectionRequest();
            
            // No one else can use this object until we're done with it
            lock (req)
            {
                if (req._payload == null || req._payload.Length != payloadSize)
                {
                    byte[] payload = null;
                    for (int i = 0; i < cachedPayloads.Count; i++)
                    {
                        if (payloadSize == ((byte[])cachedPayloads[i]).Length)
                        {
                            payload = (byte[])cachedPayloads[i];
                            break;
                        }
                    }
                    if (payload == null)
                    {
                        payload = new byte[payloadSize];
                        rand.NextBytes(payload);
                        cachedPayloads.Add(payload);
                        ro.Debug("Added new item to cachedPayloads of size {0}", payloadSize);
                    }
                    req._payload = payload;
                    req._returnPacketSize = (ushort)(payloadSize + CReflectionReply.PacketSize);
                }
                bRetval = req.SendRecvVerify(5000);
            }
            return bRetval;            
        }

        public bool DoICMP()
        {
            bool bRetval;
            CICMPRequest req = GetICMPRequest();
            
            // No one else can use this object until we're done with it
            lock (req)
            {
                // If signature is null then we haven't sent the reflection request yet, so fill
                // it in. This should only need to be done once per ICMP packet.
                // Also, if the packet is too old, we need to do a reflection request to get a
                // fresh timestamp.  In testnet, XDS will ignore packets older than 5 minutes,
                // so we'll set our refresh interval less than that.
                long timediff = System.DateTime.Now.Ticks - req._localtimestamp;
                
                // Our threshold is 2 minutes plus or minus 30 seconds
                // Ticks is in 100-nanosecond intervals
                long randsecs = rand.Next(60) - 30;
                long timediffthresh = (120 + randsecs) * (1000 * 1000 * 10);
                
                if (req._signature == null || timediff >= timediffthresh)
                {
                    // Make reflection request first
                    CReflectionRequest req1 = new CReflectionRequest(128); 

                    if (req1.SendRecvVerify(4000))
                    {
                        // Now we can make the ICMP request
                        req.SetTimestamp(req1.reply.Signature, req1.reply.TimeStamp);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException("Reflection request for ICMP packet failed");
                    }
                }

                // If we're getting UDP Connection Reset events, we should wait for one,
                // which will give us definitive proof that the ICMP packet got through.
                // If we're not getting the reset events, then we can't verify we got
                // a reply, so we shouldn't wait for anything. We'll just fling packets
                // as fast as possible, I suppose.
                bRetval = req.SendRecvVerify(0);

                // If we get no reply, SendRecvVerify returns false. This does not mean it failed
                // necessarily.
                bRetval = true;
            }
            return bRetval;            
        }

        protected abstract bool XdsExecute();
    }
}
