using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Net;
using System.Net.Sockets;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.protocol;
using xonline.common.config;
using System.IO;

[assembly: RootNode(typeof(AAGatewayTests.AAGateway))]

namespace AAGatewayTests
{
    /// <summary>
    /// Test Plan on the Wiki
    /// http://xblwiki/default.aspx/XboxLive/ActiveAuthGatewayTestPlan.html
    /// </summary>
    [Owner("johnmcp"), TestFrequency("Daily"), EnvRequirement("TestFD")]
    public class AAGateway : TestNode
    {
        public override void PreRun(RUN_TYPE runType)
        {
            //setup passport
            AuthClientBase.InitializePassportIDCRL();

            // set some defaults
            HttpClient.Verbose = false;
            AAGatewayTestBase.IgnoreAAModule = false;

            //
            if (runType == RUN_TYPE.STRESS)
            {
                PirateSGTest.SharedStressTests.SetupStress();
            }
        }

        public override void PostRun(RUN_TYPE runType)
        {
            if (runType == RUN_TYPE.STRESS)
            {
                PirateSGTest.SharedStressTests.EndStress();
            }
        }
    }

    /// <summary>
    /// The base class for all ActiveAuth Gateway tests.
    /// </summary>
    public class AAGatewayTestBase : TestNode
    {
        #region TestBase Related

        private DateTime startTime;

        public override void PreRun()
        {
            startTime = System.DateTime.Now;
        }

        /// <summary>
        /// The time that the test began executing.
        /// </summary>
        protected DateTime TestExecutionBegin
        {
            get
            {
                return startTime;
            }
        }

        /// <summary>
        /// Use AAExecute for test code.
        /// </summary>
        public override void Run()
        {
            AAExecute();
        }

        /// <summary>
        /// The function for real test code.
        /// </summary>
        protected virtual void AAExecute () { }

        /// <summary>
        /// The test case name as a nice XRLScan-passing path and query string.
        /// </summary>
        public string TestCaseQueryString
        {
            get
            {
                return TestFDReflectPath + "?" + String.Join("", Name.Split(new char[] { '_', ' ', '[', ']', '+', '-' }));
            }
        }

        /// <summary>
        /// The virtual interface name of the reflector.
        /// </summary>
        public static string ReflectorVInterfaceName
        {
            get
            {
                return "testfd";
            }
        }

        /// <summary>
        /// If true, the module is assumed to be MIA.
        /// </summary>
        public static bool IgnoreAAModule = false;

        /// <summary>
        /// A path that is known to be mapped through the gateway.
        /// </summary>
        public const string TestFDReflectPath = "/testfd/Reflect.ashx";

        /// <summary>
        /// A path that is known to NOT be mapped through the gateway.
        /// </summary>
        public const string TestFDReflectNoAuthSgPath = "/testfd/ReflectNoAuthSg.ashx";

        /// <summary>
        /// A path that to a folder that should be handled by the reflector.
        /// </summary>
        public const string TestFDReflectFolderPath = "/testfd/Reflect/";

        /// <summary>
        /// A path that is known to be NOT mapped through the gateway.
        /// </summary>
        public const string TestFDNoReflectPath = TestFDReflectFolderPath + "authsg/WillNotReflect.ashx";

        /// <summary>
        /// This should allow the HttpClient to connect to the AAGateway.
        /// </summary>
        public static IPEndPoint AAGatewayServer
        {
            get
            {
                return AAGatewayInfo.AAGatewayServer;
            }
        }

        /// <summary>
        /// The default Host name for our requests.
        /// </summary>
        public static string DefaultHost
        {
            get
            {
                return AAGatewayInfo.GetInstanceHostname("activeauth");
            }
        }

        #endregion

        #region SQL Related

        /// <summary>
        /// The SQL command that gets the mapped XRLs.
        /// </summary>
        public const string GetForwardServiceListString = @"
    select
        vc_XRL,
        vc_virtual_interface,
        vc_environment
    from
        t_xrl_virtual_interface_mappings
    where
        ti_authsg = 1 and
        (vc_environment = 'ALL' or vc_environment = '{0}')
";

        /// <summary>
        /// Simple data about a row from t_xrl_virtual_interface_mappings.
        /// </summary>
        public class XrlMapping
        {
            public class Entry
            {
                public string VirtualInterface;
                public string Environment;
            }

            public XrlMapping ()
            {
                Entries = new List<Entry>();
            }

            public string XRL;
            public List<Entry> Entries;
        }

        /// <summary>
        /// Gets a dictionary of the currently mapped XRLs.
        /// Does not use the stored procedure that the gateway does.
        /// </summary>
        /// <returns>A dictionary of the currently mapped XRLs.</returns>
        public static Dictionary<string, XrlMapping> GetMappedXRLs ()
        {
            Dictionary<string, XrlMapping> ans = new Dictionary<string, XrlMapping>();

            SqlCommand comm = new SqlCommand(string.Format(GetForwardServiceListString, 
                Config.Environment.Replace("'", "''")));
            comm.CommandType = System.Data.CommandType.Text;

            using (SqlConnection conn = new SqlConnection(xonline.common.config.Config.NpdbConnectionString))
            {
                comm.Connection = conn;
                conn.Open();

                SqlDataReader reader = comm.ExecuteReader();

                while (reader.Read())
                {
                    string xrl = reader.GetString(0);
                    string vint = reader.GetString(1);
                    string env = reader.GetString(2);

                    XrlMapping xm = null;

                    if (ans.ContainsKey(xrl))
                    {
                        xm = ans[xrl];
                    }
                    else
                    {
                        xm = new XrlMapping();
                        xm.XRL = xrl;
                        ans.Add(xrl, xm);
                    }

                    xm.Entries.Add(new XrlMapping.Entry() { VirtualInterface = vint, Environment = env });
                }

                conn.Close();
            }

            return ans;
        }

