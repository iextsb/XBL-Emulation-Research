using System;
using System.Collections.Generic;
using System.Threading;

namespace ServerTestFramework.LiveService.Auth
{

    /// <summary>
    /// A collection of SGConnections that are managed by the pool.
    /// </summary>
    public class SGConnectionPool
    {

        /// <summary>
        /// The threads that are being used to keep the connections going.
        /// </summary>
        private List<Thread> Threads;

        /// <summary>
        /// The connections in the pool.
        /// </summary>
        private SGConnection[] Connections;

        /// <summary>
        /// The index that is used by the threads to walk through the connections.
        /// </summary>
        private int ThreadConnectionPointer;

        /// <summary>
        /// The transport for use by the connections.
        /// </summary>
        private XspUdp Transport;

        /// <summary>
        /// The number of threads to use to keep the connections going.
        /// </summary>
        public int ThreadCount { get; private set; }

        /// <summary>
        /// The number of connections that are in the pool.
        /// </summary>
        public int MaxConnectionCount { get; private set; }

        /// <summary>
        /// True if the pool is running; false if it is not.
        /// </summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Create a new connection pool with default values.
        /// </summary>
        public SGConnectionPool ()
        {
            ThreadCount = 4;
            MaxConnectionCount = 10000;
            NewConnection = CreateNewConnection;
            ProcessChallenge = PrivateProcessChallenge;
        }

        /// <summary>
        /// Create a new connection pool with specified values.
        /// </summary>
        public SGConnectionPool (int threadCount, int maxConnectionCount) : this()
        {
            ThreadCount = threadCount;
            MaxConnectionCount = maxConnectionCount;
        }

        /// <summary>
        /// Start the connection pool, which creates and signs in all of the connections.
        /// </summary>
        public void Start ()
        {
            Threads = new List<Thread>();
            Connections = new SGConnection[MaxConnectionCount];
            ThreadConnectionPointer = 0;
            Transport = new XspUdp();

            IsRunning = true;

            try
            {
                for (int i = 0; i < ThreadCount; ++i)
                {
                    Thread t = new Thread(ThreadHandler);
                    t.Start();
                    Threads.Add(t);
                }
            }
            catch
            {
                Stop();
                throw;
            }
        }

        /// <summary>
        /// Stops the connection pool, which signs out all of the connections and discards them.
        /// </summary>
        public void Stop ()
        {
            IsRunning = false;

            if (Threads != null)
            {
                for (int i = 0; i < Threads.Count; ++i)
                {
                    Threads[i].Join();
                }

                Threads = null;
            }

            Connections = null;

            if (Transport != null)
            {
                Transport.Close();
                Transport = null;
            }
        }

        /// <summary>
        /// The thread start function for keeping the connections going.
        /// </summary>
        private void ThreadHandler ()
        {
            while (IsRunning)
            {
                try
                {
                    long currentIndex = ((uint)(Interlocked.Increment(ref ThreadConnectionPointer) - 1)) % Connections.Length;
                    SGConnection conn = Connections[currentIndex];

                    if (conn == null)
                    {
                        conn = (NewConnection ?? CreateNewConnection)();
                        Connections[currentIndex] = conn;
                    }

                    // check if we are disconnected
                    if (conn.State == SGConnection.ConnectionState.Disconnected)
                    {
                        // attempt to connect and go back around
                        if (conn.SinceLastKeyexInit >= conn.KeyExchangeMinRetryTime)
                        {
                            conn.ConnectAsync();
                        }
                        continue;
                    }

                    // always pump the queue
                    conn.ProcessReceiveQueue();

                    switch (conn.State)
                    {
                        case SGConnection.ConnectionState.Disconnected:
                            // disconnected by server
                            continue;

                        case SGConnection.ConnectionState.ConnectWait:
                            if (conn.SinceLastKeyexInit.TotalMilliseconds >= conn.KeyExchangeTimeoutInMs)
                            {
                                // keyex timeout
                                conn.SetDisconnected();
                            }
                            continue;
                    }

                    // check for a challenge
                    if (conn.HasCurrentChallenge && ProcessChallenge != null)
                    {
                        ProcessChallenge(conn);
                    }

                    // if needed, send a heartbeat
                    conn.SendHeartbeat(true);
                }
                catch (Exception e)
                {
                    Global.RO.Error(e.ToString());
                }
            }

            // no longer running, we need to disconnect everyone
            for (int i = 0; i < Connections.Length; ++i)
            {
                try
                {
                    long currentIndex = ((uint)(Interlocked.Increment(ref ThreadConnectionPointer) - 1)) % Connections.Length;
                    SGConnection conn = Connections[currentIndex];

                    if (conn == null)
                    {
                        continue;
                    }

                    conn.Disconnect();
                }
                catch (Exception e)
                {
                    Global.RO.Error(e.ToString());
                }
            }
        }

