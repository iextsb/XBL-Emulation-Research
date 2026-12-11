using System;
using System.Collections.Generic;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.Globalization;
using System.Diagnostics;
using System.Runtime.Remoting.Messaging;
using ServerTestFramework.LiveService.FakeSG;


namespace ServerTestFramework.LiveService
{
    // ****************************************
    // FD Transaction
    //  Utility class to perform HTTP transaction with Front Door servers
    //
    public class FDTransaction : IDeepCloneable
    {
        /// <summary>
        /// IP or DNS name of server
        /// </summary>
        public IPEndPoint endPoint = null;

        /// <summary>
        /// FD transactions can be UDP or TCP now
        /// </summary>
        public enum Transports
        {
            TCP,
            UDP
        }

        /// <summary>
        /// Use the UDP protocol transport for delivery
        /// </summary>
        public Transports transport = Transports.TCP;

        public static int sReceiveTimeOut = 35000;
        public static int sSendTimeOut = 35000;

        // For billing related requests, use a longer timeout 130 seconds.
        public const int BillingReceiveTimeout = 130000;

        public int ReceiveTimeOut = sReceiveTimeOut;
        public int SendTimeOut = sSendTimeOut;

        // if this flag is set to true then we will not wait for any UDP response.
        public bool IgnoreUDPReceive = false;

        /// <summary>
        /// http status in response
        /// </summary>
        public HttpStatusCode httpStatus
        {
            get { return _httpStatus; }
        }
        private HttpStatusCode _httpStatus = HttpStatusCode.NotFound;

        /// <summary>
        /// Buffer sized to contain raw contents of response
        /// </summary>
        public byte[] ResponseContents
        {
            get { return _respBuff; }
        }
        private byte[] _respBuff = null;

        /// <summary>
        /// Buffer sized to contain raw contents of error response
        /// </summary>
        public byte[] ErrorContents
        {
            get { return _errBuff; }
        }
        private byte[] _errBuff = null;

        [ThreadStatic]
        static byte[] responseData;

        /// <summary>
        /// Value returned in XErr header field when http response status is 500.
        /// </summary>
        public uint XErr
        {
            get { return _XErr; }
        }
        private uint _XErr = HResult.E_FAIL;

        public bool AppendSGIPPort = false;


        /// <summary>
        /// HTTP response header for client-side throttling
        /// </summary>
        public uint XDelay
        {
            get { return _XDelay; }
        }
        private uint _XDelay = 0;

        private int GetEndOfHeaderIndex(byte[] bytes)
        {
            // There may or may not be a complete header at this point
            int endOfHeader = -1;
            for (int i = 3; i < bytes.Length; i++)
            {
                if (bytes[i - 3] == '\r' && bytes[i - 2] == '\n' && bytes[i - 1] == '\r' && bytes[i] == '\n')
                {
                    endOfHeader = i;
                    break;
                }
            }
            return (endOfHeader);
        }

        private string GetHeaderString(byte[] bytes)
        {
            string header = null;
            int eohIdx = GetEndOfHeaderIndex(bytes);
            if (0 != eohIdx)
            {
                // We have header
                header = Encoding.ASCII.GetString(bytes, 0, eohIdx + 1);
            }
            return (header);
        }

        public Dictionary<string, string> GetHeader()
        {
            if (responseData == null)
            {
                return null;
            }

            string headerString = GetHeaderString(responseData);
            if (headerString == null)
            {
                return null;
            }
            Dictionary<string, string> headerDict = new Dictionary<string,string>();
            string[] fields = headerString.Split('\n');
            foreach (string field in fields)
            {
                string[] parts = field.Split(new char[] { ':' }, 2);
                if (parts.Length == 2)
                {
                    headerDict.Add(parts[0].Trim(), parts[1].Trim());
                }
            }
            return headerDict;
        }

        public object DeepClone()
        {
            // Shallow first
            FDTransaction clone = (FDTransaction)this.MemberwiseClone();
            // Then make it deep
            if (_respBuff != null)
            {
                clone._respBuff = (byte[])this._respBuff.Clone();
            }
            if (this.endPoint != null)
            {
                clone.endPoint = (IPEndPoint)this.endPoint.Create(this.endPoint.Serialize());
            }
            return (clone);
        }

        /*
                Regex RegexHttp=new Regex(@"HTTP\/1\.1 (?<error>(\d)+)");
                Regex RegexLength=new Regex(@"Content-Length: (?<length>(\d)+)");
                Regex RegexXerr=new Regex(@"X-Err: (?<XErr>(.)+)");
        */

        private uint HexToInt(byte b)
        {
            if (b >= 'a')
                return (uint)b - 'a' + 10;
            if (b >= 'A')
                return (uint)b - 'A' + 10;
            return (uint)b - '0';
        }