        /// <summary>
        /// Executes SQL against NPDB.
        /// </summary>
        /// <param name="sql">The SQL to execute.</param>
        public static void ExecuteSQL (string sql)
        {
            PirateSGTest.SharedSetup.ExecuteSQL(sql);
        }

        /// <summary>
        /// Executes SQL against NPDB.
        /// </summary>
        /// <param name="sql">The SQL to execute.</param>
        /// <returns>The first column of the first row returned.</returns>
        public static string ExecuteScalarSQL (string sql)
        {
            return PirateSGTest.SharedSetup.ExecuteScalarSQL(sql);
        }

        /// <summary>
        /// Sets up the mapping from the gateway to the virtual interface.  Should also enable the request to pass
        /// through XRLScan at the virtual interface destination.
        /// </summary>
        /// <param name="path">The path to map on the gateway.</param>
        /// <param name="vinterface">The virtual interface to map to.</param>
        /// <remarks>DEPRECATED because this should only be used sparingly.</remarks>
        public static void MapFromGatewayToVirtualInterfaceDEPRECATED(string path, string vinterface, bool ti_authsg)
        {
            ExecuteSQL(MapFromGatewayToVirtualInterface_SQL(path, vinterface, ti_authsg));
        }

        public static void MapFromGatewayToVirtualInterfaceDEPRECATED(string path, string vinterface, bool ti_authsg, bool ti_allow_no_exact_match)
        {
            ExecuteSQL(MapFromGatewayToVirtualInterface_SQL(path, vinterface, ti_authsg, ti_allow_no_exact_match));
        }

        public static string MapFromGatewayToVirtualInterface_SQL(string path, string vinterface, bool ti_authsg)
        {
            return MapFromGatewayToVirtualInterface_SQL(path, vinterface, ti_authsg, false);
        }

        /// <summary>
        /// Creates the sql for setting up the gateway.
        /// </summary>
        /// <param name="path">The path to map on the gateway.</param>
        /// <param name="vinterface">The virtual interface to map to.</param>
        /// <returns>The sql for mapping the gateway to the virtual interface.</returns>
        public static string MapFromGatewayToVirtualInterface_SQL (string path, string vinterface, bool ti_authsg, bool ti_allow_no_exact_match)
        {
            return String.Format(@"
if exists(select null from t_xrl_virtual_interface_mappings where vc_xrl = '{0}' and vc_virtual_interface = '{1}') begin
    update t_xrl_virtual_interface_mappings set
        [ti_xrlscan] = 1, [ti_websg] = 0, [ti_livepxy] = 0, [i_max_url_length] = 10000, 
        [i_max_content_length] = -1, [i_max_query_string_length] = 40000, [ti_allow_text_xml_type] = 1, 
        [ti_dont_get_sg_info] = 1, [ti_allow_no_exact_match] = {2}, [ti_authsg] = {3}
        where vc_xrl = '{0}' and vc_virtual_interface = '{1}'
end else begin
    insert into t_xrl_virtual_interface_mappings
        ([vc_xrl], [vc_virtual_interface], [ti_xrlscan], [ti_websg], [ti_livepxy], [i_max_url_length], 
         [i_max_content_length], [i_max_query_string_length], [ti_allow_text_xml_type], [ti_dont_get_sg_info], 
         [ti_allow_no_exact_match], [ti_authsg], [vc_http_verbs])
        values
        ('{0}', '{1}', 1, 0, 0, 10000, -1, 40000, 1, 1, {2}, {3}, 'GET,POST,PUT,DELETE')
end
                ", path.Replace("'", "''"), vinterface.Replace("'", "''"), (ti_allow_no_exact_match ? "1" : "0"), (ti_authsg ? "1" : "0"));
        }
        /*
        /// <summary>
        /// Removes the mapping from the gateway to the virtual interface.  Should also disable the request to pass
        /// through XRLScan at the virtual interface destination.
        /// </summary>
        /// <param name="path">The path to unmap on the gateway.</param>
        /// <param name="vinterface">The virtual interface to unmap from.</param>
        /// <remarks>DEPRECATED because this should only be used sparingly.</remarks>
        public static void UnmapFromGatewayToVirtualInterfaceDEPRECATED (string path, string vinterface)
        {
            ExecuteSQL(String.Format(@"
delete from t_xrl_virtual_interface_mappings
    where vc_xrl = '{0}' and vc_virtual_interface = '{1}'
                ", path.Replace("'", "''"), vinterface.Replace("'", "''")));

            // give servers some time to pick up the changes
            System.Threading.Thread.Sleep(250);
        }
        */
        /// <summary>
        /// Sets up the module policy to allow the specified path through with no trouble.
        /// </summary>
        /// <param name="path">The path to set up.</param>
        /// <remarks>DEPRECATED because this should only be used sparingly.</remarks>
        public static void SetModulePolicyDEPRECATED (string path)
        {
            if (IgnoreAAModule)
            {
                return;
            }

            // currently the PolicyEntry doesn't escape ', not that a path should have any 's, but its safer
            ActiveAuthHttpConfig.PolicyEntry pe = new ActiveAuthHttpConfig.PolicyEntry();
            pe.Path = path.Replace("'", "''");
            ActiveAuthHttpConfig.SetPolicyEntry(pe);
        }
        
        #endregion

        #region XMGMT Related

        /// <summary>
        /// Calls the XMGMT reload command.
        /// </summary>
        public static bool Reload ()
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;
            bool ans = true;
            string response = null;

            foreach (AAGatewayInfo info in servers)
            {
                if (info.XmgmtEndPoint == null)
                {
                    Global.RO.Debug("A gentle reminder, the server {0} could not be found and will not be reloaded.",
                        info.Name);
                }
                else if (ExecuteXmgmtCmd(info.XmgmtEndPoint, "e :authsg reload", out response))
                {
                    if (response == null || response.Trim() != "ActiveAuthGateway reloaded")
                    {
                        Global.RO.Error("Expecting to get the response 'ActiveAuthGateway reloaded', got: {0}",
                            (response == null ? "<null>" : response.Trim()));
                        ans = false;
                    }
                }
                else if (response != null && response.Trim() == "Process/Component not found")
                {
                    Global.RO.Debug("AAGateway not found on the server, assuming that it has just been unloaded.");
                    ans = true;
                }
                else
                {
                    Global.RO.Error("Error reloading the AAGateway: {0}", (response == null ? "<null>" : response));
                    ans = false;
                }
            }

            Global.RO.Debug("Finished reloading the AAGateway.");
            return ans;
        }

