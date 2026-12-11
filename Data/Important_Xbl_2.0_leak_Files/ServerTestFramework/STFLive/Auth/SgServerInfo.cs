using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;

using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Represents information about an SG server. This includes the name, xmgmt ip (not 
    /// the datacenter ip in NPDB), and the network path to the SGCFG directory.
    /// </summary>
    public class SgServerInfo
    {
        #region Public Fields

        /// <summary>Machine name of the server.</summary>
        public string Name;
        /// <summary>IP and port of the internet side of the SG.</summary>
        public IPEndPoint InternetIp;
        /// <summary>IP and port of the datacenter side of the SG.</summary>
        public IPEndPoint DatacenterIp;
        /// <summary>IP and port of the Xmgmt service on the server.</summary>
        public IPEndPoint XmgmtIp;
        /// <summary>Path to the SGCFG directory on the server.</summary>
        public string SgcfgPath;

        #endregion

        #region Static singleton

        #region Server List

        private static List<SgServerInfo> _Servers = new List<SgServerInfo>();
        private static volatile bool _ServersInitialized = false;

        /// <summary>
        /// The number of servers that we know of.
        /// </summary>
        public static int NumServers
        {
            get
            {
                if (_ServersInitialized)
                {
                    return _Servers.Count;
                }

                return Servers.Length;
            }
        }

        /// <summary>
        /// The list of servers that we know of.
        /// </summary>
        public static SgServerInfo[] Servers
        {
            get
            {
                if (_ServersInitialized)
                {
                    return _Servers.ToArray();
                }

                lock (_Servers)
                {
                    if (!_ServersInitialized)
                    {
                        string[] serverNames = Global.XEnv.GetServerListByInterface(Interface.sgsvc_int);

                        for (int i = 0; i < serverNames.Length; i++)
                        {
                            // Skip the NAT detection servers
                            if (serverNames[i].ToUpper().Contains("SECUNAT"))
                                continue;

                            // Look up the IP address associated with the server name 
                            // ("XESECUINH001", for instance). Looking up the interface ips of 
                            // "sgsvc_int" does not work. ConfigDB returns the SGMSG 
                            // interface, which XMGMT does not use.
                            IPHostEntry host = null;

                            try
                            {
                                host = Dns.GetHostEntry(serverNames[i]);
                            }
                            catch (SocketException se)
                            {
                                Global.RO.Warn("Could not resolve the server name '{0}': {1}",
                                    serverNames[i], se.Message);
                                continue;
                            }

                            // find the first IPv4 address
                            IPEndPoint ip = null;

                            foreach (IPAddress ipa in host.AddressList)
                            {
                                if (ipa.AddressFamily == AddressFamily.InterNetwork)
                                {
                                    ip = new IPEndPoint(ipa, 4100);
                                }
                            }

                            if (ip == null)
                            {
                                Global.RO.Warn("Could not find an IPv4 address for server '{0}'",
                                    serverNames[i]);
                                continue;
                            }

                            // Try to determine the path to \sgcfg\
                            string path = "";
                            string a = "d$\\webroot\\sgcfg\\";          // typical Testnet
                            string b = "c$\\esp\\webroot\\sgsvc\\sgcfg\\";   // typical Xblob
                            string c = "d$\\esp\\webroot\\sgsvc\\sgcfg\\";   // alternate Xblob
                            if (Directory.Exists("\\\\" + serverNames[i] + "\\" + a))
                                path = a;
                            else if (Directory.Exists("\\\\" + serverNames[i] + "\\" + b))
                                path = b;
                            else if (Directory.Exists("\\\\" + serverNames[i] + "\\" + c))
                                path = c;
                            else
                                path = null; // can't find one, throw an exception on use

                            //ro.Debug("Adding server {0}, ip {1}, path {2}", serverNames[i], 
                            //ip, path);
                            SgServerInfo temp_ssi = new SgServerInfo(serverNames[i], ip, path);

                            // use config to get IPs
                            temp_ssi.InternetIp = Global.XEnv.GetInterface(Interface.sgsvc, temp_ssi.Name);
                            temp_ssi.DatacenterIp = Global.XEnv.GetInterface(Interface.sgsvc_int, temp_ssi.Name);

                            _Servers.Add(temp_ssi);
                        }

                        _ServersInitialized = true;
                    }
                }

                return _Servers.ToArray();
            }
        }

        /// <summary>
        /// The names of the servers that we know of.
        /// Created each call, so reuse if possible.
        /// </summary>
        public static string[] ServerNames
        {
            get
            {
                SgServerInfo[] servers = Servers;
                string[] ans = new string[servers.Length];

                for (int i = 0; i < servers.Length; ++i)
                {
                    ans[i] = servers[i].Name;
                }

                return ans;
            }
        }

        #endregion

        #region Xmgmt and Configuration Reload

        /// <summary>
        /// Executes an Xmgmt command against the endpoint.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="server">The server to execute the command on.</param>
        /// <param name="response">The response from running the command.</param>
        /// <returns>True if the command succeeded; false otherwise.</returns>
        public static bool Execute (string command, IPEndPoint server, out string response)
        {
            return Execute(command, server, out response, 10000);
        }

        /// <summary>
        /// Executes an Xmgmt command against the endpoint.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="server">The server to execute the command on.</param>
        /// <param name="response">The response from running the command.</param>
        /// <param name="timeoutInMS">The timeout for running the command.</param>
        /// <returns>True if the command succeeded; false otherwise.</returns>
        public static bool Execute (string command, IPEndPoint server, out string response, int timeoutInMS)
        {
            bool bSuccess = false;
            response = "";
            try
            {
                ManagementConsole.sendTimeout = timeoutInMS;
                ManagementConsole.receiveTimeout = timeoutInMS;
                bSuccess = ManagementConsole.Execute(server, command, out response);
            }
            catch (System.IO.IOException e)
            {
                Global.RO.Warn("Error executing \"{0}\" on {1}: {2}", command, server, e.Message);
            }
            catch (System.Net.Sockets.SocketException e)
            {
                Global.RO.Warn("Error executing \"{0}\" on {1}: {2}", command, server, e.Message);
            }
            return bSuccess;
        }

        /// <summary>
        /// Executes xmgmt command "reload_config" against all known SG servers.
        /// </summary>
        public static void ReloadConfiguration ()
        {
            ReloadConfiguration(10000, true);
        }

        /// <summary>
        /// Executes xmgmt command "reload_config" against all known SG servers.
        /// </summary>
        public static void ReloadConfiguration (int timeoutInMS, bool waitForFinish)
        {
            bool lsf;
            ReloadConfiguration(timeoutInMS, waitForFinish, out lsf);
        }

        /// <summary>
        /// Calls 'e :sg reload_config' on the SGs.
        /// </summary>
        /// <param name="timeoutInMS">
        /// The maximum amount of time to wait for the reload to finish.
        /// The actual maximum could be up to twice this value.
        /// </param>
        /// <param name="waitForFinish">
        /// If true, waits for the asynchronous reload to finish; if false, returns immediately.
        /// </param>
        /// <param name="luaScriptFailure">
        /// Will be true if a lua script load failure is detected; false otherwise.
        /// </param>
        public static void ReloadConfiguration (int timeoutInMS, bool waitForFinish, out bool luaScriptFailure)
        {
            // start out false
            luaScriptFailure = false;

            SgServerInfo[] sgs = Servers;
            ServerTestFramework.Utilities.Events eventCheck = null;

            if (waitForFinish)
            {
                eventCheck = new ServerTestFramework.Utilities.Events(ServerNames);
                eventCheck.Init();
            }

            string response;
            foreach (SgServerInfo server in sgs)
            {
                if (Execute("e :sg reload_config", server.XmgmtIp, out response, timeoutInMS))
                {
                    //ro.Debug("Successfully reloaded the config on {0}. Response: {1}", 
                    //server.XmgmtIp.ToString(), response.Trim());
                }
                else
                {
                    throw new SgReloadConfigException("Failed to reload config with xmgmt on " + server.Name);
                }
            }

            if (waitForFinish)
            {
                bool reloadFailed = false;

                // wait 2 seconds for scheduled reload to begin
                System.Threading.Thread.Sleep(2000);

                int maxtime = (timeoutInMS - 2000) / 1000;
                for (int i = 0; i < maxtime; ++i)
                {
                    System.Threading.Thread.Sleep(1000);

                    // check for initial failure
                    if (!eventCheck.TestForChangeAll("SgConfig failed using new configuration", false, false))
                    {
                        reloadFailed = true;
                        break;
                    }

                    // check for Lua script failure, finding this multiple times doesn't matter
                    if ((!eventCheck.TestForChangeAll("Configuration error: Failed to load script file", false, false)) ||
                        (!eventCheck.TestForChangeAll("Configuration error: LUA operation failed for script", false, false)))
                    {
                        luaScriptFailure = true;
                    }

                    if (eventCheck.TestForChangeAll("Configuration successfully reloaded", true, false) ||
                        eventCheck.TestForChangeAll("Configuration loaded successfully", true, false))
                    {
                        return;
                    }
                }

                // check for reload error
                if (reloadFailed)
                {
                    if (!eventCheck.TestForChangeAll("SgConfig failed using last known good configuration", false))
                    {
                        Global.RO.Error("In case the test absorbed the exception, the fallback config on the SG failed to reload.  This is very bad (unless Lua caused it).");
                        throw new SgReloadConfigException("Fallback configuration failed, this is a very bad failure (unless Lua caused it).");
                    }

                    throw new SgReloadConfigException("New config failed to load, check the event log of the SGs for more information.");
                }

                throw new SgReloadConfigException("Waited for reload to finish, it did not happen within the timeout.");
            }
        }

        /// <summary>
        /// Executes xmgmt command "reload_challenges" against all known SG servers.
        /// </summary>
        public static void ReloadChallenges ()
        {
            SgServerInfo[] sgs = Servers;

            string response;
            foreach (SgServerInfo server in sgs)
            {
                if (!Execute("e :sg reload_challenges", server.XmgmtIp, out response))
                {
                    throw new SgReloadConfigException("Failed to reload challenges with xmgmt on " + server.Name);
                }
            }
        }

        #endregion

        #region Properties

        /// <summary>Backing for BestInterfaceForVip.</summary>
        private static IPAddress _BestInterfaceForVip;

        /// <summary>The best interface to </summary>
        public static IPAddress BestInterfaceForVip
        {
            get
            {
                if (_BestInterfaceForVip == null)
                {
                    _BestInterfaceForVip = ServerTestFramework.Utilities.IpHelper.GetBestInterface(
                        Global.XEnv.GetVirtualInterface(VirtualInterface.sgsvc).Address);
                }

                return _BestInterfaceForVip;
            }
        }

        #endregion

        #endregion

        #region Individual methods for each server

        public SgServerInfo (string serverName, IPEndPoint xmgmtIp) :
            this(serverName, xmgmtIp, @"d$\webroot\sgcfg")
        {
        }

        public SgServerInfo (string serverName, IPEndPoint xmgmtIp, string pathToSgcfg)
        {
            Name = serverName;
            XmgmtIp = xmgmtIp;
            XmgmtIp.Port = 4100;
            SgcfgPath = pathToSgcfg;
        }

        /// <summary>
        /// Gets a string that is the URL of the requested file on the server.
        /// </summary>
        /// <param name="configFilename">The file to get the URL for.</param>
        /// <returns>A string that is the URL of the requested file on the server.</returns>
        public string URL (string configFilename)
        {
            if (SgcfgPath == null)
            {
                throw new Exception("Unable to find a suitable \\sgcfg\\ directory on server " + Name);
            }

            return "\\\\" + Name + "\\" + SgcfgPath + "\\" + configFilename;
        }

        #endregion
    }

    /// <summary>
    /// Thrown when an error occurs during a configuration reload.
    /// </summary>
    public class SgReloadConfigException : Exception
    {
        public SgReloadConfigException (string message)
            : base(message)
        {
        }
    }
}