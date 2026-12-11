using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;


namespace XkdcTest
{

    abstract public class TestBase_Xmacs : TestBase
    {
        // Use this for all output
        public Report ro = new Report("Xmacs");

        //static public AuthContext.ClientTypes   ClientType      = AuthContext.ClientTypes.Xenon;
        //static public bool                      IsXenonClient   = false;

        private AuthContext.ClientTypes     _ClientType;
        public bool                         ClientTypeInitialized = false;

        public bool                         DisableRetryBehaviour=false;

        public AuthContext.ClientTypes ClientType
        {
            get { return _ClientType; }
            set { _ClientType = value; ClientTypeInitialized = true; }
        }
        public bool IsXenonClient
        {
            get 
            {
                return ClientType == AuthContext.ClientTypes.Xenon;
            }
        }
        public bool IsPanoramaClient
        {
            get { return ClientType == AuthContext.ClientTypes.Panorama; }
        }

        public AuthContext.ClientTypes ParentClientType
        {
            get
            {
                TestNode cur=Parent;
                while (cur!=null)
                {
                    if (cur is XkdcTestBaseGroup)
                    {
                        return ((XkdcTestBaseGroup)cur).ParentClientType;
                    }

                    cur=cur.Parent;
                }

                throw new System.Exception("Could not find a XkdcTestBaseGroup parent node, so unable to determine client type");
            }
        }

        // Exceptions
        static protected ServerTestFramework.Utilities.TimeoutException E_NoResponse = new ServerTestFramework.Utilities.TimeoutException();
        static protected KerbErrException E_PrincipalUnknown = new KerbErrException(0x6);
        static protected KerbErrException E_PreauthFailed = new KerbErrException(0x18);
        static protected KerbErrException E_PreauthRequired = new KerbErrException(0x19);
        static protected KerbErrException E_WrongRealm = new KerbErrException(0x44);
        static protected KerbErrException E_TimeSkew = new KerbErrException(0x25);
        static protected KerbErrException E_TokenInvalid = new KerbErrException(0x1000);
        static protected KerbErrException E_TokenBanned = new KerbErrException(0x1001);
        static protected KerbErrException E_TokenUsageExceeded = new KerbErrException(0x1002);
        static protected KerbErrException E_ServiceUnavailable = new KerbErrException(0x1d);  // KDC_ERR_SVC_UNAVAILABLE
        static protected KerbErrException E_TokenInUse = new KerbErrException(0x1003);  // KDC_ERR_XBOX_TOKEN_IN_USE
       
        //static readonly protected ConsoleCertificate k_DefaultConsoleCert = new ConsoleCertificate();

        // Override the following members in your test
        //

        // Only applies for Xenon signins
        protected ConsoleCertificate consoleCert = new ConsoleCertificate();
        public bool UseXenonMacRequest2=true;

        // Should Xenon XMACS requests use the test key or the real key?
        private bool _bUseXmacsTestKey = false;
        protected bool bUseXmacsTestKeyUpdated = false;
        protected bool bUseXmacsTestKey
        {
            get
            {
                if (bUseXmacsTestKeyUpdated)
                    return _bUseXmacsTestKey;
                else
                    return XmacsClient.UseXmacsTestKey();
            }
            set
            {
                _bUseXmacsTestKey = value;
                bUseXmacsTestKeyUpdated = true;
            }
        }
        
        // If an exception is thrown, usually because of a test case with the wrong expected exception,
        // should we throw it up or swallow it?  For debugging test cases, swallowing it is useful.
        protected bool bContinueOnException = true;

        // Verbose output?  Useful for debugging tests and seeing what is going on.
        protected bool bVerbose = false;

        // List of created accounts, to allow us to verify them (by signing in to the ASKDC)
        // at a later point, and all at once.
        protected ArrayList createdAccounts = new ArrayList();

        //override default timeout value
        protected int OverrideTimeout=-1;

        protected void Fail(string format, params object[] args)
        {
            ro.Warn(format, args);
            ResultCode = TEST_RESULTS.FAILED;
        }

        protected XmacsClient DoRequest(XonlinepUser inputMachine)
        {
            return DoRequest(inputMachine, null, true);
        }

        protected XmacsClient DoRequest(XonlinepUser inputMachine, Exception expected)
        {
            return DoRequest(inputMachine, expected, true);
        }