        /// <summary>
        /// Calls Reload, and throws if it fails.
        /// </summary>
        public static void ReloadWithFail ()
        {
            if (!Reload())
            {
                throw new AAGatewayException("The AAGateway reload failed.");
            }
        }

        /// <summary>
        /// Calls configcacherefresh on the authsg.
        /// </summary>
        public static void ConfigCacheRefresh ()
        {
            ExecuteXmgmtCmd("e :authsg configcacherefresh");
        }

        /// <summary>
        /// Calls configcacherefresh on the AAModule.
        /// </summary>
        public static void ConfigCacheRefreshModule ()
        {
            if (!IgnoreAAModule)
            {
                AAGatewayInfo[] servers = AAGatewayInfo.Servers;

                foreach (AAGatewayInfo server in servers)
                {
                    ReloadIISProcessHelper(server.Name, server.XmgmtEndPoint, "authsg", "aamodule configcacherefresh");
                }
            }
        }

        /// <summary>
        /// Reloads the AAModule.
        /// </summary>
        public static void ReloadModule ()
        {
            if (!IgnoreAAModule)
            {
                AAGatewayInfo[] servers = AAGatewayInfo.Servers;

                foreach (AAGatewayInfo server in servers)
                {
                    ReloadIISProcessHelper(server.Name, server.XmgmtEndPoint, "authsg", "aamodule reload");
                }
            }
        }

        /// <summary>
        /// Reloads xrlscan on AuthSG and TestFD.
        /// </summary>
        public static void ReloadXrlscan ()
        {
            ReloadXrlscan(true);
        }

        /// <summary>
        /// Reloads xrlscan on AuthSG, and optionally reloads it on TestFD.
        /// </summary>
        /// <param name="testFdAlso">If true, reloads xrlscan on TestFD; does not otherwise.</param>
        public static void ReloadXrlscan (bool testFdAlso)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;

            foreach (AAGatewayInfo server in servers)
            {
                ReloadIISProcessHelper(server.Name, server.XmgmtEndPoint, "authsg", "xrlscan reload_mappings");
            }

            // now testfd, if requested
            if (testFdAlso)
            {
                string[] testfds = Global.XEnv.GetServerListByInterface(Interface.testfd);

                foreach (string server in testfds)
                {
                    IPEndPoint ipe = Global.XEnv.GetInterface(Interface.xmgmtsrv, server);

                    ReloadIISProcessHelper(server, ipe, "testfd", "xrlscan reload_mappings");
                }
            }
        }

        /// <summary>
        /// A helper for reload functions that need to know the process id.
        /// </summary>
        protected static void ReloadIISProcessHelper (string serverName, IPEndPoint xmgmgtIpe, string processOwner, string reloadCommand)
        {
            int[] pid = ManagementConsole.GetIISProcessIDs(xmgmgtIpe, processOwner);
            string response;

            if (pid.Length == 0)
            {
                Global.RO.Debug("No " + processOwner + " instance running on " + serverName);
                return;
            }

            if (pid.Length > 1)
            {
                Global.RO.Warn("Multitple " + processOwner + " instances running on " + serverName + ", please investigate.");
            }

            for (int i = 0; i < pid.Length; ++i)
            {
                ExecuteXmgmtCmd(xmgmgtIpe, "e " + pid[i].ToString() + ":" + reloadCommand, out response);
            }
        }

        /// <summary>
        /// A result from executing an Xmgmt command.
        /// </summary>
        public class XmgmtCommandResult
        {
            public AAGatewayInfo Server = null;
            public bool Success = false;
            public string Response = null;
        }

        /// <summary>
        /// Executes an Xmgmt command against all AAGateway servers.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <returns>An array of XmgmtCommandResult s.</returns>
        public static XmgmtCommandResult[] ExecuteXmgmtCmd(string command)
        {
            return ExecuteXmgmtCmd(command, "authsg");
        }

        /// <summary>
        /// Executes an Xmgmt command against all AAGateway servers.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="subProcess">The subProcess to execute against</param>
        /// <returns>An array of XmgmtCommandResult s.</returns>
        public static XmgmtCommandResult[] ExecuteXmgmtCmd (string command, string subProcess)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;
            string response = null;
            XmgmtCommandResult[] results = new XmgmtCommandResult[servers.Length];
            bool find_pid = command.Contains("%PID%");

