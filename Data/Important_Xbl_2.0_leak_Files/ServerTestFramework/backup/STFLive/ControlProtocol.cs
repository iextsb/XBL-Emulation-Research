using System;
using System.Threading;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Collections;

namespace ServerTestFramework.LiveService
{
    public delegate void CmdListener_Stop();

    public enum PortConstants
    {
        Server = 65450,
        ServerCommand =65451
    }

    public class Controller
    {
        public int                  heartbeatTimeoutSecs    = 300;
        
        protected Register          msgRegister             = new Register();
        protected byte[]            bytesRegister           = null;
        protected AutoResetEvent    ShutDownEvent           = new System.Threading.AutoResetEvent(false);
        protected int               listenerPort            = 0;
        protected Thread            threadCommand;
        protected Thread            threadHeartbeat;
        protected IPEndPoint        epControllerServer      = null;
        
        // Function delegates
        protected CmdListener_Stop  funcStop                = null;

        /// <summary>
        /// Main thread for sending heartbeat messages to the server. Also responsible for sending
        /// initial register message, which is the same as a heartbeat.
        /// </summary>
        public void HeartbeatThread()
        {

            // Create socket
            FDTransaction.MyUdpClient sock = new FDTransaction.MyUdpClient();
            sock.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.SendTimeout,1000);

            // Send the intial 'start' message
            SendStart(sock);

            while(true)
            {
                try
                {
                    // Send the 'running' heartbeat message
                    SendRunning(sock);
					
                    // Sleep for x ms (5 minutes), but shutdown if event is signaled
                    int time = 1000 * heartbeatTimeoutSecs;
                    if(ShutDownEvent.WaitOne(time, false))
                    {
                        ShutDownEvent.Set();
                        
                        // Send the 'stop' message
                        SendStop(sock);

                        return;
                    }
					
                }
                catch(System.Exception e)
                {
                    System.Console.WriteLine(e);
                }
            }
        }

        private void SendStart(FDTransaction.MyUdpClient sock)
        {
            if (msgRegister.State != (int)TestState.start)
            {
                msgRegister.State = (int)TestState.start;
                bytesRegister = msgRegister.RebuildRegisterMessage();
            }
            sock.Send(bytesRegister, bytesRegister.Length, epControllerServer);
        }

        private void SendRunning(FDTransaction.MyUdpClient sock)
        {
            if (msgRegister.State != (int)TestState.running)
            {
                msgRegister.State = (int)TestState.running;
                bytesRegister = msgRegister.RebuildRegisterMessage();
            }
            sock.Send(bytesRegister, bytesRegister.Length, epControllerServer);
        }

        private void SendStop(FDTransaction.MyUdpClient sock)
        {
            if (msgRegister.State != (int)TestState.stop)
            {
                msgRegister.State = (int)TestState.stop;
                bytesRegister = msgRegister.RebuildRegisterMessage();
            }
            sock.Send(bytesRegister, bytesRegister.Length, epControllerServer);
        }
		
