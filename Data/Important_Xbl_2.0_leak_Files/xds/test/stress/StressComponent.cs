using System;
using System.Threading;
using System.Xml;
using System.Net;
using System.Net.Sockets;
using System.Timers;
using xonline.server.download.test.functional;

namespace xonline.server.download.test.stress 
{

    // used to store data for test cases.
    public struct TestCase
    {
        public ushort  _protocolVersion;
        public ushort  _requestType;
        public ushort  _returnPacketSize;
        public string  _payload;
        public string  _xboxSerialNumber;
        public string  _PPA1;
        public ushort  _lengthToLog;
        public string  _logdata;
        public uint    _packetsize;
    }

    // statistics structure
    public class CStressStats
    {
        protected long _success_Reflect;
        protected long _success_ICMP;
        protected long _success_Log;
        protected long _fail_Reflect;
        protected long _fail_ICMP;
        protected long _fail_Log;
        protected long _timeout;
        protected DateTime _startTime;

        public void GetStats( 
            ref long success_ref, 
            ref long success_icmp, 
            ref long success_log, 
            ref long fail_ref, 
            ref long fail_icmp, 
            ref long fail_log, 
            ref long timeout,
            ref long timeIntervalInSecs)
        {
            DateTime dt;
            TimeSpan tsNow;
            TimeSpan tsStart;

            lock( this )
            {
                // copy out the current values and unlock.
                success_ref = _success_Reflect;
                success_icmp = _success_ICMP;
                success_log = _success_Log;
                fail_ref = _fail_Reflect;
                fail_icmp = _fail_ICMP;
                fail_log = _fail_Log;
                timeout = _timeout;
                dt = DateTime.Now;
            }

            tsNow = new TimeSpan( dt.Ticks );
            tsStart = new TimeSpan( _startTime.Ticks );

            timeIntervalInSecs = (long)((tsNow - tsStart).TotalSeconds);
        }

        public void INC_Successful_Reflect()
        {
            lock( this )
            {
                _success_Reflect++;
            }
            Console.Write("+");
        }

        public void INC_Successful_ICMP()
        {
            lock( this )
            {
                _success_ICMP++;
            }
            Console.Write("+");
        }

        public void INC_Successful_Log()
        {
            lock( this )
            {
                _success_Log++;
            }
            Console.Write("+");
        }

        public void INC_Fail_Reflect()
        {
            lock( this )
            {
                _fail_Reflect++;
            }
            Console.Write("-");
        }

        public void INC_Fail_ICMP()
        {
            lock( this )
            {
                _fail_ICMP++;
            }
            Console.Write("-");
        }

        public void INC_Fail_Log()
        {
            lock( this )
            {
                _fail_Log++;
            }
            Console.Write("-");
        }

        public void INC_Timeout()
        {
            lock( this )
            {
                _timeout++;
            }
            Console.Write("X");
        }

        public void Start_Time()
        {
            lock(this)
            {
                _startTime = DateTime.Now;
            }
        }

    }

    /// <summary>
	/// Summary description for StressComponent.
	/// </summary>
	public class StressMgr
	{
        protected StressThread[]    _aStressThreadList;
        protected int               _numberOfThreads;
        protected int               _numberOfXdsIPs;
        protected CfgIPAddr[]       _xdsIPAddrs;
        protected int               _numberOfTestCases;
        protected TestCase[]        _testcases;

        public CStressStats         _stats;


		public StressMgr( string xmlCfgFileName )
		{
            // load form xml ini file.
            LoadConfig( xmlCfgFileName );

            // create teh statistics.
            _stats = new CStressStats();
            
            // create and start the threads.
            CreateThreads();
		}

        public void Close()
        {
            // start all the threads.
            for ( int nCount = 0; nCount < _numberOfThreads; nCount++ )
            {
                _aStressThreadList[nCount].Close();
            }            
        }

