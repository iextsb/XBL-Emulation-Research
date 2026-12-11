using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml.Linq;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.LiveInfo;

using xonline.common.config;

namespace Hive.Functional
{
    ///<HighLevel>
    ///The goal of this test plan is define the test coverage for the LIVE HIVE. Included you will find API descriptions, a test matrix, and signoff criteria.
    ///
    ///<b>What is LIVE HIVE?</b>
    ///Thought of as a LIVE Registry, the Xbox LIVE Hive stores client configuration settings that affect symbolic references to online resources, and various knobs that change a client's behavior towards Live. Clients call into a GetClientConfig API that returns relevant values based on the context in which they are requested. Currently this is targeted exclusively towards the Xbox 360. 
    ///
    ///<b>How it works?</b>
    ///The HIVE is a fairly simple concept. The HIVE contains a settings table exists in NPDB, the table name is t_live_registry_settings. 
    ///
    /// <center>
    ///    <Table>
    ///        <tr align="center" bgcolor="#FFFFF0">
    ///            <td>guid_setting</td>
    ///            <td>vc_environment</td>
    ///            <td>vc_client_config</td>
    ///            <td>si_build</td>
    ///            <td>si_qfe</td>
    ///            <td>ti_beta_machine</td>
    ///            <td>vc_setting</td>
    ///            <td>vc_value</td>
    ///        </tr>
    ///        <tr>
    ///           <td>954ed4c9-9a5c-494d-b116-6fa72dd5ee81</td>	
    ///           <td>testnet</td>
    ///           <td>xenon</td>
    ///           <td>NULL</td>
    ///           <td>NULL</td>
    ///           <td>0	</td>
    ///           <td>AdCenterUri</td>	
    ///           <td>http://mfs.msn-int.com/mfs/mfs.aspx</td>
    ///        </tr>
    ///    </Table>
    ///</center>
    ///
    ///GetLiveConfig only has one input value, and that is the config name. The config name is used to gather up all the settings that need to be sent back. The frontdoor code walks through all of the rows in the table and builds a cache for each config name it sees. When a client makes a request, a simple lookup and return is done on the passed in config name. 
    ///
    ///The plan is to put in place some code that picks up on changes and flushes the cache so that the new settings are always available.
    ///
    ///The returned item is a string of name=value pairs.
    ///
    ///Setting1=foo
    ///Setting2=bar
    ///</HighLevel>
    ///<Goals>
    /// •	Verify that requesting info for a specific config name returns only the info for that config name.
    /// •	Verify that sending invalid data will not cause and problems.
    /// •	Verify that database changes are picked up and cached automatically.
    /// •	Verify that performance meets minimum requirements.
    ///</Goals>
    ///<NonGoals>
    /// •	Test NPDB
    ///</NonGoals>
    ///<Implementation>
    ///    <code>
    ///     // GetLiveConfigRequest
    ///     public class GetLiveConfigRequest : XRLObject2
    ///     {
    ///         [WireInfoAttribute(Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH*XOn.UTF8_MULT)]
    ///         public ushort confignameLen;
    ///
    ///         [WireInfoAttribute(SizeParam="confignameLen", Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH)]
    ///         public string configname;
    ///
    ///         public override string Xrl
    ///         {
    ///             get { return "/stfd/getliveconfig.ashx"; }
    ///         }
    ///     }
    ///
    ///     // GetLiveConfigResponse
    ///     public class GetLiveConfigResponse: XRLObject2
    ///     {
    ///         public uint configLen;
    ///
    ///         [WireInfoAttribute(SizeParam="configLen")]
    ///         public string config;
    ///     }
    ///    </code>
    ///    <code>
    ///     public static GetLiveConfigResponse GetLiveConfig(IClient _client, 
    ///                                                         XblUser _user, 
    ///                                                         string _configType)
    ///     {
    ///         GetLiveConfigRequest request = new GetLiveConfigRequest();
    ///         GetLiveConfigResponse response = new GetLiveConfigResponse();
    ///
    ///         request.configname = _configType;
    ///
    ///         uint hr = SendRequest(_client, _user, request, response);
    ///         Throw.IfXErrFailed(hr);
    ///
    ///         return response;
    ///     }
    ///     </code>
    ///</Implementation>
    ///
    public class Doc
    {
    }

    public class HiveTestNode: TestNode
    {
        public ulong MachinePuid;

        public virtual void Setup() {}
        public virtual void Cleanup() {}

        public override void PreRun()
        {
            MachinePuid=MachineEditor.CreateNew().Id;
            Global.RO.Debug("MachinePuid=0x{0}", MachinePuid);

            Setup();
        }

        public override void PostRun()
        {
            Cleanup();
        }

        public XRLGetLiveConfig CreateXRL(string client)
        {
            XRLGetLiveConfig xrl=new XRLGetLiveConfig();
            xrl.Request.configname=client;
            xrl.Slot.machinePuid=MachinePuid;
            xrl.SetClientVersion(2, 0, 0, 0);
            xrl.SetBetaGroupFlag(false);

            return xrl;
        }

        public static void ExecuteXrl(XRLGetLiveConfig xrl)
        {
            if (!xrl.Execute())
            {
                throw new UnexpectedTestResultException("XRLGetLiveConfig error response: "+xrl.ErrorStatusMessage);
            }
        }

        public static void ExecuteXrlExpectingFailure(XRLGetLiveConfig xrl, uint hrError)
        {
            if (xrl.Execute())
            {
                throw new UnexpectedTestResultException("XRLGetLiveConfig unexpectedly succeeded.");
            }

            if (xrl.XErr!=hrError)
            {
                throw new UnexpectedTestResultException("XRLGetLiveConfig failed with the wrong error.  Expected "+Global.XErrToString(hrError)+" but got "+Global.XErrToString(xrl.XErr));
            }
        }
    };

