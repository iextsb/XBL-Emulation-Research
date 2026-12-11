using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

using xonline.common.config;

using ServerTestFramework;

namespace ServerTestFramework.LiveService
{
    /// <summary>
    /// Summary description for ManagementConsole.
    /// </summary>
    public class ManagementConsole
    {
        private const int MGMT_SEND_TIMEOUT = 5 * 1000;
        private const int MGMT_RECV_TIMEOUT = 30 * 1000;
        private const int MGMT_PORT = 4100;
        static Regex regexSize = new Regex(@"Size=(?<size>[^/n]*)");
        static Regex regexResult = new Regex(@"Result=(?<size>[^/n]*)");

        public static int sendTimeout = MGMT_SEND_TIMEOUT;
        public static int receiveTimeout = MGMT_RECV_TIMEOUT;

        public static Report MCReport = new Report("ManagementConsole");

        public ManagementConsole()
        {
        }

        static public string Execute(string target, string command)
        {
            string ret = String.Empty;
            Execute(target, command, out ret);
            return ret;
        }

        static public bool Execute(string target, string command, out string text)
        {
            uint hr = 0x8015190d;
            TcpClient client = new TcpClient();
            text = string.Empty;
            command = command + "\n";

            MCReport.Debug(String.Format("Executing command: {0}", command));

            //
            //  Set timeouts so we don't hang on management commands.
            //

            client.SendTimeout = sendTimeout;
            client.ReceiveTimeout = receiveTimeout;

            client.NoDelay = true;
            client.Connect(target, MGMT_PORT);

            NetworkStream stream = client.GetStream();
            TextReader reader = new StreamReader(stream);

            if (stream.CanWrite && stream.CanRead)
            {
                byte[] sendBytes = Encoding.ASCII.GetBytes(command);

                stream.Write(sendBytes, 0, sendBytes.Length);

                while (true)
                {
                    string t = reader.ReadLine();
                    if (t == null || t.Length == 0)
                        break;

                    //check the result match.
                    Match resultMatch = regexResult.Match(t);
                    if (resultMatch.Length > 0)
                    {
                        hr = Convert.ToUInt32(resultMatch.Groups[1].Value);
                        break;
                    }

                    Match sizeMatch = regexSize.Match(t);
                    if (sizeMatch.Length == 0)
                    {
                        // Size line not parsed, this must be an error
                        return false;
                    }

                    int dataLength = Convert.ToInt32(sizeMatch.Groups[1].Value);
                    char[] buffer = new char[dataLength];

                    reader.Read(buffer, 0, dataLength);
                    StringBuilder SB = new StringBuilder(dataLength);
                    SB.Append(buffer);
                    text = text + SB.ToString();
                }
            }

            client.Close();

            return HResult.S_OK == hr;
        }

        /// <summary>
        /// Returns a list of all process IDs in of the specified process name for a specific subProcess.
        /// </summary>
        /// <param name="target">The endpoint to query.</param>
        /// <param name="process">The process name, or null for no limitation.</param>
        /// <param name="subProcess">The component name.</param>
        public static int[] GetProcessIDs (IPEndPoint target, string process, string subProcess)
        {
            string lowerProcess = (process != null ? process.ToLower() : null);
            string lowerSubProcess = subProcess.ToLower();

            System.Collections.Generic.List<int> pidList = new List<int>();

            //First execute list to get a list of all processes
            string list;
            if (!Execute(target, "list", out list))
            {
                MCReport.Warn("xmgmt list command failed on " + target.Address + ": " + list);
                return new int[0];
            }

            //Find the lines that contains the pid of the entry we want.  It will look something like: w3wp.exe(2708) AAIFDReflector
            string[] listLines = list.Split(new char[] { '\n' });
            foreach (string line in listLines)
            {
                string lowerLine = line.ToLower();
                lowerLine = lowerLine.Replace("\r", ""); //we don't care about these

                if ((lowerProcess == null || lowerLine.StartsWith(lowerProcess)) && lowerLine.EndsWith(lowerSubProcess))
                {
                    //extract the pid from that line
                    int indFirstParen = lowerLine.IndexOf("(");
                    int indLastParen = lowerLine.IndexOf(")");

                    if (indFirstParen == -1 || indLastParen == -1)
                    {
                        MCReport.Warn("GetProcessIDs: Unexpected format trying to parse process ID out of line, will skip it: " + lowerLine);
                    }
                    else
                    {
                        string pidString = lowerLine.Substring(indFirstParen + 1, indLastParen - indFirstParen - 1);
                        int pid = int.Parse(pidString);
                        pidList.Add(pid);
                    }
                }
            }

            return pidList.ToArray();
        }

        /// <summary>
        /// Returns a list of all process IDs in w3wp for a specific subProcess.
        /// </summary>
        public static int[] GetIISProcessIDs (IPEndPoint target, string subProcess)
        {
            return GetProcessIDs(target, "w3wp", subProcess);
        }