        private void LoadConfig( string xmlCfgFileName )
        {
            XmlDocument cfg = new XmlDocument();
            int nCount = 0;

            //Load the the document with the last book node.
            XmlTextReader reader = new XmlTextReader( xmlCfgFileName );
            reader.WhitespaceHandling = WhitespaceHandling.None;
            reader.MoveToContent();
            cfg.Load(reader);

            XmlElement xdstest = cfg.DocumentElement;
            XmlNodeList nl = xdstest.SelectNodes( "//xdstest/stress/config/threads" );

            // we'll only consider the first setting.
            _numberOfThreads = int.Parse((nl[0].Attributes.GetNamedItem("number")).Value);
            
            // load the xds ip configuration.
            nl = xdstest.SelectNodes( "//xdstest/stress/config/xdsip" );
            _numberOfXdsIPs = nl.Count;

            _xdsIPAddrs = new CfgIPAddr[_numberOfXdsIPs];
            foreach( XmlNode xn in nl )
            {
                _xdsIPAddrs[nCount]._ipAddr     = xn.Attributes.GetNamedItem("ip").Value;
                _xdsIPAddrs[nCount]._port       = ushort.Parse(xn.Attributes.GetNamedItem("port").Value);
                _xdsIPAddrs[nCount]._nUsagePct  = int.Parse(xn.Attributes.GetNamedItem("usagePct").Value);

                nCount++;
            }

            // load the test cases.
            nl = xdstest.SelectNodes( "//xdstest/stress/cases" );
            _numberOfTestCases = nl.Count;

            // reset the counter;
            nCount = 0;

            // setup up the array.
            _testcases = new TestCase[_numberOfTestCases];
            foreach( XmlNode xn in nl )
            {
                _testcases[nCount]._protocolVersion     = ushort.Parse(xn.Attributes.GetNamedItem("protocolversion").Value);
                _testcases[nCount]._requestType         = ushort.Parse(xn.Attributes.GetNamedItem("requesttype").Value);
                _testcases[nCount]._returnPacketSize    = ushort.Parse(xn.Attributes.GetNamedItem("returnpacketsize").Value);
                _testcases[nCount]._payload             = xn.Attributes.GetNamedItem("payload").Value;

                // store extra stuff for the special case.
                if ( _testcases[nCount]._requestType == 4 )
                {
                    _testcases[nCount]._xboxSerialNumber    = xn.Attributes.GetNamedItem("xboxsn").Value;
                    _testcases[nCount]._PPA1                = xn.Attributes.GetNamedItem("ppa1").Value;
                    _testcases[nCount]._logdata             = xn.Attributes.GetNamedItem("log").Value;
                    _testcases[nCount]._packetsize          = uint.Parse(xn.Attributes.GetNamedItem("packetsize").Value);

                }
                else if ( _testcases[nCount]._requestType == 3 )
                {
                    _testcases[nCount]._packetsize = uint.Parse(xn.Attributes.GetNamedItem("packetsize").Value);
                }

                nCount++;
            }
        
        }

        // responsible for setting up the threads and starting them.
        private void CreateThreads()
        {
            int nCount = 0;
            Random rand = new Random();
            int totalPct = 0;

            // create the thread list.
            _aStressThreadList = new StressThread[_numberOfThreads];

            // get the total percentage these amount to.
            foreach( CfgIPAddr cia in _xdsIPAddrs )
            {
                totalPct += cia._nUsagePct;
            }

            // create each thread with different params.
            for ( nCount = 0; nCount < _numberOfThreads; nCount++ )
            {
                string chosenRemoteIp = "";
                int chosenRemotePort = 0;
                int selection = 0;
                int nRange = 0;

                selection = rand.Next( totalPct );

                // check which sector the selection fell into.
                for ( int nX = 0; nX < _numberOfXdsIPs; nX++ )
                {
                    // check the range
                    if ( selection >= nRange && selection <= ( nRange + _xdsIPAddrs[nX]._nUsagePct ))
                    {
                        // set the default values... we're using this one.
                        chosenRemoteIp      = _xdsIPAddrs[nX]._ipAddr;
                        chosenRemotePort    = _xdsIPAddrs[nX]._port;
                        break;
                    }
                    // move to the next sector.
                    nRange += _xdsIPAddrs[nX]._nUsagePct;
                }

                // figure out which test case this thread will run.
                selection = rand.Next( _numberOfTestCases );

                _aStressThreadList[nCount] = new StressThread( chosenRemoteIp, chosenRemotePort, _testcases[selection], _stats );
            }

            // set the starting time stamp.
            _stats.Start_Time();

            // start all the threads.
            for ( nCount = 0; nCount < _numberOfThreads; nCount++ )
            {
                _aStressThreadList[nCount].Start();
            }

        }

