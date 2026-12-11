using System;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;

using ServerTestFramework;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// An exception thrown by the HttpClient class.
    /// </summary>
    public class HttpClientException : Exception
    {
        /// <summary>
        /// An exception thrown by the HttpClient class.
        /// </summary>
        public HttpClientException () : base() { }

        /// <summary>
        /// An exception thrown by the HttpClient class, with the given message.
        /// </summary>
        public HttpClientException (string message) : base(message) { }
    }

    /// <summary>
    /// A simple generic http client.
    /// Unlike .NET's wrapper, this does not guarentee that a built request is actually valid, making it useful for negative cases.
    /// </summary>
    public class HttpClient: IDisposable
    {
        public static bool Verbose=false;

        //Request, Response
        #region Useful Structs

        /// <summary>
        /// Used to build a request to the server.
        /// Any field set to null will not be included in the request.
        /// Each field is seperated by \r\n.
        /// </summary>
        public class Request
        {
            //Required first header
            public string Method="GET";
            public string URI="/";                                    //Path or Resourse to access (for example "/foo/bar.html")
            public string Version="HTTP/1.1";

            //Common headers
            public string Host;                                       //Name of the server (for example "livetest")
            public string UserAgent="STFTest/1.0";
            public string ContentLength;

            //Any other headers you'd like to include.
            //Each header is just added as-is (For valid requests you need to format it like "Name: Value"), and is seperated by \r\n.
            public LinkedList<string> OtherHeaders=new LinkedList<string>(); //A list of extra fields to include

            //The data-body to include
            public byte []Content;

            // --

            //ctors
            public Request()
            {
            }
            public Request(string host, string path)
            {
                Host=host;
                URI=path;
            }
            public Request(byte []requestBlob)
            {
                //parse out the headers chunk
                Nullify(); //we want a full clean slate here
                int bodyIndex=ArrayEx.SearchByteArray(requestBlob,ByteEncoding.Instance.GetBytes("\r\n\r\n"),0);
                if (bodyIndex!=-1) bodyIndex+=4; //rnrn

                string blob=ByteEncoding.Instance.GetString(requestBlob,0,(bodyIndex==-1?requestBlob.Length:bodyIndex));
                string []lines=blob.Split(new string[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);

                if (lines.Length>0)
                {
                    //the first line is the VERB URI VER line
                    string chunk="";
                    lines[0]+=" "; //simplify parsing
                    foreach (char c in lines[0])
                    {
                        if (c==' ') //section change
                        {
                            if (chunk.Length>0) //we finished a section
                            {
                                if (Method==null)
                                {
                                    Method=chunk;
                                    chunk="";
                                }
                                else if (URI==null)
                                {
                                    URI=chunk;
                                    chunk="";
                                }
                                else if (Version==null)
                                {
                                    Version=chunk;
                                    chunk="";
                                }
                            }
                        }
                        else
                            chunk+=c;
                    }

                    //the rest of the lines are headers
                    for (int l=1; l<lines.Length; ++l)
                    {
                        int divInd=lines[l].IndexOf(':');
                        if (divInd==-1) //?
                        {
                            //Global.RO.Warn("Unexpected header line format while parsing request blob: "+lines[l]);
                            OtherHeaders.AddLast(lines[l]); //just dump it into "others"
                        }
                        else
                        {
                            //use key to place as a known header if possible
                            string key=lines[l].Substring(0,divInd).Trim();
                            if (key=="Host") Host=lines[l].Substring(divInd+1).Trim();
                            else if (key=="User-Agent") UserAgent=lines[l].Substring(divInd+1).Trim();
                            else if (key=="Content-Length") ContentLength=lines[l].Substring(divInd+1).Trim();
                            else //any others go in "others"
                            {
                                OtherHeaders.AddLast(lines[l]);
                            }
                        }
                    }
                }

                //the rest is the body
                int contentLen=requestBlob.Length-bodyIndex;
                if (contentLen>0)
                {
                    Content=new byte[contentLen];
                    System.Buffer.BlockCopy(requestBlob,bodyIndex,Content,0,Content.Length);
                }
            }

            //sets all fields to null/empty
            public void Nullify()
            {
                Method=null;
                URI=null;
                Version=null;
                Host=null;
                UserAgent=null;
                ContentLength=null;
                OtherHeaders.Clear();
                Content=null;
            }

            //Sets the Content-Length and the body for the message
            public void SetContentLengthAndBody(byte []data)
            {
                Content=(byte[])data.Clone();
                ContentLength=data.Length.ToString();
            }
            public void SetContentLengthAndBody(string str)
            {
                SetContentLengthAndBody(ByteEncoding.Instance.GetBytes(str));
            }

            //Retrieves the body content as a string
            public string GetContentString()
            {
                return ByteEncoding.Instance.GetString(Content);
            }

            /// <summary>
            /// Constructs the header string.
            /// </summary>
            /// <returns>The header string.</returns>
            protected string GetHeaderString()
            {
                Request useRequest=this;
                if (BuildHeaderEvent!=null) BuildHeaderEvent(this, out useRequest);

                string s = "";

                //headers
                if (useRequest.Method != null) s += useRequest.Method + " ";
                if (useRequest.URI != null) s += useRequest.URI + " ";
                if (useRequest.Version != null) s += useRequest.Version;
                if (useRequest.Method != null || useRequest.URI != null || useRequest.Version != null) s += "\r\n";

                if (useRequest.Host != null) s += "Host: " + useRequest.Host + "\r\n";

                if (useRequest.UserAgent != null) s += "User-Agent: " + useRequest.UserAgent + "\r\n";

                if (useRequest.ContentLength != null) s += "Content-Length: " + useRequest.ContentLength + "\r\n";

                foreach (string ext in useRequest.OtherHeaders)
                {
                    s += ext + "\r\n";
                }

                s += "\r\n";

                return s;
            }

            //puts all the fields together into a single string for the request
            public override string ToString()
            {
                string s = GetHeaderString();

                if (Content!=null) s+=ByteEncoding.Instance.GetString(Content);

                return s;
            }

            //puts the string representation into bytes
            public byte[] ToBytes()
            {
                string headers = GetHeaderString();
                int byte_count = ByteEncoding.Instance.GetByteCount(headers);
                byte[] ans = new byte[byte_count + (Content == null ? 0 : Content.Length)];

                ByteEncoding.Instance.GetBytes(headers, 0, headers.Length, ans, 0);
                if (Content != null)
                {
                    Buffer.BlockCopy(Content, 0, ans, byte_count, Content.Length);
                }

                return ans;
            }

            //creates a copy of the object, with the headers being seperate, but the body data still shared
            public Request ShallowCloneWithDeepHeaders()
            {
                Request req=new Request();
                req.Method=Method;
                req.URI=URI;
                req.Version=Version;
                req.Host=Host;
                req.UserAgent=UserAgent;
                req.ContentLength=ContentLength;
                req.Content=Content;

                foreach (string s in OtherHeaders)
                {
                    req.OtherHeaders.AddLast(s);
                }

                return req;
            }

            //Event for a request being converted to data.  This can be hooked to fuzz the request at a higher level.
            public delegate void BuildHeaderDelegate(/*const*/ Request inReq, out Request outReq);
            public static event BuildHeaderDelegate BuildHeaderEvent;
        };

        /// <summary>
        /// Used to return the response from a server.
        /// If a field is null, it means there was no response for it.
        /// </summary>
        public class Response
        {
            //Required headers for every response
            public string Version;          //For example: HTTP/1.1
            public int Status;              //The response code from the server (200, etc)
            public string Reason;           //The human-friendly meaning of the returned code.

            //All headers are in here
            public LinkedList< KeyValuePair<string,string> > Headers=new LinkedList< KeyValuePair<string,string> >();

            //The body of the response
            public string ContentString;    //As a string
            public byte[] ContentBytes;     //As a binary blob

            /// <summary>An exception thrown when attempting to retrieve this response.</summary>
            public Exception Exception = null;

            // --

            //Returns the count of a specific header name.
            public uint GetHeaderCount(string name)
            {
                uint count=0;
                foreach (KeyValuePair<string,string> pair in Headers)
                {
                    if (pair.Key==name)
                    {
                        ++count;
                    }
                }

                return count;
            }

            //Returns the value of a specific header.  This throws if the header is not found, or if more than one were found.
            public string GetSingleHeader(string name)
            {
                string value=null;

                foreach (KeyValuePair<string,string> pair in Headers)
                {
                    if (pair.Key==name)
                    {
                        if (value!=null) throw new Exception("More than one header with the name "+name+" was found.");
                        else value=pair.Value;
                    }
                }

                if (value==null) throw new Exception("No header by the name "+name+" was found.");
                return value;
            }

            //Returns all values for a specific header (does not throw)
            public string[] GetHeaders(string name)
            {
                List<string> values=new List<string>();

                foreach (KeyValuePair<string,string> pair in Headers)
                {
                    if (pair.Key==name)
                    {
                        values.Add(pair.Value);
                    }
                }

                return values.ToArray();
            }

            //Parses a response from the server to fill in this struct.  Note that this assumes that the server returns well-formed responses.
            // If inData contains a full response, then returns true and outExtraData points to any extra unused bytes.
            // Else returns false if there's not enough data to build a full response.
            public bool FromBlob(byte []inData, bool parseBody, out byte []outExtraData)
            {
                outExtraData=null;

                //Parse out the Version+Status+Reason line
                string tmp="";
                int offset=0;
                foreach (byte b in inData)
                {
                    if (b==(byte)'\r') break;

                    if (b==32) //space
                    {
                        if (Version==null) Version=tmp;
                        else if (Status==0) Status=int.Parse(tmp);
                        else if (Reason==null) Reason=tmp;
                        else Reason+=" "+tmp;

                        tmp="";
                    }
                    else
                        tmp+=(char)b;

                    ++offset;
                }

                if (Reason==null) Reason=tmp;
                else Reason+=" "+tmp;

                offset+=2; //skip the \n

                if (Version==null || Status==0) return false;
                if (Verbose) CoreGlobal.RO.Debug("Parsed response status: "+Version+" "+Status+" "+Reason);

                //Parse out the headers
                int consecutiveBreaks=0;
                string key="";
                string val="";
                bool isDoingVal=false;
                for (; offset<inData.Length; ++offset)
                {
                    byte b=inData[offset];

                    //handle linebreaks
                    if (b==(byte)'\r' || b==(byte)'\n')
                    {
                        ++consecutiveBreaks;
                        if (consecutiveBreaks==4) break; //two \r\n in a row means end of headers

                        if (key.Length!=0) //add new header
                        {
                            if (Verbose) CoreGlobal.RO.Debug("Parsed response header: "+key+":"+val);
                            Headers.AddLast(new KeyValuePair<string,string>(key,val.Trim()));
                        }

                        key="";
                        val="";
                        isDoingVal=false;

                        continue;
                    }

                    consecutiveBreaks=0;

                    //handle other chars
                    if (!isDoingVal) //parsing key
                    {
                        if (b==(byte)':') //: is the end of the key
                            isDoingVal=true;
                        else
                            key+=(char)b;
                    }
                    else //parsing val
                    {
                        val+=(char)b;
                    }
                }
                ++offset;

                //if we don't need a body, return what we have
                if (!parseBody)
                {
                    if (offset<inData.Length) //is more data for another response
                    {
                        outExtraData=new byte[inData.Length-offset];
                        Buffer.BlockCopy(inData, offset, outExtraData, 0, outExtraData.Length);
                    }

                    return true;
                }

                //Parse out body if any
                int bodyBytes=0;
                if (GetHeaderCount("Content-Length")>0) bodyBytes=int.Parse(GetSingleHeader("Content-Length"));
                if (bodyBytes+offset>inData.Length) //not enough data to form the response body
                {
                    return false;
                }

                ContentBytes=new byte[bodyBytes];
                if (bodyBytes > 0)
                {
                    System.Buffer.BlockCopy(inData, offset, ContentBytes, 0, bodyBytes);
                }

                ContentString=ByteEncoding.Instance.GetString(ContentBytes);
                if (Verbose) CoreGlobal.RO.Debug("Parsed response body:\n"+ContentString);

                offset+=bodyBytes;

                //return the rest of the data
                if (offset<inData.Length) //is more data for another response
                {
                    outExtraData=new byte[inData.Length-offset];
                    Buffer.BlockCopy(inData, offset, outExtraData, 0, outExtraData.Length);
                }
                return true;
            }

            //Converts the struct back into a string that represents all the fields
            public override string ToString()
            {
                string s=Version+" "+Status+" "+Reason+"\r\n";

                foreach (KeyValuePair<string,string> pair in Headers)
                {
                    s+=pair.Key+": "+pair.Value+"\r\n";
                }

                s+="\r\n";
                if (ContentString!=null) s+=ContentString;

                return s;
            }
        };

        #endregion //Useful Structs

        //Constructor
        #region Setup

        /// <summary>
        /// Creates the socket, used by other constructors.
        /// </summary>
        protected HttpClient ()
        {
            sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        }

        /// <summary>
        /// From a hostname/ip and port.
        /// </summary>
        public HttpClient(string host, ushort port) : this()
        {
            Setup(host,port);
        }

        /// <summary>
        /// From a url (only the hostname and port are used).
        /// </summary>
        public HttpClient(string url) : this()
        {
            //remove prefix
            int htInd=url.IndexOf("http://");
            if (htInd==-1) htInd=url.IndexOf("https://");
            string sstr=url;
            if (htInd==0) sstr=url.Substring(sstr.IndexOf('/')+2);

            //remove path suffix
            int slashInd=sstr.IndexOf('/');
            if (slashInd!=-1) sstr=sstr.Substring(0,slashInd);

            //parse out name and port (default 80) from what's left([sub.]name[.domain]:port or just [sub.]name[.domain])
            string []parts=sstr.Split(new char[]{':'});
            serverHost=parts[0];
            serverPort=80;
            if (parts.Length>1) serverPort=ushort.Parse(parts[1]);

            //
            Setup(serverHost,serverPort);
        }

        /// <summary>
        /// Creates a client that points at the given IP endpoint.
        /// </summary>
        /// <param name="endpoint">The location to talk to.</param>
        public HttpClient (IPEndPoint endpoint) : this()
        {
            serverIP = endpoint.Address;
            serverHost = endpoint.Address.ToString();

            serverPort = (ushort) endpoint.Port;

            sock.ReceiveTimeout = (int) defaultSocketTimeout;
            sock.SendTimeout = (int) defaultSocketTimeout;
        }

        /// <summary>
        /// Creates a client using the given socket and IP endpoint.
        /// </summary>
        /// <param name="socket">The socket to use for the connection.</param>
        /// <param name="endpoint">The location to talk to.</param>
        public HttpClient (Socket socket, IPEndPoint endpoint)
        {
            serverIP = endpoint.Address;
            serverHost = endpoint.Address.ToString();

            serverPort = (ushort) endpoint.Port;

            sock = socket;
            sock.ReceiveTimeout = (int) defaultSocketTimeout;
            sock.SendTimeout = (int) defaultSocketTimeout;
        }

        public void Dispose()
        {
            if (sock!=null)
            {
                try
                {
                    sock.Close();
                }
                catch
                {
                }
            }
        }

        #endregion //Setup

        //Useful members
        public Socket Socket
        {
            get { return sock; }
        }

        //Event for data being sent.  This can be hooked to provide last-minute fuzzing or such.
        public delegate void DataSendDelegate(/*const*/ byte []inBytes, out byte []outBytes);
        public static event DataSendDelegate DataSendEvent;

        private delegate Response GetResponseDelegate(Boolean parseBody);

        /// <summary>
        /// Sends a request to the server.
        /// If we aren't connected, it will attempt to connect.
        /// </summary>
        public void SendRequest(Request r)
        {
            SendRequest(r.ToBytes());
        }
        public void SendRequest(string s)
        {
            SendRequest(ByteEncoding.Instance.GetBytes(s));
        }
        public void SendRequest(byte []blob)
        {
            Connect();

            byte []sendBlob=blob;
            if (DataSendEvent!=null) DataSendEvent(blob, out sendBlob);
            sock.Send(sendBlob);
            if (Verbose) CoreGlobal.RO.Debug("Sent request:\n"+ByteEncoding.Instance.GetString(sendBlob));
        }

        /// <summary>
        /// Receives and parses a single response from the server.  This call will block if required.
        /// If the request times out or not enough data to form a response comes back, returns null.
        /// </summary>
        /// <param name="parseBody">Whether a body should be parsed from the response.</param>
        public Response GetResponse()
        {
            return GetResponse(true);
        }

        public Response GetResponse(bool parseBody)
        {
            if (Verbose) CoreGlobal.RO.Debug("Starting http GetResponse()");
            //go until we either have a full response built, or stop getting packets
            while (sock.Poll(sock.ReceiveTimeout*1000, SelectMode.SelectRead))
            {
                //grab data
                if (sock.Available==0) break; //error?

                Response r = CheckForResponse(parseBody);

                if (r != null)
                {
                    return r;
                }
            }

            if (Verbose) CoreGlobal.RO.Debug("GetResponse() returning without a response");
            return null;
        }

        public IAsyncResult BeginGetResponse(AsyncCallback callback, Object state)
        {
            return BeginGetResponse(true, callback, state);
        }

        public IAsyncResult BeginGetResponse(Boolean parseBody, AsyncCallback callback, Object state)
        {
            GetResponseDelegate getResponse = new GetResponseDelegate(GetResponse);

            return getResponse.BeginInvoke(parseBody, callback, state);
        }

        public Response EndGetResponse(IAsyncResult ar)
        {
            System.Runtime.Remoting.Messaging.AsyncResult result = ar as System.Runtime.Remoting.Messaging.AsyncResult;
            var getResponse = result.AsyncDelegate as GetResponseDelegate;

            return getResponse.EndInvoke(result);
        }

        /// <summary>
        /// Checks a data blob to see if it contains a valid response.
        /// </summary>
        /// <param name="readBody">
        /// If true, read the body as specified by the Content-Length header; if false, do not.
        /// </param>
        /// <returns>The response if a valid one is found, or null if one is not.</returns>
        protected Response CheckForResponse (bool readBody)
        {
            Response r = new Response();
            byte[] extraBlob;

            lock (pendingBlob)
            {
                while (sock.Available > 0)
                {
                    byte[] blob = new byte[sock.Available];
                    sock.Receive(blob);
                    if (Verbose) CoreGlobal.RO.Debug("Got a packet of size " + blob.Length);
                    
                    pendingBlob.AddRange(blob);
                }

                if (r.FromBlob(pendingBlob.ToArray(), readBody, out extraBlob))
                {
                    pendingBlob.Clear();
                    if (extraBlob != null) pendingBlob.AddRange(extraBlob);

                    return r;
                }
            }

            return null;
        }

        /// <summary>
        /// Connect the socket to the remote server if it is not.
        /// </summary>
        public void Connect()
        {
            // shouldn't matter as an unconnected socket can't really touch pendingBlob
            lock (pendingBlob)
            {
                if (!sock.Connected)
                {
                    sock.Connect(serverIP, serverPort);
                    pendingBlob.Clear();
                }
            }
        }

        #region Async

        #region Types

        /// <summary>
        /// Called when a response is received asynchronously.
        /// </summary>
        /// <param name="response">The response that was received, or null if timed out.</param>
        public delegate void AsyncResponseCallback (Response response);

        /// <summary>
        /// The state object passed between the async calls.
        /// </summary>
        protected class AsyncState
        {
            public const int ReceiveBufferSize = 1024;
            public const double DefaultMaxReceiveTimeInSecs = 5;

            public byte[] Request = null;
            public int BytesSent = 0;
            public bool DoSend = false;
            public bool DoReceive = false;
            public bool ReadBody = false;
            public AsyncResponseCallback ResponseCallback = null;
            public byte[] Blob = null;
            public DateTime ReceiveBegin;
            public double MaxReceiveTimeInSecs = DefaultMaxReceiveTimeInSecs;

            public AsyncState () { }
        }

        #endregion

        #region Public

        /// <summary>
        /// Sends a request asynchronously.
        /// </summary>
        /// <param name="request">The request to send.</param>
        public void SendRequestAsync (Request request)
        {
            SendRequestAsync(request.ToBytes());
        }

        /// <summary>
        /// Sends a request asynchronously.
        /// </summary>
        /// <param name="request">The request to send.</param>
        public void SendRequestAsync (byte[] request)
        {
            AsyncState state = new AsyncState();
            state.Request = request;
            state.DoSend = true;

            if (!Socket.Connected)
            {
                ConnectAsync(state);
            }
            else
            {
                SendAsync(state);
            }
        }

        /// <summary>
        /// Gets a response asynchrounously.
        /// </summary>
        /// <param name="readBody">If true, read the body of the response; if false, do not.</param>
        /// <param name="callback">Called when a response is received.</param>
        public void GetResponseAsync (bool readBody, AsyncResponseCallback callback)
        {
            AsyncState state = new AsyncState();
            state.ReadBody = readBody;
            state.ResponseCallback = callback;
            state.Blob = new byte[AsyncState.ReceiveBufferSize];

            ReceiveAsync(state);
        }

        /// <summary>
        /// Sends and receives asynchrounously.
        /// </summary>
        /// <param name="request">The request to send.</param>
        /// <param name="readBody">If true, read the body of the response; if false, do not.</param>
        /// <param name="callback">Called when a response is received.</param>
        public void SendReceiveAsync (Request request, bool readBody, AsyncResponseCallback callback)
        {
            SendReceiveAsync(request.ToBytes(), readBody, callback);
        }

        /// <summary>
        /// Sends and receives asynchrounously.
        /// </summary>
        /// <param name="request">The request to send.</param>
        /// <param name="readBody">If true, read the body of the response; if false, do not.</param>
        /// <param name="callback">Called when a response is received.</param>
        public void SendReceiveAsync (byte[] request, bool readBody, AsyncResponseCallback callback)
        {
            AsyncState state = new AsyncState();
            state.Request = request;
            state.DoSend = true;
            state.DoReceive = true;
            state.ReadBody = readBody;
            state.ResponseCallback = callback;
            state.Blob = new byte[AsyncState.ReceiveBufferSize];

            if (!Socket.Connected)
            {
                ConnectAsync(state);
            }
            else
            {
                SendAsync(state);
            }
        }

        #endregion

        #region Objects

        /// <summary>
        /// Used to keep any other threads from calling BeginConnect while we are waiting to connect.
        /// </summary>
        private System.Threading.AutoResetEvent _connect_sync = new System.Threading.AutoResetEvent(true);

        #endregion

        #region NonPublic

        /// <summary>
        /// Begins the connect.
        /// </summary>
        /// <param name="state">The state to use.</param>
        protected void ConnectAsync (AsyncState state)
        {
            _connect_sync.WaitOne();

            if (Socket.Connected)
            {
                if (!_connect_sync.Set())
                {
                    throw new HttpClientException("Failed to set the connection sync object.");
                }

                if (state.DoSend)
                {
                    SendAsync(state);
                }
            }
            else
            {
                Socket.BeginConnect(serverIP, serverPort, new AsyncCallback(ConnectAsyncComplete), state);
            }
        }

        /// <summary>
        /// Ends the connect.
        /// </summary>
        /// <param name="result">The result passed in.</param>
        protected void ConnectAsyncComplete (IAsyncResult result)
        {
            try
            {
                Socket.EndConnect(result);

                if (!Socket.Connected)
                {
                    CoreGlobal.RO.Warn("After EndConnect, we should be connected.");
                }

                AsyncState state = (AsyncState) result.AsyncState;

                if (state.DoSend)
                {
                    SendAsync(state);
                }
            }
            catch (Exception exc)
            {
                CoreGlobal.RO.Error(exc.ToString());
            }
            finally
            {
                // Release everyone, even if we aren't connected
                if (!_connect_sync.Set())
                {
                    CoreGlobal.RO.Fatal("Failed to set the connection sync object.  This HttpClient will probably never connect.");
                }
            }
        }

        /// <summary>
        /// Begins the send.
        /// </summary>
        /// <param name="state">The state to use.</param>
        protected void SendAsync (AsyncState state)
        {
            Socket.BeginSend(state.Request, 0, state.Request.Length, SocketFlags.None,
                new AsyncCallback(SendAsyncComplete), state);
        }

        /// <summary>
        /// Ends the send.
        /// </summary>
        /// <param name="result">The result passed in.</param>
        protected void SendAsyncComplete (IAsyncResult result)
        {
            AsyncState state = (AsyncState) result.AsyncState;

            // get the number of bytes sent
            int sent = Socket.EndSend(result);

            if (sent == 0)
            {
                CoreGlobal.RO.Warn("Attempt to send did not move any bytes, aborting send.");
            }

            state.BytesSent += sent;

            // if the total number of bytes sent is less than the buffer, call send again
            if (state.BytesSent < state.Request.Length)
            {
                Socket.BeginSend(state.Request, state.BytesSent, state.Request.Length - state.BytesSent,
                    SocketFlags.None, new AsyncCallback(SendAsyncComplete), state);
            }
            else if (state.DoReceive)
            {
                ReceiveAsync(state);
            }
        }

        /// <summary>
        /// Begins the receive.
        /// </summary>
        /// <param name="state">The state to use.</param>
        protected void ReceiveAsync (AsyncState state)
        {
            state.ReceiveBegin = DateTime.Now;
            Socket.BeginReceive(state.Blob, 0, state.Blob.Length, SocketFlags.None,
                new AsyncCallback(ReceiveAsyncComplete), state);
        }

        /// <summary>
        /// Ends the receive.
        /// </summary>
        /// <param name="result">The result passed in.</param>
        protected void ReceiveAsyncComplete (IAsyncResult result)
        {
            AsyncState state = (AsyncState) result.AsyncState;
            Response resp = null;

            try
            {
                lock (pendingBlob)
                {
                    int recv = Socket.EndReceive(result);

                    // we got a full buffer
                    if (recv == state.Blob.Length)
                    {
                        pendingBlob.AddRange(state.Blob);
                    }
                    else
                    {
                        // is this the best way?  seems like it might be
                        byte[] temp = new byte[recv];
                        Buffer.BlockCopy(state.Blob, 0, temp, 0, recv);
                        pendingBlob.AddRange(temp);
                    }
                }

                // this will read all available bytes (no blocking, just read those bytes that are here now)
                // and check for a valid response from what is on pendingBlob
                resp = CheckForResponse(state.ReadBody);
            }
            catch (Exception e)
            {
                resp = new Response();
                resp.Exception = e;
            }

            if (resp != null)
            {
                state.ResponseCallback(resp);
                return;
            }

            TimeSpan elapsed = DateTime.Now.Subtract(state.ReceiveBegin);

            if (elapsed.TotalSeconds > state.MaxReceiveTimeInSecs)
            {
                state.ResponseCallback(null);
                return;
            }

            Socket.BeginReceive(state.Blob, 0, state.Blob.Length, SocketFlags.None,
                new AsyncCallback(ReceiveAsyncComplete), state);
        }

        #endregion

        #endregion

        #region Internal

        //socket and server
        Socket sock = null;
        string serverHost;
        IPAddress serverIP;
        ushort serverPort;

        private static uint defaultSocketTimeout=70000; //default send/receive timeout of the socket


        //leftover tcp data
        List<byte> pendingBlob=new List<byte>();

        //real constructor
        private void Setup(string hostName, ushort hostPort)
        {
            if (hostName==null || hostName.Length==0)
            {
                throw new System.Exception("No hostname provided");
            }

            IPAddress []ipAdd=Dns.GetHostAddresses(hostName);
            if (ipAdd.Length<1) throw new System.Exception("Dns lookup failed for: "+hostName);
            if (ipAdd.Length>1) CoreGlobal.RO.Warn(hostName+" has "+ipAdd.Length+" different addresses.  We are only using: "+ipAdd[0].ToString());
            serverIP=ipAdd[0];
            serverHost=hostName;

            serverPort=hostPort;

            sock.ReceiveTimeout=(int)defaultSocketTimeout;
            sock.SendTimeout=(int)defaultSocketTimeout;
            sock.ReceiveBufferSize=32*1024;
        }

        #endregion
    };
}