        private unsafe void ParseReturn(byte[] data, out HttpStatusCode StatusCode, out uint ixErr, out uint ixDelay, out int contentLen)
        {
            int iError = 0;
            int i;
            int len = data.Length;
            contentLen = 0;

            /*
             *  This code will dump []data to the console. Every now and then this will come in handy
             * to diagnose things. I recommend we keep this here.
                        ASCIIEncoding AE=new ASCIIEncoding();
                        char []buf=new Char[data.Length];
                        int len2=AE.GetDecoder().GetChars(data,0,data.Length,buf,0);
                        for (i=0; i<len2; i++)
                            Console.Write(buf[i]);
                        Console.WriteLine("\n");
             */

            fixed (byte* pData = data)
            {
                // find HTTP error code
                byte* p = pData + 9;
                iError = (*(p) - '0') * 100;
                iError += (*(p + 1) - '0') * 10;
                iError += (*(p + 2) - '0');

                // find XError code
                ixErr = 0;
                ixDelay = 0;
                for (i = 5; i < len; i += 2)
                {
                    if (p[i] <= 0x0D)
                    {
                        // this is a part of a CRLF. Let's see which
                        if (p[i] == 0x0D)
                            i += 2;
                        else
                            i++;

                        if (p[i] == 0x0D && p[i + 1] == 0x0A)
                            break;

                        if (p[i] == 'X')
                        {
                            if (p[i + 1] != '-' || (p[i + 2] != 'E' && p[i + 2] != 'D'))
                                continue;
                            // this may be X-Err or X-Delay (but don't be fooled by X-Event)
                            if (p[i + 2] == 'E' && p[i + 3] == 'r' && p[i + 4] == 'r')
                            {
                                i += 7;
                                // Is the error code '0x' prefixed?
                                if (p[i] == '0' && p[i + 1] == 'x')
                                {
                                    i += 2;
                                }
                                int j = i;
                                ixErr = 0;
                                int digits = 0;
                                while (p[j] >= '0' && digits < 8)
                                {
                                    ixErr <<= 4;
                                    ixErr += HexToInt(p[j]);
                                    j++;
                                    digits++;
                                }
                            }
                            else    //'D'
                            {
                                i += 9;
                                int j = i;
                                ixDelay = 0;
                                while (p[j] >= '0' && p[j] <= '9')
                                {
                                    ixDelay *= 10;
                                    ixDelay += (uint)(p[j] - '0');
                                    j++;
                                }
                            }
                        }
                        else if ((p[i] == 'C') && (p[i + 1] == 'o') && (p[i + 2] == 'n') && (p[i + 3] == 't'))
                        {
                            if ((p[i + 7] == '-') && (p[i + 8] == 'L'))
                            {
                                int j = i + 16; // j is the beginning of contentLen
                                contentLen = 0;
                                while (p[j] > 0x0D)
                                {
                                    contentLen = contentLen * 10 + (p[j] - '0');
                                    j++;
                                }
                            }
                        }
                    }
                }
            }
            StatusCode = HttpStatusCode.InternalServerError;

            switch (iError)
            {
                case 200:
                    StatusCode = HttpStatusCode.OK;
                    break;
                case 100:
                    StatusCode = HttpStatusCode.Continue;
                    break;
                case 400:
                    StatusCode = HttpStatusCode.BadRequest;
                    break;
                case 401:
                    StatusCode = HttpStatusCode.Unauthorized;
                    break;
                case 403:
                    StatusCode = HttpStatusCode.Forbidden;
                    break;
                case 404:
                    StatusCode = HttpStatusCode.NotFound;
                    break;
                case 405:
                    StatusCode = HttpStatusCode.MethodNotAllowed;
                    break;
                case 500:
                    StatusCode = HttpStatusCode.InternalServerError;
                    break;
                case 503:
                    StatusCode = HttpStatusCode.ServiceUnavailable;
                    break;
                default:
                    throw new Exception("Unknown http status code " + iError);
            }

        }

        // ----------------------------------------
        // Method: Execute
        //  Does http POST to url built from server and service and loads results into
        //  ResponseContents and XErr when appropriate.
        //  Params:
        //      reqStream - XRL data packed and ready for request contents.
        //  Returns
        //      true -  http rstatus is 200 or 500, the only possible values returned by a FD code.
        //                  XErr and ResponseContents are worth checking out.
        //      false - http status is something else.  XErr isn't set, but ResponseContents might not be empty.
        //
        //  This version also accepts a port number. The request will be sent out from that port
        //
        static int counter = 0;

        public class MyTcpClient : System.Net.Sockets.TcpClient, ITcpClient
        {
            public ushort Bind()
            {
                Client.Bind(new IPEndPoint(IPAddress.Any, 0));
                return (ushort)((IPEndPoint)Client.LocalEndPoint).Port;
            }
            ISocket ITcpClient.Client
            {
                get
                {
                    return new SocketToISocket(base.Client);
                }
            }

            Stream ITcpClient.GetStream ()
            {
                return base.GetStream();
            }
        }