        /// <summary>
        /// Executes a management command on every machine of a specific type, for a specific process.  This will
        ///   prepend the subCommand you provide with "e processid:", where processid is the process id of subProcess.
        /// For example, target might be the ip for xtou_int to get you the pool box that xtou lives on, subProcess
        ///   might be "xtou" to get you the w3wp process id for xtou, and subCommand might be "xrlscan reload".  The
        ///   final command that gets executed then would be something like: "e 12345:xrlscan reload".
        /// </summary>
        public static bool ExecuteOnProcess (IPEndPoint target, string process, string subProcess, string subCommand, out string text)
        {
            //get all proccess IDs for the subProcess... We expect only 1.
            int[] pids = GetProcessIDs(target, process, subProcess);

            if (pids.Length == 0)
            {
                text = "No process id for " + (process != null ? process + ":" : "") + subProcess + 
                    " seems to be running on " + target.Address + " right now.";
                return false;
            }
            else if (pids.Length > 1)
            {
                MCReport.Warn("ExecuteOnProcess: More than one entry found that matches process " + 
                    (process != null ? process + ":" : "") + subProcess + ".  Only the first entry will be used.");
            }

            //build the command and execute it
            string command = "e " + pids[0] + ":" + subCommand;
            return Execute(target, command, out text);
        }

        /// <summary>
        /// Executes a management command on every machine of a specific type, for a specific IIS process.  This will
        ///   prepend the subCommand you provide with "e processid:", where processid is the process id of subProcess.
        /// For example, target might be the ip for xtou_int to get you the pool box that xtou lives on, subProcess
        ///   might be "xtou" to get you the w3wp process id for xtou, and subCommand might be "xrlscan reload".  The
        ///   final command that gets executed then would be something like: "e 12345:xrlscan reload".
        /// </summary>
        public static bool ExecuteOnIISProcess (IPEndPoint target, string subProcess, string subCommand, out string text)
        {
            return ExecuteOnProcess(target, "w3wp", subProcess, subCommand, out text);
        }

        /// <summary>
        /// Executes a management command against all servers of a given interface for a specific process
        /// </summary>
        /// <param name="interfaceName">The interface upon which to execute the command</param>
        /// <param name="process">The process to search for to determine the PID</param>
        /// <param name="subProcess">The sub-process to search for to determine the PID</param>
        /// <param name="subCommand">The command to execute</param>
        /// <param name="text">A list of all of the output generated by the commands</param>
        /// <returns>The boolean AND of the result of all the executions</returns>
        public static bool ExecuteOnAllProcess (String interfaceName, string process, string subProcess, string subCommand, out string text)
        {
            bool result = true;
            String executeText = String.Empty;
            StringBuilder outText = new StringBuilder();

            // Get all servers associated with the given interface
            IPEndPoint[] endPoints = ManagementListener.GetXmgmtEndPoints(interfaceName);

            // For each interface, execute the provided command
            foreach (IPEndPoint endPoint in endPoints)
            {
                result &= ExecuteOnProcess(endPoint, process, subProcess, subCommand, out executeText);
                executeText = executeText.Trim();
                if (executeText.Length > 0)
                {
                    outText.AppendLine(executeText);
                }
            }

            text = outText.ToString();

            return result;
        }

        /// <summary>
        /// Executes a management command against all servers of a given interface for a specific IIS Process
        /// </summary>
        /// <param name="interfaceName">The interface upon which to execute the command</param>
        /// <param name="subProcess">The process to search for to determine the PID</param>
        /// <param name="subCommand">The command to execute</param>
        /// <param name="text">A list of all of the output generated by the commands</param>
        /// <returns>The boolean AND of the result of all the executions</returns>
        public static bool ExecuteOnAllIISProcess (String interfaceName, string subProcess, string subCommand, out string text)
        {
            return ExecuteOnAllProcess(interfaceName, "w3wp", subProcess, subCommand, out text);
        }

        /// <summary>
        /// Opens a connection to the specified management server.
        /// </summary>
        /// <param name="target">The ip address to execute against.</param>
        /// <returns>A TcpClient that is connected to the management server.</returns>
        public static TcpClient OpenManagementConnection (IPEndPoint target)
        {
            TcpClient client = new TcpClient();

            //
            //  Set five second send and receive timeouts so we don't hang on management commands.
            //

            client.SendTimeout = sendTimeout;
            client.ReceiveTimeout = receiveTimeout;

            client.NoDelay = true;

            try
            {
                target.Port = MGMT_PORT;
                client.Connect(target);
            }
            catch (SocketException ex)
            {
                // Wrap the socket exception with something that tells us which target we
                // were trying to connect to 
                throw new UnexpectedTestResultException("Could not connect to management target: " +
                    target.ToString(), ex);
            }

            return client;
        }

        /// <summary>
        /// Executes a management command against the given endpoint's ip address.  Does not actually use the port
        /// specified by the endpoint.
        /// </summary>
        /// <param name="target">The ip address to execute against.</param>
        /// <param name="command">The command to execute.</param>
        /// <param name="text">The response from executing the command.</param>
        /// <returns>True if the command executed successfully, false if it did not.</returns>
        static public bool Execute(IPEndPoint target, string command, out string text)
        {
            bool bReturn = false;
            TcpClient client = null;
            text = "";

            try
            {
                client = OpenManagementConnection(target);
                uint hr = Execute(client, command, out text);
                if (HResult.S_OK == hr)
                {
                    bReturn = true;
                }
                else
                {
                    MCReport.Error("Management command failed: {0}, HR: 0x{1:x} on {2}",
                                   command.Trim(), hr, target.ToString());
                }
            }
            catch (ManagementConsoleException)
            {
            }
            finally
            {
                if (client != null)
                { 
                    client.Close();
                }
            }

            return bReturn;
        }