        protected struct CfgIPAddr
        {
            public string _ipAddr;
            public ushort _port;
            public int    _nUsagePct;
        }

	}


    public class StressThread
    {
        protected Socket        _udp;
        protected Thread        _internalThread;
        protected string        _remoteIpAddr;
        protected int           _port;
        protected TestCase      _testcase;
        protected CStressStats  _stats;

        public StressThread( string remoteIpAddr, int port, TestCase testcase, CStressStats stats )
        {
            _remoteIpAddr = remoteIpAddr;
            _port = port;

            _testcase = testcase;

            _stats = stats;

            _udp = new Socket( AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp );

            // bind to the local host.
            IPHostEntry localHE = Dns.GetHostByName(Dns.GetHostName());
				
            //Bind the UDP client to any local port chosen by the kernel.
            IPEndPoint localIpEP = new IPEndPoint( localHE.AddressList[0], 0 );
				
            _udp.Bind( localIpEP );

            ThreadStart ts = new ThreadStart( Run );
            _internalThread = new Thread(ts);

        }

        public void Start()
        {
            _internalThread.Start();
        }

        public void Close()
        {
            _internalThread.Abort();
            _internalThread = null;
            _udp.Close();
        }

        private void Run()
        {
            // do until told otherwise.
            while (true)
            {
                try
                {
                    uint selected = _testcase._requestType;
                    CReflectionReply reply = null;

                    switch( selected )
                    {
                        case 0:
                        case 1:
                        case 2:
                        {
                            ReflectionRequest( ref reply );
                        }
                            break;
                        case 3:
                        {
                            if ( ReflectionRequest( ref reply ) )
                            {
                                ICMPRequest( reply );
                            }
                        }
                            break;
                        case 4:
                        {
                            if ( ReflectionRequest( ref reply ) )
                            {
                                LogRequest( reply );
                            }
                        }
                            break;
                        default:
                            break;
                    }
                    

                }
                catch ( ThreadAbortException ae )
                {
                    string something = ae.Message;
                    break;
                }
                catch ( Exception e )
                {
                    string something = e.Message;
                    _stats.INC_Timeout();

                    // do something with e.
                }
            }
        }

        private bool ReflectionRequest( ref CReflectionReply rreply )
        {
            CReflectionRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[_testcase._returnPacketSize];
            string output = "";
            bool bRes = false;
            ushort requesttype = 0;
            string payload = "";

            // see what is being requested.        
            if ( _testcase._requestType == 3 || _testcase._requestType == 4 )
            {
                requesttype = (ushort)0;
            }
            else
            {
                requesttype = (ushort)_testcase._requestType;
            }

            // set random data for payload test.
            if ( _testcase._payload == "*" )
            {
                payload = GenerateRandomString( (_testcase._returnPacketSize) - 37 );
            }
            else
            {
                payload = _testcase._payload;
            }

            // gather variables
            request = new CReflectionRequest( _testcase._protocolVersion,
                requesttype, 
                _testcase._returnPacketSize,
                payload
                );

            // build 
            msg = request.GetPacket();

            if ( UdpSendAndReceive( 5, msg, resp ) )
            {
                // received response.
                output += "Received Size=" + resp.Length;

                CReflectionReply rr = new CReflectionReply( resp );

                if ( request.VerifyReply( rr ) )
                {
                    _stats.INC_Successful_Reflect();

                    // log results.
                    rreply = rr;
                    bRes = true;
                }
                else
                {
                    _stats.INC_Fail_Reflect();
                    bRes = false;
                }
            }
            else
            {
                _stats.INC_Timeout();
                bRes = false;
            }

            return bRes;
        
        }

