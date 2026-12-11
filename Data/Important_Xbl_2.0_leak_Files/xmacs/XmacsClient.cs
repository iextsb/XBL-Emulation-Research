using System;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using System.Xml;
using live.client;

namespace live.common.kdc
{
    class XmacsClient : AuthClientBase
    {
        /// <summary>
        /// Xenon constructor, allows for custom console certificates to be used
        /// </summary>
        /// <param name="ctx">AuthContext state</param>
        /// <param name="cert">Your own custom ConsoleCertificate. May be null.</param>
        /// <param name="ip">IP address of the XMACS server. May be null.</param>
        /// <param name="manualSetup">If false, use default values. If true, user will set all values.</param>
        public XmacsClient(AuthContext ctx, ConsoleCertificate cert, IPEndPoint ip, bool manualSetup)
            : base(ctx, ip, manualSetup)
        {
            authContext.ConsoleCert = cert;
            Initialize(ctx);
        }

        public XmacsClient(AuthContext ctx)
            : base(ctx, null, false)
        {
            Initialize(ctx);
        }

        private static object lockCreateToken = new object();
        //private static int SettingUseXmacsTestKey = -1;  // -1 uninitialized, 0=false, 1=true

        // This should only be set if you want to use the old console certificate format
        // instead of the new one.  The new one is in AuthContext and will always be
        // used by default, unless this member variable is set.
        public ConsoleCertificateOld ConsoleCertificateOldOverride = null;

        //By default we only make a single request and fail if that times out (after 5s by default).
        //Setting this will use timeout values (replacing TimeoutInMs) and retry timedout requests similar to how a real xbox/pc/etc client would do it.
        public bool EmulateClientBehavior = false;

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
        protected override void Initialize(AuthContext ctx)
        {
            // Default IP
            if (ipServer == null)
            {
                ipServer = live.common.Config.Current.GetIPEndPoint(XOService.KDCSvc);
            }

            // machine request
            if (ctx.MachineUser == null)
                ctx.MachineUser = new XonlinepUser();

            // Default cert
            if (ctx.IsXenonConsole && ctx.ConsoleCert == null)
            {
                // Use default one
                ctx.ConsoleCert = new ConsoleCertificate();
            }
        }

        /// <summary>
        /// Reset everything to valid default values. You should be able to sign in with 
        /// just these values.  Think of this as the most basic, simple, valid request possible.
        /// </summary>
        public static void SetDefaults(AuthContext ctx)
        {
            if (ctx.IsXenonConsole)
            {
                // Default cert
                if (ctx.IsXenonConsole && ctx.ConsoleCert == null)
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
            }
            else if (ctx.IsPanorama)
            {
                // The new AuthContext.PassportAuthenticate() will automatically create a 
                // new Passport user for you.  The DoS2 caches in xmacs and askdc 
                // necessitate this.
                //ctx.PassportMemberName = "kdctest@xboxtest.com";
                //ctx.PassportPassword   = "SuperSecret1";
                ctx.PcId = new byte[8];
                rand.NextBytes(ctx.PcId);
                if (ctx.SponsorToken == null) ctx.SponsorToken = "PPPPP-PPPPP-PPPPP-PPPPP-PPPPP";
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

            SetDefaults(ctx.MachineUser);
        }

        public static void SetDefaultsForClient(Xbox360Client client)
        {
            if (client.AuthContext.ConsoleCert == null)
            {
                // Use default one
                client.AuthContext.ConsoleCert = new ConsoleCertificate();
            }

            // XMACS Key - do we really want random?
            rand.NextBytes(client.AuthContext.MachineUser.Key);

            // set console cert then set machine user gamertag. important to do both.
            client.AuthContext.ConsoleCert.SetConsoleIdFromGamertag(client.Principal);
            BuildXenonConsolePrincipal(client.AuthContext.ConsoleCert.ConsoleId, client.AuthContext.MachineUser.Gamertag);

            SetDefaults(client.AuthContext.MachineUser);
            client.AuthContext.SetTitle(client.TitleId, 1, 1);

        }

        /// <summary>
        /// Set defaults for machine for Key, KerberosRealm, and Domain. 
        /// Does not set the gamertag since it depends on Xenon/Xbox.
        /// </summary>
        /// <param name="machine"></param>
        public static void SetDefaults(XonlinepUser machine)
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
        public void SignInXmacs()
        {
            //decrement uses left for limited machine on the same token (this is for informational purposes only)
            if (authContext.IsPCLimited)
            {
                if (authContext.LimitedMacsLeft > 0)
                    --authContext.LimitedMacsLeft;
            }

            //do request
            int maxTries = (EmulateClientBehavior ? MAX_KERB_RETRIES : 1);
            for (int curTry = 0; curTry < maxTries; ++curTry)
            {
                if (EmulateClientBehavior)
                {
                    TimeoutInMs = c_dwDefaultMACSRetryDelayInMilliSeconds[curTry];
                }

                System.DateTime requestStartTime = System.DateTime.Now;
                try
                {
                    BuildRequest();
                    SendRecv("Xmacs");
                    break;
                }
                catch (ServerTestFramework.Utilities.TimeoutException)
                {
                    Logging.WriteLine("Xmacs TimeoutException on attempt " + (curTry + 1) + " of " + maxTries + " after " + (System.DateTime.Now - requestStartTime).TotalMilliseconds + "ms");
                    if (curTry == maxTries - 1) throw;
                }
            }

            //
            VerifyResponse();
        }
        /*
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
        */
        /// <summary>
        /// Signs into the xmacs using a specific consoleID.
        /// </summary>
        /// <param name="machinePuid"></param>
        public void SignInXmacsWithConsoleID(string cid)
        {
            authContext.MachineUser.SetGamertag(cid);
            authContext.ConsoleCert = new ConsoleCertificate();
            authContext.ConsoleCert.SetConsoleIdFromGamertag(cid);

            SignInXmacs();
        }

        /// <summary>
        ///  Builds up an XMACS request based on the ClientType of the 
        ///  AuthContext
        /// </summary>
        public byte[] BuildRequest()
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
                if (authContext.IsPanorama)
                    BuildPanoramaRequest();

                else if (authContext.IsXenonConsole)
                    BuildXenonRequest();

                else
                    BuildXboxRequest();
            }
            catch (Exception)
            {
                tgtContext.Dispose();
                tgtContext = null;
                throw;
            }

