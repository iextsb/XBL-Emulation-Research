using System;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    public class XmacsClient : AuthClientBase
    {
        //static constructor, hook us up to callback for environment changes
        static XmacsClient()
        {
            Global.Singleton.EnvironmentChangedSuccessEvent+=EnvironmentChangedCallback;
            EnvironmentChangedCallback(null);
        }

        /// <summary>
        /// Xenon constructor, allows for custom console certificates to be used
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="cert">Your own custom ConsoleCertificate. May be null.</param>
        /// <param name="ip">IP address of the XMACS server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public XmacsClient (AuthContext ctx, ConsoleCertificate cert, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            authContext.ConsoleCert = cert;
            Initialize(ctx);
        }

        public XmacsClient (AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }

        public XmacsClient (MachineEditor medit)
            : base(new AuthContext(ClientTypeFromMachinePuid(medit.Id)), null, false)
        {
            Initialize(authContext);

            //set info for the machine
            string consoleId=medit.ConsoleId;
            authContext.MachineUser.SetGamertag(consoleId);
            authContext.ConsoleCert = new ConsoleCertificate();
            authContext.ConsoleCert.SetConsoleIdFromGamertag(consoleId);
        }

        private static object lockCreateToken = new object();

        //We used to only make a single request and fail if that times out (after 5s by default).  Set this to true to go back to that old behaviour.
        //If this is true, then we will use timeout values (replacing TimeoutInMs) and retry timedout requests similar to how a real client would do it.
        public bool EmulateClientBehavior = true;

        /// <summary>
        /// Return the console id, which is really the gamertag
        /// </summary>
        public string ConsoleId 
        {
            get 
            {
                if (Context == null || Context.MachineUser == null)
                    return null;
                // Gamertag is XE.nnnnnnnnnnnn, so strip off the "XE."
                return AuthClientBase.BytesToString(Context.MachineUser.Gamertag).Substring(3);
            }
        }

        /// <summary>
        /// Return the machine puid, which is only known after the account is created 
        /// </summary>
        public ulong MachinePuid 
        {
            get 
            {
                if (Context == null || Context.UsersMachine == null)
                    return 0;
                return Context.UsersMachine.xuid.qwUserID;
            }
        }

        /// <summary>
        /// Common constructor code to intialize various members and member of AuthContext
        /// </summary>
        protected override void Initialize (AuthContext ctx)
        {
            // Default IP
            if(ipServer == null)
            {
                ipServer = Global.XEnv.GetVirtualInterface(VirtualInterface.kdcsvc);
            }

            // machine request
            if(ctx.MachineUser == null)
                ctx.MachineUser = new XonlinepUser();

            // Default cert
            if(ctx.IsXenonConsole && ctx.ConsoleCert == null)
            {
                // Use default one
                ctx.ConsoleCert = new ConsoleCertificate();
            }

            //set a serial number so that we'll use request2 by default
            if (ctx.IsXenonConsole && ctx.ConsoleSerialNumber==null && ctx.UseXenonMac2)
            {
                ctx.ConsoleSerialNumber=ServerTestFramework.LiveService.Auth.Asn.Kerberos.PreauthXenonMacRequest2.GenerateRandomConsoleSerialNumber();
            }
        }

        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public static void SetDefaults (AuthContext ctx)
        {
            if(ctx.IsXenonConsole)
            {
                // Default cert
                if(ctx.IsXenonConsole && ctx.ConsoleCert == null)
                {
                    // Use default one
                    ctx.ConsoleCert = new ConsoleCertificate();
                }

                // XMACS Key - do we really want random?
                rand.NextBytes(ctx.MachineUser.Key);

                // XMACS Principal (gamertag), make a new one
                string principal = GenerateXenonPrincipal();
                // set console cert then set machine user gamertag. important to do both.
                ctx.ConsoleCert.SetConsoleIdFromGamertag(principal);
                BuildXenonConsolePrincipal(ctx.ConsoleCert.ConsoleId, ctx.MachineUser.Gamertag);

                //set a serial number so that we'll use request2 by default
                if (ctx.ConsoleSerialNumber==null && ctx.UseXenonMac2)
                {
                    ctx.ConsoleSerialNumber=ServerTestFramework.LiveService.Auth.Asn.Kerberos.PreauthXenonMacRequest2.GenerateRandomConsoleSerialNumber();
                }
            }
            else if(ctx.IsPanorama)
            {
                // The new AuthContext.PassportAuthenticate() will automatically create a 
                // new Passport user for you.  The DoS2 caches in xmacs and askdc 
                // necessitate this.
                //ctx.PassportMemberName = "kdctest@xboxtest.com";
                //ctx.PassportPassword   = "SuperSecret1";
                ctx.PcId               = new byte[8];
                rand.NextBytes(ctx.PcId);
                if (ctx.SponsorToken==null) ctx.SponsorToken = "PPPPP-PPPPP-PPPPP-PPPPP-PPPPP";
            }
            else
            {
                // XMACS Key - don't use random
                string key = "0xB274D292FE16A0175870DB617B02D0AD";
                ctx.MachineUser.Key = Hexer.unhex(key);

                // XMACS Principal (gamertag), make a new one
                string serial = GenerateDevkitSerial();
                AuthClientBase.StringToBytes(ctx.MachineUser.Gamertag, serial);
            }

            // Clear out results from last XMACS and ASKDC result, if any
            ctx.UsersMachine = null;
            ctx.CombinedTgt = null;

            SetDefaults(ctx.MachineUser);
        }

        /// <summary>
        /// Set defaults for machine for Key, KerberosRealm, and Domain. 
        /// Does not set the gamertag since it depends on Xenon/Xbox.
        /// </summary>
        /// <param name="machine"></param>
        public static void SetDefaults (XonlinepUser machine)
        {
            // XMACS Kerberos Realm
            AuthClientBase.StringToBytes(machine.KerberosRealm, "MACS.XBOX.COM");

            // XMACS Domain is null (is this important? need to overwrite ASKDC's stuff?)
            AuthClientBase.StringToBytes(machine.Domain, null);

            // Hmm, I saw this in kerbclient
            machine.xuid.qwUserID = 1;
        }

        public TgtContext tgtContext = null;
        private byte[] bytesMachineUser;

        /// <summary>
        /// Sign in to the XMACS server.  You should tweak the values in TitleInfo,
        /// machineUser, and consoleCert before calling this, if you want anything but 
        /// the default request.
        /// </summary>
        /// <returns></returns>
        public void SignInXmacs ()
        {
            //decrement uses left for limited machine on the same token (this is for informational purposes only)
            if (authContext.IsPCLimited)
            {
                if (authContext.LimitedMacsLeft>0)
                    --authContext.LimitedMacsLeft;
            }

            //do request
            int maxTries=(EmulateClientBehavior?MAX_KERB_RETRIES:1);
            for (int curTry=0; curTry<maxTries; ++curTry)
            {
                if (EmulateClientBehavior)
                {
                    TimeoutInMs=c_dwDefaultMACSRetryDelayInMilliSeconds[curTry];
                }

                System.DateTime requestStartTime=System.DateTime.Now;
                try
                {
                    BuildRequest();
                    SendRecv("Xmacs");
                    break;
                }
                catch (ServerTestFramework.Utilities.TimeoutException)
                {
                    Global.RO.Warn("Xmacs TimeoutException on attempt "+(curTry+1)+" of "+maxTries+" after "+(System.DateTime.Now-requestStartTime).TotalMilliseconds+"ms");
                    if (curTry==maxTries-1) throw;
                }
            }

            //
            VerifyResponse();
        }

        /// <summary>
        /// Signs into the xmacs using a specific machine puid.
        /// </summary>
        /// <param name="machinePuid"></param>
        public void SignInXmacsWithMachinePuid(ulong puid)
        {
            //look up machine gamertag for this puid
            string machGamerTag = UodbWS.LookupConsoleIDFromMachineID(puid);
            if (machGamerTag==null || machGamerTag.Length==0)
            {
                throw new System.Exception("Failed to look up machine gamertag for the puid " + puid);
            }

            //
            SignInXmacsWithConsoleID(machGamerTag);
        }

        /// <summary>
        /// Signs into the xmacs using a specific consoleID.
        /// </summary>
        /// <param name="machinePuid"></param>
        public void SignInXmacsWithConsoleID(string cid)
        {
            if (!authContext.IsSignedInXmacs)
            {
                SetDefaults(this.authContext);
                this.isManualSetup = true;
            }
            authContext.MachineUser.SetGamertag(cid);
            authContext.ConsoleCert = new ConsoleCertificate();
            authContext.ConsoleCert.SetConsoleIdFromGamertag(cid);

            SignInXmacs();
        }

        /// <summary>
        ///  Builds up an XMACS request based on the ClientType of the 
        ///  AuthContext
        /// </summary>
        public void BuildRequest()
        {
            isSignedIn = false;

            if (!isManualSetup && !authContext.IsSignedInXmacs)
            {
                SetDefaults(authContext);
            }

            tgtContext = new TgtContext();

            bytesMachineUser = (byte[])authContext.MachineUser;

            try
            {
                if(authContext.IsPanorama)
                    BuildPanoramaRequest();

                else if(authContext.IsXenonConsole)
                    BuildXenonRequest();

                else
                    BuildXboxRequest();
            }
            catch(Exception)
            {
                tgtContext.Dispose();
                tgtContext = null;
                throw;
            }
            finally
            {
                SpewKerbclientDebug();
            }
        }


        private void BuildXboxRequest()
        {
            byte[] bytesTitleInfo = (byte[])authContext.TitleInfo;

            // Set up a default preauth list if none was provided
            uint []preauthList=authContext.PreAuthListXmacs; //default here is same as askdc since internal code path is same-ish in kerbclient
            if (preauthList==null)
            {
                preauthList = new uint[] {
                    PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                    PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                    PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                    PreAuthType.KRB5_PADATA_XBOX_ECHO };
            }

            // Build it
            packetLength = packet.Length;
            DLL_BuildXboxMachine(
                bytesTitleInfo,         // in
                (byte[])authContext.MachineUser,       // in
                preauthList,
                (uint)preauthList.Length,
                packet,
                ref packetLength,
                tgtContext.tgtToken);
        }


        private void BuildXenonRequest()
        {
            byte[] bytesTitleInfo = (byte[])authContext.TitleInfo;

            byte[] bytesConsoleCert;
            int bSignConsoleCert=1;

            bytesConsoleCert = (byte[])authContext.ConsoleCert;

            //serialize serial number
            byte []serialNumber=null;
            if (authContext.UseXenonMac2)
            {
                if (authContext.ConsoleSerialNumber!=null)
                {
                    serialNumber=ServerTestFramework.Utilities.ByteEncoding.Instance.GetBytes(authContext.ConsoleSerialNumber);
                    if (serialNumber.Length!=12)
                    {
                        throw new System.Exception("Console serial number must be exactly 12 bytes.");
                    }
                }
                else //make one up
                {
                    serialNumber=ServerTestFramework.Utilities.ByteEncoding.Instance.GetBytes(ServerTestFramework.LiveService.Auth.Asn.Kerberos.PreauthXenonMacRequest2.GenerateRandomConsoleSerialNumber());
                }
            }
            else //just pass blank
            {
                serialNumber=new byte[12];
            }

            // Set up a default preauth list if none was provided
            uint []preauthList=authContext.PreAuthListXmacs;
            if (preauthList==null)
            {
                if (authContext.UseXenonMac2)
                {
                    preauthList = new uint[] {
                        PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                        PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                        PreAuthType.KRB5_PADATA_XENON_MAC_REQUEST2 };
                }
                else
                {
                    preauthList = new uint[] {
                        PreAuthType.KRB5_PADATA_PAC_REQUEST_EX,
                        PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                        PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                        PreAuthType.KRB5_PADATA_XENON_MAC_REQUEST };
                }
            }

            //
            packetLength = packet.Length;
            DLL_BuildXenonMachine(
                bytesConsoleCert,
                bSignConsoleCert,       // 1 or 0
                authContext.UseXmacsTestKey ? 1 : 0,
                bytesTitleInfo,         // in
                bytesMachineUser, // in
                preauthList,
                (uint)preauthList.Length,
                packet,
                ref packetLength,
                tgtContext.tgtToken,
                serialNumber);
        }

        private static object buildPanLock=new object();

        private void BuildPanoramaRequest()
        {
            // Get a Passport ticket for Panorama sign-ins automatically, but only if we 
            // need to and only if the user is not using manual setup. Presumably, only 
            // the KDC tests will use manual setup.
            if(authContext.PassportTicket == null || authContext.PassportSessionKey == null)
            {
                if(!isManualSetup)
                {
                    if (authContext.DefaultPcXmacsPreauth==2)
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

            // Set up a default preauth list if none was provided
            uint []preauthList=authContext.PreAuthListXmacs;
            if (preauthList==null)
            {
                if (authContext.DefaultPcXmacsPreauth==2)
                {
                    preauthList = new uint[] {
                        PreAuthType.KRB5_PADATA_PC_ACCOUNT_CREATION2,
                        PreAuthType.KRB5_PADATA_ENC_TIMESTAMP };
                }
                else
                {
                    preauthList = new uint[] {
                        PreAuthType.KRB5_PADATA_PC_ACCOUNT_CREATION,
                        PreAuthType.KRB5_PADATA_ENC_TIMESTAMP };
                }
            }

            // Build it
            packetLength = packet.Length;

            lock (buildPanLock)
            {
                DLL_BuildPcMachineRequest(
                    authContext.PassportTicket,
                    authContext.PassportTicket != null ? authContext.PassportTicket.Length : 0,
                    authContext.PcId,
                    authContext.PcId != null ? authContext.PcId.Length : 0,
                    authContext.SponsorToken,
                    authContext.PassportSessionKey,
                    authContext.PassportSessionKey != null ? authContext.PassportSessionKey.Length : 0,
                    authContext.k_PcMachineName,        // pc.@xbox.com
                    authContext.k_XboxKerberosRealm,    // xbox.com
                    authContext.k_MacsKerberosRealm,    // macs.xbox.com
                    preauthList,
                    (uint)preauthList.Length,
                    authContext.UseXmacsTestKey,
                    packet,
                    out packetLength,
                    tgtContext.tgtToken);
            }
        }


        /// <summary>
        ///  Verifies the integrity of the response of the XMACS.
        /// </summary>
        public void VerifyResponse ()
        {
            if(tgtContext == null)
                throw new FieldAccessException("The TgtContext is null. This can occur if BuildRequest was not called before calling VerifyResponse, or if BuildRequest encountered an exception.");

            try
            {
                if(authContext.IsPanorama)
                    VerifyPanoramaResponse();

                else if(authContext.IsXenonConsole)
                    VerifyXenonResponse();

                else
                    VerifyXboxResponse();
            }
            catch(COMException e)
            {
                if(KerbErr.IsKerbErr(e.ErrorCode))
                    throw new KerbErrException(e.ErrorCode, e);
                throw;

            }
            finally
            {
                SpewKerbclientDebug();

                tgtContext.Dispose();
                tgtContext = null;
            }

            // Result from XMACS will now be stored in the UsersMachine member.
            authContext.UsersMachine = new XonlinepUser();
            authContext.UsersMachine.ReadBytes(bytesMachineUser);

            // Update the realm to prepare for ASKDC sign in
            if(authContext.UsersMachine != null)
            {
                StringToBytes(authContext.UsersMachine.Domain, authContext.k_XboxKerberosRealm);

                // Upates from MACS.XBOX.COM to PASSPORT.NET
                StringToBytes(authContext.UsersMachine.KerberosRealm, authContext.k_PassportKerberosRealm);
            }

            isSignedIn = true;
        }


        private void VerifyXboxResponse ()
        {
            DLL_VerifyMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }

        private void VerifyXenonResponse ()
        {
            DLL_VerifyMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }

        private void VerifyPanoramaResponse ()
        {
            DLL_VerifyPcMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }

        private static AuthContext.ClientTypes ClientTypeFromMachinePuid(ulong puid)
        {
            if ((puid&0xfa00000000000000) == 0xfa00000000000000)
            {
                return AuthContext.ClientTypes.Xenon;
            }
            else if ((puid&0xfb00000000000000) == 0xfb00000000000000)
            {
                return AuthContext.ClientTypes.Panorama;
            }
            else
            {
                return AuthContext.ClientTypes.Xbox;
            }
        }

        public ulong GetMachinePuid()
        {
            // Gotta be signed in
            if (!authContext.IsSignedInXmacs)
                throw new Exception("Must be signed in to XMACS to get the machine puid");

            // Have we already retrieved the puid?
            if (authContext.UsersMachine.xuid.qwUserID != 0)
                return authContext.UsersMachine.xuid.qwUserID;

            // Talk to uodb to get the puid and store it in UsersMachine
            string gamertag = AuthClientBase.BytesToString(authContext.UsersMachine.Gamertag);
            ulong machinepuid = UodbWS.GetUserIDFromGamerTag(gamertag);
            authContext.UsersMachine.xuid.qwUserID = machinepuid;
            return machinepuid;
        }

        public static bool ResetToken(string token, int useCount, int tokenStatus, bool bDeleteUseAccounts)
        {
            // token:
            //   "nnnnn-nnnnn-nnnnn-nnnnn-nnnnn"
            // status:
            //   0 valid
            //   1 invalid
            //   2 banned

            // First convert string token to hash
            byte[] hash = Ppa.CalculateVoucherSha(token);

            string cmd = String.Format(
                "update t_vouchers set i_use_count={0}, i_voucher_status_id={1} where bin_voucher_hash=0x{2}",
                useCount, tokenStatus, Hexer.tohex(hash));
            int count = TokendbWS.ExecuteSQLNonQuery(cmd, BitConverter.ToInt64(hash, 0));
            if (count < 1)
            {
                throw new StfException("Failed to update voucher token {0}, ExecuteSQLUpdate returned {1}", token, count);
            }

            // Delete rows in t_pc_accounts that use this voucher?  This is how the 
            // use_count is actually trcked, the i_use_count field is never decremented.
            if (bDeleteUseAccounts)
            {
                UodbTable dbtable2 = new UodbTable("t_pc_accounts", "bin_voucher_hash");
                dbtable2.SetConstraint("bin_voucher_hash", hash);
                count = UodbWS.ExecuteSQLDelete(dbtable2);
                // we may delete 0, 1, or more.. can't check anything.
            }

            return true;
        }


        /// <summary>
        /// Generate Xbox (not Xenon) serial # for gamertag.
        /// </summary>
        /// <returns></returns>
        public static string GenerateDevkitSerial ()
        {
            // 12 byte string of numbers
            // Indices 8 and 9 should be "99", i.e.
            // ________99__

            StringBuilder sb = new StringBuilder();
            for(int i = 0; i < 12; i++)
            {
                if(i == 8 || i == 9)
                {
                    sb.Append("9");
                }
                else
                {
                    int n = rand.Next(10);
                    sb.Append(n.ToString());
                }
            }
            System.Diagnostics.Debug.Assert(sb.Length == 12, "xbox devkit serial string length");
            return sb.ToString();
        }

        /// <summary>
        /// Generate Xenon (not Xbox) principal for gamertag. This is an encoded version of the
        /// console id, which is a 5 byte array with a 4 bit checksum on the end. Thus the 
        /// principal is a bit tricky to generate correctly.
        /// </summary>
        /// <returns></returns>
        public static string GenerateXenonPrincipal ()
        {
            // First generate a totally random 5 byte array
            byte[] id = new byte[5];
            rand.NextBytes(id);

            // Encode to a string (as byte array). The checksum will be wrong.
            byte[] principal = new byte[15];
            AuthClientBase.BuildXenonConsolePrincipal(id, principal);

            // Calculate correct checksum
            int chksum = 0;
            int digit = 0;
            for(int i = 3; i < principal.Length - 1; i++)
            {
                digit = principal[i] - '0';
                chksum += digit;
            }

            // Very last digit/byte/character is the checksum mod 10.
            principal[14] = (byte)((chksum % 10) + '0');

            // Convert to string, return
            return AuthClientBase.BytesToString(principal);
        }

        //returns whether to use the real or test xmacs key by default
        public static bool UseXmacsTestKey ()
        {
            if (GlobalOverrideUsingXmacsTestKey!=-1)
            {
                return GlobalOverrideUsingXmacsTestKey>0;
            }
            else if (XmlOverrideUseXmacsTestKey==-1) //need to check xml
            {
                XmlOverrideUseXmacsTestKey=-2;

                // Check if overriden in xml
                // Sample: <setting name=UseXmacsTestKey value=1 />
                XmlElement el = Global.GetEnvironmentSettingsGroup();
                if(el != null)
                {
                    string xpath = "//setting[@name=\"UseXmacsTestKey\"]";
                    XmlElement elSetting = el.SelectSingleNode(xpath) as XmlElement;
                    if(elSetting != null)
                    {
                        string boolvalue = elSetting.GetAttribute("value").ToLower();
                        if(boolvalue != null)
                        {
                            if(boolvalue.ToLower() == "true" || boolvalue.ToLower() == "1")
                                XmlOverrideUseXmacsTestKey=1;
                            else if(boolvalue.ToLower() == "false" || boolvalue.ToLower() == "0")
                                XmlOverrideUseXmacsTestKey=0;
                            Global.RO.Info("UseXmacsTestKey={0} from XML file", XmlOverrideUseXmacsTestKey);
                        }
                    }
                }
            }

            if (XmlOverrideUseXmacsTestKey>=0)
            {
                return XmlOverrideUseXmacsTestKey>0;
            }

            return  (ncipherIsPresent?false:true);
        }

        //-1 = use default, 0 = don't use, 1 = use.  -2 = already checked xml and use default
        public static int GlobalOverrideUsingXmacsTestKey=-1;
        private static int XmlOverrideUseXmacsTestKey=-1;

        private static bool ncipherIsPresent=true; //whether we have ncipher in the current environment

        //called when the environment changes
        private static void EnvironmentChangedCallback(string name)
        {
            if (Global.CurrentEnvironment==null || Global.CurrentEnvironment.NpdbIp==null || Global.CurrentEnvironment.NpdbIp.Length==0) //change to empty environment
            {
                Global.RO.Debug("XmacsClient: No environment set, so defaulting to the real key.");
                ncipherIsPresent=true;
                return;
            }

            //normal environment change
            try
            {
                bool currentNcipherSetting=Global.XEnv.GetBoolSetting("kdcsvc_xmacs_useNCipher");
                if (currentNcipherSetting!=ncipherIsPresent)
                {
                    ncipherIsPresent=currentNcipherSetting;

                    if (GlobalOverrideUsingXmacsTestKey==-1)
                    {
                        Global.RO.Debug("XmacsClient: Default is now the "+(ncipherIsPresent?"Real":"Test")+" key, based on kdcsvc_xmacs_useNCipher.");
                    }
                }
            }
            catch (System.Exception e)
            {
                if (GlobalOverrideUsingXmacsTestKey==-1)
                {
                    Global.RO.Warn("XmacsClient: Unable to determine if ncipher is present, so assuming that it is.  Exception:\n"+e);
                }
                ncipherIsPresent=true;
            }
        }
    }
}
