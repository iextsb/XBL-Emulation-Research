//This setup is shared by both the gateway test suite and the module test suite.

using System;
using System.Data.SqlClient;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;

namespace PirateSGTest
{
    public class SharedSetup
    {
        //configures a uri to point to the appropriate reflector and require passport auth.
        //the module on the reflector will need reloaded after this.
        public static void ConfigureUri(string path, bool authRequired)
        {
            ConfigureUri(path, authRequired, false, false);
        }

        public static void ConfigureUri(string path, bool authRequired, bool sslRequired)
        {
            ConfigureUri(path, authRequired, sslRequired, false);
        }

        public static void ConfigureUri(string path, bool authRequired, bool sslRequired, bool antiDosRequired)
        {
            ConfigureUri(path, authRequired, (authRequired ? "MBI" : null), sslRequired, antiDosRequired, false, false, 0, 0);
        }

        public static void ConfigureUri(string path, bool authRequired, string authLevel, bool sslRequired, bool antiDosRequired, 
            bool xuid, bool throttle, int halflife, int threshold)
        {
            //setup active auth module policy
            ActiveAuthHttpConfig.PolicyEntry policy=new ActiveAuthHttpConfig.PolicyEntry();
            policy.Path=path;
            if (authRequired)
            {
                policy.AuthRequired=true;
                policy.AuthPolicy = authLevel;
            }
        
            policy.SSLRequired = sslRequired;
            policy.AntiDOS = antiDosRequired;

            policy.RequiresXuid = xuid;
            policy.Throttle = throttle;
            policy.ThrottleHalflifeSeconds = halflife;
            policy.ThrottleThreshold = threshold;

            ConfigureUri(policy);
        }

        public static void ConfigureUri(ActiveAuthHttpConfig.PolicyEntry policy)
        {
            ConfigureUri(policy, false);
        }

        public static void ConfigureUri (ActiveAuthHttpConfig.PolicyEntry policy, Boolean allowPartialMatch)
        {
            ActiveAuthHttpConfig.SetPolicyEntry(policy);

#if GatewayTests
            AAGatewayTests.AAGatewayTestBase.MapFromGatewayToVirtualInterfaceDEPRECATED(policy.Path, 
                AAGatewayTests.AAGatewayTestBase.ReflectorVInterfaceName, true, allowPartialMatch);
#endif
        }

        //reloads the module/gateway
        public static void Reload()
        {
#if GatewayTests
            AAGatewayTests.AAGatewayTestBase.ConfigCacheRefresh();
            AAGatewayTests.AAGatewayTestBase.ConfigCacheRefreshModule();
            AAGatewayTests.AAGatewayTestBase.ReloadModule();
            AAGatewayTests.AAGatewayTestBase.ReloadWithFail();
            AAGatewayTests.AAGatewayTestBase.ReloadXrlscan();
#elif ModuleTests
            AAModuleSuite.AAModuleReload();
#else
            Global.RO.Fatal("Unknown aa test type.  You should define whether the tests are for the gateway or the module.");
#endif
        }

        /// <summary>
        /// The name of the host to connect to for SSL, also needs to match the cert on the machine.
        /// </summary>
        /// <remarks>
        /// MASSIVE TODO: find name of the activeauth box... and build request string based on that.
        /// This will only work on a hardcoded list until then.
        /// </remarks>
        public static string SSLHost
        {
            get
            {
#if GatewayTests
                return Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg_ssl).Address.ToString();
#elif ModuleTests
                if (Global.XEnv.GetEnv().ToLower()=="stressnet") return "s1xblaasgiis801.core.live";
                else if (Global.XEnv.GetEnv().ToLower()=="testnet") return "txxblsecuinh101.core.live";
                else if (Global.XEnv.GetEnv().ToLower()=="stressnet2") return "s2xblaasgiis801.core.live";
                else
                {
                    Global.RO.Warn("SSLHost: We are not coded for environment: "+Global.XEnv.GetEnv()+", so defaulting to stressnet1 server.");
                    return "S1XBLAASGIIS001.test.live";
                }
#else
                return "";
#endif
            }
        }

        /// <summary>
        /// The port to use when connecting to ActiveAuth with SSL.
        /// </summary>
#if ModuleTests
        public static readonly int SSLPort = 12346;
#else //GatewayTests
        public static int SSLPort
        {
            get
            {
                return Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg_ssl).Port;
            }
        }
