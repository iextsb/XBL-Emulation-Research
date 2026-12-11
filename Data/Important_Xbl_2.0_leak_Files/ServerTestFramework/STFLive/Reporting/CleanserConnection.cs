using System;
using System.Net;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Net.Sockets;



using ServerTestFramework;
using xonline.common.config;
using xonline.common.mgmt;



using ServerTestFramework.STFLive.Reporting;



namespace ServerTestFramework.STFLive.Reporting
{

    public enum CleanserConnectionType
    {
        VipConnection = 0,
        FirstCleanser
    }

    /// <summary>
    /// Encapsulates a connection to the cleanser using the cleanser protocol. Simulates the ReportConnection
    /// object used by the XomLog system during regular logging from service components. The exception is that
    /// this class does not simulate the async IO ReportConnection uses. This class is also not threadsafe.
    /// </summary>
    public class CleanserConnection
    {

        private Socket socket = null;
        private IPEndPoint remoteEP = null;
       
        public IPEndPoint RemoteEndPoint
        {
            get { return remoteEP; }
        }

        //default to first cleanser as most tests will want to operate on a single cleanser directly
        private CleanserConnectionType conType = CleanserConnectionType.FirstCleanser;

        public CleanserConnectionType ConnectionType
        {
            get
            {
                return conType;
            }
        }

        //default to 10,000 even tho max message size is 2048 currently. This allows us to test the truncation 
        //mechanism (core/mgmt/XomLogTarget.cs)
        private int messageBufferSize = 10000;
        
        private long currentTime = 0;

        private Report log = new Report("CleanserConnection"); 

        public CleanserConnection(CleanserConnectionType conType,ServiceComponentType ct)
        {
            Init(conType,ct);
        }

        
        public CleanserConnection(CleanserConnectionType conType,ServiceComponentType ct, int bufferSize)
        {
            messageBufferSize = bufferSize;
            Init(conType,ct);
        }
         


        private void Init(CleanserConnectionType inconType, ServiceComponentType ct)
        {
            currentTime = DateTime.UtcNow.ToFileTimeUtc();

            string[] szServers = null;

            IInterfaceInfo face = null;
            remoteEP = null;

            conType = inconType;

            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            if (conType == CleanserConnectionType.VipConnection)
            {
                remoteEP = GetVirutalInterface();
            }
            else if (conType == CleanserConnectionType.FirstCleanser)
            {
                remoteEP = GetFirstCleanser();
            }

            if (remoteEP == null)
            {
                log.Info("No virtual IP Endpoint could be found for this environment. Looking for first cleanser found...");


                szServers = Config.GetServerListByInterface(Interface.cleanser);

                if (null == szServers)
                {
                    log.Fatal("No cleansers found for current configuration! Aborting");
                    throw new ApplicationException("No cleanser found for current environment");
                }
                else
                {
                    face = Config.GetInterface(szServers[0], Interface.cleanser);
                    remoteEP = new IPEndPoint(face.IPAddress, face.Port);
                }
            }

            string hostName = System.Environment.MachineName;

            // Connect to the remote endpoint.
            socket.Connect(remoteEP);

            ReportMessageConnect connect = new ReportMessageConnect();
            connect.vcServer = hostName;  //connecting from this machine
            connect.iComponentID = (int)ct; //emulate the correct component for the message

            Send((byte[])connect);
            
        }


        ~CleanserConnection()
        {
            try
            {
                Close();
            }
            catch (Exception)
            {
                //eat this
            }
        }

        /// <summary>
        /// Helper function to get the remote endpoint of the first available cleanser
        /// </summary>
        /// <returns></returns>
        private IPEndPoint GetFirstCleanser()
        {
            IPEndPoint remoteEP = null;

            try
            {

                //vInterface = Global.XEnv.GetInterface("Cleanser");
                string[] szServers = null;
                szServers = Config.GetServerListByInterface(Interface.cleanser);
                IInterfaceInfo face = Config.GetInterface(szServers[0], Interface.cleanser);
                remoteEP = new IPEndPoint(face.IPAddress, face.Port);
                
            }
            catch (Exception)
            {
                //error loading, or was not found. Either way, VIP not available
                log.Info("Cleanser Not Found!!!!");
            }

            
            return remoteEP;
        }


        /// <summary>
        /// Helper function to find the cleanserinh vip endpoint
        /// </summary>
        /// <returns></returns>
        private IPEndPoint GetVirutalInterface()
        {
            IVirtualInterfaceInfo interfaceInfo = null;

            try
            {
                interfaceInfo = Config.GetVirtualInterface("cleanserinh");
                
            }
            catch (Exception)
            {
                //error loading, or was not found. Either way, VIP not available
                //we may still be able recover by finding the servers directly
                //but that is up to the caller
                log.Info("CleanserINH Not VIP FOUND");
                return null;
            }

            return new IPEndPoint(interfaceInfo.IPAddress, interfaceInfo.Port);
        }

   

        //Close the connection to the cleanser and cleanup the socket resources
        public void Close()
        {

            if (socket != null)
            {
                if (socket.Connected)
                {
                    //close the connection to the cleanser via the protocol
                    ReportMessageBase msgDisconnect = new ReportMessageBase();
                    msgDisconnect.bMsgType = (byte)RPT_MSG_TYPE.RPT_MSG_DISCONNECT;
                    Send((byte[])msgDisconnect);

                    socket.Shutdown(SocketShutdown.Both);

                }
                socket.Close();
                socket = null;
            }

        }




        public void Send(string logLine)
        {
            if (string.IsNullOrEmpty(logLine))
            {
                throw new ArgumentNullException("Null or empty logline submitted to Send");
            }


            //Use the cleanser protocol to send the logline
            ReportMessageData data = new ReportMessageData();
            data.szMessage = logLine;
            data.llTime = currentTime;
            Send((byte[])data);
        }


        //Helper function for blitting a bitstream to the cleanser
        private void Send(byte[] buffer)
        {
            Debug.Assert(buffer.Length != 0);

            int sizeSent = -1;


            try
            {
                sizeSent = socket.Send(buffer, SocketFlags.None);
                
                
            }
            catch (Exception e)
            {
                log.Fatal(e.ToString());
                throw;
            }
            if (sizeSent != buffer.Length)
            {
                throw new Exception("Failed to send full message: original size = " + buffer.Length + " sent size  = " + sizeSent);
            }
        }



        public bool CheckConnection()
        {
            if( (socket != null) && (socket.Connected) )
            {
                //Try to send a keepalive, and see if the cleanser is still there
                ReportMessageBase msgKeepAlive = new ReportMessageBase();
                msgKeepAlive.bMsgType = (byte)RPT_MSG_TYPE.RPT_MSG_KEEPALIVE;
                Send( (byte[])msgKeepAlive );
                return true;
            }
            return false;
        }

    }
}