        /// <summary>
        /// Executes a management command against the given connection, which must already be established.
        /// </summary>
        /// <param name="client">The connection to execute against.</param>
        /// <param name="command">The command to execute.</param>
        /// <param name="text">The response from executing the command.</param>
        /// <returns>The result of executing the command.</returns>
        public static uint Execute(TcpClient client, string command, out string text)
        {
            uint hr = 0x8015190d;
            StringBuilder SB = new StringBuilder();
            text = "";
            command = command + "\n";

            MCReport.Debug(String.Format("Executing command: {0}", command));

            NetworkStream stream = client.GetStream();

            try
            {
                TextReader reader = new StreamReader(stream);

                if (!stream.CanWrite || !stream.CanRead)
                {
                    throw new ManagementConsoleException("Cannot read and write to client stream.");
                }

                byte[] sendBytes = Encoding.ASCII.GetBytes(command);
                stream.Write(sendBytes, 0, sendBytes.Length);

                // 2 ways out, a result line or a line without a proper beginning
                while (true)
                {
                    string t = reader.ReadLine();
                    Match sizeMatch = regexSize.Match(t);
                    Match resultMatch = regexResult.Match(t);

                    if (resultMatch.Length > 0)
                    {
                        hr = Convert.ToUInt32(resultMatch.Groups[1].Value);
                        goto lbDone;
                    }

                    if (sizeMatch.Length == 0)
                    {
                        // Size line not parsed, this must be an error
                        goto lbDone;
                    }

                    int dataLength = Convert.ToInt32(sizeMatch.Groups[1].Value);
                    char[] buffer = new char[dataLength];
                    int totalRead = 0;

                    //read the data in
                    System.DateTime readStartTime = System.DateTime.UtcNow;
                    while (totalRead < dataLength)
                    {
                        int timeoutInMS = receiveTimeout - (int)(System.DateTime.UtcNow - readStartTime).TotalMilliseconds;
                        if (timeoutInMS <= 0)
                        {
                            throw new ManagementConsoleException("Timed out waiting for expected data from the stream.");
                        }
                        stream.ReadTimeout = timeoutInMS;

                        totalRead += reader.Read(buffer, totalRead, dataLength - totalRead);
                    }

                    SB.Append(buffer);
                }

            lbDone:
                text = SB.ToString();

                

                return hr;
            }
            finally
            {
                // This seems to actually close the TCP connection as well
                //stream.Close();
            }
        }

        /// <summary>
        /// Executes a management command against all servers of a given interface.
        /// </summary>
        /// <param name="interfaceName">The interface upon which to execute the command</param>
        /// <param name="command">The command to execute</param>
        /// <returns>The boolean AND of the result of all the executions</returns>
        public static bool ExecuteOnAll(String interfaceName, string command, out string text)
        {
            bool result = true;
            String executeText = String.Empty;
            StringBuilder outText = new StringBuilder();

            IPEndPoint[] endPoints = ManagementListener.GetXmgmtEndPoints(interfaceName);

            foreach (IPEndPoint endPoint in endPoints)
            {
                result &= Execute(endPoint, command, out executeText);
                executeText = executeText.Trim();
                if (executeText.Length > 0)
                {
                    outText.AppendLine(executeText);
                }
            }

            text = outText.ToString();

            return result;
        }

        /// <summary>
        /// A container for a response from an xmgmt command.
        /// </summary>
        public class XmgmtResponse
        {
            public string InterfaceName;
            public string Command;
            public IPEndPoint EndPoint;
            public bool Result;
            public string Response;
        }

        /// <summary>
        /// Executes a management command against all servers of a given interface.
        /// Yields results, thus requiring the entire list to be enumerated in order to be fully executed.
        /// </summary>
        /// <param name="interfaceName">The interface upon which to execute the command</param>
        /// <param name="command">The command to execute</param>
        /// <returns>An IEnumerable&lt;XmgmtResponse&gt; that contains the results of the execution.</returns>
        public static IEnumerable<XmgmtResponse> ExecuteOnAll (String interfaceName, string command)
        {
            IPEndPoint[] endPoints = ManagementListener.GetXmgmtEndPoints(interfaceName);

            foreach (IPEndPoint endPoint in endPoints)
            {
                XmgmtResponse ans = new XmgmtResponse();
                ans.InterfaceName = interfaceName;
                ans.Command = command;
                ans.EndPoint = endPoint;

                ans.Result = Execute(endPoint, command, out ans.Response);

                yield return ans;
            }
        }
    }

    /// <summary>
    /// Attaches to a remote management console and receives trace/logs from it.
    /// </summary>
    public static class ManagementListener
    {        
        #region Sockets

        /// <summary>A 'connection' to a management server.</summary>
        private class Connection
        {
            public IPEndPoint RemoteEP = null;
            public IPEndPoint LocalEP = null;
            public TcpClient TcpClient = null;
            public Socket Socket = null;
            public object TargetLock = new object();