#endif

        /// <summary>
        /// List of interfaces to the server.
        /// </summary>
        public static string[] ServerList
        {
            get
            {
#if ModuleTests
                return Global.XEnv.GetServerListByInterface(AAModuleSuite.IFDReflectorInterface);
#else //GatewayTests
                return Global.XEnv.GetServerListByInterface(xonline.common.config.Interface.authsg);
#endif
            }
        }

        #region NPDB

        /// <summary>
        /// Executes SQL against NPDB.
        /// </summary>
        /// <param name="sql">The SQL to execute.</param>
        public static void ExecuteSQL (string sql)
        {
            //Global.RO.Debug("ExecuteSQL:\n{0}", sql);
            StaticNpdb.ExecuteScalar(sql);
        }

        /// <summary>
        /// Executes SQL against NPDB.
        /// </summary>
        /// <param name="sql">The SQL to execute.</param>
        /// <returns>The first column of the first row returned.</returns>
        public static string ExecuteScalarSQL (string sql)
        {
            string ans = null;

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlDataReader reader;
                npdb.ReadData(sql, out reader);

                try
                {
                    if (reader.Read())
                    {
                        ans = reader.GetString(0);
                    }
                }
                finally
                {
                    reader.Close();
                }
            }
            finally
            {
                npdb.Close();
            }

            return ans;
        }

        #endregion
    }

    /// <summary>
    /// A utility class for Anti-DOS settings.
    /// </summary>
    public static class AntiDosSettingUtils
    {
        public const string TrackingThresholdSettingName = "aamodule_antidosTrackingThreshold";
        public const string ThrottlingThresholdSettingName = "aamodule_antidosThrottlingThreshold";
        public const string BlockingThresholdSettingName = "aamodule_antidosBlockingThreshold";
        public const string MaxRecordsToTrackSettingName = "aamodule_antidosMaxRecordsToTrack";
        public const string BanTimeInSecondsSettingName = "aamodule_antidosBanTimeInSeconds";
        public const string IpOverridesSettingName = "aamodule_antidosIpOverrides";

        private static string _Initial_TrackingThreshold;
        private static string _Initial_ThrottlingThreshold;
        private static string _Initial_BlockingThreshold;
        private static string _Initial_MaxRecordsToTrack;
        private static string _Initial_BanTimeInSeconds;
        private static string[] _Initial_IpOverrides;

        private static string _Current_TrackingThreshold;
        private static string _Current_ThrottlingThreshold;
        private static string _Current_BlockingThreshold;
        private static string _Current_MaxRecordsToTrack;
        private static string _Current_BanTimeInSeconds;

        public static string CurrentTrackingThreshold { get { return _Current_TrackingThreshold; } }
        public static string CurrentThrottlingThreshold { get { return _Current_ThrottlingThreshold; } }
        public static string CurrentBlockingThreshold { get { return _Current_BlockingThreshold; } }
        public static string CurrentMaxRecordsToTrack { get { return _Current_MaxRecordsToTrack; } }
        public static string CurrentBanTimeInSeconds { get { return _Current_BanTimeInSeconds; } }

        /// <summary>
        /// Saves the current setting state from the DB, should be used for group init so that 
        /// we may revert our changes.
        /// 
        /// Does not take into account setting overrides, they will pretty much invalidate the tests.
        /// </summary>
        public static void SaveInitial()
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            SqlCommand comm = npdb.CreateCommand();

            comm.CommandType = System.Data.CommandType.Text;
            comm.CommandText=String.Format(@"
Select vc_setting, vc_value from t_settings
where vc_setting in ('{0}', '{1}', '{2}', '{3}', '{4}')

Select count(*) from t_multisettings where vc_multisetting = '{5}'

Select vc_value from t_multisettings where vc_multisetting = '{5}'
", TrackingThresholdSettingName, ThrottlingThresholdSettingName, BlockingThresholdSettingName,
MaxRecordsToTrackSettingName, BanTimeInSecondsSettingName, IpOverridesSettingName);

            try
            {
                SqlDataReader reader;
                npdb.ReadData(comm, out reader);

                try
                {
                    while (reader.Read())
                    {
                        switch (reader.GetString(0))
                        {
                            case TrackingThresholdSettingName:
                                _Initial_TrackingThreshold = _Current_TrackingThreshold = reader.GetString(1);
                                break;

                            case ThrottlingThresholdSettingName:
                                _Initial_ThrottlingThreshold = _Current_ThrottlingThreshold = reader.GetString(1);
                                break;

                            case BlockingThresholdSettingName:
                                _Initial_BlockingThreshold = _Current_BlockingThreshold = reader.GetString(1);
                                break;

                            case MaxRecordsToTrackSettingName:
                                _Initial_MaxRecordsToTrack = _Current_MaxRecordsToTrack = reader.GetString(1);
                                break;

                            case BanTimeInSecondsSettingName:
                                _Initial_BanTimeInSeconds = _Current_BanTimeInSeconds = reader.GetString(1);
                                break;

                            default:
                                throw new UnexpectedTestResultException("This should not ever happen.");
                        }
                    }

                    // move to number of IP overrides
                    reader.NextResult();

                    reader.Read();
                    _Initial_IpOverrides = new string[reader.GetInt32(0)];

                    // move to IP override values
                    reader.NextResult();

                    for (int i = 0; i < _Initial_IpOverrides.Length; ++i)
                    {
                        reader.Read();
                        _Initial_IpOverrides[i] = reader.GetString(0);
                    }
                }
                finally
                {
                    reader.Close();
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        /// <summary>
        /// Applies the initial settings.
        /// </summary>
        public static void RevertToInitial ()
        {
            ApplySettings(_Initial_TrackingThreshold, _Initial_ThrottlingThreshold, _Initial_BlockingThreshold,
                _Initial_MaxRecordsToTrack, _Initial_BanTimeInSeconds, true, _Initial_IpOverrides);
        }

        /// <summary>
        /// Applies the settings in a random order to increase the chances that the order will cause a failure.
        /// </summary>
        public static void ApplySettings (string TrackingThreshold, string ThrottlingThreshold,
            string BlockingThreshold, string MaxRecordsToTrack, string BanTimeInSeconds, bool ClearIpOverrides,
            string[] IpOverrides)
        {
            uint[] order = Permute(6);
            string sql = "";

            if (TrackingThreshold == null) { TrackingThreshold = _Initial_TrackingThreshold; }
            if (ThrottlingThreshold == null) { ThrottlingThreshold = _Initial_ThrottlingThreshold; }
            if (BlockingThreshold == null) { BlockingThreshold = _Initial_BlockingThreshold; }
            if (MaxRecordsToTrack == null) { MaxRecordsToTrack = _Initial_MaxRecordsToTrack; }
            if (BanTimeInSeconds == null) { BanTimeInSeconds = _Initial_BanTimeInSeconds; }

            foreach (uint i in order)
            {
                switch (i)
                {
                    case 0:
                        if (TrackingThreshold != null && TrackingThreshold != _Current_TrackingThreshold)
                        {
                            sql += "Update t_settings set vc_value = '" + TrackingThreshold.Replace("'", "''") +
                                "' where vc_setting = '" + TrackingThresholdSettingName + "'\n";
                            _Current_TrackingThreshold = TrackingThreshold;
                        }
                        break;

                    case 1:
                        if (ThrottlingThreshold != null && ThrottlingThreshold != _Current_ThrottlingThreshold)
                        {
                            sql += "Update t_settings set vc_value = '" + ThrottlingThreshold.Replace("'", "''") +
                                "' where vc_setting = '" + ThrottlingThresholdSettingName + "'\n";
                            _Current_ThrottlingThreshold = ThrottlingThreshold;
                        }
                        break;

                    case 2:
                        if (BlockingThreshold != null && BlockingThreshold != _Current_BlockingThreshold)
                        {
                            sql += "Update t_settings set vc_value = '" + BlockingThreshold.Replace("'", "''") +
                                "' where vc_setting = '" + BlockingThresholdSettingName + "'\n";
                            _Current_BlockingThreshold = BlockingThreshold;
                        }
                        break;

                    case 3:
                        if (MaxRecordsToTrack != null && MaxRecordsToTrack != _Current_MaxRecordsToTrack)
                        {
                            sql += "Update t_settings set vc_value = '" + MaxRecordsToTrack.Replace("'", "''") +
                                "' where vc_setting = '" + MaxRecordsToTrackSettingName + "'\n";
                            _Current_MaxRecordsToTrack = MaxRecordsToTrack;
                        }
                        break;

                    case 4:
                        if (BanTimeInSeconds != null && BanTimeInSeconds != _Current_BanTimeInSeconds)
                        {
                            sql += "Update t_settings set vc_value = '" + BanTimeInSeconds.Replace("'", "''") +
                                "' where vc_setting = '" + BanTimeInSecondsSettingName + "'\n";
                            _Current_BanTimeInSeconds = BanTimeInSeconds;
                        }
                        break;

                    case 5:
                        if (ClearIpOverrides)
                        {
                            sql += "Delete from t_multisettings where vc_multisetting = '" +
                                IpOverridesSettingName + "'\n";
                        }

                        if (IpOverrides != null)
                        {
                            foreach (string ipor in IpOverrides)
                            {
                                sql += "Insert into t_multisettings (vc_multisetting, vc_value) values ('" +
                                    IpOverridesSettingName + "', '" + ipor.Replace("'", "''") + "')\n";
                            }
                        }
                        break;
                }
            }

            Global.RO.Debug("Setting update SQL:\n" + sql);

            SharedSetup.ExecuteSQL(sql);
        }

        /// <summary>
        /// Permutes the numbers 0 to num - 1.
        /// </summary>
        /// <param name="num">The number of items to permute.</param>
        /// <returns>The computed permutation.</returns>
        public static uint[] Permute (uint num)
        {
            uint[] arr = new uint[num];
            for (uint i = 0; i < num; ++i) { arr[i] = i; }
            Permute(arr, arr);
            return arr;
        }

        /// <summary>
        /// Permutes the given items, placing them into the permuted array.
        /// </summary>
        /// <param name="items">The items to permute.</param>
        /// <param name="permuted">The resulting permuted items.</param>
        public static void Permute (uint[] items, uint[] permuted)
        {
            if (items == null) { throw new ArgumentNullException("items"); }
            if (permuted == null) { throw new ArgumentNullException("permuted"); }

            if (items.Length != permuted.Length)
            {
                throw new ArgumentException("items and permuted must be the same length");
            }

            // copy items over, if needed
            if (items != permuted)
            {
                for (int i = 0; i < items.Length; ++i)
                {
                    permuted[i] = items[i];
                }
            }

            Random rand = new Random();

            for (int i = 0; i < items.Length - 1; ++i)
            {
                int num = i + rand.Next(items.Length - i);

                uint temp = permuted[i];
                permuted[i] = permuted[num];
                permuted[num] = temp;
            }
        }
    }
    // -- fuzzing helpers
    public class FuzzHelpers
    {
        //handles fuzzing the http request at the last minute
        public static void DataSendHandler(byte []inBytes, out byte []outBytes)
        {
            //copy the bytes first
            outBytes=(byte[])inBytes.Clone();

            //play with them
            int fuzzCount=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(3);
            if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<10) fuzzCount+=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(256);

            int fuzzChance=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100);

            if (fuzzChance<40) //40% chance to fuzz bytes
            {
                for (int i=0; i<fuzzCount; ++i)
                {
                    if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<75) // 75% of the time choose an typeable character, to improve our chances against xrlscan
                        outBytes[ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outBytes.Length)]=(byte)((byte)32+(byte)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(96));
                    else
                        outBytes[ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outBytes.Length)]=(byte)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(256);
                }
            }
            else if (fuzzChance<80) //40% chance to fuzz bits
            {
                for (int i=0; i<fuzzCount; ++i)
                {
                    outBytes[ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outBytes.Length)]^=(byte)(1<<ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(8));
                }
            }
        }

        //handles fuzzing http headers
        public static void BuildHeaderHandler(HttpClient.Request inReq, out HttpClient.Request outReq)
        {
            //copy the request first
            outReq=inReq.ShallowCloneWithDeepHeaders();

            //consolidate all standard headers into the generic header list first
            if (outReq.Host!=null)
            {
                outReq.OtherHeaders.AddFirst("Host: "+outReq.Host);
                outReq.Host=null;
            }
            if (outReq.UserAgent!=null)
            {
                outReq.OtherHeaders.AddFirst("User-Agent: "+outReq.UserAgent);
                outReq.UserAgent=null;
            }
            if (outReq.ContentLength!=null)
            {
                //fuzz content length value while we're at it
                string clString=outReq.ContentLength;
                if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<10) //10% chance
                {
                    if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<30) //30% chance of just nudging a little
                        clString=(int.Parse(clString)+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(200)-100).ToString();
                    else //70% change totally random number
                    {
                        if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<50) //50% gigantic
                            unchecked{clString=((long)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong()).ToString();}
                        else //50% chance sane
                            unchecked{clString=(((long)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong()%80000)-40000).ToString();}
                    }
                }
                outReq.OtherHeaders.AddFirst("Content-Length: "+clString);
                outReq.ContentLength=null;
            }
            if (outReq.Method!=null || outReq.URI!=null || outReq.Version!=null)
            {
                string mainHeader="";
                if (outReq.Method!=null) mainHeader+=outReq.Method + " ";
                if (outReq.URI!=null) mainHeader+=outReq.URI + " ";
                if (outReq.Version!=null) mainHeader+=outReq.Version;
                outReq.OtherHeaders.AddFirst(mainHeader);

                outReq.Method=null;
                outReq.URI=null;
                outReq.Version=null;
            }

            //mess with it
            if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<30) //30% we'll add a random extra header
            {
                outReq.OtherHeaders.AddLast(ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(0,32)+": "+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(0,64));
            }
            if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<40) //40% we'll rearrange some headers
            {
                int numRearrange=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(3)+1;
                for (int i=0; i<numRearrange; ++i)
                {
                    //pick a header at random, remove it, then add it back to the end
                    int headNum=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outReq.OtherHeaders.Count);
                    LinkedListNode<string> node=outReq.OtherHeaders.First;
                    for (int h=0; h<headNum; ++h)
                    {
                        node=node.Next;
                    }

                    outReq.OtherHeaders.Remove(node);
                    outReq.OtherHeaders.AddLast(node.Value);
                }
            }
            if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<20) //20% change to duplicate some headers
            {
                int numRearrange=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(2)+1;
                for (int i=0; i<numRearrange; ++i)
                {
                    //pick a header at random, remove it, then add it back to the end
                    int headNum=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outReq.OtherHeaders.Count);
                    LinkedListNode<string> node=outReq.OtherHeaders.First;
                    for (int h=0; h<headNum; ++h)
                    {
                        node=node.Next;
                    }

                    outReq.OtherHeaders.AddLast(node.Value);
                }
            }
            if (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(100)<20) //20% change to removes some headers
            {
                int numRearrange=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(2)+1;
                for (int i=0; i<numRearrange; ++i)
                {
                    //pick a header at random, remove it, then add it back to the end
                    int headNum=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(outReq.OtherHeaders.Count);
                    LinkedListNode<string> node=outReq.OtherHeaders.First;
                    for (int h=0; h<headNum; ++h)
                    {
                        node=node.Next;
                    }

                    outReq.OtherHeaders.Remove(node);
                }
            }
        }
    }

    /// <summary>
    /// Fuzz control gui.
    /// </summary>
    public class AASettingsGui : STFGui.Plugins.IPluginGui
    {
        public System.Windows.Forms.MenuItem GetNewMenu()
        {
            System.Windows.Forms.MenuItem baseMenu=new System.Windows.Forms.MenuItem("ActiveAuth");

            //do not fuzz by default
            System.Windows.Forms.MenuItem miFuzz=new System.Windows.Forms.MenuItem("Fuzz outgoing http requests", MenuChoice_FuzzHttp);
            miFuzz.Checked=false;
            baseMenu.MenuItems.Add(miFuzz);

            return baseMenu;
        }

        private void MenuChoice_FuzzHttp(object sender, EventArgs args)
        {
            System.Windows.Forms.MenuItem mi=(System.Windows.Forms.MenuItem)sender;
            mi.Checked=!mi.Checked;
            Global.RO.Info("Setting FuzzHttp="+mi.Checked);

            if (mi.Checked)
            {
                HttpClient.DataSendEvent+=FuzzHelpers.DataSendHandler;
                HttpClient.Request.BuildHeaderEvent+=FuzzHelpers.BuildHeaderHandler;
            }
            else
            {
                HttpClient.DataSendEvent-=FuzzHelpers.DataSendHandler;
                HttpClient.Request.BuildHeaderEvent-=FuzzHelpers.BuildHeaderHandler;
            }
        }

        #region IPluginGui Members

        public STFGui.Plugins.MainGuiHooks GuiHooks
        {
            get;
            set;
        }

        public System.Windows.Forms.TabPage GetNewTabPage ()
        {
            return null;
        }

        public void OnGuiShown ()
        {
        }

        #endregion
    };
}
