using System;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    public class AskdcClient : AuthClientBase
    {
        /// <summary>
        /// ASKDC constructor.  Signs on users and machine to get a combinedTgt.
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="ip">IP address of the ASKDC server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public AskdcClient(AuthContext ctx, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            Initialize(ctx);
        }

        public AskdcClient(AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }

        private static object lockBuild = new object();
        private static object lockProcess = new object();

        //enables overly verbose output result
        public static bool EnableOverlyVerboseOutput = false;

        //We used to only make a single request and fail if that times out (after 5s by default).  Set this to true to go back to that old behaviour.
        //If this is true, then we will use timeout values (replacing TimeoutInMs) and retry timedout requests similar to how a real client would do it.
        public bool EmulateClientBehavior = true;
        private int signinTryNumber=0;

        //By default, if we get KDC_ERR_PREAUTH_REQUIRED, we will automatically remake the request echoing back the echo preauth data
        public bool AutomaticallyRespondToEcho = true;

        //callback triggered before each step of signin.  message will not be sent if it returns false;
        public delegate bool SigninProgressCallbackDelegate(AuthContext ctx, XonlinepUser user, bool isMachine, bool isEchoRetry, ref byte []echoBytesToSend);
        public SigninProgressCallbackDelegate SigninProgressCallback;

        /// <summary>
        /// Common constructor code to initialize various members and member of AuthContext
        /// </summary>
        protected override void Initialize(AuthContext ctx)
        {
            // Default IP
            if (ipServer == null)
            {
                try
                {
                    ipServer = Global.XEnv.GetVirtualInterface(VirtualInterface.kdcsvc);
                }
                catch
                {
                    Global.RO.Error("GetVirtualInterface failed for kdcsvc.  If you have no Npdb, you must specify this in an override.");
                    throw;
                }
            }

            // Users
            if (ctx.Users == null)
            {
                ctx.Users = new XonlinepUser[4];
                for (int i = 0; i < ctx.Users.Length; i++)
                {
                    ctx.Users[i] = null;
                }
            }

        }


        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public static void SetDefaults(AuthContext ctx)
        {
            // All we really need is a valid machine account.  We could also have a user or 4, but
            // it's not necessary.

            // I think we need to update the realm, etc of the machine account
            if (ctx.UsersMachine != null)
            {
                StringToBytes(ctx.UsersMachine.Domain, ctx.k_XboxKerberosRealm);
                StringToBytes(ctx.UsersMachine.KerberosRealm, ctx.k_PassportKerberosRealm);
            }

        }


        private TgtContext prevTgt;
        private TgtContext curTgt;
        private byte[] bytesTitleInfo;

        /// <summary>
        ///  Sign in to the ASKDC server. 
        /// </summary>
        public void SignInAskdc()
        {
            PrepareForSignIn();
            authContext.CombinedTgt=null;

            bool machineFirst=true; //We are now doing the machine first by default, but original askdc non-encrypted passport user requests require machine to be last

            if (authContext.IsPanorama && !authContext.IncludeEncryptedPassportByDefault)
            {
                machineFirst=false;
            }

            try
            {
                if (machineFirst)
                {
                    if (authContext.UsersMachine != null)
                    {
                        SignInUser(authContext.UsersMachine, true);
                        prevTgt=curTgt;
                    }
                }

                // Loop through and sign in each user. Don't forget there can be holes in the array of users.
                for (int i=0; i<4; ++i)
                {
                    if (i==0 && authContext.AskdcFirstUserHasTgt) //for neg preauth case: set the tgt on first user (doesn't have to be valid)
                    {
                        Global.RO.Debug("AskdcFirstUserHasFakeTGT fake token used: "+prevTgt.tgtToken);
                    }

                    if (authContext.Users[i]==null)
                        continue;
                    SignInUser(authContext.Users[i], false);
                    prevTgt=curTgt;
                }

                if (!machineFirst)
                {
                    if (authContext.UsersMachine!=null)
                    {
                        SignInUser(authContext.UsersMachine, true);
                        prevTgt=curTgt;
                    }
                }

                // Done!
                authContext.CombinedTgt=curTgt;
                if (authContext.CombinedTgt==null)
                {
                    throw new LogonException("Invalid response received from ASKDC");
                }

                if (!InitializePUIDS())
                {
                    throw new LogonException("Failed to copy puids out of encrypted askdc ticket.");
                }

                isSignedIn=true;
            }
            finally
            {
                if (prevTgt!=null)
                {
                    prevTgt=null; //just remove reference, don't Dispose since authContext.CombinedTgt points to the same thing
                }
            }
        }


        // Now we need to copy the puids, which are embedded in the encrypted and packet ticket within
        // the TGT context, out to the PUID fields in the TGT context.  This handy function will also
        // return the puids to us.  Handy indeed.
        // Let's put them in the XonlinepUser structures.  This may be atypical, so keep your eyes open.
        //
        // Hmm.  I don't think we're getting any user puids.  What's in the ticket may just be what is
        // in the request, which would be our ingoing TGT.  It has puids of 0, except for the machine
        // one, which XMACS gives to us.  Everything (TGS) seems to work with only machine puid,
        // so maybe this doesn't matter. The actual user puids can be retrieved from within the AuthData
        // structure in the TGS ticket.
        public bool InitializePUIDS ()
        {
            try
            {
                ulong[] puidUsers = new ulong[4];
                DLL_CopyPuidsOutToTgtContext(
                    ServiceKeys.GetServiceKey(ServiceKeys.Key_KdcXboxCom),
                    authContext.CombinedTgt.tgtToken,
                    out authContext.UsersMachine.xuid.qwUserID,
                    puidUsers);
                for(int i = 0; i < puidUsers.Length; i++)
                {
                    if(authContext.Users != null && authContext.Users[i] != null)
                    {
                        authContext.Users[i].xuid.qwUserID = puidUsers[i];
                    }
                }
            }
            catch(COMException e)
            {
                Global.RO.Debug("Failed CopyPuidsOutToTgtContext. I think decryption failed. ErrorCode=0x{0:X}", e.ErrorCode);
                return false;
            }
            finally
            {
                SpewKerbclientDebug();
            }

            return true;
        }

        //
        public void PrepareForSignIn ()
        {
            isSignedIn = false;
            signinTryNumber = 0;
            echoBytes=null; //forget old echo

            // First make sure we have a valid machine account. 
            if(!authContext.IsSignedInXmacs)
            {
                XmacsClient xmacs = new XmacsClient(authContext);
                xmacs.EmulateClientBehavior=EmulateClientBehavior;
                xmacs.SignInXmacs();
            }

            // Then set up defaults if necessary
            if(!isManualSetup)
            {
                SetDefaults(authContext);
            }

            // Store bytes 
            bytesTitleInfo = (byte[])authContext.TitleInfo;

            // Get a Passport ticket for Panorama sign-ins automatically, but only if we 
            // need to and only if the user is not using manual setup. Presumably, only 
            // the KDC tests will use manual setup.
            if(authContext.IsPanorama && authContext.NumUsers> 0 && authContext.PassportTicket == null)
            {
                if(!isManualSetup)
                {
                    if (authContext.IncludeEncryptedPassportByDefault)
                    {
                        authContext.PassportAuthenticate("MBI", AuthClientBase.PassportSite.KdcPanorama);
                    }
                    else
                    {
                        authContext.PassportAuthenticate("MBI_KEY_OLD", AuthClientBase.PassportSite.KdcPanorama);
                    }
                }
                else
                {
                    Global.RO.Warn("Your PassportTicket in authContext is null, maybe you want to call PassportAuthenticate()?");
                }
            }

            if (prevTgt!=null)
                prevTgt.Dispose();
            prevTgt = null;

            if (curTgt!=null)
                curTgt.Dispose();
            curTgt = null;
        }


        private XonlinepUser user;

        public void BuildUserRequest(XonlinepUser user,
                                      bool fIsMachine,
                                      byte []echoBytesToSend)
        {
            try
            {
                curTgt=new TgtContext();
                this.user=user;
                authContext.KerbAsRequestInfo.UsePcNonceKey=0;

                uint []preauthList=authContext.PreAuthListAskdc;

                //Decide which preauths to include if the using the default
                if (!fIsMachine && authContext.IncludeEncryptedPassportByDefault) //user request using encrypted passport
                {
                    if (preauthList==null)
                    {
                        preauthList=new uint[] {
                            PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                            PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                            PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                            PreAuthType.KRB5_PADATA_XBOX_ECHO,
                            PreAuthType.KRB5_PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION };
                    }
                }
                else if(authContext.IsPanorama && !fIsMachine) //pc user old request
                {
                    authContext.KerbAsRequestInfo.UsePcNonceKey=1;

                    if (authContext.KerbAsRequestInfo.AutoRandomizePcNonce)
                    {
                        authContext.KerbAsRequestInfo.PcNonce=rand.NextUlong();
                    }

                    if (preauthList==null)
                    {
                        preauthList=new uint[] {
                            PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                            PreAuthType.KRB5_PADATA_PAC_REQUEST_EX, //the old client that uses this preauth includes this so include it by default in these cases
                            PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                            PreAuthType.KRB5_PADATA_XBOX_ECHO,
                            PreAuthType.KRB5_PADATA_PASSPORT_AUTHENTICATION };
                    }
                }
                else //machine or non-passport user
                {
                    if (preauthList==null)
                    {
                        //see if we have a xenon certificate hash available
                        bool certHashAvailable=(authContext.ConsoleCert!=null);

                        // Set up a default preauth list if none was provided
                        if (certHashAvailable && fIsMachine && user.Gamertag.Length>=3 && user.Gamertag[0]==(byte)'X' && user.Gamertag[1]==(byte)'E' && user.Gamertag[2]==(byte)'.') //xenon machine
                        {
                            if (authContext.KerbAsRequestInfo.AutoComputeCertificateHash)
                            {
                                authContext.KerbAsRequestInfo.CertificateHash=authContext.ConsoleCert.ComputeHash();
                            }

                            preauthList=new uint[] {
                                PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                                PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                                PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                                PreAuthType.KRB5_PADATA_XBOX_ECHO,
                                PreAuthType.KRB5_PADATA_XENON_PPA };
                        }
                        else //xbox machine or xbox/xenon user or old xenon machine that doesn't use the xenon ppa preauth
                        {
                            preauthList=new uint[] {
                                PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                                PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                                PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                                PreAuthType.KRB5_PADATA_XBOX_ECHO };
                        }
                    }
                }

                // Copy passport ticket into AS request info if needed
                foreach (uint pa in preauthList)
                {
                    if (pa==PreAuthType.KRB5_PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION || pa==PreAuthType.KRB5_PADATA_PASSPORT_AUTHENTICATION)
                    {
                        if (authContext.PassportTicket!=null)
                        {
                            authContext.KerbAsRequestInfo.PassportTicket=authContext.PassportTicket;
                            authContext.KerbAsRequestInfo.PassportTicketLength=(uint)authContext.PassportTicket.Length;
                        }
                        else
                        {
                            throw new System.Exception("AskdcClient BuildUserRequest: PassportTicket is required for this request.");
                        }
                    }

                    if (pa==PreAuthType.KRB5_PADATA_PASSPORT_AUTHENTICATION)
                    {
                        if (authContext.PassportSessionKey!=null)
                        {
                            authContext.KerbAsRequestInfo.PassportSessionKey=authContext.PassportSessionKey;
                            authContext.KerbAsRequestInfo.PassportSessionKeyLength=(uint)authContext.PassportSessionKey.Length;
                        }
                        else
                        {
                            throw new System.Exception("AskdcClient BuildUserRequest: PassportSessionKey is required for this request.");
                        }
                    }
                }

                // Store bytes
                byte[] bytesUser=(byte[])user;
                byte[] bytesAsInfo=(byte[])authContext.KerbAsRequestInfo;

                // Build the request
                packetLength=packet.Length;
                lock(lockBuild)
                {
                    DLL_BuildAs(
                        bytesTitleInfo,
                        bytesAsInfo,
                        (uint)bytesAsInfo.Length,
                        1, //TODO: Investigate what's going on here.  After the change to send machine accounts first in the chain, the old logic caused the wrong sname to be sent to askdc.  Old logic: fIsMachine ? (uint)1 : (uint)0,
                        bytesUser,
                        preauthList,
                        (uint)preauthList.Length,
                        (echoBytesToSend==null?null:echoBytesToSend),
                        (echoBytesToSend==null?0:(uint)echoBytesToSend.Length),
                        authContext.AskdcFirstUserHasTgt,
                        packet,
                        ref packetLength,
                        curTgt.tgtToken,
                        (prevTgt==null) ? IntPtr.Zero : prevTgt.tgtToken
                        );
                }
            }
            catch(Exception)
            {
                if(curTgt!=null)
                    curTgt.Dispose();
                curTgt=null;
                if(prevTgt!=null)
                    prevTgt.Dispose();
                prevTgt=null;
                throw;
            }
            finally
            {
                SpewKerbclientDebug();
            }
        }

        protected void VerifyResponse()
        {
            if(packetLength < 10)
            {
                Global.RO.Warn("SignInUser: returned packet is {0} bytes long, this is too short", packetLength);
                return;
            }

            // Process it
            try
            {
                lock(lockProcess)
                {
                    DLL_VerifyAs(
                        packetRecv,
                        packetRecvLength,
                        curTgt.tgtToken
                        );
                }
            }
            catch(COMException e)
            {
                if(KerbErr.IsKerbErr(e.ErrorCode))
                {
                    KerbErrException ke = new KerbErrException(e.ErrorCode, e);
                    ke.ExtraMessage = "User " + AuthClientBase.BytesToString(user.Gamertag)+", Attempt "+(1+signinTryNumber);
                    throw ke;
                }
                if((uint)e.ErrorCode == 0xD000006D || (uint)e.ErrorCode == 0xC000006D)
                    throw new LogonException("Askdc returned 0x{0:X}, UDP port is {1}, user is {2}"+", Attempt "+(1+signinTryNumber),
                        e.ErrorCode,
                        ((IPEndPoint)Context.Udp.udpSocket.LocalEndPoint).Port,
                        AuthClientBase.BytesToString(user.Gamertag));

                throw;
            }
            finally
            {
                SpewKerbclientDebug();
            }

            if (EnableOverlyVerboseOutput)
            {
                //use the managed kerberos classes to parse this and spit it out
                try
                {
                    long bytesUsed;
                    ServerTestFramework.LiveService.Auth.Asn.AsnValueBase asn=ServerTestFramework.LiveService.Auth.Asn.Compound.AsnValueParser.Parse(packetRecv, 0, packetRecvLength, out bytesUsed);
                    AskdcGenericReply reply=AskdcGenericReply.CreateFromAsnForClientType(asn, authContext.ClientType);
                    reply.Decrypt(null, ServiceKeys.GetServiceKey(ServiceKeys.Key_KdcXboxCom));

                    Global.RO.Debug("Got askdc response:");
                    Global.RO.Debug(reply.ToString());
                }
                catch (System.Exception e)
                {
                    Global.RO.Debug("Exception parsing native askdc client response using managed client ("+e.Message+").");
                }
            }
        }

        private byte []echoBytes=null;

        //PrepareForSignin should have been called at some point before this
        protected void SignInUser(XonlinepUser user, bool fIsMachine)
        {
            if (EnableOverlyVerboseOutput)
            {
                Global.RO.Debug("Making askdc request for principal: "+user.GetGamertag());
            }

            try
            {
                int maxTries=EmulateClientBehavior?MAX_KERB_RETRIES:1;
                for (; signinTryNumber<maxTries; ++signinTryNumber)
                {
                    if (EmulateClientBehavior)
                    {
                        TimeoutInMs=c_dwDefaultKerbRetryDelayInMilliSeconds[signinTryNumber];
                    }

                    System.DateTime requestStartTime=System.DateTime.Now;
                    try
                    {
                        //try normal request
                        if (SigninProgressCallback!=null)
                        {
                            if (!SigninProgressCallback(authContext, user, fIsMachine, false, ref echoBytes))
                            {
                                return;
                            }
                        }

                        BuildUserRequest(user, fIsMachine, echoBytes);
                        SendRecv("Askdc");

                        //verify
                        try
                        {
                            VerifyResponse();
                        }
                        catch (KerbErrException kee)
                        {
                            if (EnableOverlyVerboseOutput)
                            {
                                Global.RO.Debug("Got KerbError: "+kee.Message);
                            }

                            //preauth with echo retry may be needed
                            if (AutomaticallyRespondToEcho && kee.KerbErr==KerbErrCode.KDC_ERR_PREAUTH_REQUIRED && curTgt!=null)
                            {
                                uint echoByteCount=kcl_GetTGTEchoBytes(curTgt.tgtToken, echoBytes, 0);
                                echoBytes=new byte[echoByteCount];
                                kcl_GetTGTEchoBytes(curTgt.tgtToken, echoBytes, echoByteCount);

                                //try again using echo data this time
                                if (SigninProgressCallback!=null)
                                {
                                    if (!SigninProgressCallback(authContext, user, fIsMachine, true, ref echoBytes))
                                    {
                                        return;
                                    }
                                }
                                else if (echoByteCount==0) //not meant for us to handle if no echo data
                                {
                                    throw;
                                }

                                BuildUserRequest(user, fIsMachine, echoBytes);
                                SendRecv("Askdc");

                                VerifyResponse();
                            }
                            else
                            {
                                throw;
                            }
                        }

                        break;
                    }
                    catch (ServerTestFramework.Utilities.TimeoutException)
                    {
                        Global.RO.Warn("Askdc TimeoutException on attempt "+(signinTryNumber+1)+" of "+maxTries+" after "+(System.DateTime.Now-requestStartTime).TotalMilliseconds+"ms for "+(fIsMachine?"machine ":"user ")+user.GetGamertag());
                        if (signinTryNumber==maxTries-1) throw;
                    }
                }
            }
            catch
            {
                if (curTgt!=null)
                    curTgt.Dispose();
                curTgt=null;

                if(prevTgt != null)
                    prevTgt.Dispose();
                prevTgt=null;

                throw;
            }
        }

        /// <summary>
        /// Adds time to the ticket expiration time. Currently in Testnet, tickets
        /// expire after 30 minutes (I believe), which makes stress testing difficult.
        /// Use this to artificially add more time to the ticket.
        /// </summary>
        public bool AddToTicketTimeRemaining(int nSecsToAdd)
        {
            try
            {
                if (authContext.CombinedTgt==null)
                {
                    Global.RO.Error("AddToTicketTimeRemaining failed: no tgt context in auth data to work with.");
                    return false;
                }
                else
                {
                    DLL_AddToTicketTimeRemaining(
                        ServiceKeys.GetServiceKey(ServiceKeys.Key_KdcXboxCom),
                        authContext.CombinedTgt.tgtToken,
                        nSecsToAdd);
                    return true;
                }
            }
            finally
            {
                SpewKerbclientDebug();
            }
        }

        /// <summary>
        /// Decrypts the bytes that the askdc returned in an echo preauth.
        /// </summary>
        public static byte[] DecryptEchoBytes(byte []echoBytesFromServer)
        {
            byte []data=new byte[echoBytesFromServer.Length];
            Array.Copy(echoBytesFromServer, data, echoBytesFromServer.Length);

            byte []echoKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_AskdcEcho);

            try
            {
                XcCrypt2(XC_SERVICE_AES256_CIPHER, XC_SERVICE_DECRYPT,
                    echoKey, (uint)echoKey.Length,
                    new byte[16], 16,
                    data, (uint)data.Length,
                    new byte[0], 0);
            }
            finally
            {
                SpewKerbclientDebug();
            }

            return data;
        }

        /// <summary>
        /// Encrypts bytes to store in the askdc echo preauth.
        /// </summary>
        public static byte[] EncryptEchoBytes(byte []echoBytesToEncrypt)
        {
            byte []data=new byte[echoBytesToEncrypt.Length];
            Array.Copy(echoBytesToEncrypt, data, echoBytesToEncrypt.Length);

            byte []echoKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_AskdcEcho);

            try
            {
                XcCrypt2(XC_SERVICE_AES256_CIPHER, XC_SERVICE_ENCRYPT,
                    echoKey, (uint)echoKey.Length,
                    new byte[16], 16,
                    data, (uint)data.Length,
                    new byte[0], 0);
            }
            finally
            {
                SpewKerbclientDebug();
            }

            return data;
        }
    }
}