            public byte[] Buffer = new byte[9216]; 
            public Dictionary<string, ListenerCallback> Callbacks = new Dictionary<string, ListenerCallback>();

            public int RefCount = 0;
        }

        /// <summary>The sockets used for all connections.</summary>
        private static Dictionary<IPEndPoint, Connection> _sockets = new Dictionary<IPEndPoint, Connection>();

        /// <summary>
        /// Gets the Connection for a given endpoint.
        /// </summary>
        /// <param name="endpoint">The remote endpoint of the connection.</param>
        /// <returns>The Connection object for the endpoint.</returns>
        private static Connection GetConnectionForEndpoint(IPEndPoint endpoint)
        {
            lock (_sockets)
            {
                // have we already got a connection to that server?
                if (_sockets.ContainsKey(endpoint))
                {
                    return _sockets[endpoint];
                }

                // create the connection
                Connection conn = new Connection();
                conn.RemoteEP = endpoint;


                // including a TCP connection to the server
                conn.TcpClient = new TcpClient();

                conn.TcpClient.NoDelay = true;
                conn.TcpClient.SendTimeout = ManagementConsole.sendTimeout;
                conn.TcpClient.ReceiveTimeout = ManagementConsole.receiveTimeout;

                conn.TcpClient.Connect(endpoint);

                // and the socket
                conn.Socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                conn.Socket.ReceiveBufferSize = 8192 * 4;
                conn.Socket.Bind(new IPEndPoint(((IPEndPoint)conn.TcpClient.Client.LocalEndPoint).Address, 0));
                conn.LocalEP = (IPEndPoint)conn.Socket.LocalEndPoint;

                // remember to actually put it in the cache...
                _sockets.Add(endpoint, conn);

                return conn;
            }
        }

        /// <summary>
        /// Increments the ref count on the connection.
        /// </summary>
        /// <param name="conn">The connection to acquire.</param>
        private static void AcquireConnection(Connection conn)
        {
            // if this is the first one, we need to start listening
            if (Interlocked.CompareExchange(ref conn.RefCount, 1, 0) == 0)
            {
                conn.Socket.BeginReceive(conn.Buffer, 0, conn.Buffer.Length, SocketFlags.None,
                    BeginReceiveCallback, conn);
            }
            else
            {
                Interlocked.Increment(ref conn.RefCount);
            }
        }

        /// <summary>
        /// Receives datagrams from the socket, parses them, and passes them along to the listeners.
        /// </summary>
        /// <param name="result">The async result object.</param>
        private static void BeginReceiveCallback(IAsyncResult result)
        {
            Connection conn = (Connection)result.AsyncState;            
            try
            {
                // we are going to assume that 1 packet == 1 call through this function
                // we are probably wrong for some case, oh well find it through use
                int read = conn.Socket.EndReceive(result);

                if (read == 0)
                {
                    Global.RO.Warn("ManagementListener did not receive any data for {0}", conn.RemoteEP);
                }
                else
                {                        
                    Encoding enc = Encoding.UTF8;
                    //Global.RO.Info(enc.GetString(conn.Buffer, 0, read)); //Took this out because high throughput cases logging so much 
                                                                           //caused themselves to drop some of these packets.                    
                    Datagram packet = new Datagram();
                    int start = 0, semi = -1;

                    packet.RemoteEP = conn.RemoteEP;

                    // process
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find process in datagram."); goto next; }
                    packet.Process = enc.GetString(conn.Buffer, start, semi - start);

                    // process id/domain
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find process id/domain in datagram."); goto next; }

                    string potential_domain_value = enc.GetString(conn.Buffer, start, semi - start);
                    if (!int.TryParse(potential_domain_value, out packet.ProcessID))
                    {
                        // failed to parse the int, so this is a domain string
                        packet.Domain = potential_domain_value;
                        packet.IsManaged = true;
                    }

                    // component
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find component in datagram."); goto next; }
                    packet.Component = enc.GetString(conn.Buffer, start, semi - start);

                    // thread id
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find thread id in datagram."); goto next; }
                    packet.ThreadID = int.Parse(enc.GetString(conn.Buffer, start, semi - start));

                    // area
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find area in datagram."); goto next; }
                    packet.Area = enc.GetString(conn.Buffer, start, semi - start);

                    // level
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find level in datagram."); goto next; }
                    packet.Level = int.Parse(enc.GetString(conn.Buffer, start, semi - start));

                    // event id
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)';') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find event id in datagram."); goto next; }
                    packet.EventID = int.Parse(enc.GetString(conn.Buffer, start, semi - start));

                    // Flow token
                    for (start = ++semi; semi < read; ++semi) { if (conn.Buffer[semi] == (byte)':') { break; } }
                    if (semi >= read) { Global.RO.Error("Failed to find flowtoken in datagram."); goto next; }
                    packet.Flowtoken = enc.GetString(conn.Buffer, start, semi - start);

                    // text
                    if (++semi >= read || conn.Buffer[semi] != (byte)':')
                    {
                        Global.RO.Error("Expecting two colons before log line.");
                        goto next;
                    }

                    if (++semi >= read)
                    {
                        packet.Text = "";
                    }
                    else
                    {
                        packet.Text = enc.GetString(conn.Buffer, semi, read - semi);
                    }

                    // get callback and call it
                    string listen_id = ConstructListenerID(packet.Component, packet.Area);
                    
                    
                    //We updated Xom remote in CL563046 - some tests might be looking for process name 
                    //instead of component name. Keeping this to avoid breaking cases. 
                    string oldListen_id = ConstructListenerID(packet.Process, packet.Area);                    
                                                                                                
                    ListenerCallback callback;

                    if (conn.Callbacks.TryGetValue(listen_id, out callback))
                    {
                        callback(packet);
                    }
                    else
                    {
                        if (conn.Callbacks.TryGetValue(oldListen_id, out callback))
                        {
                            Global.RO.Warn("Matched the datagram to a listener based on process name. This may indicate a mismatch between process name and component name.");
                            callback(packet);
                        }
                        else
                        {
                            Global.RO.Warn("Received datagram with no listener callback: {0}", packet);
                        }
                    }
                }
            }
            catch (ObjectDisposedException)
            {
                // this is standard if the socket got closed on us, no need to spam about it
                // for now we are going to assume that this occured because of DestroyConnection
                return;
            }
            catch (Exception e)
            {
                Global.RO.Error("ManagementListener encountered an error in BeginReceiveCallback:\r\n{0}\r\n{1}",
                    e.Message, e.StackTrace);
            }

