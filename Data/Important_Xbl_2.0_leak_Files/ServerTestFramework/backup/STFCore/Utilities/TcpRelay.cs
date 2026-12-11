using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;

using ServerTestFramework;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Listens for tcp connections on a port, and relays all that traffic to/from the destination.
    /// You must Dispose() this object when you are done with it, in order to kill the listener thread.
    /// </summary>
    public class TcpRelay: IDisposable
    {
        /// <summary>
        /// Prevent connections from anyone but ourself.
        /// </summary>
        public bool AllowOnlyLocalHost=false;

        /// <summary>
        /// The remote host to which traffic is relayed.
        /// </summary>
        public string Destination
        {
            get { return targetAddr.ToString(); }
        }

        /// <summary>
        /// The port on the remote host.
        /// </summary>
        public ushort RemotePort
        {
            get { return targetPort; }
        }

        /// <summary>
        /// The local port on which we listen for new connections.
        /// </summary>
        public ushort LocalListenPort
        {
            get { return localPort; }
        }

        /// <summary>
        /// Spew connections and relayed data.
        /// </summary>
        public bool Verbose
        {
            get { return verbose; }
            set { verbose=value;  }
        }

        //
        public TcpRelay(string remoteHost, ushort remotePort)
        {
            Startup(remoteHost, remotePort, 0);
        }

        //
        public TcpRelay(string remoteHost, ushort remotePort, ushort localPort)
        {
            Startup(remoteHost, remotePort, localPort);
        }

        /// <summary>
        /// Shuts down the listener thread and connections.
        /// </summary>
        public void Dispose()
        {
            string relayName="local port "+LocalListenPort+" to "+Destination+":"+RemotePort;
            CoreGlobal.RO.Debug("Stopping TCP relay: "+relayName+"...");

            lock (listenerThreadLock)
            {
                listener=null;

                while (connections.Count>0)
                {
                    try
                    {
                        connections.First.Value.local.Close();
                        connections.First.Value.remote.Close();
                    }
                    catch (Exception e)
                    {
                        CoreGlobal.RO.Error("Exception while closing socket: "+e.Message);
                    }

                    connections.RemoveFirst();
                }
            }

            CoreGlobal.RO.Debug("Stopped TCP relay: "+relayName);
        }

        /// <summary>
        /// Override this in order to alter the data before it is relayed from one side to the other.
        /// </summary>
        /// <param name="isRemoteTarget">If true, then the data being processed here is passing from the local side to the remote side.</param>
        public virtual void ProcessData(Connection c, bool isRemoteTarget, byte []incData, out byte []outData)
        {
            outData=incData;
        }

        /// <summary>
        /// Represents a connection on which we are relaying data
        /// </summary>
        public class Connection
        {
            public Socket local;
            public Socket remote;
        };

        #region Internals

        // --

        //constructor work
        private void Startup(string remoteHost, ushort remotePort, ushort localPort)
        {
            targetPort=remotePort;

            //setup the socket
            IPAddress []ipAdd=Dns.GetHostAddresses(remoteHost);
            if (ipAdd.Length<1) throw new System.Exception("Dns lookup failed for: "+remoteHost);
            if (ipAdd.Length>1) CoreGlobal.RO.Warn(remoteHost+" has "+ipAdd.Length+" different addresses.  We are only using: "+ipAdd[0].ToString());
            targetAddr=ipAdd[0];

            listener=new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint ep=new IPEndPoint(IPAddress.Any, localPort);
            listener.Bind(ep);
            this.localPort=(ushort)((IPEndPoint)(listener.LocalEndPoint)).Port;
            listener.Listen(256);

            CoreGlobal.RO.Debug("Started TCP relay: local port "+LocalListenPort+" to "+Destination+":"+RemotePort);

            //start the thread
            ThreadMaker.CreateThread(ListenerProc).Start();
        }

        //listener thread proc
        private void ListenerProc()
        {
            while (true)
            {
                lock (listenerThreadLock)
                {
                    if (listener==null) break;

                    //check the sockets
                    List<Socket> listenList=new List<Socket>();
                    listenList.Add(listener);

                    //List<Socket> checkList0=new List<Socket>();
                    List<Socket> checkList1=new List<Socket>();
                    foreach (Connection c in connections)
                    {
                        //checkList0.Add(c.local);
                        checkList1.Add(c.local);
                        //checkList0.Add(c.remote);
                        checkList1.Add(c.remote);
                    }

                    Socket.Select(listenList, null/*checkList0*/, checkList1, 1000000); //1s timeout

                    //process new connections
                    try
                    {
                        foreach (Socket s in listenList)
                        {
                            Socket local=s.Accept();
                            if (AllowOnlyLocalHost && !IPAddress.IsLoopback(((IPEndPoint)(local.RemoteEndPoint)).Address)) continue;

                            //make a new remote connection for this one
                            if (verbose)
                            {
                                CoreGlobal.RO.Info("New incoming connection: "+local.RemoteEndPoint+".  Will relay to "+targetAddr+":"+targetPort);
                            }

                            Socket remote=new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                            remote.Connect(targetAddr, targetPort);

                            Connection c=new Connection();
                            local.ReceiveTimeout=2000;
                            local.SendTimeout=2000;
                            remote.ReceiveTimeout=2000;
                            remote.SendTimeout=2000;
                            c.local=local;
                            c.remote=remote;
                            connections.AddFirst(c);
                        }
                    }
                    catch (Exception e)
                    {
                        CoreGlobal.RO.Error("TcpRelay: Exception while handling a new connection: "+e.Message);
                    }

                    //process existing connections
                    foreach (Connection c in connections)
                    {
                        try
                        {
                            //check connectedness
                            if (!c.local.Connected)
                            {
                                c.remote.Close();
                                connections.Remove(c);
                                continue;
                            }

                            if (!c.remote.Connected)
                            {
                                c.local.Close();
                                connections.Remove(c);
                                continue;
                            }

                            //relay local to remote
                            if (c.local.Available>0)
                            {
                                byte []inData=new byte[c.local.Available];
                                c.local.Receive(inData);
                                byte []outData;
                                ProcessData(c, true, inData, out outData);

                                if (verbose)
                                {
                                    CoreGlobal.RO.Debug("Outbound data: "+outData.Length+" bytes.");
                                }

                                c.remote.Send(outData);
                            }

                            //relay remote to local
                            if (c.remote.Available>0)
                            {
                                byte []inData=new byte[c.remote.Available];
                                c.remote.Receive(inData);
                                byte []outData;
                                ProcessData(c, false, inData, out outData);

                                if (verbose)
                                {
                                    CoreGlobal.RO.Debug("Inbound data: "+outData.Length+" bytes.");
                                }

                                c.local.Send(outData);
                            }
                        }
                        catch (Exception e)
                        {
                            CoreGlobal.RO.Error("TcpRelay: Exception while processing existing connection: "+e.Message);
                        }
                    }
                }
            }
        }

        // -- private data

        IPAddress targetAddr;
        ushort targetPort;
        ushort localPort;

        Socket listener;
        object listenerThreadLock=new object();

        LinkedList<Connection> connections=new LinkedList<Connection>();

        bool verbose=false;

        #endregion //Internals
    };
};