            return packet;
        }


        private void BuildXboxRequest()
        {
            byte[] bytesTitleInfo = (byte[])authContext.TitleInfo;

            // Set up a default preauth list if none was provided
            uint[] preauthList = authContext.PreAuthListXmacs; //default here is same as askdc since internal code path is same-ish in kerbclient
            if (preauthList == null)
            {
                preauthList = new uint[] {
                    PreAuthType.KRB5_PADATA_COMPOUND_IDENTITY,
                    PreAuthType.KRB5_PADATA_PAC_REQUEST_EX,
                    PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                    PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                    PreAuthType.KRB5_PADATA_XBOX_ECHO,
                    PreAuthType.KRB5_PADATA_XBOX_PPA };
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
            int bSignConsoleCert;

            if (ConsoleCertificateOldOverride != null)
            {
                bytesConsoleCert = (byte[])ConsoleCertificateOldOverride;
                bSignConsoleCert = ConsoleCertificateOldOverride.bSignConsoleCertificate ? 1 : 0;
            }
            else
            {
                bytesConsoleCert = (byte[])authContext.ConsoleCert;
                bSignConsoleCert = authContext.ConsoleCert.bSignConsoleCertificate ? 1 : 0;
            }

            // Set up a default preauth list if none was provided
            uint[] preauthList = authContext.PreAuthListXmacs;
            if (preauthList == null)
            {
                preauthList = new uint[] {
                    PreAuthType.KRB5_PADATA_PAC_REQUEST_EX,
                    PreAuthType.KRB5_PADATA_ENC_TIMESTAMP,
                    PreAuthType.KRB5_PADATA_XBOX_CLIENT_VERSION,
                    PreAuthType.KRB5_PADATA_XENON_MAC_REQUEST };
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
                tgtContext.tgtToken);
        }

        private static object buildPanLock = new object();

        private void BuildPanoramaRequest()
        {
            // Get a Passport ticket for Panorama sign-ins automatically, but only if we 
            // need to and only if the user is not using manual setup. Presumably, only 
            // the KDC tests will use manual setup.
            if (authContext.PassportTicket == null || authContext.PassportSessionKey == null)
            {
                if (!isManualSetup)
                {
                    authContext.PassportAuthenticate();
                }
                else
                {
                    Logging.WriteLine("Your PassportTicket in authContext is null, maybe you want to call PassportAuthenticate()?");
                }
            }

            // Set up a default preauth list if none was provided
            uint[] preauthList = authContext.PreAuthListXmacs;
            if (preauthList == null)
            {
                preauthList = new uint[] {
                    PreAuthType.KRB5_PADATA_PC_ACCOUNT_CREATION,
                    PreAuthType.KRB5_PADATA_ENC_TIMESTAMP };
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
                    packet,
                    out packetLength,
                    tgtContext.tgtToken);
            }
        }

        internal void VerifyResponse(byte[] resp)
        {
            packetRecv = resp;
            packetRecvLength = resp.Length;
            VerifyResponse();
        }


        /// <summary>
        ///  Verifies the integrity of the response of the XMACS.
        /// </summary>
        public void VerifyResponse()
        {
            if (tgtContext == null)
                throw new FieldAccessException("The TgtContext is null. This can occur if BuildRequest was not called before calling VerifyResponse, or if BuildRequest encountered an exception.");

            try
            {
                if (authContext.IsPanorama)
                    VerifyPanoramaResponse();

                else if (authContext.IsXenonConsole)
                    VerifyXenonResponse();

                else
                    VerifyXboxResponse();
            }
            catch (COMException e)
            {
                if (KerbErr.IsKerbErr(e.ErrorCode))
                    throw new KerbErrException(e.ErrorCode, e);
                throw;

            }
            finally
            {
                tgtContext.Dispose();
                tgtContext = null;
            }

            // Result from XMACS will now be stored in the UsersMachine member.
            authContext.UsersMachine = new XonlinepUser();
            authContext.UsersMachine.ReadBytes(bytesMachineUser);

            // Update the realm to prepare for ASKDC sign in
            if (authContext.UsersMachine != null)
            {
                StringToBytes(authContext.UsersMachine.Domain, authContext.k_XboxKerberosRealm);

                // Upates from MACS.XBOX.COM to PASSPORT.NET
                StringToBytes(authContext.UsersMachine.KerberosRealm, authContext.k_PassportKerberosRealm);
            }

            isSignedIn = true;
        }