        next:
            // we want to do this even if we have an error, but not as a finally, 
            // in case the socket has been shut down
            try
            {
                conn.Socket.BeginReceive(conn.Buffer, 0, conn.Buffer.Length, SocketFlags.None,
                    BeginReceiveCallback, conn);
            }
            catch (ObjectDisposedException)
            {
                // this is standard if the socket got closed on us, no need to spam about it
                // for now we are going to assume that this occured because of DestroyConnection
                return;
            }
            catch (Exception e)
            {
                Global.RO.Error("ManagementListener encountered an error in BeginReceiveCallback, " +
                    "Listeners on {2} have been abandoned:\r\n{0}\r\n{1}",
                    e.Message, e.StackTrace, conn.RemoteEP);
                DestroyConnection(conn);
            }
        }

        /// <summary>
        /// Decrements the ref count on the connection.
        /// </summary>
        /// <param name="conn">The connection to release.</param>
        /// <returns>True if the connection was destroyed, false if not.</returns>
        private static bool ReleaseConnection(Connection conn)
        {
            Interlocked.Decrement(ref conn.RefCount);

            // shut it down
            if (conn.RefCount <= 0)
            {
                DestroyConnection(conn);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Destroys the given connection.
        /// </summary>
        /// <param name="conn">The connection to destroy.</param>
        private static void DestroyConnection(Connection conn)
        {
            try
            {
                lock (_sockets)
                {
                    if (_sockets.ContainsKey(conn.RemoteEP))
                    {
                        if (conn.TcpClient.Connected)
                        {
                            conn.TcpClient.GetStream().Close();
                            conn.TcpClient.Close();
                        }
                        
                        conn.Socket.Close();
                        _sockets.Remove(conn.RemoteEP);

                        foreach (KeyValuePair<string, ListenerCallback> kvp in conn.Callbacks)
                        {
                            if (kvp.Value != null)
                            {
                                kvp.Value(null);
                            }
                        }

                    }
                }
            }
            catch (Exception e)
            {
                Global.RO.Error("ManagementListener encountered an error in DestroyConnection:\r\n{0}\r\n{1}",
                    e.Message, e.StackTrace);
            }
        }

        #endregion

        #region Management Help

        /// <summary>
        /// Constructs the target string given the two endpoints.
        /// </summary>
        /// <param name="remote">The management server endpoint.</param>
        /// <param name="local">The local listener endpoint.</param>
        /// <returns>A string that should be unique to the connection.</returns>
        private static string ConstructTargetString(IPEndPoint remote, IPEndPoint local)
        {
            return remote.ToString() + "to" + local.ToString();
        }

        /// <summary>
        /// Constructs an ID that should be unique to component and area.
        /// </summary>
        /// <param name="component">The component.</param>
        /// <param name="area">The area.</param>
        /// <returns>A string that should be unique to component and area.</returns>
        private static string ConstructListenerID(string component, string area)
        {
            return component.ToLower() + "|" + area.ToLower();
        }

        /// <summary>
        /// Checks for the target under the component on the server.
        /// </summary>
        /// <param name="client">The connection to the management server to check.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="target">The target to check for.</param>
        /// <returns>True if the target is found, false if not.</returns>
        private static bool CheckForTarget(TcpClient client, string component, string target)
        {
            string command = String.Format("e :{0} lt", component);
            string response;

            uint result = ManagementConsole.Execute(client,
                command,
                out response);

            if (result != HResult.S_OK)
            {
                throw new ManagementListenerException("Could not execute '" + command + "' against " +
                    client.Client.RemoteEndPoint.ToString(), response);
            }

            return response.Contains(target);
        }

        /// <summary>
        /// Checks if the target is assigned to any areas under the component on the server.
        /// </summary>
        /// <param name="client">The connection to the management server to check.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="target">The target to check for.</param>
        /// <returns>True if the target is assigned, false if not.</returns>
        private static bool CheckForTargetAreas(TcpClient client, string component, string target)
        {
            string command = String.Format("e :{0} la", component);
            string response;

            uint result = ManagementConsole.Execute(client,
                command,
                out response);

            if (result != HResult.S_OK)
            {
                throw new ManagementListenerException("Could not execute '" + command + "' against " +
                    client.Client.RemoteEndPoint.ToString(), response);
            }

            return response.Contains(target.ToLower());
        }

        /// <summary>
        /// Checks if the area is assigned to a component
        /// </summary>
        /// <param name="client">The connection to the management server to check.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="area">The area to check for.</param>
        /// <returns>True if the area is assigned, false if not.</returns>
        private static bool CheckForArea(TcpClient client, string component, string area)
        {
            string command = String.Format("e :{0} la", component);
            string response;

            uint result = ManagementConsole.Execute(client,
                command,
                out response);

            if (result != HResult.S_OK)
            {
                throw new ManagementListenerException("Could not execute '" + command + "' against " +
                    client.Client.RemoteEndPoint.ToString(), response);
            }

            return response.Contains(area.ToLower());
        }

        /// <summary>
        /// Checks whether the component is managed or unmanaged.
        /// </summary>
        /// <param name="client">The connection to the management server to check.</param>
        /// <param name="component">The component to check.</param>
        /// <returns>True if the component is managed, false if not.</returns>
        private static bool IsComponentManaged(TcpClient client, string component)
        {
            string command = String.Format("e :{0} help", component);
            string response;

            uint result = ManagementConsole.Execute(client,
                command,
                out response);

            if (result != HResult.S_OK)
            {
                throw new ManagementListenerException("Could not execute '" + command + "' against " +
                    client.Client.RemoteEndPoint.ToString(), response);
            }

            return response.Contains("SetContextOnly");
        }

#if false
        /// <summary>
        /// Cleans up all targets for the given connection.
        /// </summary>
        /// <param name="conn">The connection to clean up.</param>
        private static void RemoveTargets (Connection conn)
        {
            string target = ConstructTargetString(conn.RemoteEP, conn.LocalEP);
            string response;

            foreach (string component in conn.Components)
            {
                bool result = ManagementConsole.Execute(conn.RemoteEP,
                    String.Format("e :{0} DeleteTarget {1}", component, target),
                    out response);

                if (!result || !response.StartsWith("Target deleted."))
                {
                    Global.RO.Warn("Unable to delete target '{0}' for component '{2}' on remote server '{1}'.  " +
                        "Response: {3}", target, conn.RemoteEP, component, response);
                }
            }

            conn.Components.Clear();
        }
#endif

        #endregion

        /// <summary>A packet of data received from the management server.</summary>
        public class Datagram
        {
            public IPEndPoint RemoteEP = null;

            // shared between managed/unmanaged
            public string Process = null;
            // assembly gets put here in managed
            public string Component = null;
            public int ThreadID = 0;
            public string Area = null;
            public int Level = 0;
            // message id from managed, may be the same thing...
            public int EventID = 0;
            public string Flowtoken = String.Empty;
            public string Text = null;

            // unique to unmanaged version
            public int ProcessID = 0;

            // unique to managed version
            public string Domain = null;

            public bool IsManaged = false;

            /// <summary>Can be used to store data useful to a consumer of the service.</summary>
            public object UserData = null;

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();

                return String.Format("From {0}::{1}({2}) {3}[{4}]::{5}-{6}({7}) {8}::{9}", Nullify(RemoteEP), Nullify(Process), 
                                                                                           Nullify(ProcessID), Nullify(Component),
                                                                                           Nullify(ThreadID), Nullify(Area),
                                                                                           Nullify(Level), Nullify(EventID),
                                                                                           Nullify(Flowtoken), Nullify(Text));                
            }

            private string Nullify(Object o) 
            {
                string s = o.ToString();
                return (!String.IsNullOrEmpty(s)) ? s : "<null>"; 
            }
        }

        /// <summary>
        /// Create a new Target
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="target">The name of the target.</param>
        /// <param name="targetParameters">The parameters assoicated with the target.</param>
        /// <param name="component">The component to listen to.</param>
        /// <param name="area">The area to listen to.</param>
        /// <param name="callback">The location to send received datagrams.</param>
        public static void CreateTarget(IPEndPoint endpoint, string component, string target, string targetParameters, string area, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                string response;
                uint result = 0;

                lock (conn.TargetLock)
                {
                    if (!CheckForTarget(conn.TcpClient, component, target))
                    {
                        result = ManagementConsole.Execute(conn.TcpClient,
                            String.Format("e :{0} NewTarget {1} {2}",
                                component, target, targetParameters), out response);

                        // accept either managed or unmanaged response here
                        if (result != HResult.S_OK ||
                            !(response.StartsWith("Target " + target + " was created successfully.") || response.StartsWith("Added target " + target)))
                        {
                            throw new ManagementListenerException("Unable to create target on remote server " +
                                endpoint.ToString(), response);
                        }
                    }

                    result = ManagementConsole.Execute(conn.TcpClient,
                        String.Format("e :{0} AddTarget {1} {2}",
                            component, target, area),
                        out response);

                    // accept either managed or unmanaged response here
                    if (result != HResult.S_OK ||
                        !(response.StartsWith("Target " + target + " assigned to area " + area) ||
                        response.StartsWith("Target '" + target + "' assigned to area '" + area + "'")))
                    {
                        throw new ManagementListenerException("Unable to add target to area on remote server " +
                            endpoint.ToString(), response);
                    }

                    //Check for about 5 seconds that your target was added.
                    int tries = 0;
                    while (tries < 10 && !CheckForTarget(endpoint, component, target)) 
                    {
                        Thread.Sleep(500);
                        tries++; 
                    }
                    
                    //Check one last time after the retries.
                    if (!CheckForTarget(endpoint, component, target))
                    {
                        throw new ManagementListenerException("Unable to add target to area on remote server " +
                            endpoint.ToString(), response);
                    }                        
                }
            }
            catch
            {
                ReleaseConnection(conn);
                throw;
            }
        }

        /// <summary>
        /// Remove the target.  This does not delete the target, just removes it
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="target">The targetname.</param>
        /// <param name="component">The component to stop.</param>
        /// <param name="area">The area to stop.</param>
        /// <param name="callback">The location passed in to Listen.</param>
        public static void RemoveTarget(IPEndPoint endpoint, string component, string target, string area, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                string response;

                lock (conn.TargetLock)
                {
                    uint result = ManagementConsole.Execute(conn.TcpClient,
                        String.Format("e :{0} RemoveTarget {1} {2}",
                            component, target, area),
                        out response);

                    if (result != HResult.S_OK ||
                        !(response.StartsWith("Target removed.") ||
                        response.StartsWith("Target '" + target + "' removed from area '" + area + "'")))
                    {
                        throw new ManagementListenerException("Unable to remove target from area on remote server " +
                            endpoint.ToString(), response);
                    }
                }
            }
            catch
            {
                ReleaseConnection(conn);
            }
        }

        /// <summary>
        /// Stops listening on a remote management server.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="target">The name of the target.</param>
        /// <param name="component">The component to stop.</param>
        /// <param name="area">The area to stop.</param>
        /// <param name="callback">The location passed in to Listen.</param>
        public static void DeleteTargetIfNotUsed(IPEndPoint endpoint, string component, string target, string area, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                string response;
                uint result = 0;
                lock (conn.TargetLock)
                {
                    // target is no longer assigned, lets get rid of it
                    if (!CheckForTargetAreas(conn.TcpClient, component, target))
                    {
                        result = ManagementConsole.Execute(conn.TcpClient,
                            String.Format("e :{0} DeleteTarget {1}",
                                component, target),
                            out response);

                        if (result != HResult.S_OK ||
                            !(response.StartsWith("Target deleted.") ||
                            response.StartsWith("Removed " + target + " from targets list")))
                        {
                            throw new ManagementListenerException("Unable to delete target from remote server " +
                                endpoint.ToString(), response);
                        }
                    }
                }
            }
            finally
            {
                ReleaseConnection(conn);
            }
        }

        /// <summary>
        /// Create a new Area
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="area">The name of the target.</param>
        /// <param name="areaSettings">The parameters assoicated with the target.</param>
        /// <param name="component">The component to add to.</param>
        /// <param name="callback">The location to send received datagrams.</param>
        public static void CreateArea(IPEndPoint endpoint, string component, string area, string areaSettings, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                string response;
                uint result = 0;

                lock (conn.TargetLock)
                {
                    if (!CheckForArea(conn.TcpClient, component, area))
                    {
                        result = ManagementConsole.Execute(conn.TcpClient,
                            String.Format("e :{0} NewArea {1} {2}",
                                component, area, areaSettings), out response);

                        // accept either managed or unmanaged response here
                        if (result != HResult.S_OK ||
                            !(response.StartsWith("Area \"" + area + "\" created.")))
                        {
                            throw new ManagementListenerException("Unable to create area on remote server " +
                                endpoint.ToString(), response);
                        }
                    }
                }
            }
            catch
            {
                ReleaseConnection(conn);
                throw;
            }
        }

        /// <summary>
        /// Delete area.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="area">The area.</param>
        /// <param name="component">The component containing area.</param>
        /// <param name="callback">The location passed in to Listen.</param>
        public static void DeleteArea(IPEndPoint endpoint, string component, string area, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                string response;

                lock (conn.TargetLock)
                {
                    uint result = ManagementConsole.Execute(conn.TcpClient,
                        String.Format("e :{0} DeleteArea {1}",
                            component, area),
                        out response);

                    if (result != HResult.S_OK ||
                        !(response.StartsWith("Area removed.") ||
                        response.StartsWith("Area \"" + area + "\" removed.")))
                    {
                        throw new ManagementListenerException("Unable to remove target from area on remote server " +
                            endpoint.ToString(), response);
                    }
                }
            }
            finally
            {
                ReleaseConnection(conn);
            }
        }

        /// <summary>
        /// A callback for the Listener, called every time a datagram is received.
        /// Done on .Net worker threads, please be quick in consuming them and realize that multiple callbacks
        /// can occur at once on different threads.  Receiving a null datagram means that no more will be received.
        /// </summary>
        /// <param name="datagram">The packet of data received.</param>
        public delegate void ListenerCallback(Datagram datagram);

        /// <summary>
        /// Initiate listening on a remote management server.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="component">The component to listen to.</param>
        /// <param name="area">The area to listen to.</param>
        /// <param name="callback">The location to send received datagrams.</param>
        public static void Listen(IPEndPoint endpoint, string component, string area, ListenerCallback callback)
        {
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                string target = ConstructTargetString(endpoint, conn.LocalEP);
                bool component_managed = IsComponentManaged(conn.TcpClient, component);
                string targetParameters = String.Format("type=Remote;Address={0}{1}{2}",
                                conn.LocalEP.Address, (component_managed ? ";Port=" : ":"), conn.LocalEP.Port);

                CreateTarget(endpoint, component, target, targetParameters, area, callback);

                // wire up callback
                string listen_id = ConstructListenerID(component, area);

                if (!conn.Callbacks.ContainsKey(listen_id))
                {
                    conn.Callbacks[listen_id] = callback;
                }
                else
                {
                    conn.Callbacks[listen_id] = (ListenerCallback)Delegate.Combine(conn.Callbacks[listen_id], callback);
                }
            }
            catch
            {
                ReleaseConnection(conn);
                throw;
            }
        }

        /// <summary>
        /// Stops listening on a remote management server.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="component">The component to stop.</param>
        /// <param name="area">The area to stop.</param>
        /// <param name="callback">The location passed in to Listen.</param>
        public static void Stop(IPEndPoint endpoint, string component, string area, ListenerCallback callback)
        {
            
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                string target = ConstructTargetString(endpoint, conn.LocalEP);

                RemoveTarget(endpoint, component, target, area, callback);
                DeleteTargetIfNotUsed(endpoint, component, target, area, callback);

                // unwire callback
                string listen_id = ConstructListenerID(component, area);

                conn.Callbacks[listen_id] = (ListenerCallback)Delegate.Remove(conn.Callbacks[listen_id], callback);
            }
            finally
            {
                ReleaseConnection(conn);
            }
        }

        /// <summary>
        /// Retrieves a list of endpoints for xmgmt for all servers of a specific interface.
        /// </summary>
        public static IPEndPoint[] GetXmgmtEndPoints(string interfaceName)
        {
            string []servers=Global.XEnv.GetServerListByInterface(interfaceName);
            List<IPEndPoint> eps = new List<IPEndPoint>();
            foreach (string serv in servers)
            {
                eps.Add(Global.XEnv.GetInterface(Interface.xmgmtsrv, serv));
            }
            return eps.ToArray();
        }

        /// <summary>
        /// Checks for the target under the component on the server.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="target">The target to check for.</param>
        /// <returns>True if the target is found, false if not.</returns>
        public static bool CheckForTarget(IPEndPoint endpoint, string component, string target)
        {
            bool result = false;
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                lock (conn.TargetLock)
                {
                    result = CheckForTarget(conn.TcpClient, component, target);
                }
            }
            catch
            {
                result = false;
            }
            finally
            {
                ReleaseConnection(conn);
            }
            return result;
        }

        /// <summary>
        /// Checks if the target is assigned to any areas under the component on the server.
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="target">The target to check for.</param>
        /// <returns>True if the target is assigned, false if not.</returns>
        public static bool CheckForTargetAreas(IPEndPoint endpoint, string component, string target)
        {
            bool result = false;
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                lock (conn.TargetLock)
                {
                    result = CheckForTargetAreas(conn.TcpClient, component, target);
                }
            }
            catch
            {
                result = false;
            }
            finally
            {
                ReleaseConnection(conn);
            }
            return result;
        }

        /// <summary>
        /// Checks for area
        /// </summary>
        /// <param name="endpoint">The remote management server.</param>
        /// <param name="component">The component to check.</param>
        /// <param name="area">The area to check for.</param>
        /// <returns>True if the area is assigned, false if not.</returns>
        public static bool CheckForArea(IPEndPoint endpoint, string component, string area)
        {
            bool result = false;
            Connection conn = GetConnectionForEndpoint(endpoint);

            try
            {
                AcquireConnection(conn);

                lock (conn.TargetLock)
                {
                    result = CheckForArea(conn.TcpClient, component, area);
                }
            }
            catch
            {
                result = false;
            }
            finally
            {
                ReleaseConnection(conn);
            }
            return result;
        }

    }

    /// <summary>
    /// An exception in the ManagementConsole class.
    /// </summary>
    public class ManagementConsoleException : Exception
    {
        public ManagementConsoleException(string message) : base(message) { }
    }

    /// <summary>
    /// An exception in the ManagementListener class.
    /// </summary>
    public class ManagementListenerException : Exception
    {
        /// <summary>The xmgmt response associated with this exception, if any.</summary>
        public string XmgmtResponse = null;

        public ManagementListenerException(string message) : base(message) { }
        public ManagementListenerException(string message, string xmgmtResponse) : base(message) { XmgmtResponse = xmgmtResponse; }
    }
}
