using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;
using System.Xml;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;

using PirateSGTest;

[assembly: RootNode(typeof(AntiDos.AntiDos))]

// disable warning about a volatile ref not being volatile
#pragma warning disable 420

namespace AntiDos
{
    public class AntiDos : TestNode
    {
        private AntiDosForm _form = null;
        private AntiDosState _state = null;
        private bool _running = false;
        private Thread _client_manager = null;
        private Dictionary<Client.Behavior, LinkedList<Client>> _clients = null;
        private Random rand = new Random();

        public static readonly IPEndPoint Target = new IPEndPoint(IPAddress.Parse("10.198.103.110"), 13100);
        public const string AntiDosXRL = "/test/antidos";
        public const string NonAntiDosXRL = "/test/nonantidos";

        public override void OneTimeInitializeStress (System.Xml.XmlDocument config)
        {
            base.OneTimeInitializeStress(config);

            _state = new AntiDosState();

            _form = new AntiDosForm(_state);
            _form.Show();

            ThreadPool.QueueUserWorkItem(new WaitCallback(DBSetup));
        }

        public static void DBSetup (object dontcare)
        {
            try
            {
                // set up policies
                ActiveAuthHttpConfig.PolicyEntry policy = new ActiveAuthHttpConfig.PolicyEntry(AntiDosXRL, false, null,
                    false, true);
                ActiveAuthHttpConfig.SetPolicyEntry(policy);

                policy.Path = NonAntiDosXRL;
                policy.AntiDOS = false;
                ActiveAuthHttpConfig.SetPolicyEntry(policy);

                ActiveAuthHttpConfig.AAModuleReload();
            }
            catch (Exception e)
            {
                Global.RO.Error(e.ToString());
            }
        }

        public override void OneTimeDeinitializeStress ()
        {
            base.OneTimeDeinitializeStress();

            if (_form != null)
            {
                _form.Close();
            }
        }

        public override void InitializeStress (XmlDocument config)
        {
            base.InitializeStress(config);

            AntiDosSettingUtils.SaveInitial();
            _state.Reset();
            _state.TrackingThreshold = AntiDosSettingUtils.CurrentTrackingThreshold;
            _state.ThrottlingThreshold = AntiDosSettingUtils.CurrentThrottlingThreshold;
            _state.BlockingThreshold = AntiDosSettingUtils.CurrentBlockingThreshold;
            _state.MaxRecordsToTrack = int.Parse(AntiDosSettingUtils.CurrentMaxRecordsToTrack);
            _state.BanTimeInSeconds = int.Parse(AntiDosSettingUtils.CurrentBanTimeInSeconds);

            _clients = new Dictionary<Client.Behavior, LinkedList<Client>>();

            _client_manager = new Thread(new ThreadStart(ClientManager));
            _client_manager.Start();

            _running = true;
        }

        public override void DeinitializeStress ()
        {
            _running = false;

            AntiDosSettingUtils.RevertToInitial();

            base.DeinitializeStress();
        }