        public SGConnection BorrowConnection ()
        {
            return null;
        }

        public void ReturnConnection (SGConnection conn)
        {
        }

        /// <summary>
        /// Backing for DefaultSite.
        /// </summary>
        private static SiteInfo _DefaultSite;

        /// <summary>
        /// The default site to use for connections.
        /// </summary>
        public static SiteInfo DefaultSite
        {
            get
            {
                if (_DefaultSite == null)
                {
                    _DefaultSite = SiteInfoManager.GetDefaultSgSite().CloneDeep();
                }

                return _DefaultSite;
            }
        }

        /// <summary>Creates a new SgConnection.</summary>
        public SGConnection CreateNewConnection ()
        {
            return CreateNewConnection(AuthContext.ClientTypes.Xenon, 1);
        }

        /// <summary>Creates a new SgConnection.</summary>
        public SGConnection CreateNewConnection (AuthContext.ClientTypes clientType, int numUsers)
        {
            SGConnection ans = new SGConnection();

            ans.Context = new AuthContext(clientType);
            ans.Context.Site = DefaultSite;
            ans.Context.Authdata = Authdata_Base.NewDefaultFromSite(ans.Context.Site);
            ans.Transport = Transport;

            // Set some user names.  DefaultAuthData() will detect this and
            // make up unique puids for us.
            ans.Context.ClearUsers();
            for (int i = 0; i < numUsers; i++)
            {
                ans.Context.SetUser("sgtestuser" + i, i);
            }

            SgClient.SetDefaultAuthdata(ans.Context, ans.Context.Authdata);

            return ans;
        }

        /// <summary>Our challenge handler; will at least respond.</summary>
        private void PrivateProcessChallenge (SGConnection conn)
        {
            SecMsgSgToXbChal chal = conn.CurrentChallengePacket;

            if (chal == null)
            {
                return;
            }

            SecMsgXbToSgChalAck ack = new SecMsgXbToSgChalAck() { ChallengeNonce = chal.ChallengeNonce };
            conn.Send(ack);

            SecMsgXbToSgChalResp2 resp = new SecMsgXbToSgChalResp2() { ChallengeNonce = chal.ChallengeNonce };
            conn.Send(resp);
        }

        /// <summary>
        /// Delegate to create a new SGConnection.
        /// </summary>
        /// <returns>A new SGConnection.</returns>
        public delegate SGConnection NewConnectionDelegate ();

        /// <summary>
        /// Called when a new connection needs to be created.
        /// </summary>
        public NewConnectionDelegate NewConnection;

        /// <summary>
        /// Delegate to process challenges.
        /// </summary>
        /// <param name="conn">The connection that has the challenge.</param>
        public delegate void ProcessChallengeDelegate (SGConnection conn);

        /// <summary>
        /// Called when a connection has a challenge to be processed.
        /// </summary>
        public ProcessChallengeDelegate ProcessChallenge;

    }

}