        /// <summary>
        /// Main thread for listening to incoming server commands. 
        /// </summary>
        public void CommandListenerThread()
        {
            // Create the listening socket.
            FDTransaction.MyUdpClient sock = new FDTransaction.MyUdpClient();
            sock.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReceiveTimeout,1000);
            sock.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.SendTimeout,35000);

            // Force a bind to a local socket, as we need to send the port information to the 
            // controller server, so that it knows where to send commands.
            listenerPort = sock.Bind();

            while(true)
            {
                try
                {
                    IPEndPoint endpoint = null;
                    byte[] recvdata = new  byte[0];
                    while (recvdata.Length<=0)
                    {
                        // Quickly check for a signal
                        if(ShutDownEvent.WaitOne(1,false))
                        {
                            // If set, reset event and exit thread
                            ShutDownEvent.Set();
                            return;
                        }

                        // Attempt receive
                        try
                        {
                            recvdata = sock.Receive(ref endpoint);
                        }
                        catch(SocketException  e)
                        {
                            // Code 10060 is timed out
                            if(e.ErrorCode != 10060)	
                                throw e;
                        }
                    }

                    if (recvdata.Length > 0)
                    {
                        // Read header
                        MemoryStream reqStream = new MemoryStream(recvdata);
                        MessageHeader msgHdr = (MessageHeader)new MessageHeader();
                        msgHdr.ReadStream(reqStream);
						
                        if (msgHdr.msgType == (int)MsgTypes.Command)
                        {
                            CommandMsg msg = new CommandMsg();
                            msg.ReadStream(reqStream);

                            string cmd = msg.Text.Trim().ToLower();
                            Global.RO.Debug("StressScheduler got command: {0}", cmd);

                            string me = msgRegister.Component.ToLower();

                            if (cmd == "stop" || cmd == "stop " + me)
                            {
                                // Call delegate
                                if (funcStop != null)
                                    funcStop();
                            }
                        }
                        else if (msgHdr.msgType == (int)MsgTypes.Register)
                        {
                            throw new Exception("Invalid message type received (Register)");
                        }
                        else if (msgHdr.msgType == (int)MsgTypes.RegisterResp)
                        {
                            throw new Exception("Invalid message type received (RegisterResp)");
                        }
                        else if (msgHdr.msgType == (int)MsgTypes.UpdateState)
                        {
                            throw new Exception("Invalid message type received (UpdateState)");
                        }
                        else
                        {
                            throw new Exception("Invalid message type received (unknown)");
                        }
					
                    }
                }
                catch(System.Exception e)
                {
                    System.Console.WriteLine(e.ToString());
                }
            }
		
		
        }

        /// <summary>
        /// Call this to register listener functions for handling incoming commands
        /// </summary>
        /// <param name="funcStop"></param>
        public void RegisterListeners(CmdListener_Stop funcStop)
        {
            this.funcStop = funcStop;
        }

        /// <summary>
        /// Call this to fire up the threads and send an initial register message. Uses default server port.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="state"></param>
        /// <param name="componentName"></param>
        /// <param name="serverIp"></param>
        public void Start(TestType type, TestState state, string componentName, string serverIp, CmdListener_Stop funcStop)
        {
            Start(type, state, componentName, new IPEndPoint(System.Net.IPAddress.Parse(serverIp), (int)PortConstants.Server), funcStop);
        }

        /// <summary>
        /// Call this to fire up the threads and send an initial register message.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="state"></param>
        /// <param name="componentName"></param>
        /// <param name="epControllerServer"></param>
        public void Start(TestType type, TestState state, string componentName, IPEndPoint epControllerServer, CmdListener_Stop funcStop)
        {
            if (epControllerServer == null)
            {
                Global.RO.Warn("No IP specified for StfController server, you probably need a line in the <config> section of stf.xml like: <stfcontroller ip=xxx port=xxx/>");
                Global.RO.Warn("Aborting use of StfController");
                return;
            }
            // If port is 0, use hard coded default
            if (epControllerServer.Port == 0)
                epControllerServer.Port = (int)PortConstants.Server;
            this.epControllerServer = epControllerServer;

            // Regsiter function callbacks
            RegisterListeners(funcStop);

            // Clear the event and reset the port, since we're waiting for the new bind() by
            // checking for a value of non-zero.
            ShutDownEvent.Reset();
            listenerPort = 0;

            // Create command listener thread
            threadCommand = ThreadMaker.CreateThread(CommandListenerThread);
            threadCommand.Start();
			
            // Once the listener thread binds to a port, this will no longer be 0.
            // Wait for it.
            while (listenerPort == 0)
            {
                Thread.Sleep(100);
            }

            // Fill in register message
            msgRegister.ListeningPort = listenerPort;
            SetCurrentState(type, state, componentName);
			
            // Create heartbeat thread
            threadHeartbeat = ThreadMaker.CreateThread(HeartbeatThread);
            threadHeartbeat.Start();

            Global.RO.Debug("StfController started, sending to {0}, listening on port {1}",
                epControllerServer.ToString(),
                listenerPort);
        }

        /// <summary>
        /// Shuts down the threads and causes a stop message to be sent to the server
        /// </summary>
        public void Stop()
        {
            ShutDownEvent.Set();
        }

        /// <summary>
        /// Client should call this to update its state
        /// </summary>
        /// <param name="type"></param>
        /// <param name="state"></param>
        /// <param name="componentName"></param>
        public void SetCurrentState(TestType type, TestState state, string componentName)
        {
            msgRegister.Set(type, state, componentName);
            this.bytesRegister = msgRegister.RebuildRegisterMessage();
        }
		
    }

    #region Packet definitions

    /// <summary>
    /// In MessageHeader, to indicate which kind of message is coming
    /// </summary>
    public enum MsgTypes
    {
        Register,
        RegisterResp,
        UpdateState,
        Command
    }

    /// <summary>
    /// Always sent before all other message types
    /// </summary>
    public class MessageHeader : WireData
    {
        public int msgType;
        public int size;
        public MessageHeader()
        {
        }
        public MessageHeader(int typ)
        {
            msgType=typ;
        }
        public MessageHeader(MsgTypes typ)
        {
            msgType=(int)typ;
        }
    }

    /// <summary>
    /// State of client for Register messages
    /// Warning: StfController relies on these, watch for build breaks if you change them.
    /// </summary>
    public enum TestState
    {
        start,          // send this when starting test
        init,           // not used
        running,        // send this while running as a heartbeat
        terminating,    // not used
        stop            // send this when stopping test
    }

    /// <summary>
    /// Type of client for Register messages
    /// Warning: StfController relies on these, watch for build breaks if you change them.
    /// </summary>
    public enum TestType
    {
        Functional,
        DVTFunctional,
        Stress
    }

    /// <summary>
    /// (xmit) Register message, for sending state to server
    /// </summary>
    public class Register : WireData
    {
        public int		Type;
        public int		State;
        public int		ListeningPort;
        public byte		ComponentLen;
        public string	Component;

        public Register()
        {
        }

        public void Set(TestType type, TestState state, string componentName)
        {
            Type = (int)type;
            State = (int)state;
            if (componentName.Length >= 255)
            {
                throw new Exception("componentName is too long, must be less than 255 characters");
            }
            Component = componentName;
            ComponentLen = (byte)Component.Length;
        }

        public byte[] RebuildRegisterMessage()
        {
            // Create uber-message byte array
            MessageHeader msgHdr = new MessageHeader(MsgTypes.Register);
            byte[] header = (byte[])msgHdr;
            byte[] data = (byte[])this;
            byte[] msgRequest = new byte[header.Length + data.Length];
            
            // Re-fill in total size now
            msgHdr.size = msgRequest.Length;
            header = (byte[])msgHdr;

            Array.Copy(header, msgRequest, header.Length);
            Array.Copy(data, 0, msgRequest, header.Length, data.Length);

            return msgRequest;
        }


        public override string ToString()
        {
            return (" STF|"+Component+"|"+ Type+"|"+State+"|"+ListeningPort);
        }
    }

    /// <summary>
    /// (recv) Command message
    /// </summary>
    public class CommandMsg : WireData
    {
        public int	  TextLen;
        public string Text;
		
    }

    #endregion

	
}