        /// <summary>
        /// This function creates and manages the clients
        /// </summary>
        private void ClientManager ()
        {
            try
            {
                while (_running)
                {
                    DateTime now = DateTime.Now;

                    // create clients if necessary
                    int humans_needed = _state.NumberHuman - GetClientList(Client.Behavior.Human).Count;
                    int clockworks_needed = _state.NumberClockwork - GetClientList(Client.Behavior.Clockwork).Count;
                    int constant_needed = _state.NumberConstant - GetClientList(Client.Behavior.Constant).Count;
                    int flood_needed = _state.NumberFlood - GetClientList(Client.Behavior.Flood).Count;
                    int relentless_needed = _state.NumberRelentless - GetClientList(Client.Behavior.Relentless).Count;

                    while ((humans_needed != 0 || clockworks_needed != 0 || constant_needed != 0 || 
                            flood_needed != 0 || relentless_needed != 0)
                        && DateTime.Now.Subtract(now).Milliseconds < 75)
                    {
                        humans_needed = ChangeClientCount(humans_needed, Client.Behavior.Human);
                        clockworks_needed = ChangeClientCount(clockworks_needed, Client.Behavior.Clockwork);
                        constant_needed = ChangeClientCount(constant_needed, Client.Behavior.Constant);
                        flood_needed = ChangeClientCount(flood_needed, Client.Behavior.Flood);
                        relentless_needed = ChangeClientCount(relentless_needed, Client.Behavior.Relentless);
                    }

                    Thread.Sleep(Math.Max(100 - DateTime.Now.Subtract(now).Milliseconds, 0));
                }

                lock (_clients)
                {
                    foreach (Client.Behavior behavior in _clients.Keys)
                    {
                        while (_clients[behavior].Count > 0)
                        {
                            FreeClient(behavior);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Global.RO.Error(e.ToString());
            }
        }

        private LinkedList<Client> GetClientList (Client.Behavior behavior)
        {
            if (_clients.ContainsKey(behavior))
            {
                return _clients[behavior];
            }

            lock (_clients)
            {
                LinkedList<Client> temp = new LinkedList<Client>();
                _clients.Add(behavior, temp);
                return temp;
            }
        }

        private int ChangeClientCount (int num, Client.Behavior behavior)
        {
            if (num > 0)
            {
                for (int i = 0; i < 10 && num > 0; ++i, --num)
                {
                    if (!CreateClient(behavior))
                    {
                        ++num;
                    }
                }
            }
            else if (num < 0)
            {
                for (int i = 0; i < 10 && num < 0; ++i, ++num)
                {
                    FreeClient(behavior);
                }
            }

            return num;
        }

        private bool CreateClient (Client.Behavior state)
        {
            ClientInfo clifo = null;
            LinkedList<Client> list = GetClientList(state);

            try
            {
                Client cli = new Client(_state);
                clifo = _state.AcquireClientInfo();

                if (clifo == null)
                {
                    return false;
                }

                cli.Initialize(clifo);
                cli.State = state;
                cli.Start();

                lock (list)
                {
                    list.AddLast(cli);
                }
            }
            catch
            {
                if (clifo != null)
                {
                    _state.ReleaseClientInfo(clifo);
                }

                throw;
            }

            return true;
        }

        private void FreeClient (Client.Behavior state)
        {
            LinkedList<Client> list = GetClientList(state);
            Client cli = null;

            lock (list)
            {
                cli = list.First.Value;
                list.RemoveFirst();
            }

            _state.ReleaseClientInfo(cli.ClientInfo);
            cli.Stop();
        }
    }

    /// <summary>
    /// Contains the state for AntiDos activities.
    /// </summary>
    public class AntiDosState
    {
        public AntiDosState () { }

        #region Client List

        protected string _client_file = null;
        protected List<ClientInfo> _clients = null;
        protected LinkedList<ClientInfo> _free_clients = null;

        public string ClientFile
        {
            get { return _client_file; }
        }

        public int ClientListSize
        {
            get { return (_clients == null ? 0 : _clients.Count); }
        }

        public void LoadClientFile ()
        {
            LoadClientFile("AntiDosClients.xml");
        }

        public void LoadClientFile (string filename)
        {
            List<ClientInfo> loaded = new List<ClientInfo>();
            LinkedList<ClientInfo> free = new LinkedList<ClientInfo>();

            XmlDocument doc = new XmlDocument();
            doc.Load(filename);

            XmlNodeList nodes = doc.GetElementsByTagName("client");

            foreach (XmlNode node in nodes)
            {
                XmlAttribute ip = node.Attributes["ip"];
                XmlAttribute ipEnd = node.Attributes["ipEnd"];
                XmlAttribute port = node.Attributes["port"];

                // its a range
                if (ipEnd != null)
                {
                    byte[] ip_begin = IPAddress.Parse(ip.Value).GetAddressBytes();
                    byte[] ip_end = IPAddress.Parse(ipEnd.Value).GetAddressBytes();

                    while (true)
                    {
                        for (int i = 0; i < 4; ++i)
                        {
                            if (ip_begin[i] > ip_end[i])
                            {
                                goto Done;
                            }
                            if (ip_begin[i] < ip_end[i])
                            {
                                break;
                            }
                        }

                        ClientInfo temp = new ClientInfo(ip_begin);
                        loaded.Add(temp);
                        free.AddLast(temp);

                        // increment ip_begin (assume a single class a at most)
                        if (ip_begin[3] == 255)
                        {
                            if (ip_begin[2] == 255)
                            {
                                ip_begin[1] += 1;
                                ip_begin[2] = 0;
                                ip_begin[3] = 0;
                            }
                            else
                            {
                                ip_begin[2] += 1;
                                ip_begin[3] = 0;
                            }
                        }
                        else
                        {
                            ip_begin[3] += 1;
                        }
                    }

                Done: ;
                }
                // single client
                else
                {
                    ClientInfo temp = new ClientInfo(ip.Value, (port == null ? "0" : port.Value));
                    loaded.Add(temp);
                    free.AddLast(temp);
                }
            }

            lock (this)
            {
                _client_file = filename;
                _clients = loaded;
                _free_clients = free;
                ClientsToUse = ClientListSize;
            }
        }

        #endregion

        #region Runtime Clients

        public int ClientsToUse = 0;
        public int NumberHuman { 
            get { return ClientsToUse - (NumberClockwork + NumberConstant + NumberFlood + NumberRelentless); } 
        }
        public int NumberClockwork = 0;
        public int NumberConstant = 0;
        public int NumberFlood = 0;
        public int NumberRelentless = 0;

        public AttackType Attack = AttackType.SilentButDeadly;

        /// <summary>
        /// Pulls a client off the free list.
        /// </summary>
        /// <returns>The ClientInfo object.</returns>
        public ClientInfo AcquireClientInfo ()
        {
            lock (_free_clients)
            {
                if (_free_clients.Count == 0)
                {
                    Global.RO.Warn("Attempted to get a client when the list was empty.");
                    return null;
                }

                ClientInfo temp = _free_clients.First.Value;
                _free_clients.RemoveFirst();
                return temp;
            }
        }

        /// <summary>
        /// Puts a client back on the free list.
        /// </summary>
        /// <param name="cli">The ClientInfo object.</param>
        public void ReleaseClientInfo (ClientInfo cli)
        {
            lock (_free_clients)
            {
                _free_clients.AddLast(cli);
            }
        }

        public double Scale = 1.0;

        protected long _response_none = 0;
        protected long _response_good = 0;
        protected long _response_false_positive = 0;
        protected long _response_blocked = 0;
        protected long _response_false_negative = 0;
        protected long _response_error = 0;

        public void ReportNoResponse ()
        {
            Interlocked.Increment(ref _response_none);
            Global.RO.Warn("Got null response");
        }

        public void ReportGoodResponse ()
        {
            Interlocked.Increment(ref _response_good);
        }

        public void ReportFalsePositive ()
        {
            Interlocked.Increment(ref _response_false_positive);
        }

        public void ReportBlockedResponse ()
        {
            Interlocked.Increment(ref _response_blocked);
        }

        public void ReportFalseNegative ()
        {
            Interlocked.Increment(ref _response_false_negative);
            Global.RO.Warn("Got false negative");
        }

        public void ReportErrorResponse (int status)
        {
            Interlocked.Increment(ref _response_error);
            Global.RO.Error("Received error response: {0}", status);
        }

        #endregion

        #region Server State

        protected volatile string _test_case = null;

        protected volatile int _req_in_prog = 0;
        protected volatile int _active_clients = 0;
        protected volatile ServerState _expected_state = ServerState.None;

        protected int _tracking_on = 0;
        protected int _tracking_off = 0;
        protected int _throttling_on = 0;
        protected int _throttling_off = 0;
        protected int _blocking_on = 0;
        protected int _blocking_off = 0;
        protected int _max_records = 0;
        protected int _ban_time = 0;

        public string CurrentTestCase { get { return _test_case; } }

        public int RequestsInProgress { get { return _req_in_prog; } }
        public int ActiveClients { get { return _active_clients; } }
        public int AverageRequestsPerClient
        {
            get
            {
                int rip = _req_in_prog;
                int ac = _active_clients;

                return (ac == 0 ? 0 : rip / ac);
            }
        }
        public ServerState ExpectedState { get { return _expected_state; } }

        public string TrackingThreshold
        {
            get { return _tracking_on.ToString() + ", " + _tracking_off.ToString(); }
            set { ParseThreshold(value, ref _tracking_on, ref _tracking_off); }
        }

        public string ThrottlingThreshold
        {
            get { return _throttling_on.ToString() + ", " + _throttling_off.ToString(); }
            set { ParseThreshold(value, ref _throttling_on, ref _throttling_off); }
        }

        public string BlockingThreshold
        {
            get { return _blocking_on.ToString() + ", " + _blocking_off.ToString(); }
            set { ParseThreshold(value, ref _blocking_on, ref _blocking_off); }
        }

        protected void ParseThreshold (string threshold, ref int larger, ref int smaller)
        {
            string[] splitted = threshold.Split(',', ';');

            if (splitted.Length == 0 || splitted.Length > 2)
            {
                throw new Exception("Bad threshold value");
            }

            larger = int.Parse(splitted[0]);

            if (splitted.Length == 1)
            {
                smaller = larger;
            }
            else
            {
                smaller = int.Parse(splitted[1]);

                if (larger < smaller)
                {
                    int temp = larger;
                    larger = smaller;
                    smaller = temp;
                }
            }
        }

        public int MaxRecordsToTrack
        {
            get { return _max_records; }
            set { _max_records = value; }
        }

        public int BanTimeInSeconds
        {
            get { return _ban_time; }
            set { _ban_time = value; }
        }

        /// <summary>
        /// Should be called by clients when they send a request to the server.
        /// </summary>
        /// <param name="cli">The client making the request.</param>
        /// <returns>True if the request should succeed; false if it should be blocked.</returns>
        public bool BeginRequest (Client cli)
        {
            // increment global count
            DetermineExpectedState(Interlocked.Increment(ref _req_in_prog));

            // do global count and active clients if necessary
            int cli_rip = Interlocked.Increment(ref cli.RequestsInProgress);

            // we went from 0 to 1, thus becoming active
            if (cli_rip == 1)
            {
                Interlocked.Increment(ref _active_clients);
            }

            if (_expected_state == ServerState.None)
            {
                return true;
            }

            int throttle_limit = AverageRequestsPerClient;

            if (cli.BanTime.AddSeconds(_ban_time) > DateTime.Now && cli.RequestsInProgress > throttle_limit)
            {
                return false;
            }

            if (_expected_state == ServerState.Tracking)
            {
                return true;
            }

            if (_expected_state == ServerState.Blocking || cli.RequestsInProgress > throttle_limit)
            {
                cli.BanTime = DateTime.Now;
                return false;
            }

            return true;
        }

        public void EndRequest (Client cli)
        {
            // decrement global count
            Interlocked.Decrement(ref _req_in_prog);

            // do global count and active clients if necessary
            int cli_rip = Interlocked.Decrement(ref cli.RequestsInProgress);

            // we went from 1 to 0, thus becoming inactive
            if (cli_rip == 0)
            {
                Interlocked.Decrement(ref _active_clients);
            }
        }

        protected void DetermineExpectedState (int current_rip)
        {
            switch (_expected_state)
            {
                case ServerState.None:
                    if (current_rip >= _tracking_on) { _expected_state = ServerState.Tracking; }
                    break;

                case ServerState.Tracking:
                    if (current_rip >= _throttling_on) { _expected_state = ServerState.Throttling; }
                    else if (current_rip < _tracking_off) { _expected_state = ServerState.None; }
                    break;

                case ServerState.Throttling:
                    if (current_rip >= _blocking_on) { _expected_state = ServerState.Blocking; }
                    else if (current_rip < _throttling_off) { _expected_state = ServerState.Tracking; }
                    break;

                case ServerState.Blocking:
                    if (current_rip < _blocking_off) { _expected_state = ServerState.Throttling; }
                    break;
            }
        }

        #endregion

        public void Reset ()
        {
            if (_client_file == null)
            {
                LoadClientFile();
            }
            else
            {
                _free_clients.Clear();

                foreach (ClientInfo cli in _clients)
                {
                    _free_clients.AddLast(cli);
                }
            }

            Attack = AttackType.SilentButDeadly;

            _req_in_prog = 0;
            _active_clients = 0;
            _expected_state = ServerState.None;
            
            _response_none = 0;
            _response_good = 0;
            _response_false_positive = 0;
            _response_blocked = 0;
            _response_false_negative = 0;
            _response_error = 0;
        }
    }

    /// <summary>
    /// Contains information about a client.
    /// </summary>
    public class ClientInfo
    {
        /// <summary>
        /// The localish endpoint, 0 port means it is a local endpoint, non-zero means it is a remote tcp relay.
        /// </summary>
        public IPEndPoint ClientEndPoint = null;

        public ClientInfo (string ip, string port)
        {
            ClientEndPoint = new IPEndPoint(IPAddress.Parse(ip), int.Parse(port));
        }

        public ClientInfo (byte[] ip)
        {
            ClientEndPoint = new IPEndPoint(new IPAddress(ip), 0);
        }
    }

    /// <summary>
    /// The states that the server can be in with respect to AntiDos.
    /// </summary>
    public enum ServerState
    {
        None,
        Tracking,
        Throttling,
        Blocking
    }

    /// <summary>
    /// The different types of attacks that can be made with the 'abnormal' clients.
    /// </summary>
    public enum AttackType
    {
        /// <summary>Clients operate as normal... or do they... no, they do.</summary>
        SilentButDeadly,
        /// <summary>Distributed DoS, all at approximately equal levels.</summary>
        IfWeAllAttackAtOnce,
        /// <summary>A single client goes nuts.</summary>
        ThereCanBeOnlyOne,
    }
}