        private bool ICMPRequest( CReflectionReply rr )
        {
            CICMPRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[128];
            bool bRes = true;                        
        
            request = new CICMPRequest( _testcase._protocolVersion,
                _testcase._requestType, 
                rr.Signature,
                rr.TimeStamp,
                _testcase._packetsize
                );

            // build 
            msg = request.GetPacket();

            if ( UdpSendAndReceive( 5, msg, resp ) )
            {
                _stats.INC_Fail_ICMP();
                bRes = false;
            }
            else
            {
                _stats.INC_Successful_ICMP();
                bRes = true;
            }

            return bRes;
        
        }

        private bool LogRequest( CReflectionReply rr )
        {
            CLogRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[128];
            string output = "";
            bool bRes = true;
            string PPA = "";
                        
            // check the PPA field... * for random data.
            if ( _testcase._PPA1 == "*" )
            {
                PPA = GenerateRandomString( 20 );
            }
            else
            {
                PPA = _testcase._PPA1;
            }

            request = new CLogRequest( _testcase._protocolVersion,
                _testcase._requestType, 
                rr.Signature,
                rr.TimeStamp,
                _testcase._xboxSerialNumber,
                PPA, 
                (ushort)_testcase._logdata.Length,
                _testcase._logdata,
                _testcase._packetsize
                );

            // build 
            msg = request.GetPacket();

            if ( UdpSendAndReceive( 5, msg, resp ) )
            {
                // received response.
                output += "Received Size=" + resp.Length;

                CLogReply reply = new CLogReply( resp );
                
                if ( request.VerifyReply( reply ) )
                {
                    _stats.INC_Successful_Log();
                }
                else
                {
                    _stats.INC_Fail_Log();
                    bRes = false;
                }
            }
            else
            {
                _stats.INC_Timeout();
                bRes = false;
            }
        
            return bRes;
        }

        private bool UdpSendAndReceive( int timeOutInSecs, byte[] sendData, byte[] recvData )
        {
            System.Net.IPEndPoint remoteIPEP = null;
            bool bRes = true;
            int bytesSent = 0;
            int bytesRecv = 0;
                        
            try 
            {
                remoteIPEP = new IPEndPoint( IPAddress.Parse(_remoteIpAddr), _port );
		
                bytesSent = _udp.SendTo( sendData,  remoteIPEP );

                // ensure we sent the entire packet.
                if ( bytesSent != sendData.Length )
                {
                    throw new Exception( "The number of bytes sent does not equal the number of bytes in buffer.  bytesSent="
                        + bytesSent.ToString() + " data length=" + sendData.Length.ToString()
                        + " remote IP=" + _remoteIpAddr );
                }
                
                // poll for results
                if ( _udp.Poll( timeOutInSecs * 1000000, SelectMode.SelectRead ) )
                {
                    EndPoint remoteEP = (remoteIPEP);

                    // receive bytes.
                    bytesRecv = _udp.ReceiveFrom( recvData, ref remoteEP );

                }
                else
                {
                    bRes = false;
                }                
            }
            catch ( System.Exception exception )
            {
                string something = exception.Message;
                bRes = false;
            }

            return bRes;
        }

        private string GenerateRandomString( int size )
        {
            string result = "";
            byte[] randData = new byte[size];
            System.Text.ASCIIEncoding asci = new System.Text.ASCIIEncoding();

            System.Random rand = new System.Random();
            
            rand.NextBytes( randData );
            result = asci.GetString( randData );
            return result;
        }

    }
               
}
