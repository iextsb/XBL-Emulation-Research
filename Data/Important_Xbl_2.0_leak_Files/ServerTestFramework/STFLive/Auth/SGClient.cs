using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using ServerTestFramework.Utilities;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Custom SG exception so we can catch() more explicitly
    /// </summary>
    public class SGException : Exception
    {
        public SGException(string message) : base(message) 
        { 
            if (Global.RO != null)
                Global.RO.Error(message); 
        }
        public SGException(string format, params object[] args) : base(String.Format(format, args)) 
        { 
            if (Global.RO != null)
                Global.RO.Error(format, args); 
        }
    }

    /// <summary>
    /// Custom SG exception so we can catch() more explicitly
    /// </summary>
    public class SGNoReplyException : SGException
    {
        public SGNoReplyException(string message) : base(message) {  }
        public SGNoReplyException(string format, params object[] args) : base(String.Format(format, args)) { }
    }

    /// <summary>
    /// Custom SG exception so we can catch() more explicitly
    /// </summary>
    public class SGRetryException : SGException
    {
        public SGRetryException(string message) : base(message) {  }
        public SGRetryException(string format, params object[] args) : base(String.Format(format, args)) { }
    }



    public class SgClient : AuthClientBase
    {
        // Handy constants
        public readonly static ulong k_XboxMachinePuidMask      = 0x0009000000000000;
        public readonly static ulong k_XenonMachinePuidMask     = 0xFA00000000000000;
        public readonly static ulong k_PanoramaMachinePuidMask  = 0xFB00000000000000;
        public readonly static ulong k_UserPuidMask             = 0x0009000000000000;
        public readonly static ulong k_CounterPuidMask          = 0x000000FFFFFFFFFF;

        public static uint[] k_DefaultServices =
            new uint[] { (uint)XOService.PresNotification, 
                           (uint)XOService.User_Account, 
                           (uint)XOService.Signature_Server };

        // We want to build a unique machine puid across all instances of SgClient,
        // so this is the current counter. We'll always seed it with a random
        // value.
        protected static long          CurrentSgPuidCounter    = 0;

        /// <summary>
        /// Static Constructor.
        /// </summary>
        static SgClient ()
        {
            // Mask off 2 high bytes (for puid) plus 1 extra byte (plenty of growth room)
            // don't forget to add 0x0009... or 0xFA00....
            CurrentSgPuidCounter = (long)(rand.NextUlong() & k_CounterPuidMask);
        }

        /// <summary>
        /// The next random puid derived from CurrentSgPuidCounter.
        /// </summary>
        public static ulong NextSgPuid
        {
            get
            {
                return ((ulong)(Interlocked.Increment(ref CurrentSgPuidCounter)) & k_CounterPuidMask);
            }
        }

        public      DateTime            LastPulse               = DateTime.MinValue;       // time of last pulse sent to SG
        public      bool                bGotChallenged          = false; // set after SG sign in
        public      uint                SequenceRecv            = 1;       // XspRecv sequence number
        public      uint                SequenceXmit            = 1;       // XspSend sequence number
        public      DateTime            lastSendTime;
        public      DateTime            lastRecvTime;
        protected   uint                challengeNonce          = 0;

        // Purely for stress, stored here because on SgClients are multi-thread
        // safe in my stress client. Move along, nothing to see.
        public      double              timeToSendChalResponse  = 0;

        // Factories and cached items to speed things up
        public      XspPacketFactory            XspFactory;
        protected   QOS                         LastQOS = null;
        private     SecMsgPulse                 msgPulse = null;
        private     SecMsgDataPulse             msgDataPulse = null;
        private     SecMsgDataPulse_StateChange msgDataPulseStateChange = null;
        private     SecMsgChangeUsersReq        msgChangeUsers = null;
        private     SecMsgDelete                msgDelete = null;
        private     SecMsgNatDetReq             msgNatDetect = null;
        private     SecMsgXbToXbForward         msgXbToXbForward = null;
        private     SecMsgXbToXbForward2        msgXbToXbForward2 = null;
        private     SecMsgXbToSgChalResp2       msgChalResp = null;
        private     SecMsgXbToSgChalAck         msgChalAck = null;


        // Safety checks
        protected   ushort              OriginalPort;
        protected   uint                OriginalSpi;

        // Used to be in AuthContext, but really belong here as nothing else
        // outside of SgClient needs access to them.
        public KeyExchangeRequestPacket KeyexRequest        = null;     // set before SG sign in (key exchange)
        public KeyExchangeResponsePacket KeyexResult        = null;     // set after SG sign in (key exchange)


        /// <summary>
        /// Returns the elapsed time, in seconds, of the last successful round trip.  This of course
        /// relies on using a call that both sends and receives a packet, otherwise this value will be
        /// negative or undefined.
        /// </summary>
        public double LastRTT
        {
            get 
            {
                return (lastRecvTime - lastSendTime).TotalSeconds;
            }
        }

        public double SecondsElapsedSinceLastReceive
        {
            get
            {
                return (DateTime.Now - lastRecvTime).TotalSeconds;
            }
        }

        /// <summary>
        /// SPI of this client
        /// </summary>
        public virtual uint SPI
        {
            get 
            {
                if (this.KeyexRequest == null || this.KeyexRequest.keyexInit == null)
                    return 0;
                else
                    return this.KeyexRequest.keyexInit.SpiInit & XspHeader.XSP_SPI_MASK;
            }
        }

        /// <summary>
        /// The asynchronous challenge nonce, used for correspondence with SG
        /// </summary>
        public uint ChallengeNonce
        {
            get { return challengeNonce; }
            set { challengeNonce = value; }
        }

        /// <summary>
        /// Return the SGADDR of this client, known only after we have signed-in to the SG
        /// </summary>
        public virtual SGAddress SGADDR
        {
            get 
            {
                if (this.KeyexResult == null || this.KeyexResult.keyexResp == null)
                    return null;
                else
                    return this.KeyexResult.keyexResp.SGAddressInit;
            }
        }

        // 
        // Override the following settings for your tests, as appropriate
        //

        /// <summary>
        /// Use the SG IP address returned from the KDC or override it with our own, as specified in the
        /// stf.xml file?
        /// </summary>
        public bool bUseSgIpFromKDC     = false;

        /// <summary>
        /// Should we verify the keyex reply?  If we don't, the keys won't be stored, which means we
        /// can't send any SecMsg packets... but on the other hand, it will be faster
        /// </summary>
        public bool bVerifyKeyEx        = true;

        /// <summary>
        /// Only applies to user key exchanges (machine-only logons don't count). Requires 
        /// the presence or signature service, otherwise SG will throw an event.  With this enabled,
        /// the SG will send update messages to presence on the datacenter side of things. It may
        /// do more stuff as well..
        /// </summary>
        public bool bUseConnectionServices  = false;

        /// <summary>
        /// To get the TGS ticket, should we use the real XKDC or generate a fake ticket?
        /// TODO: port all tests that need the real KDC to set this to true
        /// </summary>
        public bool bUseRealXKDC = false;

        /// <summary>
        /// If true, sends a SecMsgDataPulse after in SignInSG.  If false, does not.
        /// </summary>
        public bool SendPulseAfterSignIn = true;

        /// <summary>
        /// Sets the real KDC client's behavior, only useful if bUseRealXKDC is true.
        /// </summary>
        public bool KDCEmulateClientBehavior = true;

        /// <summary>
        /// SG constructor.
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="ip">IP address of the SG server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public SgClient(AuthContext ctx, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            Initialize(ctx);
        }

        public SgClient(AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }


        /// <summary>
        /// Common constructor code to intialize various members and member of AuthContext
        /// </summary>
        protected override void Initialize(AuthContext ctx)
        {
            // This may be overridden prior to this, or after this.. but at least set
            // some reasonable default.
//            if (base.ipServer == null)
//            {
//                base.ipServer = Global.XEnv.GetVirtualInterface(VirtualInterface.sgsvc);
//            }

            lastSendTime = DateTime.Now;
            lastRecvTime = DateTime.Now;
            SequenceRecv = 1;
            SequenceXmit = 1;
            XspFactory = new XspPacketFactory();

            KeyexRequest = null;
            KeyexResult = null;
        }

        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public static void SetDefaults(AuthContext ctx)
        {
            if (ctx.Site == null)
            {
                ctx.Site = SiteInfoManager.GetDefaultSgSite();
            }
        }


        // FakeSignInXkdc
        // SignInSG
        // SignOutSG
        // SetRequest
        // SimpleVerify
        #region SignIn, SignOut, Verify

        /// <summary>
        /// Prepares the context for building a fake ticket by setting a site and
        /// default authdata.  Useful for making custom modifications to the default authdata.
        /// </summary>
        public static void SetupForFakeSignInXkdc (AuthContext authContext)
        {
            if (authContext == null)
            {
                throw new ArgumentNullException("authContext");
            }

            if (authContext.Site == null)
            {
                // Occasionally during stress authContext.Site is null.. not sure why,
                // so let's just set the default.  
                authContext.Site = SiteInfoManager.GetDefaultSgSite();
                //throw new NullReferenceException("authContext.Site is null in FakeSignInXkdc");
            }

            if (authContext.Authdata == null)
            {
                authContext.Authdata = Authdata_Base.NewDefaultFromSite(authContext.Site);
                SetDefaultAuthdata(authContext, authContext.Authdata);
            }
        }

        /// <summary>
        /// Helper for calling the static method using the instance context.
        /// </summary>
        public void SetupForFakeSignInXkdc ()
        {
            SetupForFakeSignInXkdc(authContext);
        }

        /// <summary>
        /// If we aren't "signed in" to the XKDC, then we need to generate
        /// fake authdata and populate it with reasonable defaults.  You are
        /// free to do this before calling SignIn, as long as the ServiceContext
        /// is set, we will be "signed in" to the XKDC.
        /// </summary>
        public static void FakeSignInXkdc (AuthContext authContext)
        {
            SetupForFakeSignInXkdc(authContext);
            BuildFakeTicket(authContext, authContext.Authdata, authContext.Site.serverName, 
                authContext.Site.siteName, authContext.Site.siteKey);
        }

        /// <summary>
        /// Creates a fake XKDC ticket.
        /// </summary>
        public void FakeSignInXkdc ()
        {
            FakeSignInXkdc(authContext);
        }
        
        /// <summary>
        /// Sign out of the SG.
        /// </summary>
        public void SignOutSG()
        {
            if (isSignedIn)
            {
                SendDelete(SecMsgDelete.SHUTDOWN);   
            }
            KeyexResult = null;
            isSignedIn = false;
            ClearCache();
        }

        public void ClearCache()
        {
            this.msgPulse = null;
            this.msgDataPulse = null;
            this.msgDataPulseStateChange = null;
            this.msgChangeUsers = null;
            this.msgDelete = null;
            this.msgXbToXbForward = null;
            this.msgNatDetect = null;
            this.msgChalResp = null;
            this.msgChalAck = null;
            this.LastQOS = null;
            this.XspFactory.Reset();
            lastSendTime = DateTime.Now;
            lastRecvTime = DateTime.Now;
        }

        public void SetRequest(KeyExchangeRequestPacket request)
        {
            // Don't want to set defaults after doing this
            KeyexRequest = request;
            isManualSetup = true;
        }

         /// <summary>
        /// Do the key exchange with the SG and store the keys. Sign in with KDC if necessary.
        /// </summary>
        public void SignInSG() 
        { 
            isSignedIn = false;

            // Set defaults if necessary
            if (!isManualSetup)
            {
                SetDefaults(authContext);
            }

            // Sign in to the XKDC automagically
            if (!authContext.IsSignedInXkdc)
            {
                if (bUseRealXKDC)
                {
                    XkdcClient xkdc = new XkdcClient(authContext);
                    xkdc.EmulateClientRetryAndTimingBehavior = KDCEmulateClientBehavior;
                    xkdc.SignInXkdc();
                }
                else
                {
                    this.FakeSignInXkdc();
                }
            }

            // Construct the request packet
            if (KeyexRequest == null)
            {
                KeyexRequest = new KeyExchangeRequestPacket();
            }
            else
            {
                KeyexRequest.Reset();
            }

            // Set Connection Services if necessary
            if (bUseConnectionServices)  // && authContext.NumUsers > 0)
            {
                // If we're logging in with at least 1 user (versus a machine-only login), then we should
                // request connection services (CS).  This is required for the data pulses (such as
                // presence uses).
                KeyexRequest.keyexInit.wFlags = KeyExchangeInit.XSIF_CONNECTION_SERVICE;
            }

            // Use SG IP from XKDC?    
            if (bUseRealXKDC && bUseSgIpFromKDC)
            {
                this.ipServer = authContext.GetSGSiteIP();
            }
                // Overridden ip address from the site info?
            else if (authContext.Site.siteIp != null)
            {
                this.ipServer = authContext.Site.siteIp;
            }
            else if (base.ipServer == null)
            {
                base.ipServer = Global.XEnv.GetVirtualInterface(VirtualInterface.sgsvc);
            }

            // Build AP            
            // This must be done for every key exchange packet that is sent, or else the SG logs 
            // event #50052, EVENT_SG_REPLAYED_KERBEROS_AUTHENTICATOR.
            byte[] apData = BuildAP();

            // Assign result to the KeyexRequest packet
            KeyexRequest.keyexAPReq.Data = apData;

            // Send and receive
            lastSendTime = DateTime.Now;
            packet = (byte[])KeyexRequest;
            packetLength = packet.Length;

            // Split the send and receive so we can better control the receive.
            Send();

            // Recv it.  We might be sharing the socket, so keep retrying up to 
            // the timeout period.
            DateTime starttime = DateTime.Now;
            bool gotReply = false;
            int packetCount = 0;
            while ((DateTime.Now - starttime).TotalMilliseconds < TimeoutInMs && !gotReply)
            {
                Recv(TimeoutInMs);
                packetCount++;
                if (packetRecv == null)
                {
                    // TODO: warning, make sure this TGT gets cleaned up
                    throw new ServerTestFramework.Utilities.TimeoutException(String.Format("{0} -> {1}/{2} timed out in {3}ms", authContext.Udp.LocalIP.ToString(), authContext.Site.serverName, ipServer.ToString(), TimeoutInMs));
                }
                else if (packetRecvLength > 6)
                {
                    // Bytes 0-3 are the SPI
                    uint spi = (uint)(packetRecv[0] + (packetRecv[1] << 8) + (packetRecv[2] << 16) + (packetRecv[3] << 24));
                    short type = (short)(packetRecv[4] + (packetRecv[5] << 8));
                    if (spi == KeyexRequest.SPI && type == KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP)
                    {
                        gotReply = true;
                    }
                    else
                    {
                        //Global.RO.Debug("Sg.SignIn: Got [{0}] unknown packet of length {1}", packetCount, packetRecvLength);
                    }
                }
            }

            if (!gotReply)
            {
                throw new ServerTestFramework.Utilities.TimeoutException(String.Format("SG timed out after receiving {0} non-keyex-response packets", packetCount));
            }

            lastRecvTime = DateTime.Now;

            // Store IP and port used to initiate the connection
            //LocalPort = authContext.Udp.LocalIP.Port;

            // Process it
            if (KeyexResult == null)
            {
                KeyexResult = new KeyExchangeResponsePacket(KeyexRequest.SPI);
            }
            KeyexResult.ReadBytes(packetRecv, packetRecvLength);

            // TODO: process AP reply
#if false
            try
            {
                APRep = this.ProcessAPRequest(KeyexResult.keyexAPRep.Data, APReq);
            }
            catch (COMException)
            {
                // Swallow this, we seem to be having trouble with ProcessAPRequest, perhaps
                // I don't fully understand the packet structure.
                //Global.RO.Warn("KeyExchange: Got COM Exception: " + e.ToString());
            }
#endif

            // Have to reset the receive sequence number, otherwise we'll decrypt with the wrong IV and get
            // garbage packets.
            SequenceRecv = 1;
            SequenceXmit = 1;

            // Valid reply?
            if (bVerifyKeyEx)
            {
                SimpleVerify();

                // Decrypt the encrypted keyex response blob
                KeyexResult.keyexResp.Decrypt(authContext.SecKeys);

                // Save original port and spi for safety checks
                // no point in doing this if we haven't decrypted, so I moved it into this block
                OriginalPort = NetConstants.HTONS((ushort)KeyexResult.keyexResp.PortInit);  // flip bytes
                OriginalSpi = (uint)KeyexResult.keyexResp.SpiResp;

                // Note: it's important to verify the first block of data, to make sure 
                // the nonce (IV) is correct. After the first block, the cipher text is 
                // used as the IV, so all additional blocks should be ok. Yeesh.  We can 
                // do this for AES, but not really DES.

                SGAddress sgaddr = KeyexResult.keyexResp.SGAddressInit;
                uint expectedSpiSg = 0;
                ulong expectedXboxID = 0;
                if (bUseConnectionServices)
                {
                    // Only get an SGADDR when using CS, otherwise it is zeroed out.
                    expectedSpiSg = KeyexResult.keyexResp.SpiResp;
                    expectedXboxID = GetMachinePuid();
                }
               
                // why oh why isn't SpiSg a uint???
                if (((uint)sgaddr.SpiSg) != expectedSpiSg)
                {
                    throw new SGException(String.Format("SpiSg in SGADDR in (decrypted) keyex response does not match -- got 0x{0:X8}, expected 0x{1:X8}",
                                                        sgaddr.SpiSg, expectedSpiSg));
                }
                if (sgaddr.XboxID != expectedXboxID)
                {
                    throw new SGException(String.Format("XboxID in SGADDR in (decrypted) keyex response does not match -- got 0x{0:X16}, expected 0x{1:X16}",
                                                        sgaddr.XboxID, expectedXboxID));
                }
                if (KeyexResult.keyexResp.PadZero != 0)
                {
                    throw new SGException("PadZero in (decrypted) keyex response is not zero -- did you decrypt correctly?");
                }

                // check IP and port as seen by the SG, it should be the same as the local unless we are behind a router
                // the IP is compared against all local IPs, because the socket only returns 0.0.0.0
                // any local IP match is a good match
                IPEndPoint local_ep = Context.Udp.LocalIP;

                IPAddress seen_ip = new IPAddress(BitConverter.GetBytes(KeyexResult.keyexResp.IPInit.S_addr));
                bool ip_found = false;

                NetworkInterface[] netIntList = NetworkInterface.GetAllNetworkInterfaces();
                foreach (NetworkInterface curNetInt in netIntList)
                {
                    //Global.RO.Debug("'{1}' {0}", curNetInt.Id, curNetInt.Name);
                    //Global.RO.Debug(" Descr: {0}", curNetInt.Description);
                    IPInterfaceProperties ipInt = curNetInt.GetIPProperties();
                    UnicastIPAddressInformationCollection unicastAddrList = ipInt.UnicastAddresses;
                    foreach (UnicastIPAddressInformation curAddr in unicastAddrList)
                    {
                        //Global.RO.Debug(" Addr: {0}", curAddr.Address);
                        if (curAddr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                            seen_ip.Equals(curAddr.Address))
                        {
                            ip_found = true;
                            break;
                        }
                    }
                }

                if (!ip_found)
                {
                    throw new SGException("IP address in keyex response (as seen by the SG) does not match any local address: {0}",
                        KeyexResult.keyexResp.IPInit);
                }

                if (OriginalPort != local_ep.Port)
                {
                    throw new SGException("Port in keyex response (as seen by the SG) does not match local: {0} != {1}",
                        OriginalPort, local_ep.Port);
                }

                // If there is a keyex challenge here, decrypt it
                if (KeyexResult.keyexChal != null)
                    KeyexResult.keyexChal.Decrypt(authContext.SecKeys);
            }

            // Send heartbeat back to acknowledge
            if (SendPulseAfterSignIn)
            {
                this.SendDataPulse();
            }

            isSignedIn = true;
        }


        /// <summary>
        /// Quickly verify that the key exchange succeeded
        /// </summary>
        /// <param name="result"></param>
        public void SimpleVerify()
        {
            // Verify authContext.KeyexResult for null
            if (KeyexResult == null)
            {
                throw new SGNoReplyException("KeyexResult is null, expected a value");
            }

            // Verify packet return type
            if (KeyexResult.keyexResp.Type != KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP)
            {
                throw new SGException("Incorrect packet type in key exchange response, type={0}", KeyexResult.keyexResp.Type);
            }

            // Verify SPI
            if (KeyexRequest.keyexInit.SpiInit != KeyexResult.keyexResp.SpiInit)
            {
                throw new SGException("SPI mismatch in KeyExchange response, RequestSPI=0x{0:X}, ResponseSPI=0x{1:X}", KeyexRequest.keyexInit.SpiInit, KeyexResult.keyexResp.SpiInit);
            }

            // Verify nonce
            byte[] nonce1 = KeyexRequest.keyexInit.NonceInit;
            byte[] nonce2 = KeyexResult.keyexResp.NonceInit;
            for (int i = 0; i < nonce1.Length; i++)
            {
                if (nonce1[i] != nonce2[i])
                {
                    throw new SGException("Nonce mismatch in KeyExchange response, RequestNonce={0}, ResponseNonce={1}",
                        Hexer.tohex(nonce1),
                        Hexer.tohex(nonce2));
                }
            }

            // Verify if we got challenged
            if (KeyexResult.keyexChal != null && 
                KeyexResult.keyexChal.Type == KeyExchangeHeader.KEYEX_TYPE_SGTOXB_CHAL &&
                KeyexResult.keyexChal.cbEnt > KeyExchangeSgToXbChallenge.SIZE)
            {
                Global.RO.Debug("We got challenged by the SG, code chal size = {0}", (KeyexResult.keyexChal.ChalCode != null ? KeyexResult.keyexChal.ChalCode.Length : 0));
                this.bGotChallenged = true;
            }

            // Key exchange looks good, store the keys
            authContext.SecKeys = new SecReg(true, KeyexResult, authContext.GetSessionKey());

        }

        
        #endregion

        // BuildAP
        // SetDefaultAuthdata (Xenon)
        // SetDefaultAuthdata (Xbox2)
        // BuildFakeTicket
        #region Packet build functions

        /// <summary>
        /// Build the Kerberos AP portion of the key exchange request packet
        /// </summary>
        /// <returns></returns>
        protected byte[] BuildAP()
        {
            return KeyexRequest.BuildAP(authContext);
        }

        public void SetDefaultAuthdata(Authdata_Base ad)
        {
            SetDefaultAuthdata(authContext, ad);
        }

        public static void SetDefaultAuthdata (AuthContext authContext, Authdata_Base ad)
        {
            if (ad.IsXenon2)
                SetDefaultAuthdata(authContext, ad as Authdata_Xenon2);
            else if (ad.IsXbox2)
                SetDefaultAuthdata(authContext, ad as Authdata_Xbox2);
            else if (ad.IsXenon)
                SetDefaultAuthdata(authContext, ad as Authdata_Xenon);
            else
                throw new Exception("Unknown authdata type");
        }

        public static void SetDefaultAuthdata(AuthContext authContext, Authdata_Xenon ad)
        {
            int i;

            // Version and size
            ad.wAuthDataVersion = 3;
            ad.wAuthDataSize = Authdata_Xenon.SIZE;
            ad.wMajorVersion = 0xF;
            ad.wMinorVersion = 0xF;
            ad.wBuildNumber = 0x0000;
            ad.wQFENumber = 0x00;

            // Client type
            switch (authContext.ClientType)
            {
                case AuthContext.ClientTypes.Xbox:
                    ad.dwAuthDataFlags = 0;
                    break;
                case AuthContext.ClientTypes.Xenon:
                    ad.dwAuthDataFlags = Authdata_Xenon.FLAGS_ISXENON;
                    break;
                case AuthContext.ClientTypes.XenonBackCompat:
                    ad.dwAuthDataFlags = Authdata_Xenon.FLAGS_ISXENONBACKCOMPAT;
                    break;
                case AuthContext.ClientTypes.Panorama:
                    ad.dwAuthDataFlags = 0;
                    break;
            }

            // Make a super fake session key
            byte[] defKey = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
            Array.Copy(defKey, ad.abKey, ad.abKey.Length);

            // Title info
            if (authContext.TitleInfo != null)
            {
                ad.dwTitleID = authContext.TitleInfo.TitleId;
                ad.dwTitleVersion = authContext.TitleInfo.TitleVersion;
                ad.dwTitleRegion = authContext.TitleInfo.TitleGameRegion;
                ad.wMajorVersion = authContext.TitleInfo.MajorVersion;
                ad.wMinorVersion = authContext.TitleInfo.MinorVersion;
                ad.wBuildNumber = authContext.TitleInfo.BuildNumber;
                ad.wQFENumber = authContext.TitleInfo.QFENumber;
            }
            else
            {
                ad.dwTitleID = 0xC0FE0800;
                ad.dwTitleVersion = 1;
                ad.dwTitleRegion = 1;
            }

            GetNewMachine(authContext, ad);

            // User puids and flags, make up something unique-ish
            ad.users = new XUserID[4];
            for (i = 0; i < 4; i++)
            {
                ad.users[i] = new XUserID();
                if (authContext.NumUsers > 0 && authContext.Users[i] != null)
                {
                    // If authcontext doesn't specify a user puid, make up a unique one
                    if (authContext.Users[i].xuid.qwUserID == 0)
                    {
                        ulong puid = NextSgPuid | k_UserPuidMask;
                        ad.users[i].qwUserID = puid;
                        // Reverse set the user puid in the authcontext
                        authContext.Users[i].xuid.qwUserID = ad.users[i].qwUserID;
                    }
                    else
                    {
                        // Otherwise let's just use the provided user puid
                        ad.users[i].qwUserID = authContext.Users[i].xuid.qwUserID;
                    }

                    // If authcontext doesn't specify a userflags, use default
                    if (authContext.Users[i].xuid.dwUserFlags == 0)
                    {
                        // typical user flags: 	0x0260676c
                        ad.users[i].dwUserFlags = 0x0260676c;
                        // Reverse set the user flags in the authcontext
                        authContext.Users[i].xuid.dwUserFlags = ad.users[i].dwUserFlags;
                    }
                    else
                    {
                        // Otherwise let's just use the provided user flags
                        ad.users[i].dwUserFlags = authContext.Users[i].xuid.dwUserFlags;
                    }
                }

            }

            // Typical services dwPrivileges[0]: 
            // mach logon: 00000000 00100100 00011010 10111100 (0x00241ABC)
            // user logon: 00000000 00101101 00111011 11111110 (0x002D3BFE)
            // Typical privileges dwPrivileges[7]:
            // user logon: 11111111 11111100 00000000 00000000 (0xfffc0000)
            //
            // Also grant access to service 28 (Test FD Service)
            if (authContext.NumUsers > 0)
            {
                ad.dwPrivileges[0] = 0x102d3bfe;
                ad.dwPrivileges[1] = 0x00000001;
                ad.dwPrivileges[7] = 0xfffc0000;
                ad.wNumPrivileges = 32;  // count 'em, if you don't believe me
            }
            else
            {
                ad.dwPrivileges[0] = 0x10241abc;
                ad.dwPrivileges[1] = 0x00000001;
                ad.dwPrivileges[7] = 0x00000000;
                ad.wNumPrivileges = 12;  // count 'em, if you don't believe me
            }

            if (authContext.IsLspContext)
            {
                // Plus change the default title id if one is not specified
                if (authContext.TitleInfo == null)
                {
                    ad.TitleId = 0xFFFF0072;
                }

                // Plus give the default LSP service id
                // By default, grant access to the SG test throughput service
                for (i = 0; i < ad.dwServiceID.Length; i++)
                {
                    if (ad.dwServiceID[i] == 0)
                    {
                        ad.dwServiceID[i] = 0xFFFF0072;
                        ad.wNumDwordServices++;
                        break;
                    }
                }
            }
        }

        public static void SetDefaultAuthdata(AuthContext authContext, Authdata_Xenon2 ad)
        {
            int i;

            // Version and size
            ad.wAuthDataVersion = 4;
            ad.wAuthDataSize = Authdata_Xenon2.SIZE;
            ad.wMajorVersion = 0xF;
            ad.wMinorVersion = 0xF;
            ad.wBuildNumber = 0x0000;
            ad.wQFENumber = 0x00;

            // Client type
            switch (authContext.ClientType)
            {
                case AuthContext.ClientTypes.Xbox:
                    ad.dwAuthDataFlags = 0;
                    break;
                case AuthContext.ClientTypes.Xenon:
                    ad.dwAuthDataFlags = Authdata_Xenon2.FLAGS_ISXENON;
                    break;
                case AuthContext.ClientTypes.XenonBackCompat:
                    ad.dwAuthDataFlags = Authdata_Xenon2.FLAGS_ISXENONBACKCOMPAT;
                    break;
                case AuthContext.ClientTypes.Panorama:
                    ad.dwAuthDataFlags = 0;
                    break;
            }

            // Make a super fake session key
            byte[] defKey = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
            Array.Copy(defKey, ad.abKey, ad.abKey.Length);

            // Title info
            if (authContext.TitleInfo != null)
            {
                ad.dwTitleID = authContext.TitleInfo.TitleId;
                ad.dwTitleVersion = authContext.TitleInfo.TitleVersion;
                ad.dwTitleRegion = authContext.TitleInfo.TitleGameRegion;
                ad.wMajorVersion = authContext.TitleInfo.MajorVersion;
                ad.wMinorVersion = authContext.TitleInfo.MinorVersion;
                ad.wBuildNumber = authContext.TitleInfo.BuildNumber;
                ad.wQFENumber = authContext.TitleInfo.QFENumber;
            }
            else
            {
                ad.dwTitleID = 0xC0FE0800;
                ad.dwTitleVersion = 1;
                ad.dwTitleRegion = 1;
            }

            GetNewMachine(authContext, ad);

            // User puids and flags, make up something unique-ish
            ad.users = new XUserID[4];
            for (i = 0; i < 4; i++)
            {
                ad.users[i] = new XUserID();
                if (authContext.NumUsers > 0 && authContext.Users[i] != null)
                {
                    // If authcontext doesn't specify a user puid, make up a unique one
                    if (authContext.Users[i].xuid.qwUserID == 0)
                    {
                        ulong puid = NextSgPuid | k_UserPuidMask;
                        ad.users[i].qwUserID = puid;
                        // Reverse set the user puid in the authcontext
                        authContext.Users[i].xuid.qwUserID = ad.users[i].qwUserID;
                    }
                    else
                    {
                        // Otherwise let's just use the provided user puid
                        ad.users[i].qwUserID = authContext.Users[i].xuid.qwUserID;
                    }

                    // If authcontext doesn't specify a userflags, use default
                    if (authContext.Users[i].xuid.dwUserFlags == 0)
                    {
                        // typical user flags: 	0x0260676c
                        ad.users[i].dwUserFlags = 0x0260676c;
                        // Reverse set the user flags in the authcontext
                        authContext.Users[i].xuid.dwUserFlags = ad.users[i].dwUserFlags;
                    }
                    else
                    {
                        // Otherwise let's just use the provided user flags
                        ad.users[i].dwUserFlags = authContext.Users[i].xuid.dwUserFlags;
                    }
                }

            }

            // Typical services dwPrivileges[0]: 
            // mach logon: 00000000 00100100 00011010 10111100 (0x00241ABC)
            // user logon: 00000000 00101101 00111011 11111110 (0x002D3BFE)
            // Typical privileges dwPrivileges[7]:
            // user logon: 11111111 11111100 00000000 00000000 (0xfffc0000)
            //
            // Also grant access to service 28 (Test FD Service)
            if (authContext.NumUsers > 0)
            {
                ad.SetPrivileges(new uint[] { 0x102d3bfe, 0x00000001, 0x0, 0x0, 0x0, 0x0, 0x0, 0xfffc0000 });
            }
            else
            {
                ad.SetPrivileges(new uint[] { 0x10241abc, 0x00000001, 0x0, 0x0, 0x0, 0x0, 0x0, 0x00000000 });
            }

            // add a flowtoken value
            ad.flowToken = xonline.common.service.Floken.NewFloken().FlowToken;

            if (authContext.IsLspContext)
            {
                // Plus change the default title id if one is not specified
                if (authContext.TitleInfo == null)
                {
                    ad.TitleId = 0xFFFF0072;
                }

                // Plus give the default LSP service id
                // By default, grant access to the SG test throughput service
                ad.AddExtendedService(0xFFFF0072);
            }
        }

        /// <summary>
        /// Puts a new machine puid in the authdata.
        /// </summary>
        public static void GetNewMachine(AuthContext authContext, Authdata_Base ad)
        {
            // Machine puid, make up something unique-ish
            ulong box_puid = NextSgPuid;
            if (authContext.IsXenonConsole)
            {
                ad.XboxID = box_puid | k_XenonMachinePuidMask;
            }
            else if (authContext.IsPanorama)
            {
                ad.XboxID = box_puid | k_PanoramaMachinePuidMask;
            }
            else
            {
                ad.XboxID = box_puid | k_XboxMachinePuidMask;
            }
        }

        /// <summary>
        /// Puts a new machine puid in the authdata.
        /// </summary>
        public void GetNewMachine()
        {
            GetNewMachine(authContext, authContext.Authdata);
        }

        /// <summary>
        /// Construct reasonable authdata info for use when building fake TGS tickets.
        /// This is for the legacy Authdata version 2 format.
        /// </summary>
        public static void SetDefaultAuthdata (AuthContext authContext, Authdata_Xbox2 ad)
        {
            // Version and size
            ad.wAuthDataVersion = 2;
            ad.wAuthDataSize = Authdata_Xbox2.SIZE;

            // Make a super fake session key
            byte[] defKey = new byte[] { 1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16 };
            Array.Copy(defKey, ad.abKey, ad.abKey.Length);

            // Title info
            if (authContext.TitleInfo != null)
            {
                ad.dwTitleID = authContext.TitleInfo.TitleId;
                ad.dwTitleVersion = authContext.TitleInfo.TitleVersion;
                ad.dwTitleRegion = authContext.TitleInfo.TitleGameRegion;
                ad.wMajorVersion = authContext.TitleInfo.MajorVersion;
                ad.wMinorVersion = authContext.TitleInfo.MinorVersion;
                ad.wBuildNumber = authContext.TitleInfo.BuildNumber;
                ad.wQFENumber = authContext.TitleInfo.QFENumber;
            }
            else
            {
                ad.dwTitleID = 0xFFC0FE00;
                ad.dwTitleVersion = 1;
                ad.dwTitleRegion = 1;
                ad.wMajorVersion = 0xF;
                ad.wMinorVersion = 0xF;
                ad.wBuildNumber = 0xFFFF;
                ad.wQFENumber = 0x0;
            }

            // Machine puid, make up something unique-ish
            ulong box_puid = NextSgPuid;
            if (authContext.IsXenonConsole)
                ad.qwXboxID = box_puid | k_XenonMachinePuidMask;
            else if (authContext.IsPanorama)
                ad.qwXboxID = box_puid | k_PanoramaMachinePuidMask;
            else
                ad.qwXboxID = box_puid | k_XboxMachinePuidMask;

            // User puids and flags, make up something unique-ish
            ad.users = new XUserID[4];
            for (int i = 0; i < 4; i++)
            {
                ad.users[i] = new XUserID();
                if (authContext.NumUsers > 0 && authContext.Users[i] != null)
                {
                    if (authContext.Users[i].xuid.qwUserID != 0)
                    {
                        ulong puid = NextSgPuid | k_UserPuidMask;
                        ad.users[i].qwUserID = puid;
                        authContext.Users[i].xuid.qwUserID = puid;
                    }
                    else
                    {
                        ad.users[i].qwUserID = authContext.Users[i].xuid.qwUserID;
                    }
                }

            }

            // services
            // Give them presence and stats by default
            ad.dwNumServices = 4;
            ad.dwServiceID[0] = (uint)XOService.PresNotification;
            ad.dwServiceID[1] = (uint)XOService.Stats;
            ad.dwServiceID[2] = (uint)SGFakeService.TEST_SERVICE_ID;
            // Also grant access to service 28 (Test FD Service)
            ad.dwServiceID[3] = (uint)28;

            if (authContext.IsLspContext)
            {
                // Plus change the default title id if one is not specified
                if (authContext.TitleInfo == null)
                {
                    ad.TitleId = 0xFFFF0072;
                }

                // Plus give the default LSP service id
                // By default, grant access to the SG test throughput service
                ad.dwNumServices = 2;
                ad.dwServiceID[0] = (uint)SGFakeService.TEST_SERVICE_ID;
                ad.dwServiceID[1] = (uint)0xFFFF0072;  // Testnet LSP service
                ad.dwServiceID[2] = 0;
            }
        }

        #region BuildFakeTicket

        public void BuildFakeTicket(Authdata_Base authdata)
        {
            if (authContext.Site == null)
                BuildFakeTicket(authContext,
                                authdata, 
                                "sg", 
                                "site1", 
                                authContext.k_XboxKerberosRealm, 
                                authContext.k_PassportKerberosRealm, 
                                authContext.k_TicketClientName1, 
                                authContext.k_TicketClientName2, 
                                ServiceKeys.GetServiceKey(ServiceKeys.Key_SG, "sg", "site1"));
            else
                BuildFakeTicket(authContext,
                                authdata, 
                                authContext.Site.serverName, 
                                authContext.Site.siteName, 
                                authContext.k_XboxKerberosRealm, 
                                authContext.k_PassportKerberosRealm, 
                                authContext.k_TicketClientName1, 
                                authContext.k_TicketClientName2, 
                                authContext.Site.siteKey);
        }


        public void BuildFakeTicket(Authdata_Base authdata, string serverName, string siteName, byte[] siteKey)
        {
            BuildFakeTicket(authContext,
                            authdata, 
                            serverName, 
                            siteName, 
                            authContext.k_XboxKerberosRealm, 
                            authContext.k_PassportKerberosRealm, 
                            authContext.k_TicketClientName1, 
                            authContext.k_TicketClientName2, 
                            siteKey);
        }

        public void BuildFakeTicket (
            Authdata_Base authdata,
            string serverName,
            string siteName,
            string ticketRealm,
            string clientRealm,
            string clientName1,
            string clientName2,
            byte[] siteKey)
        {
            BuildFakeTicket(authContext, authdata, serverName, siteName, ticketRealm, clientRealm, clientName1,
                clientName2, siteKey);
        }

        public static void BuildFakeTicket (AuthContext authContext, Authdata_Base authdata, string serverName, 
            string siteName, byte[] siteKey)
        {
            BuildFakeTicket(authContext, authdata, serverName, siteName,
                            authContext.k_XboxKerberosRealm,
                            authContext.k_PassportKerberosRealm,
                            authContext.k_TicketClientName1,
                            authContext.k_TicketClientName2,
                            siteKey);
        }
        
        public static void BuildFakeTicket(
            AuthContext authContext,
            Authdata_Base authdata, 
            string serverName, 
            string siteName, 
            string ticketRealm, 
            string clientRealm, 
            string clientName1, 
            string clientName2, 
            byte[] siteKey)
        {
            try
            {
                byte[] authdatabytes = (byte[])authdata;
                if (authContext.IsXenonTitle || authContext.IsPanorama)
                {
                    // XENON
                    if (authContext.ServiceCtxXe == null)
                    {
                        authContext.ServiceCtxXe = new ServiceContextXe();
                    }
                    else if (authContext.ServiceCtxXe.Ticket == null)
                    {
                        authContext.ServiceCtxXe.Ticket = new byte[ServiceContextXe.XONLINE_MAX_TICKET_LENGTH];
                    }

                    // Reset length
                    authContext.ServiceCtxXe.dwTicketLength = (uint)authContext.ServiceCtxXe.Ticket.Length;

                    // Ensure session key in authdata matches the session key used to encrypt the AP
                    authContext.ServiceCtxXe.SessionKey = authdata.Key;

                    AuthClientBase.DLL_BuildTicketTgs(
                        authdatabytes,
                        serverName,
                        siteName,
                        ticketRealm,
                        clientRealm,
                        clientName1,
                        clientName2,
                        authContext.ServiceCtxXe.SessionKey,
                        siteKey,
                        authContext.TicketLifetimeInMS * 10000, // This api needs time in 100 nanosecond intervals
                        authContext.ServiceCtxXe.Ticket,
                        out authContext.ServiceCtxXe.dwTicketLength);

                    // BuildApRequest requires the following fields in the ServiceContext
                    //   SessionKey
                    //   Ticket
                    //   dwTicketLength
                    //   ClientName
                    //   ClientRealm
                    // We just set Ticket and dwTicketLength.  I think ClientName and ClientRealm 
                    // get ignored.  SessionKey is used to encrypted the authenticator in the AP 
                    // request; it is also encrypted inside the TGS ticket. Thus they had better
                    // match.  

                    // Typical ClientName: "2\0XE.179811164334@xbox.com\0PASSPORT.NET"
                    // Typical ClientRealm: "PASSPORT.NET"
                }
                else
                {
                    // XBOX
                    if (authContext.ServiceCtxXbox == null)
                    {
                        authContext.ServiceCtxXbox = new ServiceContextXbox();
                    }
                    else if (authContext.ServiceCtxXbox.Ticket == null)
                    {
                        authContext.ServiceCtxXbox.Ticket = new byte[ServiceContextXbox.XONLINE_MAX_TICKET_LENGTH];
                    }
                    // Reset length
                    authContext.ServiceCtxXbox.dwTicketLength = (uint)authContext.ServiceCtxXbox.Ticket.Length;

                    // Ensure session key in authdata matches the session key used to encrypt the AP
                    authContext.ServiceCtxXbox.SessionKey = authdata.Key;

                    AuthClientBase.DLL_BuildTicketTgs(
                        authdatabytes,
                        serverName,
                        siteName,
                        ticketRealm,
                        clientRealm,
                        clientName1,
                        clientName2,
                        authContext.ServiceCtxXbox.SessionKey,
                        siteKey,
                        authContext.TicketLifetimeInMS * 10000, // This api needs time in 100 nanosecond intervals
                        authContext.ServiceCtxXbox.Ticket,
                        out authContext.ServiceCtxXbox.dwTicketLength);
                    
                    // BuildApRequest requires the following fields in the ServiceContext
                    // SessionKey
                    // Ticket
                    // dwTicketLength
                    // ClientName
                    // ClientRealm

                }
            }
            finally
            {
                SpewKerbclientDebug();
            }

        #endregion

        }


        #endregion

        // XspSendAdjustSize
        // XspSend
        // XspResend
        // XspSendData
        // XspRecv
        // SecMsgRecv
        #region XspSend and XspRecv functions

        /// <summary>
        /// Verify the port we initiated the connection with is still being used
        /// </summary>
        protected void CheckPortAndSpi(XspPacket xsp)
        {
            if (KeyexResult == null || KeyexResult.keyexResp == null)
                return;

            // Check current SPI with authContext SPI
            if (xsp.SpiHeader.GetSpi() != authContext.SecKeys.SpiRecv)
            {
                throw new SGException("CheckPortAndSpi: keys.SpiRecv 0x{0:X} does not match XSP spi 0x{1:X}",
                    authContext.SecKeys.SpiRecv,
                    xsp.SpiHeader.GetSpi());
            }

            // Check current port with original port
            // Remember to flip the bytes
            if (authContext.Udp.LocalIP.Port != OriginalPort)
            {
                throw new SGException("CheckPortAndSpi: original port {0} does not match current port {1}",
                    (ushort)OriginalPort,
                    (ushort)authContext.Udp.LocalIP.Port);
            }

            // Check current SPI with original SPI
            if (xsp.SpiHeader.GetSpi() != OriginalSpi)
            {
                throw new SGException("CheckPortAndSpi: original SPI 0x{0:X} does not match XSP spi 0x{1:X}",
                    OriginalSpi,
                    xsp.SpiHeader.GetSpi());
            }
            

        }

        /// <summary>
        /// Sends an encrypted XSP packet, but allows the caller to adjust the number of bytes sent.  Used only for 
        /// testing.
        /// </summary>
        /// <param name="message">A SecMsg* packet converted to a byte array</param>
        /// <param name="extraBytes">Extra bytes to send.  May be positive or negative.</param>
        public XspPacket XspSendAdjustSize(byte[] message, int extraBytes)
        {
            MemoryStream ms = new MemoryStream(message.Length + extraBytes);
            if (extraBytes <= 0)
            {
                ms.Write(message, 0, message.Length + extraBytes);
            }
            else
            {
                byte[] junk = new byte[extraBytes];
                ms.Write(message, 0, message.Length);
                ms.Write(junk, 0, extraBytes);
            }

            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }
            XspPacket xsp = new XspPacket(ms.ToArray(), this.authContext.SecKeys, this.SequenceXmit++);
            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
            return xsp;
        }

        /// <summary>
        /// Sends an encrypted SECMSG* XSP packet to the SG.
        /// </summary>
        /// <param name="msg">A SecMsg* packet.</param>
        public XspPacket XspSend(SecMsgHeader msg)
        {
            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }
            //XspPacket xsp = new XspPacket(msg, this.authContext.SecKeys, this.SequenceXmit++);
            XspPacket xsp = XspFactory.Get(msg, this.authContext.SecKeys, this.SequenceXmit++);
            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
            return xsp;
        }

        /// <summary>
        /// Sends an encrypted SECMSG* XSP packet to the SG.
        /// </summary>
        /// <param name="msg">A SecMsg* packet.</param>
        public XspPacket XspSend(byte[] msgBytes)
        {
            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }
            //XspPacket xsp = new XspPacket(msgBytes, this.authContext.SecKeys, this.SequenceXmit++);
            XspPacket xsp = XspFactory.Get(msgBytes, this.authContext.SecKeys, this.SequenceXmit++);
            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
            return xsp;
        }

        /// <summary>
        /// Sends an encrypted XSP packet to the SG, does not change the packet at all before sending.
        /// </summary>
        /// <param name="xsp">The packet to send.</param>
        public void XspSend (XspPacket xsp)
        {
            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }

            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
        }

        /// <summary>
        /// Resends an XSP packet. All this really has to do is increment the sequence number
        /// and re-encrypt the packet. 
        /// </summary>
        /// <param name="xsp"></param>
        /// <param name="msgBytes"></param>
        /// <returns></returns>
        public XspPacket XspResend(XspPacket xsp, byte[] msgBytes)
        {
            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }
            xsp.SequenceNumber = this.SequenceXmit++;
            xsp.Encrypt(msgBytes);
            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
            return xsp;
        }

        /// <summary>
        /// Sends an encrypted XSP packet.  Used for sending data through the SG to a service.
        /// You should probably stick to XSP_TYPE_UDP_2 for now.
        /// </summary>
        /// <param name="message">A non-SecMsg* packet converted to a byte array.</param>
        public XspPacket XspSendData(byte[] message, uint xspType, ushort srcPort, ushort dstPort)
        {
            if (!IsSignedIn)
            {
                throw new SGException("Unable to send, please sign in to the SG first");
            }
            if (dstPort == 0)
            {
                Global.RO.Warn("[SgClient] XspSendData is sending to port 0, the SG is going to toss this");
            }
            //XspPacket xsp = new XspPacket(message, xspType, srcPort, dstPort, this.authContext.SecKeys, this.SequenceXmit++);
            XspPacket xsp = XspFactory.Get(message, xspType, srcPort, dstPort, this.authContext.SecKeys, this.SequenceXmit++);
            CheckPortAndSpi(xsp);
            lastSendTime = DateTime.Now;
            xsp.Send(ipServer, authContext.Udp);
            return xsp;
        }

        /// <summary>
        /// Receives anything, useful for clearing out the incoming buffer without bothering to
        /// decrypt the packet or do anything with it.
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public byte[] AnyRecv(int timeout, out int replysize)
        {
            byte[] reply = authContext.Udp.RecvFast(timeout, out replysize);
            if (replysize > 0)
                lastRecvTime = DateTime.Now;
            return reply;
        }

        /// <summary>
        /// Receives an encrypted XSP packet from the SG.  
        /// </summary>
        /// <param name="timeout">Time out, in milliseconds, to wait for a reply.</param>
        /// <returns>The decrypted byte array, can be turned into a SecMsg* packet</returns>
        public XspPacket XspRecv(int timeout)
        {
            if (authContext.SecKeys == null)
            {
                throw new SGException("No keys have been stored - did you successfully complete a key exchange?");
            }

            //XspPacket xsp = new XspPacket(authContext.SecKeys);
            XspPacket xsp = XspFactory.Get(this.authContext.SecKeys, this.SequenceRecv);
            if (xsp.Recv(timeout, authContext.Udp) == null)
            {
                return null;
                // or throw exception??
            }
            // Read out the sequence number; we should know the high word but the low word is in the packet.
            this.SequenceRecv = xsp.SequenceNumber;
            lastRecvTime = DateTime.Now;
            return xsp;
        }

        /// <summary>
        /// If you are expecting a SecMsg* packet back, use this shortcut function
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public SecMsgHeader SecMsgRecv(int timeout)
        {
            XspPacket xsp = XspRecv(timeout);
            if (xsp == null)
            {
                return null;
            }
            return xsp.SecMsg;
        }
        /// <summary>
        /// If you are expecting a specific SecMsg* packet back, use this shortcut function.
        /// This should guarantee you get your desired packet back while tossing out the other
        /// things.
        /// </summary>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public SecMsgHeader SecMsgRecv(int timeout, short secmsgType)
        {
            DateTime start = DateTime.Now;
            while ((DateTime.Now - start).TotalMilliseconds < timeout)
            {
                SecMsgHeader hdr = SecMsgRecv(timeout);
                if (hdr == null)
                {
                    //Global.RO.Warn("[SG] Timed out waiting for SecMsg reply or got non-secmsg message");
                    //return null;
                    continue;
                }
                else if (hdr.Type == secmsgType)
                {
                    // Got it
                    return hdr;
                }
                else
                {
                    // Got something else, probably a PULSE, let's try again
                    Global.RO.Debug("[SG] Got SecMsg of wrong type 0x{0:X}, trying again for {1}ms",
                        hdr.Type,
                        (int)(timeout - (DateTime.Now - start).TotalMilliseconds));
                }
            }
            return null;
        }

        public XspPacket XspCreate(byte[] buffer, int bufferSize)
        {
            if (SequenceRecv > 0xFFFF)
            {
                int a = 0;
                a++;
            }
            XspPacket xsp = XspFactory.Get(this.authContext.SecKeys, this.SequenceRecv);
            xsp.ReadBytes(buffer, bufferSize);
            this.SequenceRecv = xsp.SequenceNumber;
            return xsp;
        }

        #endregion

        // SendPulse
        // SendDataPulse
        // SendDataPulseTitleChange
        // SendDelete
        // SendQOS
        // SendChangeUsers
        // SendNatDetect
        // SendChalResponse
        // SendChalAck
        #region XSP message send functions

        /// <summary>
        /// Send a SECMSG_TYPE_PULSE packet
        /// </summary>
        public void SendPulse()
        {
            if (msgPulse == null)
                msgPulse = new SecMsgPulse();
            XspSend(msgPulse);
        }

        /// <summary>
        /// Send a SECMSG_TYPE_XBTOSG_PULSE data pulse packet with no data
        /// </summary>
        public void SendDataPulse()
        {
            if (msgDataPulse == null)
                msgDataPulse = new SecMsgDataPulse();
            XspSend(msgDataPulse);
        }

        /// <summary>
        /// Send a SECMSG_TYPE_XBTOSG_PULSE data pulse packet with a state change message attached
        /// </summary>
        /// <param name="newState"></param>
        public void SendDataPulseStateChange(uint newState)
        {
            SendDataPulseStateChange(newState, GetFirstUserPuid());
        }

        /// <summary>
        /// Send a SECMSG_TYPE_XBTOSG_PULSE data pulse packet with a state change message attached
        /// </summary>
        /// <param name="newState"></param>
        public void SendDataPulseStateChange(uint newState, ulong userpuid1)
        {
            if (msgDataPulseStateChange == null)
                msgDataPulseStateChange = new SecMsgDataPulse_StateChange();

            msgDataPulseStateChange.UserPuid = userpuid1;
            msgDataPulseStateChange.State = newState;
            XspSend(msgDataPulseStateChange);
        }

        /// <summary>
        /// Send a SECMSG_TYPE_XBTOSG_PULSE data pulse packet with a title change message attached
        /// </summary>
        public void SendDataPulseTitleChange(uint newTitleId)
        {
            // Question: should we update the SGClient's TitleID at this point?

            SecMsgDataPulse_TitleChange msg = new SecMsgDataPulse_TitleChange();

            // Need user's PUID
            ulong id = GetFirstUserPuid();

            msg.UserPuid = id;
            msg.TitleId = newTitleId;
            XspSend(msg);

        }

        /// <summary>
        /// Send a SECMSG_TYPE_DELETE packet
        /// </summary>
        public void SendDelete() { SendDelete(SecMsgDelete.SHUTDOWN); }
        public void SendDelete(uint reason)
        {
            if (msgDelete == null)
                msgDelete = new SecMsgDelete();
            msgDelete.Reason = reason;
            XspSend(msgDelete);
            isSignedIn = false;
        }

        /// <summary>
        /// Send a pair of SECMSG_TYPE_XBTOSG_QOS_INIT packets, and return the result from the SG.
        /// </summary>
        /// <returns>QOS class encapsulating all QOS stuff</returns>
        public QOS SendQos() { return SendQos(0); }
        public QOS SendQos(int DelayMs) { return SendQos(DelayMs, true); }
        public QOS SendQos(int DelayMs, bool bRecvReply)
        {
            if (LastQOS == null)
            {
                LastQOS = new QOS(DelayMs);
            }
            else
            {
                // Reset fields
                LastQOS.DelayMs = DelayMs;
                LastQOS.Init1.QosIdx = (ushort)rand.Next();
                LastQOS.Init2.QosIdx = LastQOS.Init1.QosIdx;
            }
            if (bRecvReply)
            {
                LastQOS.SendRecv(this);
            }
            else
            {
                LastQOS.Send(this);
            }
            return LastQOS;
        }            

        /// <summary>
        /// Send a SECMSG_TYPE_CHANGE_USERS_REQ packet based on a new ServiceResult (from the XKDC)
        /// </summary>
        public bool SendChangeUsers()
        {
            // Build AP packet
            byte[] apdata = BuildAP();

            if (msgChangeUsers == null)
                msgChangeUsers = new SecMsgChangeUsersReq();
            msgChangeUsers.Time = System.DateTime.Now.Ticks;
            msgChangeUsers.UserPerm = (uint)this.KeyexRequest.keyexInit.UserPerm;
            msgChangeUsers.APReqData = apdata;

            // Send it
            XspSend(msgChangeUsers);
            
            // Recv it
            SecMsgHeader rep = SecMsgRecv(2000, SecMsgHeader.SECMSG_TYPE_CHANGE_USERS_REP);
            
            if (rep == null)
            {
                Global.RO.Warn("No reply from ChangeUsersReq");
                return false;
            }

            // Cool.  Don't know what to do with it now though.
            return true;
        }

        
        public bool SendNatDetect()
        {
            if (msgNatDetect == null)
                msgNatDetect = new SecMsgNatDetReq();
            XspSend(msgNatDetect);

            SecMsgHeader hdr = SecMsgRecv(2000, SecMsgHeader.SECMSG_TYPE_SGTOXB_NATDET_REP);          

            // No payload for this thing
            return hdr != null;
        }

        public void SendXbToXbForward(SGAddress recipient, byte[] message)
        {
            if (msgXbToXbForward == null)
                msgXbToXbForward = new SecMsgXbToXbForward();
            msgXbToXbForward.sgaddr = recipient;
            msgXbToXbForward.message = message;
            XspSend(msgXbToXbForward);
        }
        
        public void SendXbToXbForward2(SGAddress sender, SGAddress recipient, byte[] message)
        {
            if (msgXbToXbForward2 == null)
                msgXbToXbForward2 = new SecMsgXbToXbForward2();
            msgXbToXbForward2.sgaSender = sender;
            msgXbToXbForward2.sgaTarget = recipient;
            msgXbToXbForward2.SetMessage(message);
            XspSend(msgXbToXbForward2);
        }

        public void SendChallengeResponse() { SendChallengeResponse(false); }
        public void SendChallengeResponse(bool bKickMe)
        {
            if (this.msgChalResp == null)
            {
                msgChalResp = new SecMsgXbToSgChalResp2();
                msgChalResp.Execute = new byte[1024];
            }
            if (bKickMe)
            {
                // For the test challenge that is hopefully configured,
                // chalResponse[0] == 0 means don't kick me
                // chalResponse[0] >= 1 means kick me
                msgChalResp.Execute[0] = 1;
            }
            msgChalResp.ChallengeNonce = challengeNonce;
            XspSend(msgChalResp);
        }

        public void SendChallengeAck()
        {
            if (this.msgChalAck == null)
            {
                msgChalAck = new SecMsgXbToSgChalAck();
            }
            msgChalAck.ChallengeNonce = challengeNonce;
            XspSend(msgChalAck);
        }

        #endregion

        protected ulong GetMachinePuid()
        {
            return authContext.Authdata.XboxID;
        }

        protected ulong GetFirstUserPuid()
        {
            for (uint i = 0; i < 4; i++)
            {
                if (authContext.Authdata.GetUser(i).qwUserID != 0)
                {
                    return authContext.Authdata.GetUser(i).qwUserID;
                }
            }
            return 0;
        }

        #region ThroughputTest utility functions

        /// <summary>
        /// Sends XSP packet through SG to our SGFakeService using a common UDP packet format.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="?"></param>
        /// <param name="port"></param>
        /// <returns></returns>
        public XspPacket XspSendData(
            byte[] message, 
            byte serviceSequenceNum, 
            SGFakeService.ActionType action, 
            SGFakeService.IServicePort servicePort)
        {
            return XspSendData(message, serviceSequenceNum, action, 0, servicePort, (ushort)SGFakeService.TEST_SERVICE_ID);
        }

        public XspPacket XspSendData(
            byte[] message, 
            byte serviceSequenceNum, 
            SGFakeService.ActionType action, 
            byte parameter, 
            SGFakeService.IServicePort servicePort)
        {
            return XspSendData(message, serviceSequenceNum, action, parameter, servicePort, (ushort)SGFakeService.TEST_SERVICE_ID);
        }

        public XspPacket XspSendData(
            byte[] message, 
            byte serviceSequenceNum, 
            SGFakeService.ActionType action, 
            byte parameter, 
            SGFakeService.IServicePort servicePort, 
            ushort sourcePort)
        {
            uint seq;
            ulong timestamp;
            return XspSendData(message, serviceSequenceNum, action, parameter, servicePort, sourcePort, out seq, out timestamp);
        }

        public XspPacket XspSendData(
            byte[] message, 
            byte serviceSequenceNum, 
            SGFakeService.ActionType action, 
            byte parameter, 
            SGFakeService.IServicePort servicePort, 
            ushort sourcePort,
            out uint sequence,
            out ulong timestamp)
        {
            return XspSendData(message, serviceSequenceNum, action, parameter, (ushort)servicePort, sourcePort, out sequence, out timestamp);
        }

        public XspPacket XspSendData(
            byte[] message, 
            byte serviceSequenceNum, 
            SGFakeService.ActionType action, 
            byte parameter, 
            ushort servicePort, 
            ushort sourcePort,
            out uint sequence,
            out ulong timestamp)
        {
            if (message == null || message.Length < 3)
                throw new SGException("message must be at least 3 bytes long to contain the header");
            message[0] = (byte)action;
            message[1] = (byte)serviceSequenceNum;
            message[2] = parameter;
            message[3] = 0xFE;

            sequence = SequenceXmit;
            timestamp = (ulong)(DateTime.Now.Ticks - ClientBirth.Ticks);
            if (action == SGFakeService.ActionType.ReflectTimestamp)
            {
                SetTimestamp(message, 4, sequence, timestamp);
            }

            return XspSendData(
                message,
                XspHeader.XSP_TYPE_UDP_2,
                sourcePort,
                (ushort)servicePort);
        }

       #endregion
    }

    public class XspPacketFactory
    {
        protected Hashtable     items;

        public XspPacketFactory()
        {
            this.items = new Hashtable(20);
        }

        public void Reset()
        {
            items.Clear();
        }

        /// <summary>
        /// Use this constructor for receiving Xsp packets
        /// </summary>
        public XspPacket Get(SecReg keys, uint SeqRecv)
        {
            XspPacket xsp = null;
            int key = GetCacheCode();
            if (items.ContainsKey(key))
            {
                xsp = (XspPacket)items[key];
                xsp.Clear();
                xsp.SequenceNumber = SeqRecv;
                xsp.SetSecKeys(keys);
            }
            else
            {
                xsp = new XspPacket(keys);
                xsp.SequenceNumber = SeqRecv;
                items[key] = xsp;
            }
            return xsp;
        }

        /// <summary>
        /// Use this constructor for any SecMsg type message
        /// </summary>
        public XspPacket Get(SecMsgHeader msg, SecReg keys, uint SeqXmit) 
        {
            XspPacket xsp = null;
            int key = GetCacheCode(msg);
            if (items.ContainsKey(key))
            {
                xsp = (XspPacket)items[key];
                xsp.SetSecKeys(keys);
                xsp.SequenceNumber = SeqXmit;
                xsp.SecMsg = msg;
                xsp.Encrypt((byte[])msg);
            }
            else
            {
                xsp = new XspPacket(msg, keys, SeqXmit);
                items[key] = xsp;
            }
            return xsp;
        }

        /// <summary>
        /// Use this constructor for any SecMsg type message. Use for funky messages.
        /// </summary>
        public XspPacket Get(byte[] msgBytes, SecReg keys, uint SeqXmit) 
        {
            XspPacket xsp = null;
            int key = GetCacheCode(msgBytes);
            if (items.ContainsKey(key))
            {
                xsp = (XspPacket)items[key];
                xsp.SetSecKeys(keys);
                xsp.SequenceNumber = SeqXmit;
                xsp.Encrypt((byte[])msgBytes);
            }
            else
            {
                xsp = new XspPacket(msgBytes, keys, SeqXmit);
                items[key] = xsp;
            }

            return xsp;
        }

        /// <summary>
        /// Use this constructor for sending any non-SecMsg type message. This will automatically build
        /// the extra bytes needed for the UDP_1, UDP_2, etc, header.
        /// </summary>
        public XspPacket Get(byte[] msgBytes, uint xspType, int srcPort, int dstPort, SecReg keys, uint SeqXmit)
        {
            XspPacket xsp = null;
            int key = GetCacheCode(xspType, (ushort)msgBytes.Length);
            if (items.ContainsKey(key))
            {
                xsp = (XspPacket)items[key];
                xsp.SetSecKeys(keys);
                xsp.SequenceNumber = SeqXmit;
                xsp.BuildInsideHeaderBytes((ushort)srcPort, (ushort)dstPort);
                xsp.Encrypt((byte[])msgBytes);
            }
            else
            {
                xsp = new XspPacket(msgBytes, xspType, srcPort, dstPort, keys, SeqXmit);
                items[key] = xsp;
            }
            return xsp;
        }

        
        protected int GetCacheCode()
        {
            // Just a blank packet
            return 0;
        }

        protected int GetCacheCode(SecMsgHeader secmsg)
        {
            return GetCacheCodeSecMsg((ushort)secmsg.Type);
        }

        protected int GetCacheCode(byte[] msgBytes)
        {
            uint size = (uint)(msgBytes[0] << 8 + msgBytes[1]);
            return GetCacheCodeSecMsg((ushort)size);
        }
       
        protected int GetCacheCodeSecMsg(ushort msgtype)
        {
            // If SecMsg, use SecMsg type
            //if (xsptype == XspHeader.XSP_TYPE_SEC)
            if (msgtype == 0)
                return -1;
            else
                return (int)msgtype;
        }

        protected int GetCacheCode(uint xsptype, ushort payloadsize)
        {
            // If not SecMsg, XSP_TYPE field and size of encrypted message (payload)
            if (xsptype == XspHeader.XSP_TYPE_SEC)
            {
                // Not supposed to be here
                return -1;
            }
            else
            {
                uint key = (uint)((uint)(xsptype & 0xF) | (uint)(payloadsize << 4));
                return (int)key;
            }
        }

        
    }


}
        
