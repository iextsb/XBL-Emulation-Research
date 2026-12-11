using System;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections;
using ServerTestFramework.Utilities;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Custom LSP exception so we can catch() more explicitly
    /// </summary>
    public class LSPException : Exception
    {
        public LSPException(string message) : base(message) 
        { 
            if (Global.RO != null)
                Global.RO.Error(message); 
        }
        public LSPException(string format, params object[] args) : base(String.Format(format, args)) 
        { 
            if (Global.RO != null)
                Global.RO.Error(format, args); 
        }
    }


    public class LspClient : SgClient
    {
        // Used to be in AuthContext, but really belong here as nothing else
        // outside of LspClient needs access to them.  Only used for the 
        // SignInLSPWithTSKey() call.  SignInLSP() uses the regular SG key
        // exchange protocol.
        public KeyExchangeTsRequestPacket TsKeyexRequest        = null;     // set before SG sign in (key exchange)
        public KeyExchangeTsResponsePacket TsKeyexResult        = null;     // set after SG sign in (key exchange)

        public override uint SPI
        {
            get 
            {
                if (this.TsKeyexRequest == null || this.TsKeyexRequest.keyexInit == null)
                {
                    // It may be this LSP client actually signed in with SignInSg(), using 
                    // the old key exchange method. Let's return that one here, which 
                    // should still return 0 if the client hasn't signed in at all.
                    return base.SPI;
                }
                else
                {
                    return this.TsKeyexRequest.keyexInit.SpiInit & XspHeader.XSP_SPI_MASK;
                }
            }
        }

        // Note: no SGADDR in a TS key exchange response


        /// <summary>
        /// LSP constructor.
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="ip">IP address of the LSP server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public LspClient(AuthContext ctx, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            Initialize(ctx);
        }

        public LspClient(AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }


        /// <summary>
        /// Common constructor code to intialize various members and member of AuthContext
        /// </summary>
        protected override void Initialize(AuthContext ctx)
        {
            base.Initialize(ctx);

            // Set special TS key exchange structures
            TsKeyexRequest = null;
            TsKeyexResult = null;

            ctx.IsLspContext = true;
        }

        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public new static void SetDefaults(AuthContext ctx)
        {
            if (ctx.Site == null)
            {
                ctx.Site = SiteInfoManager.GetDefaultLspSite();
            }
            SgClient.SetDefaults(ctx);

            ctx.IsLspContext = true;
        }

        
        // SignOutLSP
        // SignInLSP
        // SignInLSPWithTSKey
        // SimpleVerify
        #region SignIn, SignOut, Verify

        /// <summary>
        /// Sign out of the LSPSG.
        /// </summary>
        public void SignOutLSP()
        {
            base.SignOutSG();
        }

        /// <summary>
        /// Do the key exchange with the LSPSG and store the keys.
        /// </summary>
        public void SignInLSP() 
        { 
            // Set defaults if necessary
            if (!isManualSetup)
            {
                SetDefaults(authContext);
            }
            
            // Populate authdata and build a fake TGS ticket
            if (!authContext.IsSignedInXkdc)
            {
                FakeSignInXkdc();
            }

            // That's all of the custom stuff we need to do.  Use the base method now.
            base.SignInSG();
        }

        public void SignInLSPWithTSKey()
        {
            isSignedIn = false;

            // Set defaults if necessary
            if (!isManualSetup)
            {
                SetDefaults(authContext);
            }

            // Populate authdata and build a fake TGS ticket
            if (!authContext.IsSignedInXkdc)
            {
                FakeSignInXkdc();
            }

            // Overridden ip address from the site info?
            if (authContext.Site.siteIp != null)
            {
                this.ipServer = authContext.Site.siteIp;
            }

            // Set request packet
            if (TsKeyexRequest == null)
            {
                TsKeyexRequest = new KeyExchangeTsRequestPacket();
            }
            else
            {
                TsKeyexRequest.Reset();
            }

            // Set XnKid BEFORE building AP authenticator
            TsKeyexRequest.keyexInit.Xnkid = authContext.Site.tsXnKid;
            
            // Build AP
            // This must be done for every key exchange packet that is sent, or 
            // else the SG logs event #50052,  
            // EVENT_SG_REPLAYED_KERBEROS_AUTHENTICATOR.
            byte[] apData = BuildTsAP();

            // Assign result to the KeyexRequest packet
            TsKeyexRequest.keyexAPReq.Data = apData;

            // Send and receive
            lastSendTime = DateTime.Now;
            packet = (byte[])TsKeyexRequest;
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
                    if (spi == TsKeyexRequest.SPI && type == KeyExchangeHeader.KEYEX_TYPE_TSTOXB_RESP)
                    {
                        gotReply = true;
                    }
                    else if (type == KeyExchangeHeader.KEYEX_TYPE_TSTOXB_RESP)
                    {
                        Global.RO.Warn("LspSignIn: Got TS keyexchange reply, but spi doesn't match (got 0x{0:X}, expected 0x{1:X})", spi, TsKeyexRequest.SPI);
                    }
                    else if (type == KeyExchangeHeader.KEYEX_TYPE_SGTOXB_RESP)
                    {
                        Global.RO.Warn("LspSignIn: Got regular keyexchange reply, but spi doesn't match (got 0x{0:X}, expected 0x{1:X})", spi, TsKeyexRequest.SPI);
                    }
                    else
                    {
                        //Global.RO.Debug("LspSignIn: Got [{0}] unknown packet of length {1}", packetCount, packetRecvLength);
                    }
                }
            }

            if (!gotReply)
            {
                throw new ServerTestFramework.Utilities.TimeoutException(String.Format("SG timed out after receiving {0} non-keyex-response packets", packetCount));
            }

            lastRecvTime = DateTime.Now;

            // Process it
            if (TsKeyexResult == null)
            {
                TsKeyexResult = new KeyExchangeTsResponsePacket(TsKeyexRequest.SPI);
            }
            TsKeyexResult.ReadBytes(packetRecv, packetRecvLength);


            // Have to reset the receive sequence number, otherwise we'll decrypt with the wrong IV and get
            // garbage packets.
            SequenceRecv = 1;
            SequenceXmit = 1;

            // Valid reply?
            if (bVerifyKeyEx)
            {
                SimpleVerifyTs();
            }

            // Save original port and spi for safety checks
            //OriginalPort = NetConstants.HTONS((ushort)KeyexResult.keyexResp.PortInit);  // flip bytes
            OriginalSpi = (uint)TsKeyexResult.keyexResp.SpiResp;

            // Send heartbeat back to acknowledge
            this.SendDataPulse();

            isSignedIn = true;
        }
        
        /// <summary>
        /// Build the Kerberos AP portion of the key exchange request packet
        /// </summary>
        /// <returns></returns>
        protected byte[] BuildTsAP()
        {
            long APTime;
            byte[] pb = new byte[1500];
            int cb = (int)pb.Length;

            // Compute SHA of pre-AP data
            byte[] sha      = new byte[k_Sha_Digest_Len];
            byte[] key      = authContext.GetSessionKey();
            byte[] data     = (byte[]) TsKeyexRequest.keyexInit;
            
            AuthClientBase.XcHmac4(
                key,                        key.Length,
                data,                       data.Length,
                null,                       0,
                null,                       0,
                null,                       0,
                sha,                        sha.Length);
            
            try
            {
                if (authContext.IsXenonTitle || authContext.IsPanorama)
                {
                    byte[] bytesServiceCtx = (byte[])authContext.ServiceCtxXe;
                    AuthClientBase.DLL_BuildAp(
                        bytesServiceCtx, 
                        out APTime,
                        sha,
                        k_Sha_Digest_Len,
                        pb,
                        out cb);
                }
                else
                {
                    byte[] bytesServiceCtx = (byte[])authContext.ServiceCtxXbox;
                    AuthClientBase.DLL_BuildAp(
                        bytesServiceCtx, 
                        out APTime,
                        sha,
                        k_Sha_Digest_Len,
                        pb,
                        out cb);
                }
            }
            finally
            {
                SpewKerbclientDebug();
            }

            byte[] returnPacket = new byte[cb];
            Array.Copy(pb, returnPacket, cb);

            return returnPacket;
        }


        /// <summary>
        /// Quickly verify that the key exchange succeeded
        /// </summary>
        /// <param name="result"></param>
        public void SimpleVerifyTs()
        {
            // Verify authContext.KeyexResult for null
            if (TsKeyexResult == null)
            {
                throw new SGNoReplyException("KeyexResult is null, expected a value");
            }

            // Verify packet return type
            if (TsKeyexResult.keyexResp.Type != KeyExchangeHeader.KEYEX_TYPE_TSTOXB_RESP)
            {
                throw new SGException("Incorrect packet type in key exchange response, type={0}", TsKeyexResult.keyexResp.Type);
            }

            // Verify nonce
            byte[] nonce1 = TsKeyexRequest.keyexInit.NonceInit;
            byte[] nonce2 = TsKeyexResult.keyexResp.NonceInit;
            for (int i = 0; i < nonce1.Length; i++)
            {
                if (nonce1[i] != nonce2[i])
                {
                    throw new SGException("Nonce mismatch in KeyExchange response");
                }
            }

            // Verify SPI
            if (TsKeyexRequest.SPI != TsKeyexResult.SPI)
            {
                throw new SGException("SPI mismatch in KeyExchange response, RequestSPI=0x{0:X}, ResponseSPI=0x{1:X}", TsKeyexRequest.SPI, TsKeyexResult.SPI);
            }

            // Key exchange looks good, store the keys
            authContext.SecKeys = new SecReg(true, TsKeyexResult, authContext.GetSessionKey(), authContext.Site.tsKeyExchangeKey );
        }
        
        #endregion

    }

}
        