            for (int i = 0; i < servers.Length; ++i)
            {
                AAGatewayInfo info = servers[i];

                results[i] = new XmgmtCommandResult();
                results[i].Server = info;

                if (info.XmgmtEndPoint == null)
                {
                    Global.RO.Debug("A gentle reminder, the server {0} could not be found.",
                        info.Name);
                    continue;
                }

                string actual_command = command;

                if (find_pid)
                {
                    int[] pids = ManagementConsole.GetIISProcessIDs(info.XmgmtEndPoint, subProcess);

                    if (pids.Length == 0)
                    {
                        // There are no processes running right now, just let it go
                        return new XmgmtCommandResult[0];
                        //throw new AAGatewayException("Could not find authsg process id.");
                    }

                    actual_command = actual_command.Replace("%PID%", pids[0].ToString());
                }

                if (ExecuteXmgmtCmd(info.XmgmtEndPoint, actual_command, out response))
                {
                    results[i].Success = true;
                }
                else
                {
                    Global.RO.Error("Error executing xmgmt against the AAGateway: {0}", (response == null ? "<null>" : response));
                    results[i].Success = false;
                }

                results[i].Response = response;
            }

            Global.RO.Debug("Finished executing '{0}' against the AAGateway.", command);
            return results;
        }

        /// <summary>
        /// Executes an Xmgmt command against the given endpoint.
        /// </summary>
        /// <param name="endpoint">The endpoint to execute on.</param>
        /// <param name="command">The command to execute.</param>
        /// <param name="response">The response returned by the execution.</param>
        /// <returns>True if the execution succeeded; false if it did not.</returns>
        public static bool ExecuteXmgmtCmd (IPEndPoint endpoint, string command, out string response)
        {
            bool bSuccess = false;
            response = null;

            try
            {
                bSuccess = ManagementConsole.Execute(endpoint, command, out response);
            }
            catch (System.IO.IOException e)
            {
                Global.RO.Error("Error executing \"{0}\" on {1}: {2}", command, endpoint, e.Message);
            }
            catch (System.Net.Sockets.SocketException e)
            {
                Global.RO.Error("Error executing \"{0}\" on {1}: {2}", command, endpoint, e.Message);
            }

            return bSuccess;
        }

        /// <summary>
        /// Executes an Xmgmt command against all AAGateway servers.  If any fail, throws an exception.
        /// </summary>
        public static void ExecuteXmgmtCmdWithFailure (string command)
        {
            ExecuteXmgmtCmdWithFailure(command, "authsg");
        }

        public static void ExecuteXmgmtCmdWithFailure(string command, string server)
        {
            XmgmtCommandResult[] results = ExecuteXmgmtCmd(command, server);

            foreach (XmgmtCommandResult result in results)
            {
                if (!result.Success)
                {
                    throw new AAGatewayException("Executing '{0}' against {1} failed.", command, result.Server.Name);
                }
            }
        }

        #endregion

        #region Event Related

        /// <summary>
        /// Events that the AAGateway can log.
        /// </summary>
        public enum AAGatewayEvent : long
        {
            ///<summary>
            /// Dev cause: No URL was specified in the request header. Possible Hacker.
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_URL = 0xC000F96A,

            ///<summary>
            /// Dev cause: The desired services is unknown to AuthSg. Possible Hacker.
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_UNKNOWN_SERVICE = 0xC000F96B,

            ///<summary>
            /// Dev cause: The HttpMethod specified wasn't HEAD, POST, or GET.
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_UNKNOWN_HTTP_METHOD = 0xC000F96C,

            /// <summary>
            /// Dev cause: URL was too long according to the xrlscan table
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_URL_TOO_LONG = 0xC000F96D,

            /// <summary>
            /// Dev cause: Query was too long according to the xrlscan table
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_QUERY_TOO_LONG = 0xC000F96E,

            /// <summary>
            /// Dev cause: Content was too long according to the xrlscan table
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_HACK_CONTENT_TOO_LONG = 0xC000F96F,

            ///<summary>
            /// Dev cause: An Exception without a response occured
            /// Ops action: Please monitor
            /// </summary>
            XEVENT_AAGW_EXCEPTION_WITH_NO_RESPONSE = 0xC000F970,

            ///<summary>
            /// Dev cause: NPDB contains an invalid value for a setting
            /// Ops action: Investigate NPDB setting value
            /// </summary>
            XEVENT_AAGW_CONFIG_INVALID_SETTING = 0xC000F971,

            ///<summary>
            /// Dev cause: No Service Table Exists.
            /// Ops Action: Check that t_xrl_virtual_interface_mapping exists and has some
            ///             services configured for this gateway
            /// </summary>
            XEVENT_AAGW_CONFIG_SERVICE_TABLE = 0xC000F972,

            ///<summary>
            /// Ops action: informational config event
            /// </summary>
            XEVENT_AAGW_CONFIG_INFO = 0x4000F973,

            /// <summary>
            /// Dev cause: Unexpected internal error. Look at exception text.
            /// Ops action: Report event to dev team for investigation. This is an unexpected error.
            /// </summary>
            XEVENT_AAGW_INTERNAL_ERROR = 0xC000F974,
        }

        /// <summary>
        /// Checks for the given event from the time the test started to now on all servers.
        /// Uses a 3 second window on either side to compensate for differing times on the servers.
        /// </summary>
        /// <param name="id">The event to look for.</param>
        public bool CheckForEventAll (AAGatewayEvent id)
        {
            return CheckForEventAll(id, TestExecutionBegin.AddSeconds(-3), DateTime.Now.AddSeconds(3));
        }

        /// <summary>
        /// Checks for the given event between the two times on all servers.
        /// </summary>
        /// <param name="id">The event to look for.</param>
        /// <param name="begin">The earliest time to check.</param>
        /// <param name="end">The latest time to check.</param>
        /// <returns>True if the event is found on all servers; false if not.</returns>
        public static bool CheckForEventAll (AAGatewayEvent id, DateTime begin, DateTime end)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;

            foreach (AAGatewayInfo info in servers)
            {
                if (info.XmgmtEndPoint != null && 
                    !Events.TestServerForEvents(info.Name, "Application", "", (long) id, begin, end))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks for the given string between the two times on any server.
        /// </summary>
        /// <param name="search">A string to search the event for.</param>
        /// <param name="begin">The earliest time to check.</param>
        /// <returns>True if the event is found on any server; false if not.</returns>
        public static bool CheckForEventAny (string search, DateTime begin)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;

            foreach (AAGatewayInfo info in servers)
            {
                if (info.XmgmtEndPoint != null &&
                    Events.TestServerForEvents(info.Name, "Application", "", search, begin))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks for the given event between the two times on any server.
        /// </summary>
        /// <param name="id">The event to look for.</param>
        /// <param name="begin">The earliest time to check.</param>
        /// <param name="end">The latest time to check.</param>
        /// <returns>True if the event is found on any server; false if not.</returns>
        public static bool CheckForEventAny (AAGatewayEvent id, DateTime begin, DateTime end)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;

            foreach (AAGatewayInfo info in servers)
            {
                if (info.XmgmtEndPoint != null && 
                    Events.TestServerForEvents(info.Name, "Application", "", (long) id, begin, end))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks for the given event between the two times on any server.  It must be the correct id and contain
        /// the search string.
        /// </summary>
        /// <param name="id">The event to look for.</param>
        /// <param name="search">A string to search the event for.</param>
        /// <param name="begin">The earliest time to check.</param>
        /// <param name="end">The latest time to check.</param>
        /// <returns>True if the event is found on any server; false if not.</returns>
        public static bool CheckForEventAny (AAGatewayEvent id, string search, DateTime begin, DateTime end)
        {
            AAGatewayInfo[] servers = AAGatewayInfo.Servers;

            foreach (AAGatewayInfo info in servers)
            {
                if (info.XmgmtEndPoint != null &&
                    Events.TestServerForEvents(info.Name, "Application", "", (long) id, search, begin, end))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region HttpClient Related

        /// <summary>
        /// Checks a response for a specific status code, throws an exception if its not correct.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="status">The status code to check for.</param>
        public static void CheckResponseForStatus (HttpClient.Response response, int status)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }
            CheckResponseForStatus(response.ToString(), response.Status, response.Reason, status);
        }

        /// <summary>
        /// Check the status
        /// </summary>
        /// <param name="responseBody">Content of the response</param>
        /// <param name="responseStatus">Status Code of the Response</param>
        /// <param name="responseReason">Readable translation of the status code</param>
        /// <param name="status">ExpectedStatus</param>
        public static void CheckResponseForStatus(string responseBody, int responseStatus, string responseReason, int status)
        {

            if (responseStatus != status)
            {
                Global.RO.Debug(responseBody);
                throw new AAGatewayException("Expecting status {0}, got status {1} [{2}].  See debug output " +
                    "for full response.", status, responseStatus, responseReason);
            }
        }

        /// <summary>
        /// Checks a response for a specific status code, throws an exception if its not correct.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="status">The status code to check for.</param>
        public static void CheckResponseForStatus(HttpWebResponse response, int status)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }
            using (var responseStream = response.GetResponseStream())
            {
                using (var streamReader = new StreamReader(responseStream))
                {
                    CheckResponseForStatus(streamReader.ReadToEnd(), (int)response.StatusCode, response.StatusCode.ToString(), status);
                }
            }
        }

        /// <summary>
        /// Checks a response for a specific status code, throws an exception if its not correct.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="status">The status code to check for.</param>
        /// <param name="description">The status description to check for.</param>
        public static void CheckResponseForStatus (HttpClient.Response response, int status, string description)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }

            if (response.Status != status)
            {
                Global.RO.Debug(response.ToString());
                throw new AAGatewayException("Expecting status {0}, got status {1} [{2}].  See debug output " +
                    "for full response.", status, response.Status, response.Reason);
            }

            if (response.Reason != description)
            {
                Global.RO.Debug(response.ToString());
                throw new AAGatewayException("Expecting status description '{0}', got status description '{1}'.  " +
                    "See debug output for full response.", description, response.Reason);
            }
        }

        /// <summary>
        /// Checks a response for a specific content length, throws an exception if its not correct.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="length">The length to check for.</param>
        public static void CheckResponseForContentLength (HttpClient.Response response, int length)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }

            if (response.GetSingleHeader("Content-Length") != length.ToString())
            {
                Global.RO.Debug(response.ToString());
                throw new AAGatewayException("Expecting Content-Length {0}, got {1}.  See debug output " +
                    "for full response.", length, response.GetSingleHeader("Content-Length"));
            }
        }

        /// <summary>
        /// Checks a response for specific content body, throws an exception if its not correct.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="body">The body to check for.</param>
        public static void CheckResponseForContent (HttpClient.Response response, string body)
        {
            CheckResponseForContentLength(response, body.Length);

            // check actual body against bytes
            string resp_body = response.ContentString;

            if (resp_body.Length != body.Length)
            {
                Global.RO.Debug(response.ToString());
                throw new AAGatewayException("Expecting body length {0}, got {1}.  See debug output " +
                    "for full response.", body.Length, resp_body.Length);
            }

            if (resp_body != body)
            {
                Global.RO.Debug(response.ToString());
                throw new AAGatewayException("Expecting body '{0}', got '{1}'.  See debug output " +
                    "for full response.", body.Substring(0, 20) + (body.Length > 20 ? "..." : ""),
                    resp_body.Substring(0, 20) + (resp_body.Length > 20 ? "..." : ""));
            }
        }

        /// <summary>
        /// Checks a response for a header having the specified value.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="name">The name of the header.</param>
        /// <param name="value">The value that the header should have.</param>
        public void CheckResponseForHeader (HttpClient.Response response, string name, string value)
        {
            string respHeader = response.GetSingleHeader(name);
            ValueCheck.Test("Response header " + name, value, respHeader);
        }

        /// <summary>
        /// Checks a response against what we believe the gateway should return for an unknown service.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="request">The request that generated the response.</param>
        public void CheckResponseForGatewayUnknownService (HttpClient.Response response, HttpClient.Request request)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }

            CheckResponseForStatus(response, 400);

            CheckResponseForHeader(response, "X-Err", "0x8015000A");
            CheckResponseForHeader(response, "X-Event", "63851");

            if (response.ContentString != "Bad Request" && response.ContentString != String.Empty)
            {
                System.Xml.XmlDocument xml = new System.Xml.XmlDocument();
                xml.LoadXml(response.ContentString);

                Action<string, string> pathCheck = delegate(string path, string value)
                {
                    System.Xml.XmlNode node = xml.SelectSingleNode(path);
                    if (node == null)
                    {
                        throw new AAGatewayException("Xml node not present.");
                    }
                    ValueCheck.Test("Xml node " + path, value, node.InnerText);
                };

                pathCheck("/Exception/Type", "xonline.common.service.ExceptionWithEventId");
                pathCheck("/Exception/Message", "AuthSg: The desired service " + request.URI.ToLower() +
                    " is unknown to AuthSg. This could be a hacker. Please Monitor.");
                pathCheck("/Exception/HResult", "0x8015000A");
                pathCheck("/Exception/EventId", "63851");
            }

            if (!CheckForEventAny(AAGatewayEvent.XEVENT_AAGW_HACK_UNKNOWN_SERVICE, 
                // look for the string given by the gateway, not feapp
                RemoveQueryString(request.URI).ToLower(),
                // fudge the time a little
                TestExecutionBegin.AddSeconds(-15), DateTime.Now.AddSeconds(15)))
            {
                throw new AAGatewayException("Did not find an event about the requested service being unknown.");
            }
        }

        /// <summary>
        /// Checks a response against what we believe the gateway should return for an unknown method.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="request">The request that generated the response.</param>
        public void CheckResponseForGatewayUnknownMethod (HttpClient.Response response, HttpClient.Request request)
        {
            if (response == null)
            {
                throw new AAGatewayException("Response is null.");
            }

            CheckResponseForStatus(response, 405);
            if (request.Method != "HEAD")
            {
                CheckResponseForContentLength(response, 0);
            }

            if (!CheckForEventAny(AAGatewayEvent.XEVENT_AAGW_HACK_UNKNOWN_SERVICE, request.URI,
                // fudge the time a little
                TestExecutionBegin.AddSeconds(-5), DateTime.Now.AddSeconds(5)))
            {
                throw new AAGatewayException("Did not find an event about the requested service being unknown.");
            }
        }

        /// <summary>
        /// Checks the response against the given request to verify that it was reflected properly.
        /// </summary>
        /// <param name="response">The response from the request.</param>
        /// <param name="request">The request that generated the response.</param>
        /// <returns>The reflected response body.</returns>
        public static TestFdReflectorResponse CheckResponseAgainstRequest (HttpClient.Response response,
            HttpClient.Request request)
        {
            return CheckResponseAgainstRequest(response, request, true);
        }

        /// <summary>
        /// Checks the response against the given request to verify that it was reflected properly.
        /// </summary>
        /// <param name="response">The response from the request.</param>
        /// <param name="request">The request that generated the response.</param>
        /// <param name="checkHeaders">If true, check the headers, if false, don't.</param>
        /// <returns>The reflected response body.</returns>
        public static TestFdReflectorResponse CheckResponseAgainstRequest (HttpClient.Response response, 
            HttpClient.Request request, bool checkHeaders)
        {
            try
            {
                if (response == null)
                {
                    throw new AAGatewayException("Response is null.");
                }

                CheckResponseForStatus(response, 200);

                TestFdReflectorResponse reflected = new TestFdReflectorResponse();
                reflected.ReadBytes(response.ContentBytes);

                if (reflected == null)
                {
                    Global.RO.Debug(response.ToString());
                    throw new AAGatewayException("Reflected response was not parsed correctly.");
                }

                TestFdReflectorResponse.HttpRequestWD ref_req = reflected.HttpRequest;

                if (ref_req.Method != request.Method)
                {
                    throw new AAGatewayException("Reflected Method [{0}] does not match requested Method [{1}].",
                        (ref_req.Method == null ? "null" : ref_req.Method),
                        (request.Method == null ? "null" : request.Method));
                }

                if (ref_req.URLAndQueryString != request.URI)
                {
                    throw new AAGatewayException("Reflected URI [{0}] does not match requested URI [{1}].",
                        (ref_req.URLAndQueryString == null ? "null" : ref_req.URLAndQueryString),
                        (request.URI == null ? "null" : request.URI));
                }

                if (ref_req.ServerProtocol != request.Version)
                {
                    throw new AAGatewayException("Reflected Version [{0}] does not match requested Version [{1}].",
                        (ref_req.ServerProtocol == null ? "null" : ref_req.ServerProtocol),
                        (request.Version == null ? "null" : request.Version));
                }

                // get the header dictionary and make it case insensitive
                Dictionary<string, string> refReqHeaders = 
                    new Dictionary<string, string>(ref_req.Headers.Dict, StringComparer.OrdinalIgnoreCase);

                string rrcl;
                if (!refReqHeaders.TryGetValue("Content-Length", out rrcl)) { rrcl = null; }
                if (rrcl != request.ContentLength)
                {
                    throw new AAGatewayException("Reflected ContentLength [{0}] does not match requested ContentLength [{1}].",
                        (rrcl == null ? "null" : rrcl),
                        (request.ContentLength == null ? "null" : request.ContentLength));
                }

                if (checkHeaders)
                {
                    string rrh = refReqHeaders["Host"];
                    if (rrh == request.Host)
                    {
                        throw new AAGatewayException("Reflected Host [{0}] matches requested Host [{1}], it should not.",
                            (rrh == null ? "null" : rrh),
                            (request.Host == null ? "null" : request.Host));
                    }

                    foreach (string header in request.OtherHeaders)
                    {
                        string header_name = header;
                        int pos = header.IndexOf(':');

                        if (pos >= 0)
                        {
                            header_name = header.Substring(0, pos);
                        }

                        if (!refReqHeaders.ContainsKey(header_name))
                        {
                            throw new AAGatewayException("Reflected request does not contain the header [{0}].", header);
                        }
                    }
                }

                bool ref_req_content_empty = (ref_req.Content == null || ref_req.Content.Length == 0);
                bool request_content_empty = (request.Content == null || request.Content.Length == 0);

                if (ref_req_content_empty != request_content_empty)
                {
                    string ref_req_content_string = (ref_req.Content == null ? "null" : "not null");
                    string request_content_string = (request.Content == null ? "null" : "not null");

                    throw new AAGatewayException("Reflected Content [{0}] does not match requested Content [{1}].",
                        ref_req_content_string, request_content_string);
                }

                if (ref_req.Content != null && request.Content != null &&
                    !ArrayEx.Compare(ref_req.Content, request.Content))
                {
                    // Inefficient, but shouldn't happen too often.
                    int i = 0;
                    for (i = 0; i < ref_req.Content.Length; ++i)
                    {
                        if (ref_req.Content[i] != request.Content[i])
                            break;
                    }

                    throw new AAGatewayException("Reflected Content does not match requested Content at index {2}.", i);
                }

                return reflected;
            }
            catch
            {
                if (request != null)
                {
                    Global.RO.Debug("****** Request ******:\n" + request);
                }

                if (response != null)
                {
                    Global.RO.Debug("****** Response ******:\n" + response);
                }

                throw;
            }
        }

        /// <summary>
        /// Checks the response for what we expect from an XRLScan block.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForXRLScanBlock (HttpClient.Response response)
        {
            CheckResponseForStatus(response, 404);
        }

        /// <summary>
        /// Checks the response for what we expect from a module block.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForModuleBlock (HttpClient.Response response)
        {
            CheckResponseForStatus(response, 404);
        }

        /// <summary>
        /// Checks the response for what we expect from a module block.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForModuleBlock(HttpWebResponse response)
        {
            CheckResponseForStatus(response, 404);
        }

        /// <summary>
        /// Checks the response for what we expect from a malformed request.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForBadRequest (HttpClient.Response response)
        {
            CheckResponseForStatus(response, 400);
        }

        /// <summary>
        /// Checks the response for what we expect from a client timeout.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForClientTimeout (HttpClient.Response response)
        {
            CheckResponseForStatus(response, 408);
        }

        /// <summary>
        /// Checks the response for what we expect from a timeout.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForTimeout (HttpClient.Response response)
        {
            if (response != null)
            {
                throw new AAGatewayException("Got a response when we expected it to timeout.");
            }
        }

        /// <summary>
        /// Checks the response for what we expect from a gateway timeout.
        /// </summary>
        /// <param name="response">The response to check.</param>
        public static void CheckResponseForGatewayTimeout (HttpClient.Response response)
        {
            CheckResponseForStatus(response, 504);
        }

        /// <summary>
        /// Checks for bad things having happened on the server(s).
        /// </summary>
        /// <param name="request">The request that caused nasty things.</param>
        public void CheckForNastyEvents (HttpClient.Request request)
        {
            if (CheckForEventAny("unhandled exception", TestExecutionBegin.AddSeconds(-3)))
            {
                throw new AAGatewayException("A nasty event occured, check the servers for more info.");
            }
        }

        /// <summary>
        /// Sends a request after first making sure that it will pass XRLScan.
        /// </summary>
        /// <param name="client">The client to send with.</param>
        /// <param name="request">The request to send.</param>
        public static void SendRequestPassXRLScan (HttpClient client, HttpClient.Request request)
        {
            if (request.Content != null && request.Content.Length > 0 && request.Method == "GET")
            {
                Global.RO.Warn("A GET request with a body will not have said body when it reaches the front door.");
            }

            client.SendRequest(request);
        }

        /// <summary>
        /// Does the standard request sending: Maps the path, reloads the gateway, sets the module policy, 
        /// reloads the module, sends the request, gets the response.
        /// </summary>
        /// <param name="path">The path to send the request to.</param>
        /// <returns>The response from sending the request.</returns>
        public static HttpClient.Response StandardXRLTestExecute (string path)
        {
            HttpClient.Request request;
            return StandardXRLTestExecute(path, out request);
        }

        /// <summary>
        /// Does the standard request sending: Maps the path, reloads the gateway, sets the module policy, 
        /// reloads the module, sends the request, gets the response.
        /// </summary>
        /// <param name="path">The path to send the request to.</param>
        /// <param name="request">The request that was sent.</param>
        /// <returns>The response from sending the request.</returns>
        public static HttpClient.Response StandardXRLTestExecute (string path, out HttpClient.Request request)
        {
            request = new HttpClient.Request(DefaultHost, path);
            HttpClient client = new HttpClient(AAGatewayServer);
            SendRequestPassXRLScan(client, request);
            return client.GetResponse();
        }

        /// <summary>
        /// Escapes the given string with HTTP escapes (%XX).
        /// </summary>
        /// <param name="input">The string to escape.</param>
        /// <returns>The escaped string.</returns>
        public static string EscapeString (string input)
        {
            StringBuilder buff = new StringBuilder();

            foreach (char c in input)
            {
                buff.Append(Uri.HexEscape(c));
            }

            return buff.ToString();
        }

        /// <summary>
        /// Removes the query string from a given url.
        /// </summary>
        /// <param name="url">The url.</param>
        /// <returns>The url with no query string.</returns>
        public static string RemoveQueryString (string url)
        {
            int pos = url.IndexOf('?');

            if (pos == -1)
            {
                return url;
            }

            return url.Substring(0, pos);
        }

        #endregion
    }

    /// <summary>
    /// An exception thrown by the AAGateway tests.
    /// </summary>
    public class AAGatewayException : Exception
    {
        /// <summary>
        /// Creates a default AAGatewayException.
        /// </summary>
        public AAGatewayException () : base() {}

        /// <summary>
        /// Creates an AAGatewayException with the given message.
        /// </summary>
        /// <param name="message">The message.</param>
        public AAGatewayException (string message) : base(message) {}

        /// <summary>
        /// Creates an AAGatewayException with the given formatted message.
        /// </summary>
        /// <param name="messageFormat">The message to format.</param>
        /// <param name="args">The format arguments.</param>
        public AAGatewayException (string messageFormat, params object[] args) : 
            base(String.Format(messageFormat, args)) { }
    }

    public class AAGatewayInfo
    {
        static AAGatewayInfo ()
        {
            Global.Singleton.EnvironmentChangedSuccessEvent += new Global.EnvironmentChangedDelegate(EnvironmentChangedSuccessEvent);
        }

        static void EnvironmentChangedSuccessEvent (string newEnvironmentName)
        {
            // just invalidate and rebuild later
            _servers = null;
            _AAGatewayServer = null;
            _hostnames = new Dictionary<string,string>();
        }

        /// <summary>The name of the server.</summary>
        public string Name = null;
        /// <summary>The IP end point for Xmgmt.</summary>
        public IPEndPoint XmgmtEndPoint = null;

        /// <summary>The backing for Servers.</summary>
        private static AAGatewayInfo[] _servers = null;

        /// <summary>The list of servers that the AAGateway is on.</summary>
        public static AAGatewayInfo[] Servers
        {
            get
            {
                if (_servers != null)
                {
                    return _servers;
                }

                lock (typeof(AAGatewayInfo))
                {
                    // for case when others are waiting on the lock
                    if (_servers != null)
                    {
                        return _servers;
                    }

                    // maybe this should be replaced with the appropriate const, once its actually there
                    string[] names = Global.XEnv.GetServerListByInterface(Interface.authsg);

                    AAGatewayInfo[] temp = new AAGatewayInfo[names.Length];

                    for (int i = 0; i < names.Length; ++i)
                    {
                        temp[i] = new AAGatewayInfo();

                        temp[i].Name = names[i];

                        IPHostEntry host = null;

                        try
                        {
                            host = Dns.GetHostEntry(names[i]);
                        }
                        catch (SocketException se)
                        {
                            Global.RO.Warn("Could not resolve the server name '{0}': {1}",
                                names[i], se.Message);
                            continue;
                        }

                        for (int j = 0; j < host.AddressList.Length; j++)
                        {
                            if (host.AddressList[j].AddressFamily == AddressFamily.InterNetwork)
                            {
                                Global.RO.Debug("Dns.GetHostEntry for {0} returned {1} entries, using #{2} (ipv4): {3}",
                                                names[i], host.AddressList.Length, j, host.AddressList[j]);
                                temp[i].XmgmtEndPoint = new IPEndPoint(host.AddressList[j], 4100);
                                break;
                            }
                        }
                    }

                    _servers = temp;

                    return _servers;
                }
            }
        }

        /// <summary>The port on which to connect to the AAGateway.</summary>
        public const ushort AAGatewayPort = 11250;
        /// <summary>The port on which to connect to the AA Test Reflector.</summary>
        public const ushort ReflectorPort = 10280;

        private static IPEndPoint _AAGatewayServer = null;

        /// <summary>
        /// This should allow the HttpClient to connect to the AAGateway.
        /// </summary>
        public static IPEndPoint AAGatewayServer
        {
            get
            {
                if (_AAGatewayServer != null)
                {
                    return _AAGatewayServer;
                }

                lock (typeof(AAGatewayInfo))
                {
                    if (_AAGatewayServer == null)
                    {
                        _AAGatewayServer = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg);
                        Global.RO.Debug("Using authsg: {0}", _AAGatewayServer);
                    }
                }

                return _AAGatewayServer;
            }
        }

        private static Dictionary<string, string> _hostnames = new Dictionary<string,string>();

        /// <summary>
        /// Gets the hostname for the given instance.
        /// </summary>
        public static string GetInstanceHostname (string instance)
        {
            Dictionary<string, string> oldHostnames = _hostnames;

            // see if we already know it
            string ans;
            if (oldHostnames.TryGetValue(instance, out ans))
            {
                return ans;
            }

            // we don't, get it
            ServerTestFramework.Database.InstanceEditor editor = ServerTestFramework.Database.InstanceEditor.FromName(instance);
            ans = (editor.Exists ? editor.Hostname : null);

            // save it to a new dictionary
            Dictionary<string, string> newHostnames = new Dictionary<string, string>(oldHostnames);
            newHostnames.Add(instance, ans);
            _hostnames = newHostnames;

            return ans;
        }

        /// <summary>
        /// Creates a string representation of this object.
        /// </summary>
        /// <returns>A string representation of this object.</returns>
        public override string ToString ()
        {
            return (Name == null ? "<No Server Name>" : Name) + " :: " + 
                (XmgmtEndPoint == null ? "<No EndPoint>" : XmgmtEndPoint.ToString());
        }
    }
}