        protected XmacsClient DoRequest(XonlinepUser inputMachine, Exception expected, bool bVerify)
        {
            if (!ClientTypeInitialized)
            {
                ClientType = ParentClientType;
            }
            AuthContext ctx = new AuthContext(ClientType);
            ctx.ConsoleCert = consoleCert;

            if (inputMachine == null)
            {
                // Set defaults for MachineUser in AuthContext
                XmacsClient.SetDefaults(ctx);
            }
            else
            {
                // Copy user, don't want to set just the pointer
                ctx.MachineUser = (XonlinepUser)inputMachine.Clone();
            }

            return DoRequest(ctx, expected, bVerify);
        }

        protected XmacsClient DoRequest(AuthContext ctx, Exception expected, bool bVerify)
        {
            if (ResultCode != TEST_RESULTS.FAILED)
                ResultCode = TEST_RESULTS.PASSED;

            // Set flag only if the test overrode it
            if (bUseXmacsTestKeyUpdated)
                ctx.UseXmacsTestKey = this.bUseXmacsTestKey;

            if (ctx.IsXenonConsole) //set serial number if desired
            {
                ctx.UseXenonMac2=UseXenonMacRequest2;
            }

            // We want manual setup
            XmacsClient xmacs = new XmacsClient(ctx, consoleCert, null, true);
            if (DisableRetryBehaviour) xmacs.EmulateClientBehavior=false;
            xmacs.TimeoutInMs = 2000;
            if (OverrideTimeout!=-1)
            {
                xmacs.TimeoutInMs=OverrideTimeout;
            }

            try
            {
                // Here we go

                if (bVerbose)
                {
                    if (ctx.IsPanorama)
                    {
                        ro.Debug("DoRequest for Realm={0}, Token={1}, PcId=0x{2}",
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            ctx.SponsorToken,
                            Hexer.tohex(ctx.PcId));
                    }
                    else
                    {
                        ro.Debug("DoRequest for Gamertag={0}, Key=0x{1}, Realm={2}",
                                 AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                                 Hexer.tohex(ctx.MachineUser.Key),
                                 AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm));
                    }
                }
                
                // Sign in
                xmacs.SignInXmacs();

                if (expected != null)
                {
                    if (ctx.IsXenonConsole)
                    {
                        ro.Warn("Unexpectedly succeeded for Gamertag={0}, Key=0x{1}, Realm={2}, CID=[{3:X},{4:X},{5:X},{6:X},{7:X}], Expected {8}",
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            consoleCert.ConsoleId[0], consoleCert.ConsoleId[1], consoleCert.ConsoleId[2],
                            consoleCert.ConsoleId[3], consoleCert.ConsoleId[4],
                            expected == null ? "<none>" : expected.Message);
                    }
                    else if (ctx.IsPanorama)
                    {
                        // MachineUser has nothing for Panorama. Since this succeeded, we 
                        // can use UsersMachine (the output) for the gamertag and key
                        ro.Warn("Unexpectedly succeeded for Gamertag={0}, Key=0x{1}, Realm={2}, Token={3}, PcId=0x{4}, Expected {5}",
                            AuthClientBase.BytesToString(ctx.UsersMachine.Gamertag),
                            Hexer.tohex(ctx.UsersMachine.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            ctx.SponsorToken,
                            Hexer.tohex(ctx.PcId),
                            expected == null ? "<none>" : expected.Message);
                    }
                    else
                    {
                        ro.Warn("Unexpectedly succeeded for Gamertag={0}, Key=0x{1}, Realm={2}, Expected {3}",
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            expected == null ? "<none>" : expected.Message);
                    }
                    if (!bContinueOnException)
                        throw new UnexpectedTestResultException("Test unexpectedly succeeded.");
                    else
                        ResultCode = TEST_RESULTS.FAILED;
                    return xmacs;
                }

                // Verify puid, gamertag, etc of (input machine, created machine)
                if (bVerify)
                {
                    VerifyMachine(ctx.MachineUser, ctx.UsersMachine);
                    if (ctx.IsPanorama)
                    {
                        ValueCheck.IsTrue(ctx.PassportTicket != null && ctx.PassportTicket.Length > 0, "passport ticket length");
                    }
                        
                }

                return xmacs;
            }
            catch(KerbErrException actual)
            {
                if (!(expected is KerbErrException) || (expected as KerbErrException != actual))
                {
                    if (ctx.IsXenonConsole)
                    {
                        ro.Warn("Got KerbErr {0} for Gamertag={1}, Key=0x{2}, Realm={3}, CID=[{4:X},{5:X},{6:X},{7:X},{8:X}], Expected {9}",
                            actual.KerbErr,
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            consoleCert.ConsoleId[0], consoleCert.ConsoleId[1], consoleCert.ConsoleId[2],
                            consoleCert.ConsoleId[3], consoleCert.ConsoleId[4],
                            expected == null ? "<none>" : expected.Message);
                    }
                    else if (ctx.IsPanorama)
                    {
                        ro.Warn("Got KerbErr {0} for Gamertag={1}, Key=0x{2}, Realm={3}, Token={4}, PcId=0x{5}, Expected {6}",
                            actual.KerbErr,
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            ctx.SponsorToken,
                            Hexer.tohex(ctx.PcId),
                            expected == null ? "<none>" : expected.Message);
                    }
                    else
                    {
                        ro.Warn("Got KerbErr {0} for Gamertag={1}, Key=0x{2}, Realm={3}, Expected {4}",
                            actual.KerbErr,
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            expected == null ? "<none>" : expected.Message);
                    }
                    if (!bContinueOnException)
                        throw new UnexpectedTestResultException("KerbErr not expected.", actual);
                    else
                        ResultCode = TEST_RESULTS.FAILED;
                }
            }
            catch(ServerTestFramework.Utilities.TimeoutException actual)
            {
                if (!(expected is ServerTestFramework.Utilities.TimeoutException))
                {
                    if (ctx.IsXenonConsole)
                    {
                        ro.Warn("Timed out for Gamertag={0}, Key=0x{1}, Realm={2}, CID=[{3:X},{4:X},{5:X},{6:X},{7:X}], ConsoleType=0x{8:X}",
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            consoleCert.ConsoleId[0], consoleCert.ConsoleId[1], consoleCert.ConsoleId[2],
                            consoleCert.ConsoleId[3], consoleCert.ConsoleId[4],
                            consoleCert.ConsoleType);
                    }
                    else if (ctx.IsPanorama)
                    {
                        ro.Warn("Timed out for Gamertag={0}, Key=0x{1}, Realm={2}, Token={3}, PcId=0x{4}",
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm),
                            ctx.SponsorToken,
                            Hexer.tohex(ctx.PcId));

                    }
                    else
                    {
                        ro.Warn("Timed out for Gamertag={0}, Key=0x{1}, Realm={2}",
                            AuthClientBase.BytesToString(ctx.MachineUser.Gamertag),
                            Hexer.tohex(ctx.MachineUser.Key),
                            AuthClientBase.BytesToString(ctx.MachineUser.KerberosRealm));
                    }

                    if (!bContinueOnException)
                        throw new UnexpectedTestResultException("Timeout not expected.", actual);
                    else
                        ResultCode = TEST_RESULTS.FAILED;
                }
            }
            catch(PassportException actual)
            {
                if (expected is PassportException)
                {
                    ro.Debug("[OK] " + actual.Message);
                }
                else
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    ro.Error("[ERR] " + actual.Message);
                    if (!bContinueOnException)
                        throw new UnexpectedTestResultException("Passport error not expected", actual);
                }
            }

