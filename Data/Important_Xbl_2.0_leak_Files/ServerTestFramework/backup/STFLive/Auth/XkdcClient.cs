using System;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Auth
{
    public class XkdcClient : AuthClientBase
    {
        //enables overly verbose output result
        public static bool EnableOverlyVerboseOutput = false;

        //Sets all implemented client behavioral emulation.
        public bool EmulateClientBehavior
        {
            set {EmulateClientRetryAndTimingBehavior=EmulateClientMultirequestBehavior=value;}
        }

        //We used to only make a single request and fail if that times out (after 5s by default).  Set this to true to go back to that old behaviour.
        //If this is true, then we will use timeout values (replacing TimeoutInMs) and retry timedout requests similar to how a real client would do it.
        public bool EmulateClientRetryAndTimingBehavior = true;

        //By default we just make a single request and return the result of that.
        //Setting this to true will make repeated requests for each service that returned as being on a different site until all services have been obtained.  Only the last request's result is stored though.
        public bool EmulateClientMultirequestBehavior = false;

        /// <summary>
        /// XKDC constructor.
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="ip">IP address of the XKDC server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public XkdcClient(AuthContext ctx, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            Initialize(ctx);
        }

        public XkdcClient(AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }

        /// <summary>
        /// Common constructor code to intialize various members and member of AuthContext
        /// </summary>
        protected override void Initialize(AuthContext ctx)
        {
            // Default IP
            if (ipServer == null)
            {
                ipServer = Global.XEnv.GetVirtualInterface(VirtualInterface.kdcsvc);
            }

            if ((ctx.IsXenonTitle || ctx.IsPanorama) && ctx.ServiceCtxXe == null)
            {
                ctx.ServiceCtxXe = new ServiceContextXe();
            }
            else if (!ctx.IsXenonTitle && ctx.ServiceCtxXbox == null)
            {
                ctx.ServiceCtxXbox = new ServiceContextXbox();
            }
        }

        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public static void SetDefaults(AuthContext ctx)
        {
            int i;

            // Normally the creation of this structure would go in Initialize(),
            // but I want to duplcate it here since it is quite possible
            // this XkdcClient object will be reused with different flags
            // set in the AuthContext.
            if ((ctx.IsXenonTitle || ctx.IsPanorama) && ctx.ServiceCtxXe == null)
            {
                ctx.ServiceCtxXe = new ServiceContextXe();
            }
            else if (!ctx.IsXenonTitle && ctx.ServiceCtxXbox == null)
            {
                ctx.ServiceCtxXbox = new ServiceContextXbox();
            }

            if (ctx.IsXenonTitle || ctx.IsPanorama)
            {
                // Prep Xenon

                ServiceContextXe sc = ctx.ServiceCtxXe;
                // Should set title info deep within CXoTest object.. ?
                sc.dwNumServices = 0;

                for (i = 0; i < sc.bServiceID3.Length; i++)
                {
                    sc.bServiceID3[i] = 0;          // XONLINE_INVALID_SERVICE
                    sc.hrServiceBytes3[i] = 1;      // S_FALSE
                }
                for (i = 0; i < sc.bServiceID4.Length; i++)
                {
                    sc.bServiceID4[i] = 0;          // XONLINE_INVALID_SERVICE
                    sc.hrServiceBytes4[i] = 1;      // S_FALSE
                }
                for (i = 0; i < sc.dwServiceID3.Length; i++)
                {
                    sc.dwServiceID3[i] = 0;         // XONLINE_INVALID_SERVICE
                    sc.hrServiceDwords3[i] = 1;     // S_FALSE
                }

                // Iterate through our desired requested services.  Place them
                // into either bServiceID3 or dwServiceID3 as appropriate.

                // PUIDs for machine and users should come from the TGT,
                // which isn't possible at the moment. 
                // TODO: do this in the DLL
                //sc.MachineID = ctx.CombinedTgt.MachineID
                //sc.MachineID = ctx.UsersMachine.xuid.qwUserID;

                // By default, we don't set services, let auto-discover do its thing.
                sc.wAutoDiscoverServices = 1;

            }
            else
            {
                // Prep Xbox

                // Should be all zeroes at this point
                ServiceContextXbox sc = ctx.ServiceCtxXbox;

                // Since we don't have auto-discover, we need to set some default services
                // to request.  
                sc.dwNumServices = 1;
                sc.dwServiceID1[0] = (uint)XOService.Signature_Server;

                // Rest are 0
                for (i = (int)sc.dwNumServices; i < sc.dwServiceID1.Length; i++)
                {
                    sc.dwServiceID1[i] = 0;         // XONLINE_INVALID_SERVICE
                    sc.hrService1[i] = 1;           // S_FALSE
                }

                // PUIDs for machine and users should come from the TGT,
                // which isn't possible at the moment. 
                // TODO: do this in the DLL
                //sc.MachineID = ctx.CombinedTgt.MachineID
                //sc.MachineID = ctx.UsersMachine.xuid.qwUserID;

            }
        }

        /// <summary>
        /// Helper function for setting up a Xenon TGS request
        /// </summary>
        /// <param name="services">Array of service ids to request. May be null.</param>
        /// <param name="bAutoDiscoverServices">True for auto-discover of services, false if they are explicitly requested</param>
        public void SetRequest(uint[] services, bool bAutoDiscoverServices)
        {
            SetRequest(services, bAutoDiscoverServices ? (ushort)1 : (ushort)0);
        }
        public void SetRequest(uint[] services, ushort autoDiscoverValue)
        {
            // Requires Xenon
            if (!authContext.IsXenonTitle && !authContext.IsPanorama)
                throw new Exception("AuthContext must be a Xenon client");

            // Set defaults, then override them with passed in params. This negates the non-manual setup,
            // as we don't want to reset the overridden values when we sign in.
            SetDefaults(authContext);
            isManualSetup = true;

            ServiceContextXe sc = authContext.ServiceCtxXe;
            sc.wAutoDiscoverServices = autoDiscoverValue;
            sc.FlowToken=authContext.FlowToken;
            if (services != null)
            {
                sc.dwNumServices = (uint)services.Length;
                int bIdx = 0;
                int dwIdx = 0;
                for (int i = 0; i < services.Length; i++)
                {
                    // TODO:
                    // Should we limit services in the byte array to under 32 or under 256?  In other words, 
                    // should we put services greater than 32 or greater than 256 in the DWORD array?
                    if (services[i] < 256 && bIdx < ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS_2)
                    {
                        if (bIdx < ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS) //first 32 block
                        {
                            sc.bServiceID3[bIdx] = (byte)services[i];
                            bIdx++;
                        }
                        else //last 96 block
                        {
                            sc.bServiceID4[bIdx-ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS] = (byte)services[i];
                            bIdx++;
                        }
                    }
                    else if (dwIdx < ServiceContextXe.XONLINE_MAX_DWORD_SERVICEIDS)
                    {
                        sc.dwServiceID3[dwIdx] = (uint)services[i];
                        dwIdx++;
                    }
                    else
                    {
                        // TODO:
                        // error, probably too many service ids >= 256
                        // What's the right action to take here?  Ignore?
                    }
                }
            }
        }

        /// <summary>
        /// Helper function for setting up a TGS request
        /// </summary>
        /// <param name="services">Array of service ids to request</param>
        public void SetRequest(uint[] services)
        {
            if (authContext.IsXenonTitle || authContext.IsPanorama)
            {
                SetRequest(services, false);
                return;
            }

            // Continue with Xbox request

            // Set defaults, then override them with passed in params. This negates the non-manual setup,
            // as we don't want to reset the overridden values when we sign in.
            SetDefaults(authContext);
            isManualSetup = true;

            ServiceContextXbox sc = authContext.ServiceCtxXbox;

            if (services != null)
            {
                if (services.Length > sc.dwServiceID1.Length)
                {
                    // TODO: need to implement ServiceContextXbox2 for this situation. Grumble.
                    // For now let's toss an exception
                    throw new Exception("You specified over 12 services for an Xbox request, this requires ServiceContextXbox2, which is not implemented yet");
                }
                sc.dwNumServices = (uint)services.Length;
                for (int i = 0; i < services.Length; i++)
                {
                    sc.dwServiceID1[i] = services[i];
                }
            }
        }

        /// <summary>
        /// Sign in to the XKDC server.
        /// </summary>
        public void SignInXkdc()
        {
            isSignedIn = false;

            // First make sure we have a valid combined TGT (from ASKDC)
            if (!authContext.IsSignedInAskdc)
            {
                AskdcClient askdc = new AskdcClient(authContext);
                askdc.EmulateClientBehavior=EmulateClientRetryAndTimingBehavior;
                askdc.SignInAskdc();
            }

            // Then set defaults if necessary
            if (!isManualSetup)
            {
                SetDefaults(authContext);
            }

            bool origIsManualSetup=isManualSetup;

            //do it
            XkdcResult lastResult=null;
            int maxTries=(EmulateClientRetryAndTimingBehavior?MAX_KERB_RETRIES:1);
            for (int curTry=0; curTry<maxTries; ++curTry)
            {
                if (EmulateClientRetryAndTimingBehavior)
                {
                    TimeoutInMs=c_dwDefaultKerbRetryDelayInMilliSeconds[curTry];
                }

                System.DateTime requestStartTime=System.DateTime.Now;
                try
                {
                    if (EmulateClientMultirequestBehavior) //make requests until we have all services
                    {
                        while (true)
                        {
                            //do a request
                            DoSignIn();
                            if (lastResult!=null && lastResult.ServiceHRs.Length>0 && lastResult.ServiceHRs[0]==1) //Note that we should never get told to try again for the first service in the list.
                            {
                                throw new Exception("Server did not return a success or explicit error code for first service ID previously requested: "+lastResult.ServiceIDs[0]);
                            }
                            lastResult=authContext.GetXkdcResult();

                            //check if we need to do another one, and set up for it if we do
                            uint []missingServices=new uint[authContext.ServiceCtxXe!=null?ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS+ServiceContextXe.XONLINE_MAX_DWORD_SERVICEIDS:ServiceContextXbox.XONLINE_LEGACY_MAX_NUMBER_SERVICE];
                            int numMissingServices=0;
                            for (int i=0; i<lastResult.NumServices; ++i)
                            {
                                if (lastResult.ServiceHRs[i]==1)
                                {
                                    missingServices[numMissingServices++]=lastResult.ServiceIDs[i];
                                }
                            }

                            if (numMissingServices>0)
                            {
                                SetRequest(missingServices);
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                    else //single request
                    {
                        DoSignIn();
                    }
                    break;
                }
                catch (ServerTestFramework.Utilities.TimeoutException)
                {
                    Global.RO.Warn("Xkdc TimeoutException on attempt "+(curTry+1)+" of "+maxTries+" after "+(System.DateTime.Now-requestStartTime).TotalMilliseconds+"ms");
                    if (curTry==maxTries-1) throw;
                }
                finally
                {
                    if (EmulateClientMultirequestBehavior)
                    {
                        isManualSetup=origIsManualSetup;

                        //TODO: fill in hr information somewhere from all the requests we just did?
                    }
                }
            }

            isSignedIn = true;
        }

        //performs the actual build+send+receive after everything has been set up
        protected void DoSignIn()
        {
            try
            {
                SignInXkdcXenon();
            }
            catch (COMException e)
            {
                if (KerbErr.IsKerbErr(e.ErrorCode))
                    throw new KerbErrException(e.ErrorCode, e);
                if ((uint)e.ErrorCode == 0xD000006D || (uint)e.ErrorCode == 0xC000006D)
                    throw new LogonException("Xkdc returned 0x{0:X}, UDP port is {1}", 
                        e.ErrorCode,
                        ((IPEndPoint)Context.Udp.udpSocket.LocalEndPoint).Port);
                throw;
            }
            finally
            {
                SpewKerbclientDebug();
            }
        }

        /// <summary>
        /// Sign in Xenon-style
        /// </summary>
        protected void SignInXkdcXenon()
        {
            //verbose output for what we're about to do
            if (EnableOverlyVerboseOutput)
            {
                Global.RO.Debug("Making xkdc request:");

                //build user list
                string usersString="";
                if (authContext.Users!=null)
                {
                    for (int i=0; i<authContext.Users.Length; ++i)
                    {
                        if (authContext.Users[i]!=null && authContext.Users[i].GetGamertag().Length>0)
                        {
                            if (usersString.Length!=0)
                            {
                                usersString+=", ";
                            }
                            usersString+="User["+i+"]="+authContext.Users[i].GetGamertag();
                        }
                    }
                }

                //spit out
                Global.RO.Debug("title="+string.Format("0x{0:X}, version {1}, flash {2}", authContext.TitleInfo.TitleId, authContext.TitleInfo.TitleVersion, authContext.TitleInfo.FlashVersion));
                Global.RO.Debug("machine="+string.Format("0x{0:X}", authContext.UsersMachine.xuid.qwUserID)+"  -  "+(usersString.Length>0?usersString:"No users"));

                ServiceContextXe sc=authContext.ServiceCtxXe;
                string services="Autodiscover="+sc.wAutoDiscoverServices;
                services+="  Services:";
                for (int s=0; s<ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS; ++s)
                {
                    if (sc.bServiceID3[s]!=0)
                    {
                        services+=" "+sc.bServiceID3[s];
                    }
                }
                for (int s=ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS; s<ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS_2; ++s)
                {
                    if (sc.bServiceID4[s-ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS]!=0)
                    {
                        services+=" "+sc.bServiceID4[s-ServiceContextXe.XONLINE_XE_MAX_BYTE_SERVICEIDS];
                    }
                }
                for (int s=0; s<ServiceContextXe.XONLINE_MAX_DWORD_SERVICEIDS; ++s)
                {
                    if (sc.dwServiceID3[s]!=0)
                    {
                        services+=" "+sc.dwServiceID3[s];
                    }
                }
                Global.RO.Debug(services);
            }

            // Set some stuff.  These are not used in the TGS anywhere that I know of, 
            // but it seems useful to set the field here.
            authContext.ServiceCtxXe.MachineID = authContext.UsersMachine.xuid.qwUserID;

            // Each new request should clear the ctNumNonces field, or else it will start 
            // trouncing memory by incrementing beyond the array.
            authContext.ServiceCtxXe.ctNumNonces = 0;

            // Store bytes 
            byte[] bytesTitleInfo = (byte[])authContext.TitleInfo;
            byte[] bytesServiceCtx = (byte[])authContext.ServiceCtxXe;

            // Set up a default preauth list if none was provided
            uint serviceRequestPerauthNumber=PreAuthType.KRB5_PADATA_XENON_SERVICE_REQUEST2;
            if (authContext.XenonPreauthVersion==5)
            {
                serviceRequestPerauthNumber=PreAuthType.KRB5_PADATA_XENON_SERVICE_REQUEST3;
            }

            uint []preauthList=authContext.PreAuthListXkdc;
            if (preauthList==null)
            {
                preauthList = new uint[] {
                    PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                    serviceRequestPerauthNumber };
            }

            // Build it
            packetLength = packet.Length;
            try
            {
                DLL_BuildXenonTgs(
                    bytesTitleInfo,
                    authContext.CombinedTgt.tgtToken,
                    preauthList,
                    (uint)preauthList.Length,
                    packet,
                    ref packetLength,
                    bytesServiceCtx
                    );
            }
            finally
            {
                SpewKerbclientDebug();
            }

            // Send and receive
            SendRecv("Xkdc");

            if (packetLength < 100)
            {
                Global.RO.Warn("SignInXkdcXenon: returned packet is {0} bytes long, this is too short", packetLength);
                return;
            }

            // Process it
            byte []sessionKeyFromTgt=new byte[16];
            try
            {
                DLL_VerifyXenonTgs(
                    authContext.CombinedTgt.tgtToken,
                    packetRecv,
                    packetRecvLength,
                    bytesServiceCtx,
                    sessionKeyFromTgt
                    );
            }
            finally
            {
                SpewKerbclientDebug();
            }

            // Retrieve Authdata from the encrypted and packed ticket inside the ServiceContext
            authContext.Authdata = GetAuthDataStruct(bytesServiceCtx);

            // Results from the TGS should be stored in the ServiceContext
            authContext.ServiceCtxXe.ReadBytes(bytesServiceCtx);

            //verbose result
            if (EnableOverlyVerboseOutput)
            {
                Global.RO.Debug("Got xkdc response:");
                bool fallbackToOldMethod=false;

                try
                {
                    long bytesUsed;
                    ServerTestFramework.LiveService.Auth.Asn.AsnValueBase asn=ServerTestFramework.LiveService.Auth.Asn.Compound.AsnValueParser.Parse(packetRecv, 0, packetRecvLength, out bytesUsed);
                    XkdcGenericReply reply=XkdcGenericReply.CreateFromAsnForClientType(asn, authContext.ClientType);
                    if (authContext.ServiceCtxXe!=null)
                    {
                        byte []site1SgKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_SG, "sg", "site1");
                        reply.Decrypt(sessionKeyFromTgt, site1SgKey, authContext.ServiceCtxXe.Nonce[0]);
                    }

                    Global.RO.Debug(reply.ToString());

                    if (reply.Output==null)
                    {
                        fallbackToOldMethod=true;
                        Global.RO.Debug("Managed client failed to decrypt response.");
                    }
                }
                catch (System.Exception e)
                {
                    fallbackToOldMethod=true;
                    Global.RO.Debug("Exception parsing native xkdc client response using managed client ("+e.Message+").");
                }

                if (fallbackToOldMethod)
                {
                    Global.RO.Debug("Falling back to old native verbose output.");
                    XkdcResult localresult=null;
                    if (authContext.ServiceCtxXe!=null) localresult=authContext.ServiceCtxXe.GetXkdcResult();
                    else if (authContext.ServiceCtxXbox!=null) localresult=authContext.ServiceCtxXbox.GetXkdcResult();

                    if (localresult!=null)
                    {
                        //services and overall sr
                        string servs="Overall sr"+string.Format("=0x{0:X}",localresult.ServiceHR)+".  "+(localresult.authData==null?"authData is null":"authData is set")+".  Service HRs:";
                        for (int s=0; s<localresult.ServiceIDs.Length; ++s)
                        {
                            if (localresult.ServiceIDs[s]!=0)
                            {
                                servs+="  "+localresult.ServiceIDs[s]+string.Format("=0x{0:X}",localresult.ServiceHRs[s]);
                            }
                        }
                        Global.RO.Debug(servs);

                        //user privilege bits and info
                        string userInfo="";
                        for (int userNum=0; userNum<4; ++userNum)
                        {
                            //privs
                            string privs="";

                            for (int privNum=0; privNum<=255; ++privNum)
                            {
                                int whichDword=privNum/32;
                                int whichBit=privNum%32;
                                bool offered=(localresult.Privileges[userNum, whichDword] & (1<<whichBit)) != 0;

                                if (offered)
                                {
                                    if (privs.Length>0) privs+=",";
                                    privs+=privNum;
                                }
                            }

                            if (privs.Length>0)
                            {
                                Global.RO.Debug("Privelege bits for user "+userNum+": "+privs);
                            }

                            //info
                            userInfo+=(userInfo.Length>0?",  ":"")+"User["+userNum+string.Format("] hr=0x{0:X}", localresult.UserHRs[userNum])+string.Format(" flags=0x{0:X}", localresult.UserFlags[userNum]);
                        }
                        Global.RO.Debug(userInfo);
                    }
                    else
                    {
                        Global.RO.Debug("No usable result returned from xkdc.");
                    }
                }
            }

            //Verify some common response properties
            int requestVersion=0;
            if (authContext.XenonPreauthVersion==5 && authContext.TitleInfo.OverrideDefaultServiceRequest!=0 && authContext.TitleInfo.OverrideDefaultServiceRequestVersion>=6) //v6+ request
            {
                requestVersion=authContext.TitleInfo.OverrideDefaultServiceRequestVersion;
            }
            else
            {
                requestVersion=authContext.XenonPreauthVersion;
            }
            bool gotTicket=(authContext.ServiceCtxXe.siteIPAddress.S_addr!=0);
            bool isAutoDiscover=(authContext.ServiceCtxXe.wAutoDiscoverServices!=0);
            AuthClientBase.VerifyXkdcResponseCommon(requestVersion, authContext.ServiceCtxXe.ServiceAddressPreauthVersion==6, gotTicket, authContext.ExpectXkdcServiceAddressFailed, authContext.ServiceCtxXe.hr, authContext.ServiceCtxXe.hrUser, isAutoDiscover, authContext.ExpectXkdcValidTicket);
        }

        protected Authdata_Base GetAuthDataStruct(byte[] bytesServiceCtx)
        {
            byte[] recvBuff = new byte[1024];  // 1024 is max ticket length, so AD should never be larger than this
            uint adSize = (uint)recvBuff.Length;
            ushort adVersionShort = 0;
            try
            {
                byte []site1SgKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_SG, "sg", "site1");

                DLL_GetAuthDataStruct(
                    site1SgKey,
                    bytesServiceCtx,
                    recvBuff,
                    out adSize,
                    out adVersionShort);

                // Determine version and create appropriate structure
                uint adVersion = (uint)adVersionShort;
                if (adVersion == 4)
                {
                    Authdata_Xenon2 ad = new Authdata_Xenon2();
                    ad.ReadBytes(recvBuff);
                    return (Authdata_Base)ad;
                }
                else if (adVersion == 3)
                {
                    Authdata_Xenon ad = new Authdata_Xenon();
                    ad.ReadBytes(recvBuff);
                    return (Authdata_Base)ad;
                }
                else if (adVersion == 2)
                {
                    Authdata_Xbox2 ad = new Authdata_Xbox2();
                    ad.ReadBytes(recvBuff);
                    return (Authdata_Base)ad;
                }
                else
                {
                    return null;
                }
            }
            catch (Exception)
            {
                // An exception here likely means we couldn't decrypt the ticket. This means that after
                // decrypting, the checksums didn't match.  I suspect this means when we don't successfully
                // log in -- thus, we don't get a valid ticket back (or a ticket we expect?  or any ticket at all?)
                // and it fails.  
                //Global.RO.Warn("GetAuthDataStruct failed");

                //Global.RO.Warn("Exception while calling DIGetAuthDataStruct(): " + e.Message);
            }
            finally
            {
                SpewKerbclientDebug();
            }
            return null;
        }


    }
}
