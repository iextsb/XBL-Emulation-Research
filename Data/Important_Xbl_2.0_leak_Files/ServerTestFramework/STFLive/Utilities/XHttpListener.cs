using System;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Summary description for XHttpListener.
    /// </summary>
    public class XHttpListener : ThreadBase
    {
        /// <summary>
        /// random number generator.
        /// </summary>
        protected RandomEx randGen= new RandomEx();

        /// <summary>
        /// PercentError is the percentage time 500 bad request is returned with the proper xErrror 
        /// you can call SetXerror to change the default xerror returned.
        /// </summary>
        public  int PercentError=0;


        /// <summary>
        /// delay is the minumun time the request will take before it returns 200 ok
        /// </summary>
        public  int delay=-1;
		
        /// <summary>
        /// MAxcimun connection the listner can open. by default its infinity.
        /// </summary>
        public  int maxCon=-1;

        /// <summary>
        /// Flag that indicates in which state is the listner 
        /// </summary>
        public bool IsRunning= false;

        /// <summary>
        /// Port that listener accepts on
        /// </summary>
        protected int port=-1;

        /// <summary>
        /// Listener socket
        /// </summary>
        protected Socket sock = null;

        /// <summary>
        /// Number of handlers
        /// </summary>
        public int Handlers=0;

        /// <summary>
        /// Keep TCP connection open (thread will never return)?
        /// </summary>
        public bool MaintainConnection = true;

        protected AutoResetEvent ShutDownEvent = new System.Threading.AutoResetEvent(false);
		
        /// <summary>
        /// String constants
        /// </summary>
        const string Continue = "HTTP/1.1 100 Continue\r\n\r\n";
        const string ReqOk ="HTTP/1.1 200 OK\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nContent-Length: 0\r\n\r\n";
        string badreq= "HTTP/1.1 500 Bad Request\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nX-Err:"+HResult.XONLINE_E_SERVER_ERROR.ToString("x")+" \r\nContent-Length: 0\r\n\r\n";
        const int InitialBufSize = 4096;
		
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="listenPort"></param>
        public XHttpListener (int listenPort)
        {
            port= listenPort;
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="listenPort"></param>
        /// <param name="delay"></param>
        public XHttpListener (int listenPort,int delay)
        {
            port= listenPort;
            this.delay= delay;
        }


        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="listenPort"></param>
        /// <param name="delay"></param>
        /// <param name="maxConn"></param>
        public XHttpListener (int listenPort,int delay,int maxConn)
        {
            port= listenPort;
            this.delay= delay;
            this.maxCon=maxConn;
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="listenPort"></param>
        /// <param name="delay"></param>
        /// <param name="maxConn"></param>
        public XHttpListener (int listenPort,int delay,int maxConn,bool bMaintainConnection)
        {
            port= listenPort;
            this.delay= delay;
            this.maxCon=maxConn;
            this.MaintainConnection = bMaintainConnection;
        }

        public void SetXError(uint error)
        {
            badreq="HTTP/1.1 500 Bad Request\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nX-Err:"+error.ToString("X")+" \r\nContent-Length: 0\r\n\r\n";
        }


        /// <summary>
        /// Helper function to get ContentLength and other headers
        /// </summary>
        /// <param name="bytes"></param>
        /// <param name="endofheader"></param>
        /// <returns></returns>
        private void ParseHeaders(byte[] bytes, ref int Endofheader, ref int Contentlen, ref string Httpversion)
        {
            Contentlen = -1;
            //Httpversion = "";
            Endofheader= -1;

            StringBuilder Reqhead = new StringBuilder();
            int i=0;
            for(;i<bytes.Length;i++)
            {		
                char t = (char)bytes[i];
                Reqhead.Append(t);	
                if( t =='\r' && ((char)bytes[i+1]=='\n'))
                {
                    // Check for header elements
                    string header = Reqhead.ToString();

                    if(header.IndexOf("Content-Length")>0)
                    {
                        //we found content length 
                        Reqhead.Remove(0,(header.IndexOf(":")+1));
                        string tempstr = Reqhead.ToString();
                        Contentlen = Convert.ToInt32(tempstr);
                    }
                    else if (header.IndexOf("HTTP/") > 0)
                    {
                        char[] seps = { ' ', '\r', '\n' };
                        int start = header.IndexOf("HTTP/") + 5;
                        int end = header.IndexOfAny(seps, start);
                        Httpversion = header.Substring(start, end-start).Trim();
                    }

                    // End of header?  Break out and return.
                    if( (char)bytes[i+2] =='\r' && (char)bytes[i+3]=='\n')
                    {
                        // reached  the end of HTTP headers
                        //System.Console.Write("Head isolated");
                        Endofheader=i+3;
                        break;
                    }
                    Reqhead = new StringBuilder();
                }			
            }
        }

        /// <summary>
        /// Call back method that parses http request and passes it to ProcessData
        /// </summary>
        /// <param name="stateInfo"></param>
        private void IncomingReqHandler(Object stateInfo) 
        {
            Socket request = (Socket)stateInfo;
            int contentLength=0;
            int CurrentBufferSize=InitialBufSize;
            Byte[] receiveBytes=null;
            int got=0;
            int cum=0;
            bool gotHeader=false;
            int endofheader=0;
            int WaitCount=0;
            int SpinCount=0;
            string httpversion;

            request.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReceiveTimeout,120000);
					
            try
            {
                while(true)
                {
                    WaitCount=0;
                    contentLength=0;
                    CurrentBufferSize=InitialBufSize;
                    receiveBytes=new Byte[InitialBufSize+1];
                    got=0;
                    cum=0;
                    gotHeader=false;
                    endofheader= -1;
                    httpversion="1.1";

                    //Read until we at least get a complete header or the other end times out trying
                    while(!gotHeader)
                    {
                        // check if datat is Available before reading 
						
                        SpinCount=0;
                        while ((request.Available==0) && (SpinCount<10))
                        {
                            SpinCount++;
                            WaitCount++;
                            if(ShutDownEvent.WaitOne(1,false))
                            {
                                ShutDownEvent.Set();
                                return ;
                            }
                        }

                        if(request.Available>0)
                        {
                            got=request.Receive(receiveBytes,cum,CurrentBufferSize-cum,SocketFlags.None);

                            if(got==0)
                            {
                                // the remote host have shout down the socket. close the socket and exit from the thread.
                                request.Close();
                                Interlocked.Decrement(ref Handlers);
                                request= null;
                                return;
                            }
                            cum+=got;
                            // check if we received complete headers.
                            ParseHeaders(receiveBytes, ref endofheader, ref contentLength, ref httpversion);
                            if(endofheader>0)
                                gotHeader= true;
                            // if the header is not read yet double the buffer.
                            if(cum>=CurrentBufferSize)
                            {
                                byte[] temp =receiveBytes;
                                receiveBytes = new byte[(CurrentBufferSize*2)+1];
                                Array.Copy(temp,0,receiveBytes,0,cum);
                                CurrentBufferSize =CurrentBufferSize*2;
                                temp=null;
                            }
                        }
                        else 
                        {
                            if(WaitCount > 60000)
                            {
                                //System.Console.WriteLine("Current Connections = "+Handlers);
                                request.Close();
                                Interlocked.Decrement(ref Handlers);
                                request= null;
                                return;
                            }
                            if(ShutDownEvent.WaitOne(10,false))
                            {
                                // the Application is Shutting down Just Quit.
                                //System.Console.WriteLine("time out");
                                ShutDownEvent.Set();
                                return ;
                            }
                            WaitCount+=10;

                        }
                    }
							
                    //Something went wrong, get out!
                    if(contentLength <=0  || endofheader<=0)
                    {
                        request.Shutdown(SocketShutdown.Both);
                        request.Close();
                        Interlocked.Decrement(ref Handlers);
                        request= null;
                        return;
                    }

                    //If we only got the header and there is content left; send a continue
                    //Don't do this for HTTP/1.0
                    if ((contentLength!=0) && (cum-(endofheader+1) < contentLength) && httpversion != "1.0")
                    {
                        request.Send(Encoding.ASCII.GetBytes(Continue));
                    }
						
                    // Check if buffer we have is enough for data else increase the buffer
                    if((contentLength+endofheader+1) >InitialBufSize)
                    {
                        byte[] temp =receiveBytes;
                        receiveBytes = new byte[contentLength+endofheader+1];
                        Array.Copy(temp,0,receiveBytes,0,cum);
                        CurrentBufferSize =contentLength+endofheader+1;
                        temp=null;
						
                    }

                    //Get all the content or what is left of the content 
                    int Retrycount=0;
					
                    while (cum!=endofheader+1+contentLength)
                    {
                        got=request.Receive(receiveBytes,cum,CurrentBufferSize-cum,SocketFlags.None);
                        if(got==0)
                        {
                            Retrycount++;
                            Thread.Sleep(100);
                            if(Retrycount >3)
                            {
                                // Some thing went wrong we did not recive complete data .send 500 bad request and close the socket.
                                request.Send(Encoding.ASCII.GetBytes(badreq));
                                return;
                            }
                        }
						
                        cum+=got;
                    }
                    // sleep if delay is set.
                    if(delay>0)
                    {
                        //System.Console.WriteLine("Delaying Response by "+delay+"ms");
                        Thread.Sleep(delay);
                    }

                    if(PercentError >0)
                    {
                        if(randGen.Next(0,100)<PercentError)
                        {
                            request.Send(Encoding.ASCII.GetBytes(badreq));
                            return ;
                        }
                    }

                    byte []	respBody;	// http body
                    bool retval =ProcessData(receiveBytes,endofheader+1,contentLength, out respBody);

                    //Send final code

                    if(retval)
                    {
                        if(respBody == null)	// response for the http request only contains header, no body
                        {
                            request.Send(Encoding.ASCII.GetBytes(ReqOk));
                        }
                        else
                        {
                            int			headerLen = 0, bodyLen = respBody.Length;
                            string		headerStr ="HTTP/1.1 200 OK\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version:"+
                                " 1.1.0000\r\nCache-Control: private\r\nContent-Length: "+bodyLen+"\r\n\r\n";
                            headerLen = headerStr.Length;

                            byte	[]	header = Encoding.ASCII.GetBytes(headerStr);
                            byte	[]	completeResp = new byte[headerLen+bodyLen];

                            Array.Copy(header,completeResp,headerLen);
                            Array.Copy(respBody,0,completeResp,headerLen,bodyLen);

                            request.Send(completeResp);
                        }
                    }
                    else
                        request.Send(Encoding.ASCII.GetBytes(badreq));
										
                    receiveBytes= null;

                    // We've processed 1 full request now. If we're maintaining this connection,
                    // we want to keep looping.  Otherwise let's return and free up the thread.
                    if (!MaintainConnection)
                        return;
					
                }
            }
            catch(System.Threading.ThreadAbortException)
            {
                //thread told to shutdown; goto finally block
            }
            catch (SocketException)
            {
                //Console.WriteLine("socket exception 0x"+e.NativeErrorCode.ToString("X")+" Handler count ="+Handlers);
            }
            catch (ObjectDisposedException) 
            {
                // Ignore the Exception sinc the Opposite party may have  closed the connection.
                request= null;
            }
            catch (Exception e )
            {
                Console.WriteLine("unexpected exception:");
                Console.WriteLine(e.ToString()); 
            }
            finally
            {
				
                if(request != null)
                {
                    request.Shutdown(SocketShutdown.Both);
                    request.Close();
                    Interlocked.Decrement(ref Handlers);
					
                }
            }
			
        }

        /// <summary>
        /// Virtual function for processing content data
        /// </summary>
        /// <param name="ReqData"></param>
        /// <param name="ConIndex"></param>
        /// <param name="conLen"></param>
        /// <returns></returns>
        public virtual bool ProcessData(byte[] ReqData, int ConIndex, int conLen)
        {
            // if true the Listner response with 200 ok else with 500 bad request. 
            // ConIndex is the index in the buffere where the content starts
            // and conLen is the lendth of the data
            return true;
        }

        /// <summary>
        /// This is for processing requests whose reponse contains both header and body.
        /// </summary>
        /// <param name="ReqData"></param>
        /// <param name="ConIndex">the index in the buffere where the content starts</param>
        /// <param name="conLen">the lendth of the data</param>
        /// <param name="respBuff"></param>
        /// <returns></returns>
        public virtual bool ProcessData(byte[] ReqData, int ConIndex, int conLen,out byte[] resp)
        {
            resp = null;
            return ProcessData(ReqData,ConIndex,conLen);
        }

        /// <summary>
        /// The main listner threasd
        /// </summary>
        protected override void ThreadBody()
        {
            Console.WriteLine("Initializing listener.");
            int maxWorkerThreads, maxCompletionPortThreads;
            ThreadPool.GetMaxThreads(out maxWorkerThreads,
                out maxCompletionPortThreads);
            if (Global.RO != null) Global.RO.Info("Worker Thread Pool Size is " + maxWorkerThreads);
            try
            {
                sock=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);
                IPEndPoint localEP=new IPEndPoint(IPAddress.Any,port);
                try
                {
                    sock.Bind(localEP);
                }
                catch(SocketException e)
                {
                    throw new Exception("listener failed to bind to port 0x"+port.ToString("X"), e);
                }
				
                while (true)
                {
                    try
                    {
                        Socket request = null;
                        //Put socket in listen mode
                        sock.Listen(254);
                        //Accept incoming connections
                        request = sock.Accept();
						

                        if(maxCon <0 )
                        {
                            Interlocked.Increment(ref Handlers);
                            // Queue the Request, the Next available thread form the pool will handle it.
                            ThreadPool.QueueUserWorkItem(new WaitCallback(IncomingReqHandler),request);
                        }
                        else if(maxCon >=0 && Handlers<=maxCon)
                        {
                            Interlocked.Increment(ref Handlers);
                            // Queue the Request, the Next available thread form the pool will handle it.
                            ThreadPool.QueueUserWorkItem(new WaitCallback(IncomingReqHandler),request);
                        }
                        else
                        {
                            // ShutDown the Connection which will force the socket to Reset.
                            request.Shutdown(SocketShutdown.Both);
                        }
                        if (Global.RO != null) Global.RO.Info("Number of incomingRequestHanders is:" + Handlers);
                        int availWorkerThreads, availCompletionPortThreads;
                        ThreadPool.GetAvailableThreads(out availWorkerThreads,
                            out availCompletionPortThreads);
                        if (Global.RO != null) Global.RO.Info("Available Worker Threads is :" + availWorkerThreads);
                        if (availWorkerThreads == 0)
                        {
                            if (Global.RO != null) Global.RO.Error("Error - No Available Worker Threads left in Thread Pool!");
                        }
                    }
                    catch(System.Threading.ThreadAbortException)
                    {
                        //thread told to shutdown; goto finally block
                        break;
                    }
                    catch (SocketException e)
                    {
                        Console.WriteLine("socket exception 0x"+e.NativeErrorCode.ToString("X"));
                        break;
                    }
                    catch (Exception e )
                    {
                        Console.WriteLine("unexpected exception:");
                        Console.WriteLine(e.ToString()); 
                        break;
                    }

						
                }
            }
            finally
            {
				
                if (sock != null)
                    sock.Close();
                Console.WriteLine("Terminated listener.");
            }
        }

        public override void Stop()
        {
            IsRunning = false;
            ShutDownEvent.Set();
            base.Stop();
	
            try
            {
                //we are suppose to try this first before we close
                if (sock!=null)
                {
                    sock.Shutdown(SocketShutdown.Both);
                }
				

            }
            catch(System.ObjectDisposedException)
            {
                //in case sock goes out of scope when trying to shutdown which could happend if accept is released and abort is being process from the base call
            }
            catch(System.Net.Sockets.SocketException)
            {
                //expected if socket operations are taking place
            }
            finally
            {
				
                if (sock!=null)
                {
                    //this actually releases the accept blocking call
                    sock.Close();
                }
            }
        }

        public override void Go()
        {
            IsRunning = true;
            ShutDownEvent.Reset();

            base.Go();
        }

    }
}
