using System;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Embodies the Quality of Service (QoS) message/response to the Live service.
    /// </summary>
    public class QOS
    {
        public SecMsgQosInit Init1 = new SecMsgQosInit();
        public SecMsgQosInit Init2 = new SecMsgQosInit();
        public SecMsgQosResp Resp1 = null;
        public SecMsgQosResp Resp2 = null;
        
        // Cahced after the send
        public XspPacket Init1Xsp = null;
        public XspPacket Init2Xsp = null;

        // Sequence for all QOS packets sent
        public static byte PktIdx = 0;

        // Delay between sending packets
        public int DelayMs = 0;

        public long TscFreq;
        public bool TscValid;
        public long TscXmit;
        public long TscRecv1 = 0;
        public long TscRecv2;
        public double Rtt1us;
        public double Rtt2us;
        public double GapRus;
        public double GapLus;
        public const double Microseconds = 1000000.0;
        public const uint CBPKT_SECMSG_TYPE_SGTOXB_QOS_RESP = 94;
        public const uint CBPKT_SECMSG_TYPE_XBTOSG_QOS_INIT = 86;
        public const uint CBEXT_SECMSG_TYPE_XBTOSG_QOS_INIT = 1024;

        // Use large QoS packets
        protected bool _useLargePackets = false;
        /// <summary>
        /// If true, large QoS packets will be sent to the SG; otherwise small ones.
        /// </summary>
        public bool UseLargePackets
        {
            get { return _useLargePackets; }
            set { _useLargePackets = value; Reset(); }
        }

        // Sucessful QoS exchange?
        protected bool bSuccess = false;
        public bool Success
        {
            get { return bSuccess; }
        }

        // Did we even get a reply?
        public bool NoReply
        {
            get { return Resp1 == null && Resp2 == null; }
        }

        
        /// <summary>
        /// Return the current timer in milliseconds
        /// </summary>
        protected double TimerMs
        {
            get
            {
                return System.DateTime.Now.TimeOfDay.TotalMilliseconds;
            }
        }

        public QOS()
        {
            Reset();
        }

        public QOS(int delayMs)
        {
            DelayMs = delayMs;
            Reset();
        }

        /// <summary>
        /// Creates a new QOS object with the specified value for UseLargePackets.
        /// </summary>
        /// <param name="useLargePackets">The value to set UseLargePackets to.</param>
        public QOS (bool useLargePackets)
        {
            _useLargePackets = useLargePackets;
            Reset();
        }

        public void Reset()
        {
            Random rand = new Random();

            Init1.Type = SecMsgHeader.SECMSG_TYPE_XBTOSG_QOS_INIT;
            Init1.cbEnt = SecMsgQosInit.SIZE;
            Init1.QosIdx = (ushort)rand.Next();
            Init1.PktIdx = PktIdx;
            Init1.Flags = 0;
            Init1.Nonce = AuthUtils.GetNewNonce();

            // Init2 is exactly same as Init1 except for Flags
            Init2.Type = Init1.Type;
            Init2.cbEnt = Init1.cbEnt;
            Init2.QosIdx = Init1.QosIdx;
            Init2.PktIdx = Init1.PktIdx;
            Init2.Flags = SecMsgHeader.QPF_PAIR_TWO;
            Init2.Nonce = (byte[])Init1.Nonce.Clone();

            if (_useLargePackets)
            {
                Init1.cbEnt += (short) CBEXT_SECMSG_TYPE_XBTOSG_QOS_INIT;
                Init2.cbEnt += (short) CBEXT_SECMSG_TYPE_XBTOSG_QOS_INIT;
            }

            Resp1 = null;
            Resp2 = null;

            TscRecv1 = 0;
        }

        public bool SendRecv(SgClient sgclient)
        {
            Send(sgclient);
            return Recv(sgclient);
        }
        public bool SendRecv(SgClient sgclient, int timeoutInMS)
        {
            Send(sgclient);
            return Recv(sgclient,timeoutInMS);
        }

        public void Send(SgClient sgclient)
        {
            byte pkIdx=PktIdx++;

            // Save sent time for client calculations
            try
            {
                TscFreq = Timing.QueryPerformanceFrequency();
                TscValid = true;

                TscXmit = Timing.QueryPerformanceCounter();
            }
            catch (NotSupportedException)
            {
                TscValid = false;
            }


            if (Init1 != null)
            {
                Init1.PktIdx = pkIdx;
                if (Init1Xsp == null)
                {
                    Init1Xsp = sgclient.XspSend(Init1);
                }
                else
                {
                    // We can re-serialize, re-encrypt, and re-send. Fast!
                    byte[] msg = (byte[])Init1;
                    sgclient.XspResend(Init1Xsp, msg);
                }
                if (DelayMs > 0)
                {
                    System.Threading.Thread.Sleep(DelayMs);
                }
            }

            if (Init2 != null)
            {
                Init2.PktIdx = pkIdx;
                if (Init2Xsp == null)
                {
                    Init2Xsp = sgclient.XspSend(Init2);
                }
                else
                {
                    // We can re-serialize, re-encrypt, and re-send. Fast!
                    byte[] msg = (byte[])Init2;
                    sgclient.XspResend(Init2Xsp, msg);
                }

            }
        }

        public bool Recv(SgClient sgclient)
        {
            return Recv(sgclient,2000);
        }
        public bool Recv(SgClient sgclient, int timeoutInMS)
        {
            bSuccess = true;
            Resp1 = null;
            Resp2 = null;
            SecMsgHeader Resp1hdr;
            SecMsgHeader Resp2hdr;

            if (!RecvLoop(timeoutInMS, sgclient, out Resp1hdr))
            {
                bSuccess = false;
            }
            if (!RecvLoop(timeoutInMS, sgclient, out Resp2hdr))
            {
                bSuccess = false;
            }
   
            Resp1 = Resp1hdr as SecMsgQosResp;
            Resp2 = Resp2hdr as SecMsgQosResp;
            if (bSuccess)
            {
                bSuccess = VerifyResponse();
            }
            return bSuccess;
        }

        protected bool RecvLoop(int timeoutInMs, SgClient sgclient, out SecMsgHeader hdrRet)
        {
            hdrRet = null;
            SecMsgHeader hdr = null;
            double startTime = TimerMs;
            double stopTime = TimerMs + timeoutInMs;
            while (TimerMs < stopTime)
            {
                int remainTime = (int)(stopTime - TimerMs);
                hdr = sgclient.SecMsgRecv(remainTime);

                // Get the current timing value that we received this packet
                long TscNow = 0;
                if (TscValid)
                {
                    TscNow = Timing.QueryPerformanceCounter();
                    TscNow = (TscNow == 0 ? 1 : TscNow);
                }

                if (hdr == null)
                {
                    return false;
                }

                if (hdr.Type == SecMsgHeader.SECMSG_TYPE_SGTOXB_CHAL)
                {
                    SecMsgSgToXbChal sgChallenge = hdr as SecMsgSgToXbChal;
                    //if (bVerbose)
                        Global.RO.Debug("[QOS] Got SECMSG_TYPE_SGTOXB_CHAL type=0x{0:X}, size={1}, nonce={2:X8} in {3} ms", hdr.Type, hdr.cbEnt, sgChallenge.ChallengeNonce, (int)(TimerMs - startTime));
                }
                else if (hdr.Type == SecMsgHeader.SECMSG_TYPE_SGTOXB_CHALRESP_ACK)
                {
                    SecMsgSgToXbChalRespAck sgAck = hdr as SecMsgSgToXbChalRespAck;
                    //if (bVerbose)
                        Global.RO.Debug("[QOS] Got SECMSG_TYPE_SGTOXB_CHALRESP_ACK type=0x{0:X}, size={1}, nonce={2:X8} in {3} ms", hdr.Type, hdr.cbEnt, sgAck.ChallengeNonce, (int)(TimerMs - startTime));
                }
                else if (hdr.Type == SecMsgHeader.SECMSG_TYPE_SGTOXB_PULSE_2)
                {
                    //if (bVerbose)
                        Global.RO.Debug("[QOS] Got SECMSG_TYPE_SGTOXB_PULSE_2 type=0x{0:X}, size={1} in {2} ms, replying...", hdr.Type, hdr.cbEnt, (int)(TimerMs - startTime));
                    // Respond with a heartbeat
                    sgclient.SendDataPulse();
                }
                else if (hdr.Type == SecMsgHeader.SECMSG_TYPE_DELETE)
                {
                    // We just got booted :(
                    //if (bVerbose)
                        Global.RO.Debug("[CR] Got SECMSG_TYPE_DELETE type=0x{0:X}, size={1} in {2} ms", hdr.Type, hdr.cbEnt, (int)(TimerMs - startTime));
                }
                else if (hdr.Type == SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP)
                {
                    // Do client calculations for computing latency and bandwidth
                    if (TscValid)
                    {
                        // check frequency, if it has changed, then this whole thing is whack
                        long newFreq = Timing.QueryPerformanceFrequency();

                        if (newFreq != TscFreq)
                        {
                            TscValid = false;
                        }
                        else
                        {
                            SecMsgQosResp resp = (SecMsgQosResp) hdr;

                            if ((resp.Flags & SecMsgQosResp.QPF_PAIR_TWO) == 0)
                            {
                                TscRecv1 = TscNow;
                                Rtt1us = Timing.CalculatePerformanceDelta(TscXmit, TscNow) * Microseconds;
                                Rtt1us -= Math.Min(Rtt1us, (double) resp.Rtt);
                            }
                            else
                            {
                                TscRecv2 = TscNow;
                                Rtt2us = Timing.CalculatePerformanceDelta(TscXmit, TscNow) * Microseconds;
                                Rtt2us -= Math.Min(Rtt2us, (double) resp.Rtt);
                                GapRus = (double) resp.Gap;
                                Rtt2us -= Math.Min(Rtt2us, GapRus);

                                if (TscRecv1 == 0)
                                {
                                    Global.RO.Warn("QoS packets received out of order, client doesn't like this.");
                                }
                                else
                                {
                                    GapLus = Timing.CalculatePerformanceDelta(TscRecv1, TscNow) * Microseconds;
                                    Rtt2us -= Math.Min(Rtt2us, GapLus);
                                }
                            }
                        }
                    }

                    hdrRet = hdr;
                    return true;
                }
                else
                {
                    Global.RO.Debug("[CR] Got SECMSG type=0x{0:X} size={1} in {2} ms", hdr.Type, hdr.cbEnt, (int)(TimerMs - startTime));
                }
            }
            // Didn't get what we were looking for...
            return false;
        }


        public bool VerifyResponse()
        {
            // It's possible the two response packets got re-ordered, so let's correct
            // that if it happend.
            if (this.Resp1 != null && 
                (this.Resp1.Flags & SecMsgHeader.QPF_PAIR_TWO) == SecMsgHeader.QPF_PAIR_TWO)
            {
                SecMsgQosResp temp = this.Resp2;                
                this.Resp2 = this.Resp1;
                this.Resp1 = temp;
            }

            if (!VerifyResponsePair(this.Init1, this.Resp1))
            {
                Global.RO.Debug("[QoS] QoS packet pair #1 failed check");
                return false;
            }
            if (!VerifyResponsePair(this.Init2, this.Resp2))
            {
                Global.RO.Debug("[QoS] QoS packet pair #2 failed check");
                return false;
            }
            return true;
        }

        protected bool VerifyResponsePair(SecMsgQosInit init, SecMsgQosResp resp)
        {
            if (init == null)
            {
                return (resp == null);
            }

            if (resp == null)
            {
                Global.RO.Debug("[QoS] Response is null");
                return false;
            }

            if (resp.Type != SecMsgHeader.SECMSG_TYPE_SGTOXB_QOS_RESP)
            {
                Global.RO.Debug("[QoS] Wrong packet type");
                return false;
            }
            for (int i = 0; i < init.Nonce.Length; i++)
            {
                if (init.Nonce[i] != resp.Nonce[i])
                {
                    Global.RO.Debug("[QoS] Nonce mismatch");
                    return false;
                }
            }
            if (init.QosIdx != resp.QosIdx)
            {
                Global.RO.Debug("[QoS] QosIdx mismatch");
                return false;
            }
            if (init.PktIdx != resp.PktIdx)
            {
                Global.RO.Debug("[QoS] PktIdx mismatch");
                return false;
            }
            // Special processing for 2nd packet of the pair
            if ((init.Flags & SecMsgHeader.QPF_PAIR_TWO) == SecMsgHeader.QPF_PAIR_TWO)
            {
                if (init.Flags != resp.Flags && (init.Flags | SecMsgHeader.QPF_DATA_NONE) != resp.Flags)
                {
                    Global.RO.Debug("[QoS] Flags mismatch for packet 2");
                    return false;
                }
                if (resp.Gap == 0)
                {
                    Global.RO.Debug("[QoS] Gap is zero in response");
                    return false;
                }
                if (resp.Rtt != 0)
                {
                    Global.RO.Debug("[QoS] Rtt is not zero in response");
                    return false;
                }
            }
            // Special processing for 1st packet of the pair
            else 
            {
                if (init.Flags != resp.Flags)
                {
                    Global.RO.Debug("[QoS] Flags mismatch for packet 1");
                    return false;
                }
                if (resp.Gap != 0)
                {
                    Global.RO.Debug("[QoS] Gap is not zero in response");
                    return false;
                }
                if (resp.Rtt == 0)
                {
                    Global.RO.Debug("[QoS] Rtt is zero in response");
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The results of a client QoS computation.
        /// </summary>
        public class Results
        {
            public double RttMinInMsecs;
            public double RttMaxInMsecs;
            public double RttMedInMsecs;
            public double UpBitsPerSec;
            public double DnBitsPerSec;
            public double SuccessRate;

            public Results ()
            {
                RttMinInMsecs = RttMaxInMsecs = RttMedInMsecs = UpBitsPerSec = DnBitsPerSec = SuccessRate = 0;
            }
        }

        /// <summary>
        /// Computes the client QoS numbers from the given individual QoS tests.
        /// </summary>
        /// <param name="probes">The QoS tests to use.</param>
        /// <returns>A Results object that contains the same values that are computed on the client.</returns>
        /// <remarks>Adapted from \xenon\private\xtl\net\base\Ipqos.cpp::IpQosCliInfoCompute</remarks>
        public static Results ComputeClientQoS (List<QOS> probes)
        {
            Results ans = new Results();
            List<double> samples = new List<double>(probes.Count * 2);
            int numFail = 0;

            for (int i = 0; i < probes.Count; ++i)
            {
                if (probes[i].TscValid && probes[i].bSuccess)
                {
                    if (probes[i].Rtt1us != 0)
                    {
                        samples.Add(probes[i].Rtt1us);
                    }
                    if (probes[i].Rtt2us != 0)
                    {
                        samples.Add(probes[i].Rtt2us);
                    }
                }
                else
                {
                    numFail++;
                }
            }

            ans.SuccessRate = (double)(probes.Count - numFail) / probes.Count;

            if (samples.Count > 0)
            {
                samples.Sort();

                // calculate median, round into milliseconds
                int tempMid = samples.Count / 2;
                ans.RttMedInMsecs = (samples.Count % 1 == 0 ? 
                    (samples[tempMid - 1] + samples[tempMid]) / 2 : 
                    samples[tempMid]);
                ans.RttMedInMsecs = (ans.RttMedInMsecs + 500) / 1000;

                // round minimum into milliseconds
                ans.RttMinInMsecs = (samples[0] + 500) / 1000;

                // round maximum into milliseconds
                ans.RttMaxInMsecs = (samples[samples.Count - 1] + 500) / 1000;

                ans.UpBitsPerSec = ComputeClientBandwidth(probes, false);
                ans.DnBitsPerSec = ComputeClientBandwidth(probes, true);
            }

            return ans;
        }

        /// <summary>
        /// Used in ComputeClientBandwidth to 'bucketize' the sampled values.
        /// </summary>
        private class QoSBucket
        {
            public double BitsPerSecond;
            public int Count;
            public double Density;

            public QoSBucket ()
            {
                BitsPerSecond = Density = 0;
                Count = 0;
            }
        }

        /// <summary>
        /// Computes the client bandwidth from the given individual QoS tests.
        /// </summary>
        /// <param name="probes">The QoS tests to use.</param>
        /// <param name="downstream">True for the downstream bandwidth; false for the upstream.</param>
        /// <returns>The bits per second bandwidth value for the requested direction.</returns>
        /// <remarks>Adapted from \xenon\private\xtl\net\base\Ipqos.cpp::IpQosBandwidth</remarks>
        protected static double ComputeClientBandwidth (List<QOS> probes, bool downstream)
        {
            List<double> samples = new List<double>(probes.Count);

            uint bitsPerPkt = (downstream ? CBPKT_SECMSG_TYPE_SGTOXB_QOS_RESP : CBPKT_SECMSG_TYPE_XBTOSG_QOS_INIT) * 8;

            // Compute the bits per second for each probe by taking the packet size and dividing by the time between
            // receiving two packets that should have been sent consecutively.
            for (int i = 0; i < probes.Count; ++i)
            {
                double gap = (downstream ? probes[i].GapLus : probes[i].GapRus);

                if (probes[i].TscValid && probes[i].bSuccess && gap > 0)
                {
                    uint bits = bitsPerPkt;

                    if (!downstream && probes[i]._useLargePackets)
                    {
                        bits += CBEXT_SECMSG_TYPE_XBTOSG_QOS_INIT * 8;
                    }

                    gap = (((double) bits) * Microseconds) / gap;

                    samples.Add(Math.Min(gap, 10.0 * 1000.0 * 1000.0));
                }
            }

            samples.Sort();

            // For small sample size, we just use the computed values
            switch (samples.Count)
            {
                case 2:
                    return (samples[0] + samples[1]) / 2;
                case 1:
                    return samples[0];
                case 0:
                    throw new ArgumentException("No valid QoS probes were found in the given list.");
                default:
                    // We have more than a trivial amount, we need to do more processing
                    break;
            }

            // Sort all of the samples into buckets of bits per second values, then average those buckets
            List<QoSBucket> buckets = new List<QoSBucket>();
            QoSBucket bucket = null;
            double bitsPerSecond = 0;

            for (int i = 0; i < samples.Count; ++i)
            {
                double samp = samples[i];

                if (samp >= bitsPerSecond)
                {
                    if (buckets.Count > 0)
                    {
                        bucket.BitsPerSecond /= bucket.Count;
                    }

                    buckets.Add(new QoSBucket());
                    bucket = buckets[buckets.Count - 1];

                    bucket.BitsPerSecond = samp;
                    bucket.Count = 1;
                    bucket.Density = 0;

                    bitsPerSecond = samp + 5000;
                }
                else
                {
                    bucket.BitsPerSecond += samp;
                    bucket.Count += 1;
                }
            }

            bucket.BitsPerSecond /= bucket.Count;

            // If all of the values were reasonably close to each other, we just use the average
            if (buckets.Count == 1)
            {
                return buckets[0].BitsPerSecond;
            }

            // Compute density values
            // Not sure exactly what the math or reasoning behind this is
            double densityMin = double.MaxValue;

            for (int i = 0; i < buckets.Count; ++i)
            {
                QoSBucket bucket1 = buckets[i];
                double bps1 = bucket1.BitsPerSecond;

                for (int j = 0; j < buckets.Count; ++j)
                {
                    QoSBucket bucket2 = buckets[j];
                    double bps2 = bucket2.BitsPerSecond;

                    // Density[i] = sigma(j=0 .. cQosCliBucket){abs(bw[i]-bw[j])}
                    bucket1.Density += (bps1 > bps2 ? bps1 - bps2 : bps2 - bps1) * bucket2.Count;
                }

                if (densityMin > bucket1.Density)
                {
                    densityMin = bucket1.Density;
                }
            }

            samples.Clear();

            for (int i = 0; i < buckets.Count; ++i)
            {
                if (buckets[i].Density - densityMin < 0.000001)
                {
                    samples.Add(buckets[i].BitsPerSecond);
                }
            }

            if (samples.Count == 0)
            {
                throw new Exception("Despite being a value taken from the bucket list, there was no bucket " + 
                    "that matched the value.  This should never happen.");
            }

            int sampMed = samples.Count / 2;
            return ((samples.Count & 1) == 1 ? samples[sampMed] : (samples[sampMed - 1] + samples[sampMed]) / 2);
        }
    }
}