    [TestGroup]
    public class LiveHive : TestNode
    {
        public override void OneTimeSetup()
        {
            //add the setting
            string[] sharedConfigs = {"Test1", 
                                         "Test2", 
                                         "Test3", 
                                         "Test5", 
                                         "TestGen1", 
                                         "TestGen2", 
                                         "TestGen3", 
                                         "TestGen4", 
                                         "TestGen5", 
                                         "Multi", 
                                         "Special", 
                                         "dummy", 
                                         "V2WIQHB1QBX84WLRRSHL5T7SXF9F1YFPLU6SNLMYEO6MUNOBN5J9E243V4KC9WZS", //64 Chars
                                         "V2WIQHB1QBX84WLRRSHL5T7SXF9F1YFPLU6SNLMYEO6MUNOBN5J9E243V4KC9WZST", // 65 Chars
                                         "BuildQfeTest", 
                                         "BuildQfeBetaTest"};
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            String env = xonline.common.config.Config.Environment;
            string sql = "";
            string sql2 = "";

            foreach (string config in sharedConfigs)
            {
                sql += "INSERT INTO t_multisetting_overrides (vc_environment, vc_component, i_site_id, vc_server, vc_multisetting, vc_value) " +
                       "VALUES ('" + env + "', 'ALL', -1, 'ALL', 'liveinfo_allowed_shared_config_names', '" + config + "') \n";
                sql2 += "DELETE FROM t_multisetting_overrides WHERE vc_value = '" + config + "'";
            }

            npdb.IssueCommand(sql2);
            if (0 != npdb.IssueCommand(sql))
            {
                Global.RO.Debug(sql);
            }
            else
            {
                Global.RO.Error(sql);
            }

            //force the component to pick up the change
            Global.XEnv.ExecuteXmgmtCommand("liveinfo", "e :liveinfo configcacherefresh");
        }

        /// <summary>
        /// BVT that verifies that a result is returned from GetLiveConfig. A normal console will
        /// call the GetLiveConfig with just the 'Xenon' parameter. That is exactly what this test
        /// does, the difference is that this will end up pulling up the results for the 'Xenon'
        /// config rather than the results for 'Xenon.Build.QFE' which is what the server actually
        /// requests using the console auth data. While this test case does not validate a real-world
        /// scenario, it provides functional validation that the service is responsive.
        /// <b>Sean is so fun.</b>
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     BVT: A request is made with no Build or QFE Number
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does no validation, it only verifies that a response is returned.
        ///     </section>
        /// </remarks>
        [TestCase, Description("BVT verifies that a result is returned from GetLiveConfig")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(0)]
        public class P_Xenon : HiveTestNode
        {
            public override void Run()
            {
                XRLGetLiveConfig xrl=CreateXRL("xenon");
                ExecuteXrl(xrl);
                Global.RO.Debug("config:\n"+xrl.Response.config);
            }
        }

        /// <summary>
        /// Deeper BVT that really verifies that all of the different configurations in 
        /// an envrionment are valid, rather than just verifying that a response is
        /// returned.
        ///
        /// This test goes through the database, and finds the config names for all
        /// of the current configs. It then calls GetLiveConfig with each of those
        /// configs and compares the result to what it expects. If a value is incorrect
        /// it will spit it out so the tester can investigate.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made to any of the currently loaded configs returns the
        ///     correct result.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does not follow the standard that the xenon console will use to
        ///     call GetLiveConfig, which is Xenon.Build.QFE. This test only validates that
        ///     the main roots are valid and the results are correct.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that all config names in the database return the correct data")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(0)]
        public class P_GetLiveConfigBvt : HiveTestNode
        {
            public override void Run()
            {
                Utils.EmptyConfigDatabase();
                Utils.FillConfigDatabase(10, "TestGen1", 50);
                Utils.FillConfigDatabase(10, "TestGen2", 50);
                Utils.FillConfigDatabase(10, "TestGen3", 50);
                Utils.FillConfigDatabase(10, "TestGen4", 50);
                Utils.FillConfigDatabase(10, "TestGen5", 50);
                Utils.ReloadLiveRegistry();

                List<string> configNames = Utils.GetAllConfigNames();

                //
                // Loop through each of the config names and check that
                // the values match the expected
                //
                foreach(string name in configNames)
                {
                    Global.RO.Info("Validating: " + name);

                    XRLGetLiveConfig xrl=CreateXRL(name);
                    ExecuteXrl(xrl);

                    if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                    {
                        Global.RO.Success("Verified HIVE for [{0}]", name);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                    }
                }
            }

            public override void Cleanup()
            {
                Utils.EmptyConfigDatabase("", "TestGen1");
                Utils.EmptyConfigDatabase("", "TestGen2");
                Utils.EmptyConfigDatabase("", "TestGen3");
                Utils.EmptyConfigDatabase("", "TestGen4");
                Utils.EmptyConfigDatabase("", "TestGen5");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that configuration names are not case sensitive. Just in case in the
        /// future someone fat-fingers XenOn instead of xenon into the database we need
        /// to be 100% sure that it will make no difference in the result that is returned
        /// when the xenon configuration is requested.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made to any of to a loaded configuration with
        ///     incorrect case should result in the case-insensitive result to be returned.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does not follow the standard that the xenon console will use to
        ///     call GetLiveConfig, which is Xenon.Build.QFE. This test only validates that
        ///     the main roots are valid and the results are correct.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Requests the most used configname[xEnOn] case insensitive and verifies that the results match expected values.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_Request_Case : HiveTestNode
        {
            public override void Run()
            {
                XRLGetLiveConfig xrl=CreateXRL("xEnOn");
                ExecuteXrl(xrl);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", xrl.Request.configname);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", xrl.Request.configname));
                }
            }
        }