        private void VerifyXboxResponse()
        {
            DLL_VerifyMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }

        private void VerifyXenonResponse()
        {
            DLL_VerifyMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }

        private void VerifyPanoramaResponse()
        {
            DLL_VerifyPcMachine(
                    packetRecv,
                    packetRecvLength,
                    tgtContext.tgtToken,
                    bytesMachineUser); // out
        }


        public ulong GetMachinePuid()
        {
            // Gotta be signed in
            if (!authContext.IsSignedInXmacs)
                throw new Exception("Must be signed in to XMACS to get the machine puid");

            // Have we already retrieved the puid?
            if (authContext.UsersMachine.xuid.qwUserID != 0)
                return authContext.UsersMachine.xuid.qwUserID;

            /*
            // Talk to uodb to get the puid and store it in UsersMachine
            string gamertag = AuthClientBase.BytesToString(authContext.UsersMachine.Gamertag);
            ulong machinepuid = UodbWS.GetUserIDFromGamerTag(gamertag);
            authContext.UsersMachine.xuid.qwUserID = machinepuid;
            return machinepuid;
            */
            return 0;
        }
        /*
        public bool BanMachine()
        {
            ulong puid = GetMachinePuid();
            UodbTable dbtable = new UodbTable("t_machines", "bi_machine_puid");
            dbtable.SetConstraint("bi_machine_puid", puid);
            dbtable.SetProperty("dt_blocked_date", "2006-01-01 00:00:00.000");
            dbtable.SetProperty("dt_reset_date", "2006-01-01 00:00:00.000");
            int count = UodbWS.ExecuteSQLUpdate(dbtable);
            if (count != 1)
            {
                throw new Exception(string.Format("Failed to ban machine 0x{0:X}, ExecuteSQLUpdate returned {1}", puid, count));
            }
            return count == 1;
        }

        public bool MakeBetaMachine()
        {
            return MakeBetaMachine(0xFFFFFFFF);
        }

        public bool MakeBetaMachine(uint betaTitleId)
        {
            ulong puid = GetMachinePuid();
            UodbTable dbtable = new UodbTable("t_machines", "bi_machine_puid");
            dbtable.SetConstraint("bi_machine_puid", puid);
            dbtable.SetProperty("i_beta_title_id", betaTitleId);
            int count = UodbWS.ExecuteSQLUpdate(dbtable);
            if (count != 1)
            {
                throw new StfException("Failed to set beta title id 0x{0:X} on machine 0x{1:X}, ExecuteSQLUpdate returned {2}", betaTitleId, puid, count);
            }
            return count == 1;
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

            UodbTable dbtable = new UodbTable("t_vouchers", "bin_voucher_hash");
            dbtable.SetConstraint("bin_voucher_hash", hash);
            dbtable.SetProperty("i_use_count", useCount);
            dbtable.SetProperty("i_voucher_status_id", tokenStatus);
            int count = UodbWS.ExecuteSQLUpdate(dbtable);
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
        */

        /// <summary>
        /// Generate Xbox (not Xenon) serial # for gamertag.
        /// </summary>
        /// <returns></returns>
        public static string GenerateDevkitSerial()
        {
            // 12 byte string of numbers
            // Indices 8 and 9 should be "99", i.e.
            // ________99__

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 12; i++)
            {
                if (i == 8 || i == 9)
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
        public static string GenerateXenonPrincipal()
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
            for (int i = 3; i < principal.Length - 1; i++)
            {
                digit = principal[i] - '0';
                chksum += digit;
            }

            // Very last digit/byte/character is the checksum mod 10.
            principal[14] = (byte)((chksum % 10) + '0');

            // Convert to string, return
            return AuthClientBase.BytesToString(principal);
        }

        public static bool UseXmacsTestKey()
        {
            /*
            if(SettingUseXmacsTestKey == -1)
            {
                // Set default
                SettingUseXmacsTestKey = 0;

                // Overridden in XML file?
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
                                SettingUseXmacsTestKey = 1;
                            else if(boolvalue.ToLower() == "false" || boolvalue.ToLower() == "0")
                                SettingUseXmacsTestKey = 0;
                        }
                        Logging.WriteLine("INFO","UseXmacsTestKey={0} from XML file", SettingUseXmacsTestKey);
                    }
                }
            }
            */
            //return SettingUseXmacsTestKey > 0;
            return true;
        }
    }
}
