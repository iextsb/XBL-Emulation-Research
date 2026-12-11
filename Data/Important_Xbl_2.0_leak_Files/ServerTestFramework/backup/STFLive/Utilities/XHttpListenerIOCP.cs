using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using System.Text;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// Summary description for Server.
	/// </summary>
	public class XHttpListenerIOCP : ThreadBase
	{
		/// <summary>
		/// String constants
		/// </summary>
		const string Continue = "HTTP/1.1 100 Continue\r\n\r\n";
		const string ReqOk ="HTTP/1.1 200 OK\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nContent-Length: 0\r\n\r\n";
		string badreq= "HTTP/1.1 500 Bad Request\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nX-Err:"+HResult.XONLINE_E_SERVER_ERROR.ToString("x")+" \r\nContent-Length: 0\r\n\r\n";

		/// <summary>
		/// random number generator.
		/// </summary>
		protected RandomEx randGen = new RandomEx();

		/// <summary>
		/// PercentError is the percentage time 500 bad request is returned with the proper xErrror 
		/// you can call SetXerror to change the default xerror returned.
		/// </summary>
		public int PercentError = 0;

		/// <summary>
		/// delay is the minumun time the request will take before it returns 200 ok
		/// </summary>
		public int delay = -1;

		/// <summary>
		/// Maximum connections the listener can open. By default its infinity.
		/// </summary>
		public int maxCon = -1;

		/// <summary>
		/// Flag that indicates in which state is the listner 
		/// </summary>
		public bool IsRunning = false;

		/// <summary>
		/// Port that listener accepts on
		/// </summary>
		protected int port = -1;

		/// <summary>
		/// Listener socket
		/// </summary>
		protected IOCPSocket sock = null;

		/// <summary>
		/// Number of handlers
		/// </summary>
		//[Obsolete("Discrete handlers don't exist in the IOCP version")]
		public int Handlers = 0;

		/// <summary>
		/// Signaled when it's time to shut down
		/// </summary>
		protected AutoResetEvent ShutDownEvent = new AutoResetEvent(false);

		/// <summary>
		/// Let's the listener thread know it's time to call BeginAccept again
		/// </summary>
		protected AutoResetEvent ConnectionAccepted = new AutoResetEvent(false);

        private static BooleanSwitch ShowDebugSpew = new BooleanSwitch("XHttpListenerIOCP_ShowDebugSpew", "Show debug spew");

		public XHttpListenerIOCP(int listenPort)
		{
			port = listenPort;
		}

		public XHttpListenerIOCP(int listenPort, int delay)
		{
			port= listenPort;
			this.delay= delay;
		}

		public XHttpListenerIOCP(int listenPort, int delay, int maxConn)
		{
			port = listenPort;
			this.delay = delay;
			this.maxCon = maxConn;
		}

		public void SetXError(uint error)
		{
			badreq="HTTP/1.1 500 Bad Request\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: SEANWO.NET\r\nX-SeanwoNet-Version: 1.1.0000\r\nCache-Control: private\r\nX-Err:"+error.ToString("X")+" \r\nContent-Length: 0\r\n\r\n";
		}

		private void DbgW(string output)
		{
            if (ShowDebugSpew.Enabled)
            {
                Debug.WriteLine("     XHLIO[Inst:" + this.GetHashCode().ToString().PadLeft(4, '0') + 
                    "; TID:" + Thread.CurrentThread.ManagedThreadId.ToString().PadLeft(4, '0') +
                    "; Sock:" + (sock != null ? sock.GetHashCode().ToString().PadLeft(4, '0') : "0000") +
                    "]: " + output);
            }
		}

		private void DbgShowThreadStatus()
		{
			int maxWorkerThreads, maxCompletionPortThreads;
			ThreadPool.GetMaxThreads(out maxWorkerThreads, out maxCompletionPortThreads);
			DbgW("Worker Thread Pool Size is " + maxWorkerThreads);
			DbgW("Completion Port Thread Pool Size is " + maxCompletionPortThreads);
		}

		private void OnAccept(IOCPSocket acceptedSocket, object extraContext)
		{
			DbgW("Entered OnAccept given IOCPSocket " + acceptedSocket.GetHashCode() + " using socket " + acceptedSocket.Socket.GetHashCode());

			ConnectionAccepted.Set();
			HttpReceiveContext httpContext = new HttpReceiveContext();
			acceptedSocket.Receive(httpContext, new IOCPSocket.ReceiveHandler(OnReceive), null);

			DbgW("Exiting OnAccept");
		}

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
			return(endOfHeader);
		}

		private string GetHeader(byte[] bytes)
		{
			string header = "";
			int eohIdx = GetEndOfHeaderIndex(bytes);
			if (0 != eohIdx)
			{
				// We have header
				header = Encoding.ASCII.GetString(bytes, 0, eohIdx + 1);
			}
			return(header);
		}

		private int GetContentLength(string header)
		{
			int index = header.IndexOf("\r\nContent-Length: ");
			if (index == -1)
			{
				throw new Exception("Content-Length missing from header");
			}
			index += 18;	// Skip past the "\r\nContent-Length: " part and point to the left-most digit
			int endIndex = header.IndexOf("\r\n", index);
			string length = header.Substring(index, endIndex - index);
			return(int.Parse(length));
		}

		private bool GetExpectContinue(string header)
		{
			int index = header.IndexOf("\r\nExpect: 100-continue\r\n");
			return(index != -1);
		}

		private bool IsContinueRequired(HttpReceiveContext httpContext)
		{
			//BUGBUG: Need to revise to correspond with RFC 2616 8.2.3 Use of the 100 (Continue) Status
			bool required = false;
			if (httpContext.Header.IndexOf("HTTP/1.1") != -1)
			{
				//BUGBUG: Should check to confirm it's a PUT or POST request
				int contentLength = GetContentLength(httpContext.Header);
				if (contentLength > 0)
				{
					if (httpContext.Header.Length + contentLength > httpContext.Offset)
					{
						required = true;
					}
				}
			}
			return(required);
		}

		private class HttpReceiveContext : IOCPSocket.ReceiveContext
		{
			public bool HeaderReceived = false;
			public string Header = null;
			public int ContentLength = -1;

			public void DbgDumpContents()
			{
				string dbgDump = "Buffer.Length == " + Buffer.Length;
				dbgDump += "; HeaderReceived == " + HeaderReceived;
				if (HeaderReceived)
				{
					dbgDump += "; Header: \r\n" + Header;
				}
				dbgDump += "; LastRead == " + LastRead;
				dbgDump += "; Offset == " + Offset;
				Debug.WriteLine("HttpReceiveContext: " + dbgDump);
			}
		}

		private void RecycleSocket(IOCPSocket socket, int sentSize, object extraContext)
		{
			DbgW("RecycleSocket called");
			socket.Receive(new HttpReceiveContext(), new IOCPSocket.ReceiveHandler(OnReceive), null);
		}

		private void RespondAndRecycle(IOCPSocket socket, HttpReceiveContext httpContext, byte[] response)
		{
			DbgW("RespondAndRecycle called");
			object context = (object)httpContext;
			socket.Send(response, new IOCPSocket.SendHandler(RecycleSocket), context);
		}

		private void RespondAndRecycle(IOCPSocket socket, HttpReceiveContext httpContext, string response)
		{
			RespondAndRecycle(socket, httpContext, Encoding.ASCII.GetBytes(response));
		}

		private void ContinueReceiving(IOCPSocket socket, int sentSize, object extraContext)
		{
			DbgW("ContinueReceiving called");
			HttpReceiveContext httpContext = (HttpReceiveContext)extraContext;
			socket.Receive(httpContext, new IOCPSocket.ReceiveHandler(OnReceive), null);
		}

		private void RespondAndReceiveMore(IOCPSocket socket, HttpReceiveContext httpContext, string response)
		{
			DbgW("RespondAndReceiveMore called");
			object context = (object)httpContext;
			socket.Send(Encoding.ASCII.GetBytes(response), new IOCPSocket.SendHandler(ContinueReceiving), context);
		}

		private void GrowBufferToFinalSize(ref HttpReceiveContext httpContext)
		{
			int expectedBytes = httpContext.Header.Length + httpContext.ContentLength;
			if (expectedBytes <= httpContext.Buffer.Length)
			{
				return;
			}
			// How much we expect total minus the buffer's current size
			int growthDelta = expectedBytes - httpContext.Buffer.Length;
			Debug.Assert(growthDelta > 0);
			httpContext.GrowBuffer((uint)growthDelta);
		}

		private void OnReceive(IOCPSocket socket, IOCPSocket.ReceiveContext recvContext, object extraContext)
		{
			DbgW("Entered OnReceive with IOCPSocket " + socket.GetHashCode() + " using socket " + socket.Socket.GetHashCode());
			HttpReceiveContext httpContext = (HttpReceiveContext)recvContext;

			// Did we get anything?
			if (httpContext.LastRead <= 0)
			{
				DbgW("httpContext.LastRead <= 0; LastRead == " + httpContext.LastRead + 
					 "httpContext.Offset == " + httpContext.Offset + "; disconnecting socket");
				socket.CleanDisconnect();
				DbgW("Exiting OnReceive(1)");
				return;
			}

			// Have we received a complete header from this socket yet?
			if (!httpContext.HeaderReceived)
			{
				// Did we get a complete header this time around?
				int eohIdx = GetEndOfHeaderIndex(httpContext.Buffer);
				if (eohIdx == -1)
				{
					// More header goodness to read; buffer was too small - double the buffer size
					httpContext.GrowBuffer((uint)httpContext.Buffer.Length);
					socket.Receive(httpContext, new IOCPSocket.ReceiveHandler(OnReceive), null);
					DbgW("Exiting OnReceive(2)");
					return;
				}

				// We have the header
				httpContext.HeaderReceived = true;
				httpContext.Header = Encoding.ASCII.GetString(httpContext.Buffer, 0, eohIdx + 1);
				httpContext.ContentLength = GetContentLength(httpContext.Header);
				DbgW("Received Header: " + httpContext.Header);
				GrowBufferToFinalSize(ref httpContext);

				// Are they expecting a 100-Continue?
				if (GetExpectContinue(httpContext.Header) || IsContinueRequired(httpContext))
				{
					// Ask nicely for the body
					httpContext.DbgDumpContents();
					RespondAndReceiveMore(socket, httpContext, Continue);
					DbgW("Exiting OnReceive(3)");
					return;
				}
			}
			if (httpContext.HeaderReceived)
			{
				// At least part of the body (if any) is here
				string header = httpContext.Header;

				// Did we receive the entire body?
				if (httpContext.Header.Length + httpContext.ContentLength != httpContext.Offset)
				{
					// Go back to the well for more water
					ContinueReceiving(socket, 0, httpContext);
                    DbgW("Exiting OnReceive(4)");
					return;
				}

				int eohIdx = GetEndOfHeaderIndex(httpContext.Buffer);
				string bodyData = Encoding.ASCII.GetString(httpContext.Buffer, eohIdx + 1, httpContext.ContentLength);
				DbgW("Received Body");

				// Sleep if delay is set.
				if (delay > 0)
				{
					Thread.Sleep(delay);
				}

				// Mock the server ruthlessly?
				if (PercentError > 0 && randGen.Next(0,100) < PercentError)
				{
					RespondAndRecycle(socket, httpContext, badreq);
				}
				else
				{
					byte []	respBody;	// http body
					bool retval = ProcessData(httpContext.Buffer, eohIdx + 1, httpContext.ContentLength, out respBody);

					//Send final code
					if (retval)
					{
						if (respBody == null)	// response for the http request only contains header, no body
						{
							RespondAndRecycle(socket, httpContext, ReqOk);
						}
						else
						{
							int			respBodyLen = respBody.Length;
							string		respHeaderStr = "HTTP/1.1 200 OK\r\nServer: NotMicrosoft-IIS/5.0\r\nX-Powered-By: Seanwo.NET\r\nX-SeanwoNet-Version:" +
								" 1.1.0000\r\nCache-Control: private\r\nContent-Length: "+ respBodyLen +"\r\n\r\n";
							int			respHeaderLen = respHeaderStr.Length;

							byte[]		respHeader = Encoding.ASCII.GetBytes(respHeaderStr);
							byte[]		completeResp = new byte[respHeaderLen + respBodyLen];

							Array.Copy(respHeader, completeResp, respHeaderLen);
							Array.Copy(respBody, 0, completeResp, respHeaderLen, respBodyLen);

							RespondAndRecycle(socket, httpContext, completeResp);
						}
					}
					else
					{
						RespondAndRecycle(socket, httpContext, badreq);
					}
				}
			}
			DbgW("Exiting OnReceive(5)");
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
		/// The main listener thread
		/// </summary>
		protected override void ThreadBody()
		{
			DbgW("Entered ThreadBody()");

			try
			{
				sock = new IOCPSocket();
				IPEndPoint localEP = new IPEndPoint(IPAddress.Any, port);
				try
				{
					sock.Bind(localEP);
					sock.Listen(254);
				}
				catch(SocketException e)
				{
					throw new Exception("Listener failed to Bind or Listen to port 0x" + port.ToString("X"), e);
				}

				bool ShuttingDown = false;
				while (!ShuttingDown)
				{
					try
					{
						// Begin accepting incoming connections
						sock.Accept(new IOCPSocket.AcceptHandler(OnAccept), null);

						bool cont;
						do
						{
							// Wait for AcceptCallback to potentially get called and then finish with our main socket
							// Also wake up and check to see if it's shutdown time every 250 ms
							cont = ConnectionAccepted.WaitOne(250, false);
							ShuttingDown = ShutDownEvent.WaitOne(0, false);
						} while (!cont && !ShuttingDown);
					}
					catch(System.Threading.ThreadAbortException)
					{
						// Thread told to shutdown; goto finally block
						break;
					}
					catch (SocketException e)
					{
						Console.WriteLine("socket exception 0x" + e.NativeErrorCode.ToString("X"));
						break;
					}
					catch (Exception e )
					{
						Console.WriteLine("unexpected exception:");
						Console.WriteLine(e.ToString()); 
						break;
					}
				} // << end while true >>
			}
			finally
			{
				sock.CleanDisconnect();
				Console.WriteLine("Terminated listener.");
			}
			DbgW("Exiting ThreadBody()");
		}

		public override void Stop()
		{
			IsRunning = false;
			ShutDownEvent.Set();
			//base.Stop();
			base.Join();
		}

		public override void Go()
		{
			IsRunning = true;
			ShutDownEvent.Reset();

			base.Go();
		}
	}
}