        /// <summary>
        /// Validates that a more realistic usage of the Hive works as expected. Normally
        /// there will be more than a handful of settings in the hive for any given configuration. 
        /// This test will setup 1000 individual settings of length 30 and then request them and 
        /// verify that the result matches what was inserted.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made using the configuration name that has ~1000 
        ///     settings returns a valid result that contains each of those settings.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does not follow the standard that the xenon console will use to
        ///     call GetLiveConfig, which is Xenon.Build.QFE. This test only validates that
        ///     the main roots are valid and the results are correct.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Fills the database with settings, and then requests that large number of settings.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Request_Large_Num_Settings : HiveTestNode
        {
            public override void Run()
            {
                string name = "Multi";
                Utils.EmptyConfigDatabase("", "Multi");

                for (int i = 1; i <= 1000; i *= 5)
                {
                    Utils.FillConfigDatabase(i, name, 30);
                    Utils.ReloadLiveRegistry();

                    XRLGetLiveConfig xrl=CreateXRL(name);
                    ExecuteXrl(xrl);

                    if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP))
                    {
                        Global.RO.Success("Verified HIVE for [{0}], {1} Settings", name, i);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}], {1} Settings", name, i));
                    }
                }
            }
            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Multi");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that a configuration that has settings that contains one of the escape
        /// characters is returned with the correct values escaped.
        ///
        /// For example:
        ///     If the setting were- Test=^awesome
        ///     The result that comes back should be- Test=^^awesome
        ///         Basically the escape character ^ is used to escape the
        ///         ^ that is in the orignal setting.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made using the configuration name that contains
        ///     a valid escape character is returned with the escape character escaped so that
        ///     the client can read it.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does not follow the standard that the xenon console will use to
        ///     call GetLiveConfig, which is Xenon.Build.QFE. This test only validates that
        ///     the main roots are valid and the results are correct.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that a cofiguration that has escape charaters in it, is correctly handled.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Escaped_Char_Request : HiveTestNode
        {
            public override void Run()
            {
                string name = "Special";

                Utils.EmptyConfigDatabase(name, name);
                Utils.AddConfigDatabaseSetting(name, "foo=bar;foo2=ba^r;", name, xonline.common.config.Config.Environment);
                Utils.ReloadLiveRegistry();

                //
                // Loop through each of the config names and check that
                // the values match the expected
                //
                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrl(xrl);
                string configString = xrl.Response.config;

                Global.RO.Info("Actual: {0}", configString);
                Global.RO.Info("Expected: Special=foo^=bar^;foo2^=ba^^r^;;");

                if (configString == "Special=foo^=bar^;foo2^=ba^^r^;;")
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Special");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with an invalid configuration name
        /// the correct error code is returned.
        ///
        /// The correct failure code is
        /// <code>8015C101: XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG</code>
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with an invalid (not setup) configuration
        ///     name fails with the correct/expected error code.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Makes the call for a config set that does not exist")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Bad_Request : HiveTestNode
        {
            public override void Run()
            {
                string name = "IDontExist";

                //
                // Make sure no settings exist with the IDontExist config name
                //
                Utils.EmptyConfigDatabase("", name);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with an empty configuration name
        /// the correct error code is returned.
        ///
        /// The correct failure code is
        /// <code>8015C101: XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG</code>
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with an empty configuration
        ///     name fails with the correct/expected error code.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Makes the call with no config name set, or just a null terminator")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Empty_Request : HiveTestNode
        {
            public override void Run()
            {
                XRLGetLiveConfig xrl=CreateXRL("");
                ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with an configuration string that
        /// is exactly the maximum size (64), nothing breaks.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration string that is
        ///     the maximum length allowed still returns valid results that can be
        ///     verified.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Makes the call with a string that is exactly witin the allowed buffer.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Long_Request_64 : HiveTestNode
        {
            public override void Run()
            {
                string name = "V2WIQHB1QBX84WLRRSHL5T7SXF9F1YFPLU6SNLMYEO6MUNOBN5J9E243V4KC9WZS";
                Utils.FillConfigDatabase(10, name, 50);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrl(xrl);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.EmptyConfigDatabase("", "V2WIQHB1QBX84WLRRSHL5T7SXF9F1YFPLU6SNLMYEO6MUNOBN5J9E243V4KC9WZS");
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with an configuration string that
        /// is exactly one over the maximum size (64), an exception is thrown.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration string that is
        ///     the maximum length allowed plus one fails with an exception being
        ///     thrown.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Makes the call with a string that is exactly one more than the allowed buffer.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        [Ignore("Currently XRLScan is set to limit the request size to 66 (2 byte length + 64 char string) so this just returns a 404")]
        public class N_Long_Request_65 : HiveTestNode
        {
            public override void Run()
            {
                string name = "V2WIQHB1QBX84WLRRSHL5T7SXF9F1YFPLU6SNLMYEO6MUNOBN5J9E243V4KC9WZST";


                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
                //NOTE: This test assumes that i_max_content_length in t_xrl_virtual_interface_mappings is 64.
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with a congfiguration that has an
        /// expected result that is exactly 5000 characters a valid result is returned.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration whose expected
        ///     result is exactly 5000 characters gets back all 5000 characters and the
        ///     values retured match the ones in the database.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Fills in the database with configName Test1 that should return a string of exactly 5000 length")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_5000_Char_result : HiveTestNode
        {
            public override void Run()
            {
                string name = "Test1";
                int length = 5000;

                // This should build a series of settings that
                // when retrieved will be exactly 5000 characters.
                Utils.EmptyConfigDatabase("", "Test1");
                Utils.FillConfigDatabase(length / 100, name, 100);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Info("Config Length:" + configString.Length);
                Global.RO.Debug(configString);

                if (configString.Length != length)
                {
                    throw new UnexpectedTestResultException("Resp.config.Length was not = " + length + ". Retuned length was " + configString.Length);
                }

                if (!Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP))
                {
                    throw new UnexpectedTestResultException("Response settings verification failed.");
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Test1");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with a congfiguration that has an
        /// expected result that is exactly 29,999 characters a valid result is returned.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration whose expected
        ///     result is exactly 29,999 characters gets back all 29,999 characters and the
        ///     values retured match the ones in the database.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     The maximum value for the length of the return string is 30,000.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Fills in the database with configName Test2 that should return a string of exactly 29999 length")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_29999_Char_result : HiveTestNode
        {
            public override void Run()
            {
                string name = "Test2";
                int length = 29999;

                // This should build a series of settings that
                // when retrieved will be exactly 29999 characters.
                Utils.RemoveConfigDatabaseSetting("", name);
                Utils.FillConfigDatabase(299, name, 100);//29900
                Utils.FillConfigDatabase(1, name, 94);//29994
                Utils.AddConfigDatabaseSetting("a", "10", name, xonline.common.config.Config.Environment); //a=10

                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl = CreateXRL(name);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Info("Config Length:" + configString.Length);
                Global.RO.Debug(configString);

                if (configString.Length != length)
                {
                    throw new UnexpectedTestResultException("Resp.config.Length was not = " + length + ". Retuned length was " + configString.Length);
                }
                else if (!Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP))
                {
                    throw new UnexpectedTestResultException("Response settings verification failed.");
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Test2");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with a congfiguration that has an
        /// expected result that is exactly 30,000 characters a valid result is returned.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration whose expected
        ///     result is exactly 30,000 characters gets back all 30,000 characters and the
        ///     values retured match the ones in the database.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     The maximum value for the length of the return string is 30,000.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Fills in the database with configName Test3 that should return a string of exactly 30000 length")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_30000_Char_result : HiveTestNode
        {
            public override void Run()
            {
                string name = "Test3";
                int length = 30000;

                // This should build a series of settings that
                // when retrieved will be exactly 29999 characters.
                Utils.RemoveConfigDatabaseSetting("", name);
                Utils.FillConfigDatabase(length / 100, name, 100);

                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Info("Config Length:" + configString.Length);
                Global.RO.Debug(configString);

                if (configString.Length != length)
                {
                    throw new UnexpectedTestResultException("Resp.config.Length was not = " + length + ". Retuned length was " + configString.Length);
                }
                else if (!Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP))
                {
                    throw new UnexpectedTestResultException("Response settings verification failed.");
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Test3");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with a congfiguration that has an
        /// expected result that is exactly 30,001 characters an exception is thrown.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration whose expected
        ///     result is exactly 30,001 fails due to an exception being thrown.
        ///     </scenarios>
        /// 
        ///     <section name="Notes">
        ///     The maximum value for the length of the return string is 30,000.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Fills in the database with configName Test3 that should fail because the string is 1 byte too long")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_30001_Char_result : HiveTestNode
        {
            public override void Run()
            {
                string name = "Test2";

                // This should build a series of settings that
                // when retrieved will be exactly 29999 characters.
                Utils.RemoveConfigDatabaseSetting("", name);
                Utils.FillConfigDatabase(299, name, 100); //29900
                Utils.FillConfigDatabase(1, name, 64); //29964
                Utils.AddConfigDatabaseSetting("a", "0123456789012345678901234567890123", name, xonline.common.config.Config.Environment); //a=0123456789012345678901234567890123;

                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Test2");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that when calling GetLiveConfig with a configuration that has
        /// setting that contain UTF-8 characters, they are returned as UTF-8 characters.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration whose expected
        ///     result contains settings that contiant UTF-8 characters gets those
        ///     characters returned as UTF-8 and not as an ASCII string.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Last time we saw this fail, it was due to having the wrong convert
        ///     vall in our code that was sending the request.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that UTF-8 strings are working")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_UTF8_Char : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }

            public override void Run()
            {
                string name = "Test5";
                Utils.EmptyConfigDatabase("", name);
                Utils.ReloadLiveRegistry();
                //
                // Setup the connection to NPDB and execute the command
                //
                Npdb npdb = new Npdb();
                npdb.ConnectToServer();

                Byte[] utf = new Byte[] { 0x6A, 0xC3, 0xA6, 0xC3, 0xBF };
                string utf8 = UTF8Encoding.UTF8.GetString(utf);

                string sql = String.Format("INSERT INTO {0} (guid_setting, vc_environment, vc_client_config, si_build, si_qfe, vc_setting, vc_value) VALUES ('{1}', '{2}', '{3}', {4}, {5}, '{6}', '{7}')",
                                                "t_live_registry_settings",
                                                System.Guid.NewGuid(),
                                                xonline.common.config.Config.Environment,
                                                name,
                                                "6690",
                                                "1",
                                                "UTF8",
                                                utf8
                                                );

                if (0 != npdb.IssueCommand(sql))
                {
                    Global.RO.Debug(sql);
                }
                else
                {
                    Global.RO.Error(sql);
                }

                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6690, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug(configString);

                if (!Utils.VerifyHiveSettings(xrl, Utils.INITIAL_BETA_GROUP, true))
                {
                    throw new UnexpectedTestResultException("Hive settings verification failed.");
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "Test5");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        /// <summary>
        /// Validates that when LiveInfo loads settings from the database, it only generates
        /// the expected set of configs.  This ensures that other combinations of build/qfe/
        /// beta group don't get unexpected settings because a non-required config was
        /// generated.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> When any individual setting is added to the database, it 
        ///     should not cause more than one new config to be created.  This test just adds
        ///     settings under a variety of build, qfe, betagroup combinations, and then 
        ///     retrieves the list of configs from the LiveHive front door.  It then checks
        ///     that there are no extraneous configurations generated.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This was created to verify a fix to a bug that was causing a config to be 
        ///     generated for every combination of build+qfe/betagroup.  This was causing
        ///     an explosion of configs on production, most of which would never be used.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that LiveInfo generates the correct number of configs for a given set of settings")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_ExpectedConfigCount : HiveTestNode
        {
            private List<String> expectedConfigs;

            public override void Setup()
            {
                expectedConfigs = new List<string>();
                Utils.EmptyConfigDatabase();
            }

            public void AddConfig(String configName, Int32? build, Int32? qfe, Guid? betaGroup)
            {
                StringBuilder expectedName = new StringBuilder(configName);

                if (betaGroup == null)
                {
                    betaGroup = Utils.NO_GROUP;
                }

                if (build != null && qfe != null)
                {
                    expectedName.Append(".");
                    expectedName.Append(build);
                    expectedName.Append(".");
                    expectedName.Append(qfe);
                    expectedName.Append(".");
                    expectedName.Append(betaGroup);
                }

                Utils.FillConfigDatabase(10, configName, 50, build == null ? -1 : build.Value, qfe == null ? -1 : qfe.Value, betaGroup.Value);
                Utils.ReloadLiveRegistry();

                String expectedNameString = expectedName.ToString().ToLower();
                if (!expectedConfigs.Contains(expectedNameString))
                {
                    expectedConfigs.Add(expectedNameString);
                }
            }

            public override void Run()
            {
                String prefix = "TestGen1";

                Global.RO.Info("Adding non-build/qfe settings");
                AddConfig(prefix, null, null, null);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Guid betaGroup = Guid.NewGuid();
                Global.RO.Info("Adding beta group settings");
                AddConfig(prefix, 1234, 0, betaGroup);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding beta group settings with different build");
                AddConfig(prefix, 3456, 0, betaGroup);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding beta group settings with different beta");
                AddConfig(prefix, 3456, 0, betaGroup);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding qfe 0 settings");
                AddConfig(prefix, 1234, 0, null);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding qfe 1 settings");
                AddConfig(prefix, 1234, 1, null);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding different build settings");
                AddConfig(prefix, 2345, 0, null);
                VerifyExpectedConfigs(prefix, expectedConfigs);

                Global.RO.Info("Adding NO_GROUP beta group settings");
                AddConfig(prefix, 2345, 0, Guid.Empty);
                VerifyExpectedConfigs(prefix, expectedConfigs);
            }

            public void VerifyExpectedConfigs(String configPrefix, List<String> expectedConfigs)
            {
                Boolean failed = false;
                foreach (var resp in ManagementConsole.ExecuteOnAll(Interface.liveinfo, "e :liveinfo ListLiveHiveConfig"))
                {
                    var configs = resp.Response.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Skip(1)
                                      .Where(c => c.StartsWith(configPrefix, StringComparison.OrdinalIgnoreCase))
                                      .OrderBy(c => c);

                    if (configs.Count() != expectedConfigs.Count)
                    {
                        Global.RO.Warn("Unexpected number of configs returned.");
                    }

                    foreach (var c in configs)
                    {
                        if (!expectedConfigs.Contains(c, StringComparer.OrdinalIgnoreCase))
                        {
                            Global.RO.Error("Found config {0} not expected", c);
                            failed = true;
                        }
                        else
                        {
                            Global.RO.Success("Found config {0} as expected", c);
                        }
                    }
                }

                if (failed)
                {
                    throw new UnexpectedTestResultException("Unexpected configs were generated");
                }
            }

            public override void Cleanup()
            {
                Utils.EmptyConfigDatabase("", "TestGen1");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Build and QFE cannot be defined individually, if you define one you must define the other.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that simple requests with base build and qfe work correctly")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_Build_QFE : HiveTestNode
        {
            public override void Run()
            {
                string name = "BuildQfeTest";

                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 6698, 1, Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeTest");
                Utils.ReloadLiveRegistry();
            }
        }

        [TestCase, Description("Verifies that all config names in the database are returned to the healthcheck")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(0)]
        public class P_LiveHiveHealthcheck : HiveTestNode
        {
            private static readonly String configPrefx = "TestGen";
            private List<String> healthcheckUrls;

            public override void PreRun()
            {
                Utils.EmptyConfigDatabase();
                for (int i = 1; i <= 5; i++)
                {
                    Utils.FillConfigDatabase(10, configPrefx + i, 30);
                }
                Utils.ReloadLiveRegistry();

                List<string> configNames = Utils.GetAllConfigNames();

                using (NpdbHealthchecks npdb = new NpdbHealthchecks())
                {
                    npdb.ConnectToServer();

                    healthcheckUrls = npdb.GetServerHealthchecks(null, "liveinfo");
                }
            }

            public override void Run()
            {
                Global.RO.Info("Getting healthchecks");

                UriBuilder healthcheckUri = new UriBuilder(healthcheckUrls[0]);
                // This will force an updated healthcheck
                healthcheckUri.Query = "op=status";

                var req = HttpWebRequest.Create(healthcheckUri.Uri);
                var resp = req.GetResponse();
                StreamReader reader = new StreamReader(resp.GetResponseStream());
                XElement healthcheckResp = XElement.Parse(reader.ReadToEnd());

                var healthcheckConfigs = from c in healthcheckResp.Descendants("LiveInfoHealthCheckReport")
                                                                  .Descendants("LiveHiveConfig")
                                         select new
                                         {
                                             Config = c.Attribute("Config").Value,
                                             SettingCount = c.Descendants("Setting").Count(),
                                         };

                var configNames = Utils.GetAllConfigNames();

                foreach (var configName in configNames)
                {
                    if (!healthcheckConfigs.Any(c => c.Config == configName))
                    {
                        throw new UnexpectedTestResultException("Healthcheck Configs did not contain expected config name " + configName);
                    }
                }
            }

            public override void Cleanup()
            {
                for (int i = 1; i <= 5; i++)
                {
                    Utils.EmptyConfigDatabase("", configPrefx + i);
                }
                Utils.ReloadLiveRegistry();
            }
        }

        [TestCase, Description("Verifies that the ListLiveHiveConfig xmgmt command returns all the available configs")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(0)]
        public class P_Xmgmt_ListLiveHiveConfig: HiveTestNode
        {
            public override void PreRun()
            {
                Utils.EmptyConfigDatabase();
                Utils.FillConfigDatabase(10, "Test1", 30);
                Utils.ReloadLiveRegistry();
            }

            public override void Run()
            {
                // Bleh, STFs XConfig doesn't have an easy way to get the output of the an Xmgmt command
                // I'm just going to test that these execute successfully right now
                Global.XEnv.ExecuteXmgmtCommand(Interface.liveinfo, "e :liveinfo ListLiveHiveConfig");
                Global.XEnv.ExecuteXmgmtCommand(Interface.liveinfo, "e :liveinfo ListLiveHiveConfig Test1");
                Global.XEnv.ExecuteXmgmtCommand(Interface.liveinfo, "e :liveinfo ListLiveSetting CatalogUriRoot");
            }

            public override void Cleanup()
            {
                Utils.EmptyConfigDatabase("", "Test1");
                Utils.ReloadLiveRegistry();
            }
        }


        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// For this test we use the initial beta group.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [CompoundCase("InBeta", true)]
        [CompoundCase("OutOfBeta", false)]
        [TestCase, Description("Verifies that simple requests with base build, qfe, and beta group works correctly")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_Build_QFE_BetaOne : HiveTestNode
        {
            public override void Setup()
            {
                if ((bool)MyValues[0])
                {
                    Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
                }
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(4, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth", "2", Utils.INITIAL_BETA_GROUP);
                Utils.FillConfigDatabase(4, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth", "1", Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag((bool)MyValues[0]);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, ((bool)MyValues[0]?Utils.INITIAL_BETA_GROUP:Utils.NO_GROUP), true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        [TestCase]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_NoBase_QFE_AND_Group : HiveTestNode
        {
            private string ClientName { get { return Name+"Client"; }}
            private string NameUnrelated { get { return Name+"X"; }}
            private string Name0 { get { return Name+"0"; }}
            private string Name1 { get { return Name+"1"; }}

            public override void Run()
            {
                Utils.AddConfigDatabaseSetting2(ClientName, 18964, 0, Name0, "A", Utils.NO_GROUP);
                Utils.AddConfigDatabaseSetting2(ClientName, 99,    0, Name0, "AGroup", Utils.INITIAL_BETA_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(ClientName);
                xrl.SetClientVersion(2, 0, 18964, 0);
                xrl.SetBetaGroupFlag(false);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for "+ClientName);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for "+ClientName));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", ClientName);
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// For this test we use the initial beta group.
        /// In this case there is no non-beta setting available.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [CompoundCase("InBeta", true)]
        [CompoundCase("OutOfBeta", false)]
        [TestCase, Description("Verifies that it works when there is a version with ONLY a beta group setting and no non-beta group setting.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_Build_QFE_BetaOnly : HiveTestNode
        {
            public override void Setup()
            {
                if ((bool)MyValues[0])
                {
                    Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
                }
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag((bool)MyValues[0]);

                if ((bool)MyValues[0])
                {
                    ExecuteXrl(xrl);

                    string configString = xrl.Response.config;
                    Global.RO.Debug("resp.config: " + configString);

                    if (Utils.VerifyHiveSettings(xrl, Utils.INITIAL_BETA_GROUP, true))
                    {
                        Global.RO.Success("Verified HIVE for [{0}]", name);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                    }
                }
                else //not in the beta
                {
                    ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// For this test we use the initial beta group.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("A setting has multiple different values for several different beta groups, verify we get the right one.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_Xenon_Build_QFE_BetaMultipleHiveSettings : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.OTHER_BETA_GROUP1);
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(3, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.FillConfigDatabase(3, name, 50, 6699, 1, Utils.OTHER_BETA_GROUP0);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-A", "0", Utils.OTHER_BETA_GROUP0);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-B", "X0", Utils.OTHER_BETA_GROUP0);
                Utils.FillConfigDatabase(3, name, 50, 6699, 1, Utils.OTHER_BETA_GROUP1);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-A", "1", Utils.OTHER_BETA_GROUP1);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-B", "X1", Utils.OTHER_BETA_GROUP1);
                Utils.FillConfigDatabase(3, name, 50, 6699, 1, Utils.OTHER_BETA_GROUP2);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-A", "2", Utils.OTHER_BETA_GROUP2);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-B", "X2", Utils.OTHER_BETA_GROUP2);
                Utils.FillConfigDatabase(3, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "settingInBoth-A", "2", Utils.NO_GROUP);
                Utils.FillConfigDatabase(3, name, 50);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.OTHER_BETA_GROUP1, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        [TestCase, Description("A setting exists in a beta group but not in the global groups.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_UniqueBetaOnlyDifferentSettings : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "UniqueBetaSetting", "1337-A", Utils.INITIAL_BETA_GROUP);
                Utils.AddConfigDatabaseSetting2(name, null, null, "UniqueBaseSetting", "1337-B", Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.INITIAL_BETA_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        [TestCase, Description("A setting exists in a beta group but not in the global groups.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_UniqueBetaOnlySameSetting : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.AddConfigDatabaseSetting2(name, 6699, 1, "CommonSetting", "1337-A", Utils.INITIAL_BETA_GROUP);
                Utils.AddConfigDatabaseSetting2(name, null, null, "CommonSetting", "1337-C", Utils.NO_GROUP);
                Utils.AddConfigDatabaseSetting2(name, null, null, "BaseOnlySetting", "Whatever", Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.INITIAL_BETA_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        [TestCase, Description("Settings are defined for combinations of base/build/beta and verify that all configs still return correct settings")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        [CompoundCase("BaseOnly", true, false, false)]
        [CompoundCase("BuildQfeOnly", false, true, false)]
        [CompoundCase("BetaOnly", false, false, true)]
        [CompoundCase("BaseBuildQfe", true, true, false)]
        [CompoundCase("BaseBeta", true, false, true)]
        [CompoundCase("BuildQfeBeta", false, true, true)]
        [CompoundCase("BaseBuildQfeBeta", true, true, true)]
        public class P_BasicVerify : HiveTestNode
        {
            String name = "BuildQfeBetaTest";
            UInt16 build = 6699;
            UInt16 qfe = 1;

            Boolean propBase;
            Boolean propBuild;
            Boolean propBeta;

            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.OTHER_BETA_GROUP0);

                propBase = (Boolean)MyValues[0];
                propBuild = (Boolean)MyValues[1];
                propBeta = (Boolean)MyValues[2];

                if (propBase)
                {
                    // Add 10 settings to the base class
                    Utils.FillConfigDatabase(1, name, 50);
                }

                if (propBuild)
                {
                    // Add 5 settings to the empty beta group
                    Utils.FillConfigDatabase(2, name, 50, build, qfe, Utils.NO_GROUP);
                }

                if (propBeta)
                {
                    // Add 3 settings to the specific beta group
                    Utils.FillConfigDatabase(3, name, 50, build, qfe, Utils.OTHER_BETA_GROUP0);
                }

                Utils.ReloadLiveRegistry();
            }

            public override void Run()
            {
                XRLGetLiveConfig xrl;

                if (propBase)
                {
                    xrl = CreateXRL(name);

                    // Request the settings for the base group (no build/qfe or beta)
                    Global.RO.Info("Requesting base settings...");
                    ExecuteXrl(xrl);

                    if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                    {
                        Global.RO.Success("Verified base settings HIVE for [{0}]", name);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(string.Format("Failed base HIVE for [{0}]", name));
                    }
                }

                if (propBuild)
                {
                    xrl = CreateXRL(name);
                    xrl.SetClientVersion(2, 0, build, qfe);

                    // Request the settings for the build/qfe group (no beta)
                    Global.RO.Info("Requesting build/qfe settings...");
                    ExecuteXrl(xrl);

                    if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                    {
                        Global.RO.Success("Verified build/qfe settings HIVE for [{0}]", name);
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(string.Format("Failed build/qfe HIVE for [{0}]", name));
                    }
                }

                xrl = CreateXRL(name);
                xrl.SetClientVersion(2, 0, build, qfe);
                xrl.SetBetaGroupFlag(true);

                // Request the settings for the specific beta group
                Global.RO.Info("Requesting betagroup settings...");
                ExecuteXrl(xrl);

                if (Utils.VerifyHiveSettings(xrl, Utils.OTHER_BETA_GROUP0, true))
                {
                    Global.RO.Success("Verified beta settings HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed beta HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// For this test we use the initial beta group.
        /// However the beta group flag is not set in the authdata, so it should short circuit and assume it's not in a group.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Request for a machine that is in a beta group, but their authdata bit is not set so they should be treated like they're not in a group.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Xenon_Build_QFE_Beta_NoBetaFlag : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(false);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// However the beta group flag is set in the authdata even though they're not in a beta group.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Request for a machine that is not in a beta group, but their authdata bit is set.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Xenon_Build_QFE_NotInBeta_BetaFlag : HiveTestNode
        {
            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
                Utils.RemoveMachineAndGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
            }
        }

        /// <summary>
        /// Validates that GetLiveConfig will not give us settings for a group that
        /// we don't belong to.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that we don't get beta settings for a group we are not a member of.")]
        [Owner("TobiasB"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_Xenon_Build_QFE_Beta_Not_Member : HiveTestNode
        {
            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Guid betaGroup = Guid.NewGuid();
                Utils.EnsureMachineInGroup(MachinePuid, betaGroup);

                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.INITIAL_BETA_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 6699, 1, Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6699, 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                Utils.RemoveMachineAndGroup(MachinePuid, betaGroup);

                // Results are for the other group
                if (Utils.VerifyHiveSettings(xrl, betaGroup, true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates the real mainline scenario, calling GetLiveConfig with the same
        /// string that the console would normally call it with. That means that it is
        /// of the form Xenon.Build.QFE.Beta. This is accomplished by filling in the
        /// fakeSG auth data with build numbers that we expect in the database.
        /// For this test we use the initial beta group.
        /// Machine is in several unrelated non-conflicting beta groups.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration which matches
        ///     what the Xbox360 console will send gets the correct result for that
        ///     config name.
        ///     </scenarios>
        /// </remarks>
        [TestCase, Description("Request for a machine that is in multiple beta group."), Ignore("For the 2010 March XSR we added a constraint preventing a machine from being in multiple groups.  This will be allowed in a later release.")]
        [Owner("LukeL"), TestFrequency("Regression"), TestCasePriority(2)]
        [CompoundCase("GroupOverride",     5000, true)]  //the group overrides the base
        [CompoundCase("Conflicting",       4000, false)] //same version for different groups with different values
        [CompoundCase("MultipleIdentical", 3000, true)]  //same version for different groups but values are the same so there's no conflict
        public class N_Xenon_Build_QFE_Beta_MachineInMultipleGroups : HiveTestNode
        {
            public override void Setup()
            {
                Utils.EnsureMachineInGroup(MachinePuid, Utils.INITIAL_BETA_GROUP);
                Utils.EnsureMachineInGroup(MachinePuid, Utils.OTHER_BETA_GROUP0);
                Utils.EnsureMachineInGroup(MachinePuid, Utils.OTHER_BETA_GROUP1);
                Utils.EnsureMachineInGroup(MachinePuid, Utils.OTHER_BETA_GROUP2);
            }

            public override void Run()
            {
                string name = "BuildQfeBetaTest";

                Utils.FillConfigDatabase(10, name, 50, 3000, 1, Utils.NO_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 4000, 1, Utils.NO_GROUP);
                Utils.FillConfigDatabase(10, name, 50, 5000, 1, Utils.NO_GROUP);
                Utils.AddConfigDatabaseSetting2(name, 3000, 1, "SettingA", "5", Utils.OTHER_BETA_GROUP0);
                Utils.AddConfigDatabaseSetting2(name, 3000, 1, "SettingA", "5", Utils.OTHER_BETA_GROUP1);
                Utils.AddConfigDatabaseSetting2(name, 3000, 1, "SettingA", "5", Utils.OTHER_BETA_GROUP2);
                Utils.AddConfigDatabaseSetting2(name, 4000, 1, "SettingA", "3", Utils.INITIAL_BETA_GROUP);
                Utils.AddConfigDatabaseSetting2(name, 4000, 1, "SettingA", "0", Utils.OTHER_BETA_GROUP0);
                Utils.AddConfigDatabaseSetting2(name, 4000, 1, "SettingA", "1", Utils.OTHER_BETA_GROUP1);
                Utils.AddConfigDatabaseSetting2(name, 4000, 1, "SettingA", "2", Utils.OTHER_BETA_GROUP2);
                Utils.AddConfigDatabaseSetting2(name, 5000, 1, "SettingA", "4", Utils.OTHER_BETA_GROUP1);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, (ushort)(int)MyValues[0], 1);
                xrl.SetBetaGroupFlag(true);
                ExecuteXrl(xrl);

                string configString = xrl.Response.config;
                Global.RO.Debug("resp.config: " + configString);

                if (Utils.VerifyHiveSettings(xrl, ((bool)MyValues[1]?Utils.OTHER_BETA_GROUP1:Utils.NO_GROUP), true))
                {
                    Global.RO.Success("Verified HIVE for [{0}]", name);
                }
                else
                {
                    throw new UnexpectedTestResultException(string.Format("Failed HIVE for [{0}]", name));
                }
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "BuildQfeBetaTest");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that a call to GetLiveConfig without a Build and QFE is not
        /// allowed if the config name does not exists in NPDB.t_multisettings. The
        /// setting allows the call to be made without a Build and QFE specified.
        /// This should never be allowed in production.
        ///
        /// The expected failure code is
        /// <code>8015C101: XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG</code>
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made with a configuration that has not
        ///     been defined as a shared setting is denied when requested.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("BVT verifies that a result is returned from GetLiveConfig")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_NoBaseConfig : HiveTestNode
        {
            public override void Run()
            {
                string name = "NoBase";

                Utils.FillConfigDatabase(10, name, 100);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                ExecuteXrlExpectingFailure(xrl, 0x8015C101); //XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG
            }

            public override void Cleanup()
            {
                Utils.RemoveConfigDatabaseSetting("", "NoBase");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// Validates that a call to GetLiveConfig who's only settings have BUILD and
        /// QFE still returns a valid restult.
        ///
        /// Xenon           Setting1=1 Does not exist
        /// Xenon.6666.10   Setting1=1 Does exist
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> A request made to a configuration that doesn't have
        ///     a base value defined still returns valid settings.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     Beta cannot be defined if Build and QFE are not both defined.
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that a config with only settings that have BUILD and QFE still works.")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_NoBaseWithBuildQfe : HiveTestNode
        {
            public override void Run()
            {
                string name = "NoBaseConfigWithBuild";

                Utils.EmptyConfigDatabase("", name);
                Utils.FillConfigDatabase(10, name, 50, 6666, 10, Utils.NO_GROUP);
                Utils.ReloadLiveRegistry();

                XRLGetLiveConfig xrl=CreateXRL(name);
                xrl.SetClientVersion(2, 0, 6666, 10);
                ExecuteXrl(xrl);

                if (!Utils.VerifyHiveSettings(xrl, Utils.NO_GROUP, true))
                {
                    throw new UnexpectedTestResultException("Hive settings verification failed.");
                }
            }

            public override void Cleanup()
            {
                Utils.EmptyConfigDatabase("", "NoBaseConfigWithBuild");
                Utils.RemoveConfigDatabaseSetting("", "NoBaseConfigWithBuild");
                Utils.ReloadLiveRegistry();
            }
        }

        /// <summary>
        /// BVT that verifies that the Wiredata Public Key values we expect to exist in the hive for the xenon client do exist in the hive, 
        /// and that we can get the expected private key from the Crypto system.
        /// This should probably be moved into LiveBVT at some point, after the necessary steps have been taken to make it as robust as possible.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     BVT: Clients can get the public key from the hive
        ///     BVT: Xuacs can get the private key from KEKCryptoMgr.GetKey
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test compares the key returned by a query of the hive against a hardcoded known value. If the public key ever changes, then this test will need to be updated with the new value.
        ///     The value for the private key is stored unencrypted in test-pci.xboxlive.com.cspblob, and will also need to be updated if the keys ever change.
        ///     The values used in this test are (for obvious reasons) only valid for use in test environments.
        ///     </section>
        /// </remarks>
        [TestCase, Description("BVT verifies that the expected pub/priv Wiredata keys are available to clients/XUACS")]
        [Owner("ilatham"), TestFrequency("Regression"), EnvRequirement("Manual"), TestCasePriority(3)]
        public class P_WiredataKeys : HiveTestNode
        {
            public override void Run()
            {
                string expectedPublicKey = @"BgIAAACkAABSU0ExAAgAAAEAAQAZ5xN9vY2Z5B17TN7hbISt3naz/C2IvhFxgTB2jgDgCFyQU4YxQ1oveKpC6PV4r8T9xH79ATomw6wMyzmflMV1gfQ8BXiQffm/PY2rm2fKeim6480L3M4xPpbp9mUb1B0ByRnMoXXwPVuuQAQaIHRG0xmHW46tqCTZoxiYcUTiHWsRH8ohveVPG5MhV39pD4Eg65HTrMEG+qBNV+IIJ5V+EJ0muRg2MXxtapFBUdOAZMG+WV11p65MeV2oWu/53aktO0ZzgjwOMgQEUpOImg17a0N+fgu/MmHQid8OauHCW5V0DsmUo+GLxCGVOFMUCEKrQ94rN4yYq3rT2phcAZ7D";
                string expectedPrivateKeyLocation = Path.Combine(System.Environment.CurrentDirectory, @"SuitesData\Hive\test-pci.xboxlive.com.cspblob");
                byte[] expectedPrivateKey;
                string expectedPublicKeyVersion = @"1";
                string wiredataKeyVersionRegEx = @"(?<KeyVersionEntry>WiredataKeyVersion=(?<KeyVersionValue>[\w+/]*));";
                string wiredataPublicKeyRegEx = @"(?<KeyEntry>WiredataPublicKey=(?<KeyValue>[\w+/]*));";

                if (!File.Exists(expectedPrivateKeyLocation))
                {
                    throw new UnexpectedTestResultException(string.Format("Expected PrivateKey file not found: {0}.", expectedPrivateKeyLocation));
                }

                // get the decrypted private key from the Crypto Manager
                byte[] privateKey = xonline.common.service.ServiceKey.GetLatest(xonline.common.service.ServiceKeyType.WIREDATA_PRIVATE_KEY).Key; // xonline.common.crypto.KEKCryptoMgr.GetKey(keyType, publicKeyVersion);

                expectedPrivateKey = System.IO.File.ReadAllBytes(expectedPrivateKeyLocation);

                // verify that it's the expected key
                if (privateKey.Length != expectedPrivateKey.Length)
                {
                    throw new UnexpectedTestResultException(string.Format("Private Key length ({0}) not as expected ({1}).", privateKey.Length, expectedPrivateKey.Length));
                }
                for (int i = 0; i < privateKey.Length; i++)
                {
                    if (privateKey[i] != expectedPrivateKey[i])
                    {
                        System.IO.File.WriteAllBytes(expectedPrivateKeyLocation + ".actual", privateKey);
                        throw new UnexpectedTestResultException(string.Format("Private Key differs from expected value beginning at index {0}.", i));
                    }
                }

                // get the live hive settings
                XRLGetLiveConfig xrl = CreateXRL("xenon");
                ExecuteXrl(xrl);
                string configString = xrl.Response.config;

                Global.RO.Debug("resp.config: " + configString);

                // check for the WiredataKeyVersion
                System.Text.RegularExpressions.Regex keyVerRegEx = new System.Text.RegularExpressions.Regex(wiredataKeyVersionRegEx);
                System.Text.RegularExpressions.Match keyVerMatch = keyVerRegEx.Match(configString);
                if (!keyVerMatch.Success)
                {
                    Global.RO.Debug("regex: {0}", wiredataKeyVersionRegEx);
                    throw new UnexpectedTestResultException("Failed to find expected WiredataKeyVersion entry.");
                }
                else
                {
                    if (!keyVerMatch.Groups[2].Value.Equals(expectedPublicKeyVersion))
                    {
                        throw new UnexpectedTestResultException(string.Format("WiredataKeyVersion did not have expected value of \"{0}\", got value \"{0}\" instead.", expectedPublicKeyVersion, keyVerMatch.Captures[1].Value));
                    }
                }

                // check for the WireDataPublicKey
                System.Text.RegularExpressions.Regex keyRegEx = new System.Text.RegularExpressions.Regex(wiredataPublicKeyRegEx);
                System.Text.RegularExpressions.Match keyMatch = keyRegEx.Match(configString);
                if (!keyMatch.Success)
                {
                    Global.RO.Debug("regex: {0}", wiredataPublicKeyRegEx);
                    throw new UnexpectedTestResultException("Failed to find expected WiredataPublicKey entry.");
                }
                else
                {
                    if (!keyMatch.Groups[2].Value.Equals(expectedPublicKey))
                    {
                        throw new UnexpectedTestResultException(string.Format("WiredataPublicKey did not have expected value.\nexpected: {0}\ngot: {1}", expectedPublicKey, keyMatch.Groups[2].Value));
                    }
                }

                // TODO: encrypt a test blob of data with the public key we got back
                // TODO: decrypt the test blob of data with the private key
                // TODO: verify that the decrypted test data matches the starting test data
            }
        }
    }
}