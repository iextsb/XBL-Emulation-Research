using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System.Net;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using xonline.common.config;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService
{

    public class ConfigInfo
    {
        public string environment;
        public int siteid;
        public string server;
        public string component;
        public string settingName;
        public string settingvalue = null;
        public bool isStale;
        public DateTime lastEventTime;
        public string settingnewValue = null;

        public string ErrorStr = null;

        public override string ToString()
        {
            return String.Format("[{0}, {1}] [{2}, {3}, {4}] [{5}, {6}, {7}] [{8}] {9}",
                                 environment,
                                 siteid,

                                 server,
                                 component,
                                 settingName,

                                 settingvalue,
                                 settingnewValue,
                                 isStale,

                                 lastEventTime,

                                 (ErrorStr == null ? "" : ErrorStr));
        }
    }

    /// <summary>
    /// Summary description for XConfig.
    /// </summary>
    public class XConfig : InfiniteLifetimeMarshalByRefObject
    {
        internal Report RO=new Report("XConfig");

        Hashtable VInterfaceOverride = new Hashtable();
        Hashtable InterfaceOverride = new Hashtable();

        public XConfig()
        {
        }

        public string GetEnv()
        {
            return Config.Environment;
        }

        public void Initialize(XmlDocument config)
        {
            // load configdb settings
            if (!Global.IsEnvironmentInternal)
            {
                RO.Info("No default Npdb setting specified.");
                Config.NpdbServer = null;
            }
            else
            {
                Config.NpdbServer = Global.CurrentEnvironment.NpdbIp;
                try
                {
                    RO.Info("Using Npdb address {0}", Config.NpdbServer);
                }
                catch
                {
                    RO.Debug("Npdb server not found.");
                }
            }

            //Code to build override map.
            XmlNodeList Node = config.GetElementsByTagName("interfaces");
            if (Node != null && Node.Count >= 1)
            {
                for (int nodeIdx = 0; nodeIdx < Node.Count; nodeIdx++)
                {
                    XmlNodeList Interfaces = Node[nodeIdx].ChildNodes;
                    for (int i = 0; i < Interfaces.Count; i++)
                    {
                        if (Interfaces[i].Name == "interface")
                        {
                            ArrayList ipOverrides = new ArrayList();
                            string intname = Interfaces[i].Attributes["name"].Value;
                            int port = Convert.ToInt32(Interfaces[i].Attributes["port"].Value);

                            XmlNodeList Ilist = Interfaces[i].ChildNodes;
                            for (int j = 0; j < Ilist.Count; j++)
                            {
                                if (Ilist[j].Name == "vip")
                                {
                                    System.Net.IPAddress ip = System.Net.IPAddress.Parse(Ilist[j].InnerText);
                                    if (!VInterfaceOverride.Contains(intname.Trim()))
                                    {
                                        VInterfaceOverride.Add(intname.Trim(), new System.Net.IPEndPoint(ip, port));
                                    }
                                    else
                                    {
                                        VInterfaceOverride[intname.Trim()] = new System.Net.IPEndPoint(ip, port);
                                        //RO.Warn("Duplicate VIP entry found for interface " + intname.Trim() + ".");
                                    }
                                }
                                else if (Ilist[j].Name == "ip")
                                {
                                    System.Net.IPAddress ip = System.Net.IPAddress.Parse(Ilist[j].InnerText);
                                    ipOverrides.Add(new System.Net.IPEndPoint(ip, port));

                                }
                                else
                                {
                                    RO.Info(" Invalid Tag in Interface" + intname + " with name " + Ilist[j].Name);
                                }
                            }

                            if (ipOverrides.Count > 0)
                            {
                                InterfaceOverride[intname.Trim()] = ipOverrides;
                            }

                        }
                        else if (Interfaces[i].Name == "#comment")
                        {
                            continue;
                        }
                        else
                        {
                            RO.Info(" Invalid Tag in Interfaces with name " + Interfaces[i].Name);
                        }
                    }
                }
            }
            RO.Debug("Overridden vinterfaces: {0}", GetOverriddenVInterfaces());
            RO.Debug("Overridden interfaces: {0}", GetOverriddenInterfaces());
        }

        public string GetOverriddenVInterfaces()
        {
            StringBuilder sb = new StringBuilder();
            int iter = 0;
            foreach (object key in VInterfaceOverride.Keys)
            {
                IPEndPoint ip = (IPEndPoint)VInterfaceOverride[key];
                if (iter == 0)
                    sb.Append((string)key + "/" + ip.ToString());
                else
                    sb.Append(", " + (string)key + "/" + ip.ToString());
                iter++;
            }
            return sb.ToString();
        }
        
        public string GetOverriddenInterfaces()
        {
            StringBuilder sb = new StringBuilder();
            int iter = 0;
            foreach (object key in InterfaceOverride.Keys)
            {
                string ips = null;
                ArrayList ipsArray = (ArrayList)InterfaceOverride[key]; 
                for (int i = 0; i < ipsArray.Count; i++)
                {
                    ips += "/" + ((IPEndPoint)ipsArray[i]).ToString();
                }
                if (iter == 0)
                    sb.Append((string)key + ips);
                else
                    sb.Append(", " + (string)key + ips);
                iter++;
            }
            return sb.ToString();
        }

        // check npdb accessibility for each npdb
        private static ArrayList isNpdbAccessible = new ArrayList();

        /// <summary>
        /// Does a relatively quick check for whether we can talk to the NPDB machine or not.
        /// The timeout period for making an NPDB call (via SQL) when the server is not available
        /// is over 1 minute on my machine. This should time out in a couple of seconds. That is
        /// oh-so-much more tolerable.
        /// </summary>
        public static void CheckNpdbAccessibility()
        {
            //if the ip is an empty string, then we have no npdb to connect to, so don't try
            if (!Global.IsEnvironmentInternal)
            {
                throw new ServerTestFramework.Utilities.TimeoutException("No NPDB to access.");
            }

            // If we've already successfully checked, we don't need to do it again. If we
            // really did lose connectivity, then something bad happened and a long timeout
            // with "good" error message is acceptable.  If we've unsuccessfully checked,
            // then we'll keep checking in the hopes that connectivity was restored. I guess
            // this makes sense.
            if (isNpdbAccessible.Contains(Config.NpdbServer))
                return;

            // This should timeout faster than CommonConfig
            IPHostEntry hostInfo;
            try
            {
                hostInfo = System.Net.Dns.GetHostEntry(Config.NpdbServer);
            }
            catch (System.Net.Sockets.SocketException)
            {
                // No host returned, probably means we can't access the NPDB server
                throw new ServerTestFramework.Utilities.TimeoutException("Timed out looking up NPDB server address");
            }
            if (hostInfo.AddressList.Length <= 0)
            {
                // No host returned, probably means we can't access the NPDB server
                throw new ServerTestFramework.Utilities.TimeoutException("Timed out looking up NPDB server address");
            }
            isNpdbAccessible.Add(Config.NpdbServer);
        }

        // InitializeTestServer should only be done once for each npdb
        private static ArrayList testServerInitialized = new ArrayList();

        public void InitializeTestServer()
        {
            //if we're on an external environment, we can't access npdb, so give up now.
            if (!Global.IsEnvironmentInternal)
            {
                return;
            }

            // Override the default site ID for your test server, this is a hack to fool
            // other pieces of code using the config object, otherwise they lookup
            // their virtual interfaces using Config.SiteId which by default is 0.
            // I added this so that I could integrate the CryptoMgr stuff for bulkuser
            // creation.  --jacobr

            if (testServerInitialized.Contains(Config.NpdbServer))
                return;

            // No matter what happens now, we don't really want to attempt it again if 
            // something fails. If it fails, that's it, no second chances.
            testServerInitialized.Add(Config.NpdbServer);

            //if the ip is an empty string, then it was different than the global view of it.
            if (Config.NpdbServer==null || Config.NpdbServer.Length==0)
            {
                RO.Fatal("STF npdb setting and commonconfig npdb settings are mismatched.  This should never happen.");
            }

            //
            Npdb npdb = new Npdb();
            try
            {
                npdb.ConnectToServer();
            }
            catch (DatabaseException de)
            {
                RO.Error("Unable to connect to NPDB:\n"+de);
                return;
            }
            catch (SqlException se)
            {
                RO.Error("Unable to connect to NPDB:\n"+se);
                return;
            }


            // Check for existence of test server first
            SqlDataReader reader = null;
            bool skipInsert = false;
            try
            {
                npdb.ReadData("select * from t_servers where vc_server = \'" + Config.Server + "\' and vc_environment=\'" + Config.Environment + "\'", out reader);
                skipInsert = reader.HasRows;
            }
            catch (Exception ex)
            {
                RO.Error("Npdb.ReadData() failed: {0}", ex.ToString());
            }
            finally
            {
                if (null != reader && !reader.IsClosed)
                {
                    reader.Close();
                }
            }

            // No need to insert another unique server one exists for this machine already
            // and it will find the correct SiteId
            if (!skipInsert)
            {
                string stmt = "insert into t_servers (vc_environment, vc_server, i_site_id, vc_server_state) values (" +
                    "\'" + Config.Environment + "\', " +
                    "\'" + Config.Server + "\', " +
                    Config.MainSiteId.ToString() + ", " +
                    "\'offline\')";

                if (0 == npdb.IssueCommand(stmt))
                {
                    RO.Error("Failed to insert test server. Failed SQL command: {0}", stmt);
                }
            }
        }

        /// <summary>
        /// A separate list of virtual interface overrides that can be changed programmatically.
        /// </summary>
        private Dictionary<string, IPEndPoint> _virtualInterfaceRedirections = null;

        /// <summary>
        /// Will override all GetVirtualInterface calls for the given vinterface names to the specified IP endpoints.
        /// The port will be changed only if it isn't IPEndPoint.MinPort (0).
        /// 
        /// The Dictionary is assumed to be invariant; making changes to it after passing it in can result in
        /// thread safety issues.  To change the redirections, create a new Dictionary.
        /// </summary>
        /// <param name="destinations">The pairs of vinterface names and their new address.</param>
        public void RedirectVirtualInterfaces (Dictionary<string, IPEndPoint> destinations)
        {
            _virtualInterfaceRedirections = destinations;
        }

        //
        public IPEndPoint GetVirtualInterface(string InterfaceName)
        {
            IPEndPoint temp = null;
            string name = InterfaceName.Trim();
            if (VInterfaceOverride.Contains(name))
            {
                temp = (IPEndPoint)VInterfaceOverride[name];
                temp = new IPEndPoint(temp.Address, temp.Port);
            }
            else
            {
                try
                {
                    CheckNpdbAccessibility();
                }
                catch (ServerTestFramework.Utilities.TimeoutException)
                {
                    RO.Warn("Unable to communicate with NPDB. Maybe you need to have an explicit virtual interface override in stf.xml?");
                    RO.Debug("stf.xml override example in /stf/interfaces/ path:");
                    RO.Debug("\t\t<interface name='{0}' port='0'>", name);
                    RO.Debug("\t\t\t<vip>0.0.0.0</vip>");
                    RO.Debug("\t\t</interface>");
                    throw;
                }
                IVirtualInterfaceInfo tmp = (IVirtualInterfaceInfo)Config.GetVirtualInterface(InterfaceName, Site.main);
                temp = new IPEndPoint(tmp.IPAddress, tmp.Port);
            }

            // check for virtual interface redirection
            IPEndPoint new_ip;
            Dictionary<string, IPEndPoint> virs = _virtualInterfaceRedirections;
            if (virs != null && virs.TryGetValue(name, out new_ip))
            {
                temp.Address = new_ip.Address;
                if (new_ip.Port != IPEndPoint.MinPort)
                {
                    temp.Port = new_ip.Port;
                }
            }

            return temp;
        }

        //
        public IPEndPoint GetVirtualInterface(string InterfaceName, int SiteId)
        {
            IPEndPoint temp = null;
            string name = InterfaceName.Trim();
            if (VInterfaceOverride.Contains(name))
            {
                temp = (IPEndPoint)VInterfaceOverride[name];
                temp = new IPEndPoint(temp.Address, temp.Port);
            }
            else
            {
                try
                {
                    CheckNpdbAccessibility();
                }
                catch (ServerTestFramework.Utilities.TimeoutException)
                {
                    RO.Warn("Unable to communicate with NPDB. Maybe you need to have an explicit virtual interface override in stf.xml?");
                    RO.Debug("stf.xml override example in /stf/interfaces/ path:");
                    RO.Debug("\t\t<interface name='{0}' port='0'>", name);
                    RO.Debug("\t\t\t<vip>0.0.0.0</vip>");
                    RO.Debug("\t\t</interface>");
                    throw;
                }
                IVirtualInterfaceInfo tmp = (IVirtualInterfaceInfo)Config.GetVirtualInterface(InterfaceName, SiteId);
                temp = new IPEndPoint(tmp.IPAddress, tmp.Port);
            }

            // check for virtual interface redirection
            IPEndPoint new_ip;
            Dictionary<string, IPEndPoint> virs = _virtualInterfaceRedirections;
            if (virs != null && virs.TryGetValue(name, out new_ip))
            {
                temp.Address = new_ip.Address;
                if (new_ip.Port != IPEndPoint.MinPort)
                {
                    temp.Port = new_ip.Port;
                }
            }

            return temp;
        }

        public string[] GetServerListByComponent(string component)
        {
            string[] retval = null;
            string name = component.ToString();
            if (InterfaceOverride.Contains(name.Trim()))
            {
                ArrayList serverList = (ArrayList)InterfaceOverride[name.Trim()];
                string[] servers = new string[serverList.Count];

                for (int i = 0; i < serverList.Count; i++)
                {
                    IPHostEntry hostInfo = Dns.GetHostEntry(((IPEndPoint)serverList[i]).Address);
                    string[] names = hostInfo.HostName.Split(new char[] { '.' });
                    if (names != null && names.Length > 1)
                        servers[i] = names[0];
                }
                retval = servers;
            }
            else
            {
                CheckNpdbAccessibility();
                string InterfaceName = name;
                if (InterfaceName == "cron")
                {
                    InterfaceName = "cron_int";
                }
                retval = Config.GetServerListByInterface(InterfaceName);
            }
            return retval;
        }

        public string[] GetServerListByInterface(string InterfaceName)
        {
            string[] retval = null;
            string name = InterfaceName.ToString();
            if (InterfaceOverride.Contains(name.Trim()))
            {
                ArrayList serverList = (ArrayList)InterfaceOverride[name.Trim()];
                string[] servers = new string[serverList.Count];

                for (int i = 0; i < serverList.Count; i++)
                {
                    IPHostEntry hostInfo = Dns.GetHostEntry(((IPEndPoint)serverList[i]).Address);
                    string[] names = hostInfo.HostName.Split(new char[] { '.' });
                    if (names != null && names.Length >= 1)
                        servers[i] = names[0];
                }
                retval = servers;
            }
            else
            {
                CheckNpdbAccessibility();
                retval = Config.GetServerListByInterface(InterfaceName);
            }
            return retval;
        }

        public IPEndPoint[] GetBucketMappedInterface(string iface)
        {
            uint i;
            CheckNpdbAccessibility();

            uint BucketCount = Config.GetBucketCount(iface);
            uint ServerCount = 0;
            Hashtable hash   = new Hashtable();

            // For each bucket find the interface and add an endpoint for it
            for (i = 0; i < BucketCount; ++i)
            {
                // Loookup the correct endpoint for the interface and bucket index
                IInterfaceInfo interfaceInfo = null;
                IBucketServer bucketServer = Config.GetBucketServer(iface, i);
                if (bucketServer.NextServerStart >= DateTime.Now)
                {
                    interfaceInfo = bucketServer.NextServer;
                }
                else
                {
                    interfaceInfo = bucketServer.CurrentServer;
                }

                // If we haven't seen this endpoint we'll cache it
                if(!hash.Contains(interfaceInfo.IPAddress))
                {
                    ServerCount++;
                    hash[interfaceInfo.IPAddress] = new IPEndPoint(interfaceInfo.IPAddress, interfaceInfo.Port);
                }
            }

            if(0 == ServerCount)
            {
                throw new StfException("Zero unique servers found in the bucket map");
            }

            // Collapse the hash values ICollection into an array 
            i = 0;
            IPEndPoint []endpoints = new IPEndPoint[ServerCount];
            foreach(IPEndPoint ep in hash.Values)
            {
                endpoints[i++] = ep;
            }

            return endpoints;
        }

        public IPEndPoint[] GetInterface(string InterfaceName)
        {
            IPEndPoint[] IPs = null;

            string name = InterfaceName.ToString();
            if (InterfaceOverride.Contains(name.Trim()))
            {
                ArrayList serverList = (ArrayList)InterfaceOverride[name.Trim()];
                IPs = new IPEndPoint[serverList.Count];
                serverList.CopyTo(IPs, 0);
            }
            else
            {
                CheckNpdbAccessibility();
                string[] servers = Config.GetServerListByInterface(InterfaceName);
                ArrayList serverList = new ArrayList();

                foreach (string server in servers)
                {
                    IInterfaceInfo tmp = Config.GetInterface(server, InterfaceName);
                    // Don't add interfaces that are disabled
                    if (!tmp.NicDisabled)
                        serverList.Add(new IPEndPoint(tmp.IPAddress, tmp.Port));
                }
                IPs = new IPEndPoint[serverList.Count];
                serverList.CopyTo(IPs, 0);
            }

            return IPs;
        }


        public IPEndPoint GetInterface(string InterfaceName, string server)
        {
            IPEndPoint IP = null;

            string name = InterfaceName.ToString();
            if (InterfaceOverride.Contains(name.Trim()))
            {
                ArrayList serverList = (ArrayList)InterfaceOverride[name.Trim()];

                for (int i = 0; i < serverList.Count; i++)
                {
                    IPHostEntry hostInfo = Dns.GetHostEntry(((IPEndPoint)serverList[i]).Address);
                    string[] names = hostInfo.HostName.Split(new char[] { '.' });
                    if (names != null && names.Length >= 1)
                    {
                        if(server== names[0])
                        {
                            IP=(IPEndPoint)serverList[i];
                            break;
                        }
                    }
                }
                
            }
            else
            {
                IInterfaceInfo tmp = Config.GetInterface(server, InterfaceName);
                IP = new IPEndPoint(tmp.IPAddress, tmp.Port);
            }

            return IP;
        }

        public void ExecuteXmgmtCommand(string InterfaceName, string Command)
        {
            ExecuteXmgmtCommand(InterfaceName, Command, 0);
        }

        public void ExecuteXmgmtCommand(string InterfaceName, string Command, int TotalRetries)
        {
            bool failed = false;
            int currentRetries = 0;

            // check if stf.xml has  any overides
            string outparam = null;
            string name = InterfaceName.ToString();
            if (InterfaceOverride.Contains(name.Trim()))
            {
                ArrayList serverList = (ArrayList)InterfaceOverride[name.Trim()];
                for (int i = 0; i < serverList.Count; i++)
                {
overriden_retry:
                    try
                    {
                        IPHostEntry hostInfo = Dns.GetHostEntry(((IPEndPoint)serverList[i]).Address);
                        string[] names = hostInfo.HostName.Split(new char[] { '.' });
                        if (names != null && names.Length >= 1)
                            name = names[0];
                        Global.RO.Info(name);
                        IInterfaceInfo mgmti = Config.GetInterface(name, Interface.xmgmtsrv);
                        Global.RO.Info(mgmti.IPAddress + ":" + mgmti.Port);
                        ManagementConsole.Execute(new IPEndPoint(mgmti.IPAddress, mgmti.Port), Command, out outparam);
                        if (outparam != null && outparam.Length > 1)
                        {
                            Global.RO.Debug(outparam);
                        }
                        failed = false;
                    }
                    catch (System.Exception e)
                    {
                        if (outparam != null && outparam.Length > 1)
                        {
                            Global.RO.Info(outparam.Trim());
                        }
                        Global.RO.Warn("failed to execute xmgmt command \"" + Command + "\" on " + ((IPEndPoint)serverList[i]).ToString() + " for " + InterfaceName + "(" + name + ")");
                        Global.RO.Warn(e.Message);
                        failed = true;
                    }
                    if (failed)
                    {
                        if (currentRetries < TotalRetries)
                        {
                            currentRetries++;
                            System.Threading.Thread.Sleep(10);
                            goto overriden_retry;
                        }
                    }
                }
            }
            else
            {
                string[] servers = GetServerListByInterface(InterfaceName);
                foreach (string server in servers)
                {
nonoverriden_retry:
                    string ip="";
                    try
                    {
                        IInterfaceInfo tmp = Config.GetInterface(server, Interface.xmgmtsrv);
                        ip=tmp.IPAddress.ToString();
                        ManagementConsole.Execute(new IPEndPoint(tmp.IPAddress, tmp.Port), Command, out outparam);
                        if (outparam != null && outparam.Length > 1)
                        {
                            Global.RO.Debug(outparam.Trim());
                        }
                        failed = false;
                    }
                    catch (System.Exception e)
                    {
                        if (outparam != null && outparam.Length > 1)
                        {
                            Global.RO.Info(outparam);
                        }
                        Global.RO.Warn("failed to execute xmgmt command \"" + Command + "\" on " + server + " for " + InterfaceName + " = " + ip);
                        Global.RO.Warn(e.Message);
                        failed = true;
                    }
                    if (failed)
                    {
                        if (currentRetries < TotalRetries)
                        {
                            currentRetries++;
                            goto nonoverriden_retry;
                        }
                    }
                }
            }
        }

        // Execute a Xmgmt command on a particular server
        // doesn't check if stf.xml has any overides
        public void ExecuteXmgmtCommandOneServer(string serverName, string Command)
        {
            string outparam = null;

            string ip="";
            try
            {
                IInterfaceInfo tmp = Config.GetInterface(serverName, Interface.xmgmtsrv);
                ip=tmp.IPAddress.ToString();
                ManagementConsole.Execute(new IPEndPoint(tmp.IPAddress, tmp.Port), Command, out outparam);
                if (outparam != null && outparam.Length > 1)
                {
                    Global.RO.Debug(outparam.Trim());
                }
            }
            catch (System.Exception)
            {
                if (outparam != null && outparam.Length > 1)
                {
                    Global.RO.Info(outparam);
                }
                Global.RO.Warn("failed to execute xmgmt command \"" + Command + "\" on " + serverName + "(" + ip + ")");
            }
        }

        public bool GetBoolSetting(string _setting)
        {
            return Config.GetBoolSetting(_setting);

        }

        public int GetIntSetting(string _setting)
        {
            return Config.GetIntSetting(_setting);
        }

        public long GetLongSetting(string _setting)
        {
            return Config.GetLongSetting(_setting);
        }

        public double GetDoubleSetting(string _setting)
        {
            return Config.GetDoubleSetting(_setting);
        }

        public string GetSetting(string _setting)
        {
            return Config.GetSetting(_setting);
        }

        public SettingState GetOverrideSettingState(string component, string server, string _setting, int siteId)
        {
            string environ = Config.Environment;
            SettingState tmp = new SettingState(environ, component, server, _setting, siteId);

            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();

                string gsetsql = "SELECT  [vc_value] FROM [t_setting_overrides] ";
                string whereclause = "WHERE vc_environment= '" + environ + "' AND vc_component='" + component + "' AND i_site_id='" + siteId + "' AND vc_server='" + server + "' AND vc_setting='" + _setting + "'";

                SqlDataReader reader = null;

                try
                {
                    npdb.ReadData(gsetsql + whereclause, out reader);

                    if (reader != null && reader.HasRows)
                    {
                        tmp.wasoverriden = true;

                        // assume ok because of HasRows
                        reader.Read();

                        tmp.oldvalue = reader.GetString(0);

                        if (reader.Read())
                        {
                            throw new Exception("More than one match for override of setting " + _setting + ", please investigate");
                        }
                    }
                }
                finally
                {
                    if (reader != null)
                    {
                        reader.Close();
                    }
                }
            }

            return tmp;
        }

        // this functions add the setting in t_setting_overrides table and returns the old setting.
        public SettingState OverrideSetting(string component, string server, string _setting, string _settingValue)
        {
            return OverrideSetting(component, server, _setting, _settingValue, 1);
        }

        // this functions add the setting in t_setting_overrides table and returns the old setting.
        public SettingState OverrideSetting(string component, string server, string _setting, string _settingValue, int siteId)
        {
            string environ = Config.Environment;
            SettingState tmp = GetOverrideSettingState(component, server, _setting, siteId);

            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();

                string whereclause = "WHERE vc_environment= '" + environ + "' AND vc_component='" + component + "' AND i_site_id='" + siteId + "' AND vc_server='" + server + "' AND vc_setting='" + _setting + "'";

                if (tmp.wasoverriden)
                {
                    string updatesql = "UPDATE [t_setting_overrides] SET [vc_value]='" + _settingValue + "'";
                    if (npdb.IssueCommand(updatesql + whereclause) < 1)
                        throw new Exception("failed to update setting in t_setting_overrides");

                }
                else
                {
                    string insertsql = "INSERT INTO [t_setting_overrides]([vc_environment], [vc_component], [i_site_id], [vc_server], [vc_setting], [vc_value])";
                    insertsql += "VALUES('" + environ + "','" + component + "','" + siteId + "','" + server + "','" + _setting + "','" + _settingValue + "')";

                    if (npdb.IssueCommand(insertsql) < 1)
                        throw new Exception("failed to insert setting in t_setting_overrides");
                }
            }

            return tmp;
        }

        /// <summary>
        /// Restores the overridden setting to the state that it was before.
        /// </summary>
        /// <param name="state">The state before the override.</param>
        public void RestoreOverrideSettingState (SettingState state)
        {
            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();

                string whereclause = "WHERE vc_environment= '" + state.Environment + "' AND vc_component='" + state.Component + 
                    "' AND i_site_id='" + state.Site + "' AND vc_server='" + state.Server + "' AND vc_setting='" + state.Setting + "'";

                if (state.wasoverriden)
                {
                    string updatesql = "UPDATE [t_setting_overrides] SET [vc_value]='" + state.oldvalue + "' ";
                    if (npdb.IssueCommand(updatesql + whereclause) < 1)
                        throw new Exception("failed to update setting in t_setting_overrides");
                }
                else
                {
                    string gsetsql = "delete FROM [t_setting_overrides] ";
                    if (npdb.IssueCommand(gsetsql + whereclause) < 1)
                        throw new Exception("failed to delete setting " + state.Setting + " from t_setting_overrides");
                }
            }
        }

        public void DeleteOverrideSetting(string component, string server, string _setting)
        {
            DeleteOverrideSetting(component, server, _setting, 1);
        }

        public void DeleteOverrideSetting(string component, string server, string _setting, int siteId)
        {
            Npdb npdb = null;
            try
            {
                npdb = new Npdb();
                npdb.ConnectToServer();

                string gsetsql = "delete FROM [t_setting_overrides] ";
                string whereclause = "WHERE vc_environment= '" + Config.Environment + "' AND vc_component='" + component + "' AND i_site_id='" + siteId + "' AND vc_server='" + server + "' AND vc_setting='" + _setting + "'";


                if (npdb.IssueCommand(gsetsql + whereclause) < 1)
                    throw new Exception("failed to delete setting " + _setting + " from  t_setting_overrides");



            }
            finally
            {
                if (npdb != null)
                    npdb.Close();
            }

        }

        public MultisettingState GetMultisettingOverrideState(string settingName)
        {
            string env=GetEnv();
            MultisettingState mss=new MultisettingState();
            mss.Environment=env;
            mss.Setting=settingName;

            System.Collections.Generic.List<IndividualMultisettingState> settingValues=new System.Collections.Generic.List<IndividualMultisettingState>();

            string query="select vc_component, i_site_id, vc_server, vc_value, uid_value_id from t_multisetting_overrides where vc_environment='"+env+"' and vc_multisetting='"+settingName+"'";

            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();
                SqlDataReader reader;
                npdb.ReadData(query, out reader);
                using (reader)
                {
                    while (reader.Read())
                    {
                        IndividualMultisettingState imss=new IndividualMultisettingState();
                        imss.Component=(string)reader[0];
                        imss.Site=(int)reader[1];
                        imss.Server=(string)reader[2];
                        imss.Value=(string)reader[3];
                        imss.Id=(System.Guid)reader[4];
                        settingValues.Add(imss);
                    }
                }
            }

            mss.OldValues=settingValues.ToArray();
            return mss;
        }

        public void RestoreMultisettingOverrideState(MultisettingState oldState)
        {
            ClearMultisettingOverride(oldState.Environment, oldState.Setting);

            foreach (IndividualMultisettingState imss in oldState.OldValues)
            {
                AddMultisettingOverride(oldState.Environment, imss.Component, imss.Site, imss.Server, oldState.Setting, imss.Value); //NOTE: sproc doesn't let is restore imss.Id, but that's ok.
            }
        }

        public void AddMultisettingOverride(string multisetting, string value)
        {
            AddMultisettingOverride(GetEnv(), "ALL", -1, "ALL", multisetting, value);
        }

        public void AddMultisettingOverride(string component, int site, string server, string multisetting, string value)
        {
            AddMultisettingOverride(GetEnv(), component, site, server, multisetting, value);
        }

        public void AddMultisettingOverride(string environment, string component, int site, string server, string multisetting, string value) //NOTE: sproc doesn't us let restore (System.Guid id) but that's ok.
        {
            using (SqlConnection sql = new SqlConnection(Config.NpdbConnectionString))
            {
                sql.Open();

                SqlCommand cmd = new SqlCommand("dbo.p_config_add_multisetting_override");
                cmd.Connection = sql;
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@multisetting", SqlDbType.NVarChar).Value = multisetting;
                cmd.Parameters.Add("@value", SqlDbType.NVarChar).Value = value;
                if ("ALL" != environment)
                    cmd.Parameters.Add("@environment", SqlDbType.NVarChar).Value = environment;
                if ("ALL" != component)
                    cmd.Parameters.Add("@component", SqlDbType.NVarChar).Value = component;
                if (-1 != site)
                    cmd.Parameters.Add("@site_id", SqlDbType.Int).Value = site;
                if ("ALL" != server)
                    cmd.Parameters.Add("@server", SqlDbType.NVarChar).Value = server;

                cmd.ExecuteNonQuery();
            }
        }

        public void ClearMultisettingOverride(string settingName)
        {
            ClearMultisettingOverride(GetEnv(), settingName);
        }

        public void ClearMultisettingOverride(string environment, string settingName)
        {
            StaticNpdb.ExecuteNonQuery("delete from t_multisetting_overrides where vc_environment='"+environment+"' and vc_multisetting='"+settingName+"'");
        }

        /// MultiSettingAdd:
        /// Add a given multisetting to t_multisetting_overrides
        ///
        /// Parameters:
        ///    environment - vc_environment of Live Server environment
        ///    component - vc_component of Live Server component
        ///    site - i_site_id of Live Server site id
        ///    server - vc_server of Live Server server
        ///    multisetting - vc_multisetting to add
        ///    value - vc_value for the multisetting
        ///
        /// Returns n/a
        //The name on this function is misleading (it doesn't affect the base setting, only the overrides), should switch to a more descriptive name
        public void MultiSettingAdd(string environment, string component, string site, string server, string multisetting, string value)
        {
            Global.RO.Warn("XConfig.MultiSettingAdd is deprectaed.  Call AddMultisettingOverride instead.");
            AddMultisettingOverride(environment, component, int.Parse(site), server, multisetting, value);
        }

        /// MultiSettingAddBase:  Add a given multisetting to t_multisettings
        public void MultiSettingAddBase(string multisetting, string value)
        {
            //TODO: Rename this to AddMultisettingBase
            // Brandenburg isn't in R1, so manually edited this out during integrate.
            //if (Global.CurrentEnvironment.ConfigSource == ConfigType.ConfigSvc)
            //{
            //    Global.RO.Warn("MultiSettingAdd not yet implemented for ConfigType.ConfigSvc");
            //}
            //else if (Global.CurrentEnvironment.ConfigSource == ConfigType.NPDB)
            //{
            //    // NPDB 
                string[] servers = Config.GetServerListByInterface(Interface.npdb);
                string srv = servers[0]; // Grab the first server for that connection string
                IInterfaceInfo npdb = Config.GetInterface(srv, Interface.npdb);
                using (SqlConnection sql = new SqlConnection(npdb.SqlConnectionString))
                {
                    sql.Open();

                    SqlCommand cmd = new SqlCommand();
                    cmd.Connection = sql;
                    cmd.CommandType = CommandType.Text;

                    cmd.CommandText += "insert into dbo.t_multisettings (vc_multisetting, vc_value) values (@vc_multisetting, @vc_value)";

                    cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multisetting;
                    cmd.Parameters.Add("@vc_value", SqlDbType.NVarChar).Value = value;

                    cmd.ExecuteNonQuery();
                }
            //}
            //else
            //{
            //    throw new Exception("Unable to access environment.");
            //}
        }

        /// MultiSettingDelete: 
        /// Delete a given multisetting from t_multisetting_overrides (for a given environment)      
        ///
        /// Parameters:
        ///    environment - vc_environment of Live Server environment
        ///    component - vc_component of Live Server component
        ///    site - i_site_id of Live Server site id
        ///    server - vc_server of Live Server server
        ///    multisetting - vc_multisetting to delete
        ///
        /// Returns n/a
        public void MultiSettingDelete(string environment, string component, string site, string server, string multisetting)
        {
            //TODO: Rename this to DeleteMultisettingOverride
            using (SqlConnection sql = new SqlConnection(Config.NpdbConnectionString))
            {
                sql.Open();

                SqlCommand cmd = new SqlCommand();
                cmd.Connection = sql;
                cmd.CommandType = CommandType.Text;

                cmd.CommandText = "print 'Deleting Multisetting Override with parameters: @multisetting = ' + @vc_multisetting + ' @environment = ' + @vc_environment + ' @component = ' + @vc_component + ' @siteId = ' + cast(@i_site_id as varchar) + ' @server = ' + @vc_server\n";
                cmd.CommandText += "delete dbo.t_multisetting_overrides " +
                                    "where vc_environment = @vc_environment " +
                                    "and vc_component = @vc_component " +
                                    "and i_site_id = @i_site_id " +
                                    "and vc_server = @vc_server " +
                                    "and vc_multisetting = @vc_multisetting\n";
                cmd.CommandText += "print cast(@@rowcount as varchar) + ' Rows deleted.'";

                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = component;
                cmd.Parameters.Add("@i_site_id", SqlDbType.Int).Value = site;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;
                cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multisetting;

                cmd.ExecuteNonQuery();
            }
        }

        /// MultiSettingDelete: 
        /// Delete a specific multisetting from t_multisetting_overrides (for a given environment)      
        ///
        /// Parameters:
        ///    environment - vc_environment of Live Server environment
        ///    component - vc_component of Live Server component
        ///    site - i_site_id of Live Server site id
        ///    server - vc_server of Live Server server
        ///    multisetting - vc_multisetting to delete
        ///    value - vc_value to delete
        ///
        /// Returns n/a
        public void MultiSettingDeleteValue(string environment, string component, string site, string server, string multisetting, string value)
        {
            //TODO: Rename this to DeleteMultisettingOverride
            using (SqlConnection sql = new SqlConnection(Config.NpdbConnectionString))
            {
                sql.Open();

                SqlCommand cmd = new SqlCommand();
                cmd.Connection = sql;
                cmd.CommandType = CommandType.Text;

                cmd.CommandText = "print 'Deleting Multisetting Override with parameters: @multisetting = ' + @vc_multisetting + ' @environment = ' + @vc_environment + ' @component = ' + @vc_component + ' @siteId = ' + cast(@i_site_id as varchar) + ' @server = ' + @vc_server\n";
                cmd.CommandText += "delete dbo.t_multisetting_overrides " +
                                    "where vc_environment = @vc_environment " +
                                    "and vc_component = @vc_component " +
                                    "and i_site_id = @i_site_id " +
                                    "and vc_server = @vc_server " +
                                    "and vc_multisetting = @vc_multisetting\n" + 
                                    "and vc_value = @vc_value\n";
                cmd.CommandText += "print cast(@@rowcount as varchar) + ' Rows deleted.'";

                cmd.Parameters.Add("@vc_environment", SqlDbType.NVarChar).Value = environment;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = component;
                cmd.Parameters.Add("@i_site_id", SqlDbType.Int).Value = site;
                cmd.Parameters.Add("@vc_server", SqlDbType.NVarChar).Value = server;
                cmd.Parameters.Add("@vc_multisetting", SqlDbType.NVarChar).Value = multisetting;
                cmd.Parameters.Add("@vc_value", SqlDbType.NVarChar).Value = value;

                cmd.ExecuteNonQuery();
            }
        }

        public string[] MultiSettingRead(string multisetting)
        {
            string[] servers = Config.GetServerListByInterface(Interface.npdb);
            string srv = servers[0]; // Grab the first server for that connection string
            return Config.GetMultiSetting(multisetting, srv);
        }

        //process here is a name like "kdcsvc"
        public ConfigInfo GetSettingFromServerProcess(string process, string server, string _setting, bool forceReload)
        {
            string outparam = null;
            //e kdcsvc:XblConfig configcache settings
            string Command = "e "+process+":XblConfig configcache setting " + _setting.ToString();

            IInterfaceInfo tmp = Config.GetInterface(server, Interface.xmgmtsrv);
            IPEndPoint xmgmtsrv = new IPEndPoint(tmp.IPAddress, tmp.Port);

            if (forceReload)
            {
                //e kdcsvc:XblConfig configcacherefresh
                string reloadcmd = "e "+process+":XblConfig configcacherefresh ";
                ManagementConsole.Execute(xmgmtsrv, reloadcmd, out outparam);
            }

            ManagementConsole.Execute(xmgmtsrv, Command, out outparam);

            //out put   ="{testnet,1,XEPOOLIIS015,xstatsfd,stats_AllowAlternateDestination}{false,False,1/1/0001 12:00:00 AM,<null>}";
            return parseConfigCacheStr(outparam);
        }

        //"component" here is a name like "xmacs" or "aamodule" or "xrlscan"
        public ConfigInfo GetSettingFromServer(string component, string server, string _setting, bool forceReload)
        {
            //CheckConfigDataSourceAccessibility();

            string outparam = null;
            string Command = "e :" + component + " configcache setting " + _setting.ToString();
            IInterfaceInfo tmp = Config.GetInterface(server, Interface.xmgmtsrv);
            IPEndPoint xmgmtsrv = new IPEndPoint(tmp.IPAddress, tmp.Port);

            if (forceReload)
            {
                ForceConfigReload(component);
            }

            ManagementConsole.Execute(xmgmtsrv, Command, out outparam);

            //eg out put   ="{setting}{value,isStale,lastEventTime,newValue}\r\n{xarb_GarbageCollectionIntervalInSeconds}{10,False,1/1/0001 12:00:00 AM,<null>}\r\n";
            ConfigInfo info = parseConfigCacheStr(outparam);
            info.server = server;
            info.component = component;
            return info;
        }

        /// <summary>
        /// Uses xmgmt to force a config reload on all servers that expose the given interface.
        /// </summary>
        /// <param name="targetInterface">The interface that needs to reload its config.</param>
        public void ForceConfigReload (string targetInterface)
        {
            ExecuteXmgmtCommand(targetInterface, "e :" + targetInterface + " configcacherefresh");
        }

        public void CheckForUpdates()
        {
            Config.CheckForUpdates();
        }

        protected ConfigInfo parseConfigCacheStr(string data)
        {
            ConfigInfo tmp = new ConfigInfo();
            if (data.StartsWith("Error:"))
            {
                tmp.ErrorStr = data;
                return tmp;
            }


            string[] cinfos = data.Split(new char[] { ',', '{', '}' });

            if (cinfos.Length != 23)
            {
                throw new Exception("Config cache string has bad format: Expecting 23 fields, but received " + cinfos.Length + 
                                    ".  Data follows:" + data);
            }

            //tmp.environment = cinfos[12];
            //tmp.siteid = Int32.Parse(cinfos[13]);
            //tmp.server = cinfos[14];
            //tmp.component = cinfos[15];
            tmp.settingName = cinfos[16];
            tmp.settingvalue = cinfos[18];
            string IsStale = cinfos[19].Trim();
            if (IsStale.ToLower() == "true")
                tmp.isStale = true;
            else
                tmp.isStale = false;


            tmp.lastEventTime = DateTime.Parse(cinfos[20]);
            if ("<null>" == cinfos[21])
                tmp.settingnewValue = null;
            else
                tmp.settingnewValue = cinfos[21];

            return tmp;


        }

        public int GetStorageCacheRefreshTimer(int domainID)
        {
            SqlDataReader reader = null;

            using (SqlConnection sql = new SqlConnection(Config.NpdbConnectionString))
            {
                sql.Open();

                SqlCommand cmd = new SqlCommand();
                cmd.Connection = sql;
                cmd.CommandType = CommandType.Text;

                try
                {
                    cmd.CommandText = String.Format("select i_read_cache_seconds from t_storage_domains where i_domain_id={0} and vc_environment={1}", domainID, GetEnv());
                    reader = cmd.ExecuteReader();
                }
                catch (Exception) // If the environment doesn't exist
                {
                    cmd.CommandText = String.Format("select i_read_cache_seconds from t_storage_domains where i_domain_id={0} and vc_environment='ALL'", domainID);
                    reader = cmd.ExecuteReader();
                }

                reader.Read();
                int result = reader.GetInt32(reader.GetOrdinal("i_read_cache_seconds"));
                reader.Close();
                return result;
            }

        }

        public void SetStorageCacheRefreshTimer(int domainID, int refreshTimer)
        {
            SqlDataReader reader = null;
            using (SqlConnection sql = new SqlConnection(Config.NpdbConnectionString))
            {
                sql.Open();

                SqlCommand cmd = new SqlCommand();
                cmd.Connection = sql;
                cmd.CommandType = CommandType.Text;

                // First, we need to check to see if our environment has a setting on the table
                cmd.CommandText = String.Format("select i_read_cache_seconds from t_storage_domains where i_domain_id={0} and vc_environment='{1}'", domainID, GetEnv());

                reader = cmd.ExecuteReader();
                if (!reader.Read()) // Our environment is not in the table
                {
                    reader.Close();
                    cmd.CommandText = String.Format("select * from t_storage_domains where i_domain_id={0} and vc_environment='ALL'", domainID);
                    reader = cmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        reader.Close();
                        throw new Exception("There is no storage domain with i_domain_id=" + domainID);
                    }

                    string values = "";

                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        if (!values.Equals("")) // Not the beginning
                            values += ",";

                        bool quote = false;
                        if (reader.GetName(i).StartsWith("vc_")) // Needs to be wrapped in quotes
                            quote = true;

                        if (quote) values += "'";

                        string value = reader.GetValue(i).ToString();

                        if (value.Equals("")) 
                        {
                            value = "0";
                        }
                        else if (value.Equals("ALL")) // This is the one parameter we want to change.
                        {
                             value=GetEnv();
                        }

                        values += value;
                        if (quote) values += "'";
                    }

                    reader.Close();
                    cmd.CommandText = "insert into t_storage_domains values (" + values + ")";
                    cmd.ExecuteNonQuery();

                } // Our environment is now on the table                                        


                reader.Close();
                cmd.CommandText = String.Format("update t_storage_domains set i_read_cache_seconds={0} where i_domain_id={1} and vc_environment='{2}'", refreshTimer, domainID, GetEnv());
                cmd.ExecuteNonQuery();
                
            }

        }
    }


    public class SettingState
    {
        public string oldvalue = null;
        public bool wasoverriden = false;

        public string Environment;
        public string Component;
        public string Server;
        public string Setting;
        public int Site;

        public SettingState () { }

        public SettingState (string environment, string component, string server, string setting, int site)
        {
            Environment = environment;
            Component = component;
            Server = server;
            Setting = setting;
            Site = site;
        }
    }

    public class IndividualMultisettingState
    {
        public string Component;
        public string Server;
        public int Site;
        public System.Guid Id;
        public string Value;
    }

    public class MultisettingState
    {
        public IndividualMultisettingState []OldValues;
        public string Environment;
        public string Setting;
    }

    public class ConfigTestBase : TestBase
    {
        public static string component;
        private string _component;
        public static string Interface = null;
        public string setting;
        public string settingval;
        public bool forceReload = true;
        public bool IsSettingDynamic = true;

        public ConfigTestBase()
        {
            _component = component;
        }

        public ConfigTestBase(string _setting, string settingvalue, bool IsDynamic)
            : base(_setting.ToString())
        {
            _component = component;
            setting = _setting;
            settingval = settingvalue;
            IsSettingDynamic = IsDynamic;
        }

        public ConfigTestBase(string _setting, string settingvalue)
            : base(_setting.ToString())
        {
            _component = component;
            setting = _setting;
            settingval = settingvalue;
        }

        public ConfigTestBase(string componentOverride, string _setting, string settingvalue)
            : base(_setting.ToString())
        {
            _component = componentOverride;
            setting = _setting;
            settingval = settingvalue;
        }

        public virtual void Initialize()
        {
        }

        override protected void Execute()
        {

            Initialize();
            SettingState overridenSet = null;
            string[] server = null; ;

            try
            {
                if(Interface ==null)
                    Interface=_component;
                server = Global.XEnv.GetServerListByInterface(Interface);
                if (server != null && server.Length >= 1)
                {
                    overridenSet = Global.XEnv.OverrideSetting(_component, server[0], setting, settingval);
                    ConfigInfo srvCfgInfo = Global.XEnv.GetSettingFromServer(_component, server[0], setting, forceReload);
                    Verify(srvCfgInfo, overridenSet.oldvalue);
                }
                else
                    throw new Exception("No servers listed under this component " + _component);
            }
            finally
            {
                //
                if (overridenSet !=null && overridenSet.wasoverriden)
                {
                    if (server != null && server.Length >= 1)
                        Global.XEnv.OverrideSetting(_component, server[0], setting, overridenSet.oldvalue);
                }
                else
                {
                    if (server != null && server.Length >= 1)
                        Global.XEnv.DeleteOverrideSetting(_component, server[0], setting);
                }
            }
            ResultCode = TEST_RESULTS.PASSED;
        }

        public virtual void Verify(ConfigInfo srvCfgInfo, string OldSettingVal)
        {

            if (srvCfgInfo.ErrorStr != null)
                throw new Exception(srvCfgInfo.ErrorStr);

            if (IsSettingDynamic)
            {
                if (srvCfgInfo.settingvalue != settingval || srvCfgInfo.settingnewValue != null || srvCfgInfo.isStale != false)
                    throw new Exception("Server failed to dynamicly pickup setting (" + srvCfgInfo.settingName + ")");


            }
            else
            {
                if (srvCfgInfo.settingvalue != OldSettingVal || srvCfgInfo.settingnewValue != settingval || srvCfgInfo.isStale != true)
                    throw new Exception("Server dynamicly picked setting (" + srvCfgInfo.settingName + ") that needed restart");

            }

        }
    }
}