        public class MyUdpClient : System.Net.Sockets.UdpClient, IUdpClient
        {
            public ushort Bind()
            {
                Client.Bind(new IPEndPoint(IPAddress.Any, 0));
                return (ushort)((IPEndPoint)Client.LocalEndPoint).Port;
            }
            public new Socket Client
            {
                get
                {
                    return base.Client;
                }
            }

            #region IUdpClient Members

            int IUdpClient.ReceiveTimeout
            {
                set
                {
                    Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, value);
                }
            }

            int IUdpClient.SendTimeout
            {
                set
                {
                    Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendTimeout, value);
                }
            }

            IPEndPoint IUdpClient.LocalIPEndPoint
            {
                get
                {
                    return (IPEndPoint)Client.LocalEndPoint;
                }
            }

            #endregion
        }

        /// <summary>Delegate for an external TcpClient source.</summary>
        public delegate ITcpClient AcquireTcpClientDelegate (IPEndPoint remote);

        /// <summary>Delegate for an external TcpClient source.</summary>
        public static AcquireTcpClientDelegate ExternalTcpClient = null;

        /// <summary>
        /// Gets an ITcpClient for use in communicating with the given remote server.
        /// </summary>
        /// <param name="remote">The remote server that the request is bound for.</param>
        /// <returns>An ITcpClient for use in communicating with the remote server.</returns>
        protected static ITcpClient AcquireTcpClient (IPEndPoint remote)
        {
            if (ExternalTcpClient != null)
            {
                ITcpClient ans = ExternalTcpClient(remote);

                if (ans != null)
                {
                    return ans;
                }
            }

            // fall back to default if no one wants to offer one
            return new MyTcpClient();
        }

        /// <summary>Delegate for an external UdpClient source.</summary>
        public delegate IUdpClient AcquireUdpClientDelegate (IPEndPoint remote);

        /// <summary>Delegate for an external UdpClient source.</summary>
        public static AcquireUdpClientDelegate ExternalUdpClient = null;

        /// <summary>
        /// Gets an IUdpClient for use in communicating with the given remote server.
        /// </summary>
        /// <param name="remote">The remote server that the request is bound for.</param>
        /// <returns>An IUdpClient for use in communicating with the remote server.</returns>
        protected static IUdpClient AcquireUdpClient (IPEndPoint remote)
        {
            if (ExternalUdpClient != null)
            {
                IUdpClient ans = ExternalUdpClient(remote);

                if (ans != null)
                {
                    return ans;
                }
            }

            // fall back to default if no one wants to offer one
            return new MyUdpClient();
        }

        public bool Execute(byte[] httpHeader, ref CSGInfo Slot) { return Execute(httpHeader, null, ref Slot, true); }
        public bool Execute(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot) { return Execute(httpHeader, reqStream, ref Slot, true); }
        public bool Execute(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot, bool noContinue)
        {
            return Execute(httpHeader, reqStream, ref Slot, true, false);
        }

        public bool Execute(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot, bool noContinue, bool useHttpAuth)
        {
            switch (transport)
            {
                case Transports.TCP:
                    return ExecuteTCP(httpHeader, reqStream, ref Slot, noContinue, useHttpAuth);
                case Transports.UDP:
                    return ExecuteUDP(httpHeader, reqStream, ref Slot);
            }
            return false;
        }

        public bool ExecuteTCP(byte[] httpHeader, ref CSGInfo Slot)
        {
            return ExecuteTCP(httpHeader, null, ref Slot, true);
        }

        public bool ExecuteTCP(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot, bool noContinue)
        {
            return ExecuteTCP(httpHeader, reqStream, ref Slot, noContinue, false);
        }

        public bool ExecuteTCP(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot, bool noContinue, bool useHttpAuth)
        {
            ITcpClient localClient = null;
            Stream outStream = null;

            try
            {
                try
                {
                    int retries = 0;
                    while (true)
                    {
                        localClient = AcquireTcpClient(endPoint);
                        localClient.ExclusiveAddressUse = true;
                        localClient.ReceiveTimeout = ReceiveTimeOut;
                        localClient.SendTimeout = SendTimeOut;
                        Exception exc = null;

                        try
                        {
                            localClient.Connect(endPoint);
                            break;
                        }
                        catch (System.Net.Sockets.SocketException e)
                        {
                            exc = e;
                        }
                        catch (ServerTestFramework.LiveService.Auth.TcpForSGConnectionException e)
                        {
                            // ensure that the client is closed quickly
                            localClient.Close();

                            exc = e;
                        }

                        retries++;
                        if (retries == 5)
                        {
                            Global.RO.Info("Call to Connect() failed: " + exc.ToString() + "\r\nRetries exhausted; giving up.");
                            throw new FDTransactionException("Connect retries exhausted; giving up.", exc);
                        }
                        Global.RO.Info("Call to Connect() failed: " + exc.ToString() + "\r\nAttempting retry #" + retries);
                    }

                    if (useHttpAuth)
                    {
                        byte[] authHeader = Slot.GetHttpAuthHeaderBytes((IPEndPoint)localClient.Client.LocalEndPoint);

                        byte[] oldHttpHeader = httpHeader;
                        httpHeader = new byte[httpHeader.Length + authHeader.Length];
                        Array.Copy(oldHttpHeader, 0, httpHeader, 0, oldHttpHeader.Length - 2);
                        Array.Copy(authHeader, 0, httpHeader, oldHttpHeader.Length - 2, authHeader.Length);
                        httpHeader[httpHeader.Length - 2] = 0xD;
                        httpHeader[httpHeader.Length - 1] = 0xA;

                    }
                    else
                    {
                        Slot.port = (ushort)((IPEndPoint)localClient.Client.LocalEndPoint).Port;
                        if (GlobalFakeSG.FakeSG != null)
                            GlobalFakeSG.FakeSG.PutSlot(ref Slot, ((IPEndPoint)localClient.Client.LocalEndPoint).Address);
                    }

                }
                catch (Exception e)
                {
                    Interlocked.Increment(ref counter);

                    // We log here with this counter for stress applications
                    Global.RO.Error("Error communicating with Host: {0}, Message: {1}, Counter: {2}",
                        (endPoint==null?"null":endPoint.ToString()), e.Message, counter);

                    throw;
                }

                if (AppendSGIPPort)
                {
                    // append SGIPPort header
                    string sgipport = "SGIPPort: " + ((IPEndPoint)localClient.Client.LocalEndPoint).ToString() + "\r\n\r\n";
                    byte[] sgipportBytes = Encoding.ASCII.GetBytes(sgipport);

                    byte[] oldHttpHeader = httpHeader;
                    httpHeader = new byte[httpHeader.Length - 2 + sgipportBytes.Length];
                    Array.Copy(oldHttpHeader, 0, httpHeader, 0, oldHttpHeader.Length - 2);
                    Array.Copy(sgipportBytes, 0, httpHeader, oldHttpHeader.Length - 2, sgipportBytes.Length);
                }

                outStream = localClient.GetStream();

                if (responseData == null)
                {
                    responseData = new byte[localClient.ReceiveBufferSize];
                }
                int contentLen;
                if (noContinue)
                {
                    //local memory stream should be disposed via using
                    using (MemoryStream fullReq = new MemoryStream())
                    {
                        fullReq.Write(httpHeader, 0, httpHeader.Length);
                        //only write out the body (POST) if one was provided
                        if (reqStream != null && reqStream.Length > 0)
                            fullReq.Write(reqStream.GetBuffer(), 0, (int)reqStream.Length);

                        byte[] data = fullReq.GetBuffer();
                        if (data.Length > 0)    //only write to the stream if we have any data
                            outStream.Write(data, 0, (int)fullReq.Length);
                    }
                }
                else
                {
                    outStream.Write(httpHeader, 0, httpHeader.Length);

                    // This is where we get our Continue (100)
                    outStream.Read(responseData, 0, responseData.Length);
                    ParseReturn(responseData, out _httpStatus, out _XErr, out _XDelay, out contentLen);
                    if (_httpStatus != HttpStatusCode.Continue)
                    {
                        // We didn't get a continue... just exit
                        _XErr = 1;
                        return false;
                    }

                    // This is where we write out request
                    // only write out the body (POST) if one was provided
                    if (reqStream != null && reqStream.Length > 0)
                    {
                        byte[] data = reqStream.GetBuffer();
                        outStream.Write(data, 0, (int)reqStream.Length);
                    }
                }

                int bytesRead = outStream.Read(responseData, 0, responseData.Length);

                ParseReturn(responseData, out _httpStatus, out _XErr, out _XDelay, out contentLen);

                //The HEAD method is identical to GET except that the server DOES NOT return a message-body in the response.
                // if the request type is head do not read data.
                if (_httpStatus == HttpStatusCode.OK && !IsHeadRequest( httpHeader))
                {
                    int dataIndex = 0;
                    for (int i = 0; i < bytesRead - 3; i++)
                    {
                        if (responseData[i] == 0x0D && responseData[i + 1] == 0x0A &&
                            responseData[i + 2] == 0x0D && responseData[i + 3] == 0x0A)
                        {
                            dataIndex = i + 4;
                            break;
                        }
                    }

                    _respBuff = new byte[contentLen];
                    if (contentLen + dataIndex > bytesRead)
                    {
                        Array.Copy(responseData, dataIndex, _respBuff, 0, bytesRead - dataIndex);

                        int index = bytesRead - dataIndex;
                        while (index < contentLen)
                        {
                            if (contentLen - index > 1024)
                                index += outStream.Read(_respBuff, index, 1024);
                            else
                                index += outStream.Read(_respBuff, index, contentLen - index);
                        }
                    }
                    else
                    {
                        Array.Copy(responseData, dataIndex, _respBuff, 0, contentLen);
                    }
                }
                else if (!IsHeadRequest(httpHeader))
                {
                    int dataIndex = 0;
                    for (int i = 0; i < bytesRead - 3; i++)
                    {
                        if (responseData[i] == 0x0D && responseData[i + 1] == 0x0A &&
                            responseData[i + 2] == 0x0D && responseData[i + 3] == 0x0A)
                        {
                            dataIndex = i + 4;
                            break;
                        }
                    }

                    _errBuff = new byte[contentLen];
                    if (contentLen + dataIndex > bytesRead)
                    {
                        Array.Copy(responseData, dataIndex, _errBuff, 0, bytesRead - dataIndex);

                        int index = bytesRead - dataIndex;
                        while (index < contentLen)
                        {
                            if (contentLen - index > 1024)
                                index += outStream.Read(_errBuff, index, 1024);
                            else
                                index += outStream.Read(_errBuff, index, contentLen - index);
                        }
                    }
                    else
                    {
                        Array.Copy(responseData, dataIndex, _errBuff, 0, contentLen);
                    }
                }



                // Send and receive should be shutdown independently of each other
                // Do a half-close on the underlying socket
                ISocket s = localClient.Client;
                s.Shutdown(SocketShutdown.Both);
                s.Close();
            }
            finally
            {
                if (outStream != null)
                    outStream.Close();
                localClient.Close();
            }

            if (_httpStatus != HttpStatusCode.OK)
            {
                // We didn't get a continue... just ext
                if (_httpStatus == HttpStatusCode.Continue)
                {
                    //  This should never happen - we don't support multiple Continues
                    _XErr = 2;
                    return false;
                }
                return false;
            }

            return true;
        }

        public void EstablishConnection (bool useHttpAuth, byte[] httpHeader, ref CSGInfo Slot, out ITcpClient localClient) 
        {
            try
            {
                int retries = 0;
                while (true)
                {
                    localClient = AcquireTcpClient(endPoint);
                    localClient.ExclusiveAddressUse = true;
                    localClient.ReceiveTimeout = ReceiveTimeOut;
                    localClient.SendTimeout = SendTimeOut;
                    Exception exc = null;

                    try
                    {
                        localClient.Connect(endPoint);
                        break;
                    }
                    catch (System.Net.Sockets.SocketException e)
                    {
                        exc = e;
                    }
                    catch (ServerTestFramework.LiveService.Auth.TcpForSGConnectionException e)
                    {
                        // ensure that the client is closed quickly
                        localClient.Close();

                        exc = e;
                    }

                    retries++;
                    if (retries == 5)
                    {
                        Global.RO.Info("Call to Connect() failed: " + exc.ToString() + "\r\nRetries exhausted; giving up.");
                        throw new FDTransactionException("Connect retries exhausted; giving up.", exc);
                    }
                    Global.RO.Info("Call to Connect() failed: " + exc.ToString() + "\r\nAttempting retry #" + retries);
                }

            }
            catch (Exception e)
            {
                Interlocked.Increment(ref counter);

                // We log here with this counter for stress applications
                Global.RO.Error("Error communicating with Host: {0}, Message: {1}, Counter: {2}",
                                (endPoint==null?"null":endPoint.ToString()), e.Message, counter);

                throw;
            }
        }

        public void AppendSGIPPortHeader (byte[] httpHeader, ITcpClient localClient)
        {
            // append SGIPPort header
            string sgipport = "SGIPPort: " + ((IPEndPoint)localClient.Client.LocalEndPoint).ToString() + "\r\n\r\n";
            byte[] sgipportBytes = Encoding.ASCII.GetBytes(sgipport);

            byte[] oldHttpHeader = httpHeader;
            httpHeader = new byte[httpHeader.Length - 2 + sgipportBytes.Length];
            Array.Copy(oldHttpHeader, 0, httpHeader, 0, oldHttpHeader.Length - 2);
            Array.Copy(sgipportBytes, 0, httpHeader, oldHttpHeader.Length - 2, sgipportBytes.Length);
        }

        //a class for holding the state required during an XRL request.  Public so that the callback
        //delegate can hold it.  Implements IAsyncResult so that outer callers do not need access to
        //this type.
        public class RequestState : IAsyncResult {
            public Stream outStream;
            public MemoryStream reqStream;
            public byte [] httpHeader;
            public bool noContinue;
            public int contentLen;
            public AsyncCallback requestCompleteCallback;
            public byte [] responseData;
            public ITcpClient tcpClient;
            public bool success;
            public RequestStage stage;
            public XRLPayload xrl;
            //variables not created on construction
            public int index; //where in the response buffer we should write to next.
            public Exception e; //if an exception occurs during execution, store it here.

            public enum RequestStage {
                CONNECTING = 0,
                SENDING,
                RECEIVING,
                COMPLETE
            }

            public RequestState(Stream outStream,
                                MemoryStream reqStream,
                                byte [] httpHeader,
                                bool noContinue,
                                int contentLen,
                                AsyncCallback requestCompleteCallback,
                                byte [] responseData,
                                ITcpClient tcpClient,
                                bool success,
                                RequestStage stage,
                                XRLPayload xrl) 
            {
                this.outStream = outStream;
                this.reqStream = reqStream;
                this.httpHeader = httpHeader;
                this.noContinue = noContinue;
                this.contentLen = contentLen;
                this.requestCompleteCallback = requestCompleteCallback;
                this.responseData = responseData;
                this.tcpClient = tcpClient;
                this.success = success;
                this.stage = stage;
                this.xrl = xrl;
            }
            //Return this as the object containing state.
            public Object AsyncState
            {
                get { return this; }
            }

            //Currently not used.  Do not wait on this object.
            public WaitHandle AsyncWaitHandle
            {
                get { return null; }
            }

            //not used.
            public bool CompletedSynchronously 
            {
                get { return false; }
            }

            public bool IsCompleted
            {
                get { return (stage == RequestStage.COMPLETE); }
            }
        }

        //Perform this XRL Request asynchronously.  This method returns immediately after calling
        //BeginWriteRequest.  Further processing begins on the thread spawned inside the
        //BeginWriteRequest.  RequestCompleteCallback is given to every method that continues
        //processing up until the read is complete, and then executes it. If anything goes wrong, we
        //call the callback and bail.
        public IAsyncResult BeginExecute(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot, 
                                         bool noContinue, bool useHttpAuth, AsyncCallback requestCompleteCallback,
                                         XRLPayload xrl)
        {
            RequestState state = new RequestState(null, /*outStream,*/ reqStream, httpHeader, noContinue, 
                                                  0/*contentLen*/, requestCompleteCallback, null, 
                                                  null /*localClient*/, false, RequestState.RequestStage.CONNECTING, xrl);
            try {

                ITcpClient localClient;
                EstablishConnection(useHttpAuth, httpHeader, ref Slot, out localClient);
                if (useHttpAuth)
                {
                    byte[] authHeader = Slot.GetHttpAuthHeaderBytes((IPEndPoint)localClient.Client.LocalEndPoint);

                    byte[] oldHttpHeader = httpHeader;
                    httpHeader = new byte[httpHeader.Length + authHeader.Length];
                    Array.Copy(oldHttpHeader, 0, httpHeader, 0, oldHttpHeader.Length - 2);
                    Array.Copy(authHeader, 0, httpHeader, oldHttpHeader.Length - 2, authHeader.Length);
                    httpHeader[httpHeader.Length - 2] = 0xD;
                    httpHeader[httpHeader.Length - 1] = 0xA;

                }
                else
                {
                    Slot.port = (ushort)((IPEndPoint)localClient.Client.LocalEndPoint).Port;
                    if (GlobalFakeSG.FakeSG != null)
                        GlobalFakeSG.FakeSG.PutSlot(ref Slot, ((IPEndPoint)localClient.Client.LocalEndPoint).Address);
                }

                state.tcpClient = localClient;  //localClient and state.tcpClient are now synonymous
 
                if (AppendSGIPPort)
                {
                    AppendSGIPPortHeader(httpHeader, localClient);
                }

                state.outStream = state.tcpClient.GetStream();

                //Write the request.  Return false if the WriteRequest already got an error.
                if (!BeginWriteRequest(state)) {
                    //we've errored out already.  Call the requestCompleteCallback to clean up.
                    state.success = false;
                    state.requestCompleteCallback(state);
                }
                return state;
            }
            catch (Exception)
            {
                //if anything goes wrong, make sure we execute the callback.
                requestCompleteCallback(state);
                throw;
            }
        }

        //BeginWriteRequest starts posting the request, expecting that the socket has already been
        //connected.  BeginWrite hands off the write to another thread, with a callback for reading
        //the data.
        private bool BeginWriteRequest(RequestState state) 
        {
            try {
                state.stage = RequestState.RequestStage.SENDING;
                if (state.noContinue)
                {
                    state.contentLen = 0;
                    //local memory stream should be disposed via using
                    using (MemoryStream fullReq = new MemoryStream())
                    {
                        fullReq.Write(state.httpHeader, 0, state.httpHeader.Length);
                        //only write out the body (POST) if one was provided
                        if (state.reqStream != null && state.reqStream.Length > 0)
                            fullReq.Write(state.reqStream.GetBuffer(), 0, (int)state.reqStream.Length);

                        byte[] data = fullReq.GetBuffer();
                        if (data.Length > 0)    //only write to the stream if we have any data
                        {
                            state.outStream.BeginWrite(data, 0, (int)fullReq.Length, new AsyncCallback(OnWrite), state);
                        }
                    }
                }
                else
                {
                    state.outStream.Write(state.httpHeader, 0, state.httpHeader.Length);

                    // This is where we get our Continue (100)
                    state.outStream.Read(state.responseData, 0, state.responseData.Length);
                    ParseReturn(state.responseData, out _httpStatus, out _XErr, out _XDelay, out state.contentLen);
                    if (_httpStatus != HttpStatusCode.Continue)
                    {
                        // We didn't get a continue... just exit
                        _XErr = 1;
                        return false;
                    }

                    // This is where we write out request
                    // only write out the body (POST) if one was provided
                    if (state.reqStream != null && state.reqStream.Length > 0)
                    {
                        byte[] data = state.reqStream.GetBuffer();
                        state.outStream.BeginWrite(data, 0, (int)state.reqStream.Length, new AsyncCallback(OnWrite), state);
                    }
                }
            } catch (Exception e) {
                //if anything goes wrong, set the exception and return false, which calls the callback.
                state.e = e;
                return false;
            }
            return true;
        }    

        //this callback is called immediately after the write begins.  Its sole purpose is to wait
        //until the writing is complete.  Once complete, it will begin the read callback, which will
        //block until there is data to receive. 
        private void OnWrite(IAsyncResult ar) {
            RequestState state = (RequestState) ar.AsyncState;
            try {
                state.outStream.EndWrite(ar);
            } catch (Exception e) {
                state.e = e;
                state.requestCompleteCallback(state);
                return;
            }
            BeginReadRequest(state);
        }
        
        //this is called after all bytes have been written.  It kicks off the BeginRead, with a
        //callback to process the data.
        private void BeginReadRequest(RequestState state) {
            state.stage = RequestState.RequestStage.RECEIVING;

            if (state.responseData == null)
            {
                state.responseData = new byte[state.tcpClient.ReceiveBufferSize];
            }
            try {
                //Kick off the response-reading part.
                state.outStream.BeginRead(state.responseData, 0, state.responseData.Length, 
                                          new AsyncCallback(OnReadHeader), state);
            } catch (Exception e) {
                //If anything goes wrong, call the callback.
                state.e = e;
                state.requestCompleteCallback(state);
            }
        }
    

        //This callback begins the processing of data.  It begins with one async read request--when
        //any data comes back, that data is parsed for the contentLen.  Currently it appears this is
        //enough to get the content length, but it may need a reading loop to ensure this.  When
        //complete, if more data is necessary, it hands retrieving that data off to the next
        //callback method, OnReadData.
        private void OnReadHeader(IAsyncResult ar) {
            RequestState state = (RequestState) ar.AsyncState;
            try{
                int bytesRead = state.outStream.EndRead(ar);
                //do we need a reading loop here to make sure we have enough data for parsing the header?
                ParseReturn(state.responseData, out _httpStatus, out _XErr, out _XDelay, out state.contentLen);

                //The HEAD method is identical to GET except that the server DOES NOT return a message-body in the response.
                // if the request type is head do not read data.
                if (_httpStatus == HttpStatusCode.OK && !IsHeadRequest( state.httpHeader ))
                {
                    int dataIndex = 0;

                    //scan for the end of the HTTP Header, which is 0x0D0A0D0A
                    for (int i = 0; i < bytesRead - 3; i++)
                    {
                        if (state.responseData[i] == 0x0D && state.responseData[i + 1] == 0x0A &&
                            state.responseData[i + 2] == 0x0D && state.responseData[i + 3] == 0x0A)
                        {
                            dataIndex = i + 4;
                            break;
                        }
                    }

                    //prepare the data buffer, which is the response.
                    _respBuff = new byte[state.contentLen];
                    if (state.contentLen + dataIndex > bytesRead)
                    {
                        Array.Copy(responseData, dataIndex, _respBuff, 0, bytesRead - dataIndex);

                        state.index = bytesRead - dataIndex;
                        if (state.contentLen - state.index > 1024)
                            state.outStream.BeginRead(_respBuff, state.index, 1024, new AsyncCallback(OnReadData), state);
                        else
                            state.outStream.BeginRead(_respBuff, state.index, state.contentLen - state.index, 
                                                      new AsyncCallback(OnReadData), state);
                    }
                    else
                    {
                        Array.Copy(state.responseData, dataIndex, _respBuff, 0, state.contentLen);
                        state.stage = RequestState.RequestStage.COMPLETE;
                        //If we get here, the request is complete.  Call the callback which will call
                        //EndExecute to perform cleanup
                        state.requestCompleteCallback(state);
                    }
                }
                else
                {
                    //if we got here, we got an error in the http header, or there's nothing left.
                    //Call the callback, which will clean up for us.
                    state.requestCompleteCallback(state);
                }
            }
            catch (Exception e)
            {
                //if anything goes wrong, set the exception and call the callback.
                state.e = e;
                state.requestCompleteCallback(state);
            }
        }

        //This thread is called when we need to read the data portion of a response.  This is called
        //every time there is more data to be read.
        private void OnReadData(IAsyncResult ar) {
            RequestState state = (RequestState) ar.AsyncState;
            state.index += state.outStream.EndRead(ar); //increase where in the buffer we're
                                                          //storing data.
            
            if (state.index < state.contentLen)  //spin up another read if we don't have enough.
            {
                if (state.contentLen - state.index > 1024)
                    state.outStream.BeginRead(_respBuff, state.index, 1024, new AsyncCallback(OnReadData), state);
                else
                    state.outStream.BeginRead(_respBuff, state.index, state.contentLen - state.index, 
                                        new AsyncCallback(OnReadData), state);
            }            
            else
            {
                //we've read the whole response.  Call the callback, which will call
                //EndExecute to clean up the response.
                state.stage = RequestState.RequestStage.COMPLETE;
                state.requestCompleteCallback(state);
            }
        }

        public bool EndExecute(IAsyncResult ar) {
            RequestState state = (RequestState) ar.AsyncState;

            //clean up the client.
            if (state.outStream != null) 
                state.outStream.Close();
            state.tcpClient.Close();

            try{
                // Send and receive should be shutdown independently of each other
                // Do a half-close on the underlying socket
                ISocket s = state.tcpClient.Client;
                s.Shutdown(SocketShutdown.Send);
                
                // Give the other side time to close its part (our "receive" half) of the connection
                while (s.Receive(responseData) > 0)
                {
                }
                
                s.Close();
            } catch (ObjectDisposedException) {
                //they closed up the socket on their side--we don't have to do any shutdown details.
            }
            //interpret the result.
            if (_httpStatus != HttpStatusCode.OK)
            {
                // We didn't get a continue... just ext
                if (_httpStatus == HttpStatusCode.Continue)
                {
                    //  This should never happen - we don't support multiple Continues
                    _XErr = 2;
                    return false;
                }
                return false;
            }

            return true;
        }

        /*
         * Panaroma is making head request and XRlScan test uses this.
         * The HEAD method is identical to GET except that the server DOES NOT return a message-body in the response.
         * this code comparesthe first 4 Chars to "HEAD"
         */
        public bool IsHeadRequest(byte[] httpHeader)
        {
            if (httpHeader[0] == 72 && httpHeader[1] == 69 && httpHeader[2] == 65 && httpHeader[3] == 68)
                return true;

            return false;
        }

        public bool ExecuteUDP(byte[] httpHeader, MemoryStream reqStream, ref CSGInfo Slot)
        {
            IUdpClient localClient = AcquireUdpClient(endPoint);
            localClient.ReceiveTimeout = ReceiveTimeOut;
            localClient.SendTimeout = SendTimeOut;

            try
            {
                try
                {
                    localClient.Connect(endPoint);
                    Slot.port = (ushort)localClient.LocalIPEndPoint.Port;
                    if (GlobalFakeSG.FakeSG != null)
                        GlobalFakeSG.FakeSG.PutSlot(ref Slot, localClient.LocalIPEndPoint.Address);
                }
                catch (Exception e)
                {
                    Interlocked.Increment(ref counter);

                    // We log here with this counter for stress applications
                    Global.RO.Error("Error communicating with Host: {0}, Message: {1}, Counter: {2}",
                            endPoint.ToString(), e.Message, counter);

                    throw e;
                }

                int contentLen;

                MemoryStream fullReq = new MemoryStream((int)(httpHeader.Length + reqStream.Length));

                fullReq.Write(httpHeader, 0, httpHeader.Length);
                fullReq.Write(reqStream.GetBuffer(), 0, (int)reqStream.Length);

                byte[] data = fullReq.GetBuffer();

                localClient.Send(data, data.Length);

                if (!IgnoreUDPReceive)
                {
                    byte[] responseData = localClient.Receive(ref endPoint);
                    int bytesRead = responseData.Length;
                    ParseReturn(responseData, out _httpStatus, out _XErr, out _XDelay, out contentLen);
                    if (_httpStatus == HttpStatusCode.OK)
                    {
                        int dataIndex = 0;
                        for (int i = 0; i < bytesRead - 3; i++)
                        {
                            if (responseData[i] == 0x0D && responseData[i + 1] == 0x0A &&
                                responseData[i + 2] == 0x0D && responseData[i + 3] == 0x0A)
                            {
                                dataIndex = i + 4;
                                break;
                            }
                        }

                        _respBuff = new byte[contentLen];
                        if (contentLen + dataIndex > bytesRead)
                        {
                            throw new Exception("FDTransaction: corrupt UDP response");
                        }
                        else
                        {
                            Array.Copy(responseData, dataIndex, _respBuff, 0, contentLen);
                        }
                    }
                }
                else
                {
                    _respBuff = new byte[0];
                    _httpStatus = HttpStatusCode.OK;
                    this._XErr = HResult.S_OK;
                }
            }
            finally
            {
                localClient.Close();
            }

            if (_httpStatus != HttpStatusCode.OK)
            {
                // We didn't get a continue... just ext
                if (_httpStatus == HttpStatusCode.Continue)
                {
                    //  This should never happen - we don't support multiple Continues
                    _XErr = 2;
                    return false;
                }
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Exception thrown by FDTransaction.
    /// </summary>
    public class FDTransactionException : Exception
    {
        public FDTransactionException (string message, Exception inner) : base(message, inner) { }
    }
}