            return xmacs;
        }

        /// <summary>
        /// Create machine, store results so we can verify later
        /// </summary>
        /// <param name="inputMachine"></param>
        /// <returns></returns>
        protected XmacsClient CreateToBeVerified(XonlinepUser inputMachine)
        {
            // Create account with XMACS
            XmacsClient xmacs = DoRequest(inputMachine);
            // Add to arraylist
            createdAccounts.Add(xmacs.Context);
            return xmacs;
        }

        /// <summary>
        /// Create machine, verify by signing in to ASKDC
        /// </summary>
        /// <param name="inputMachine"></param>
        /// <returns></returns>
        protected XmacsClient DoRequestVerify(XonlinepUser inputMachine)
        {
            // Create account with XMACS
            XmacsClient xmacs = DoRequest(inputMachine);

            Verify(xmacs.Context);
            return xmacs;
        }

        /// <summary>
        /// Create machine, verify result with a different input machine account, and sign in to ASKDC
        /// </summary>
        /// <param name="verifyMachine"></param>
        /// <param name="inputMachine"></param>
        /// <returns></returns>
        protected XmacsClient DoRequestVerify(XonlinepUser verifyMachine, XonlinepUser inputMachine)
        {
            // Create account with XMACS
            XmacsClient xmacs = DoRequest(inputMachine, null, false);

            VerifyMachine(verifyMachine, xmacs.Context.UsersMachine);
            Verify(xmacs.Context);
            return xmacs;
        }

        /// <summary>
        /// Verifies the created machine with the machine account info used to create it
        /// </summary>
        /// <param name="inputUser"></param>
        /// <param name="createdMachine"></param>
        protected void VerifyMachine(XonlinepUser inputUser, XonlinepUser createdMachine)
        {
            // Verify puid
            if (createdMachine==null || createdMachine.xuid==null)
            {
                throw new UnexpectedTestResultException("Failed to created machine.");
            }

            ValueCheck.IsTrue(createdMachine.xuid.qwUserID > 0, "createdMachine puid not zero");
            string inputName = AuthClientBase.BytesToString(inputUser.Gamertag);
            string createdName = AuthClientBase.BytesToString(createdMachine.Gamertag);

            if (IsXenonClient)
            {
                // Check Xenon gamertag
                ValueCheck.Test("inputUser.Gamertag and createdMachine.Gamertag", inputName, createdName);
                ValueCheck.IsTrue((createdMachine.xuid.qwUserID & 0xFA00000000000000) == 0xFA00000000000000, "createdMachine puid is xenon");
            }
            else if(IsPanoramaClient)
            {
                ValueCheck.IsTrue((createdMachine.xuid.qwUserID & 0xFB00000000000000) == 0xFB00000000000000, "createdMachine puid is pc");
            }
            else
            {
                // Check Xbox gamertag, begins with "SN."
                ValueCheck.Test("createdMachine.Gamertag and inputMachine.Gamertag", createdName, "SN." + inputName);
                ValueCheck.IsTrue((createdMachine.xuid.qwUserID & 0x0009000000000000) == 0x0009000000000000, "createdMachine puid is xbox");
            }

        }

        /// <summary>
        /// Verify all created accounts by signing into ASKDC
        /// </summary>
        protected void Verify()
        {
            foreach (AuthContext ctx in createdAccounts)
            {
                Verify(ctx);
            }
        }

        /// <summary>
        /// Verify created machine by signing into ASKDC
        /// </summary>
        /// <param name="ctx"></param>
        protected void Verify(AuthContext ctx)
        {
            // Sign in to ASKDC with this machine
            ro.Debug("Signing in to ASKDC...");
            try
            {
                AskdcClient askdc = new AskdcClient(ctx);
                if (DisableRetryBehaviour) askdc.EmulateClientBehavior=false;
                askdc.SignInAskdc();
            }
            catch (Exception e)
            {
                ro.Debug("ASKDC threw exception: " + e.Message);
                throw e;
            }
        }

        /// <summary>
        /// Compare 2 machines created by XMACS. Verify they are different, or the same.
        /// </summary>
        /// <param name="m1">Machine 1</param>
        /// <param name="m2">Machine 2</param>
        /// <param name="bMachinesEqual">Should the machines be equal (via a Reset call) 
        /// or different (via a Create call)?</param>
        protected void CompareMachines(XonlinepUser m1, XonlinepUser m2, bool bMachinesEqual)
        {
            if (m1 == null || m2 == null)
            {
                Fail("One of the machines being compared is null, this is unexpected and indicates a failed XMACS request");
                return;
            }

            // Check gamertag and key and puid
            bool bGt = ArrayEx.Compare(m1.Gamertag, m2.Gamertag);
            bool bKey = ArrayEx.Compare(m1.Key, m2.Key);
            bool bPuid = (m1.xuid.qwUserID == m2.xuid.qwUserID);

            if (bMachinesEqual && !bGt)
            {
                Fail("Machine gamertags don't match: m1=\"{0}\", m2=\"{1}\"", 
                     AuthClientBase.BytesToString(m1.Gamertag),
                     AuthClientBase.BytesToString(m2.Gamertag));
            }
            else if (!bMachinesEqual && bGt)
            {
                Fail("Machine gamertags match: m1=\"{0}\", m2=\"{1}\"", 
                     AuthClientBase.BytesToString(m1.Gamertag),
                     AuthClientBase.BytesToString(m2.Gamertag));
            }

            if (bMachinesEqual && !bPuid)
            {
                Fail("Machine puids don't match: m1=0x{0:X}, m2=0x{1:X}", 
                     m1.xuid.qwUserID,
                     m2.xuid.qwUserID);
            }
            else if (!bMachinesEqual && bPuid)
            {
                Fail("Machine puids match: m1=0x{0:X}, m2=0x{1:X}", 
                     m1.xuid.qwUserID,
                     m2.xuid.qwUserID);
            }            
            
            if (bKey)
            {
                Fail("Machine keys match, they should be different for both a Create and a Reset call");
            }
        }

        protected void VerifyDatabase(XmacsClient xmacs)
        {
            if (xmacs == null || xmacs.Context == null || xmacs.Context.UsersMachine == null)
            {
                Fail("Sign-in failed, unable to verify database");
                return;
            }

            XonlinepUser machine = xmacs.Context.UsersMachine;

            // Get row from uodb
            UodbTable dbtable = new UodbTable("t_machines", "bi_machine_puid");
            dbtable.SetConstraint("bi_machine_puid", machine.xuid.qwUserID);
            int count = UodbWS.ExecuteSQLSelect(dbtable);

            ro.Debug(dbtable.ToString());

            string gamertag = AuthClientBase.BytesToString(machine.Gamertag);
            int consoleType = 0;
            byte[] consolePartNum = new byte[11];
            if (xmacs.Context.IsXenonConsole)
            {
                consoleType = (int)ConsoleCertificate.BYTESWAP32(xmacs.Context.ConsoleCert.ConsoleType);
                consolePartNum = xmacs.Context.ConsoleCert.ConsolePartNumber;
            }
            if (xmacs.Context.ClientType == AuthContext.ClientTypes.Xbox)
            {
                // Our gamertag looks like "SN.000000000000" but it is stored without the 
                // "SN." prefix in the database.
                gamertag = gamertag.Substring(3);
            }

            if (count != 1)
                Fail("[VerifyDatabase] expected 1 row returned, got {0}", count);

            if ((long)machine.xuid.qwUserID != (long)dbtable.GetProperty("bi_machine_puid"))
                Fail("[VerifyDatabase] machine puid expected 0x{0:X}, got 0x{1:X}", 
                     machine.xuid.qwUserID, 
                     (ulong)dbtable.GetProperty("bi_machine_puid"));

            if (gamertag != (string)dbtable.GetProperty("vc_serial_num"))
                Fail("[VerifyDatabase] machine gamertag expected \"{0}\", got \"{1}\"", 
                     gamertag, 
                     (string)dbtable.GetProperty("vc_serial_num"));

            try
            {
                if (consoleType != (int)dbtable.GetProperty("i_cert_console_type"))
                    Fail("[VerifyDatabase] console type expected 0x{0:X}, got 0x{1:X}", 
                         consoleType, 
                         (int)dbtable.GetProperty("i_cert_console_type"));

                ValueCheck.TestAll("cert console part number", 
                                   consolePartNum,
                                   (byte[])dbtable.GetProperty("bin_cert_part_number"));
            }
            catch (KeyNotFoundException)
            {
                Fail("t_machines has not been updated to include the i_cert_console_type and bin_cert_part_number columns");
            }
        }


        // Setting override stuff
        //

        private Dictionary<string, SettingState> _ActiveSettings = null;

        protected void OverrideSetting(string settingName, string settingValue)
        {
            // Override it
            SettingState ss = Global.XEnv.OverrideSetting(
                "kdcsvc",                               // component (or ALL)
                "ALL",                                  // server (or ALL)
                settingName, 
                settingValue);

            // Store old value for later
            if (_ActiveSettings == null)
                _ActiveSettings = new Dictionary<string, SettingState>();
            _ActiveSettings[settingName] = ss;

            // Force the server to swallow setting
            System.Threading.Thread.Sleep(2000); //TODO: why does this sometimes fix the problem of the setting not being picked up?
            Suite.RefreshKDCsConfig();

            try
            {
                ConfigInfo ci = Global.XEnv.GetSettingFromServerProcess(
                    "kdcsvc",
                    Global.XEnv.GetServerListByInterface(xonline.common.config.Interface.kdcsvc)[0],
                    settingName,
                    true);
                if (ci.settingvalue != settingValue)
                {
                    ro.Warn("Unable to override setting {0} to {1}:\n{2}", settingName, settingValue, ci.ToString());
                }
            }
            catch (Exception e)
            {
                ro.Warn("Got non-fatal exception while trying to verify the server's config cache setting. Exception: \n{0}", e.ToString());
            }
        }

        protected void RevertSettingOverrides()
        {
            if (_ActiveSettings == null)
                return;
            foreach (KeyValuePair<string, SettingState> kvp in _ActiveSettings)
            {
                string settingName = kvp.Key;
                string oldValue = kvp.Value.oldvalue;
                bool wasOverridden = kvp.Value.wasoverriden;

                if (wasOverridden)
                {
                    Global.XEnv.OverrideSetting(
                        "kdcsvc",
                        "ALL",
                        settingName,
                        oldValue);
                }
                else
                {
                    Global.XEnv.DeleteOverrideSetting(
                        "kdcsvc",
                        "ALL",
                        settingName);
                }

                // Force server to swallow setting
                System.Threading.Thread.Sleep(1000); //TODO: why does this sometimes fix the problem of the setting not being picked up?
                Suite.RefreshKDCsConfig();
            }
        }


    }



}
