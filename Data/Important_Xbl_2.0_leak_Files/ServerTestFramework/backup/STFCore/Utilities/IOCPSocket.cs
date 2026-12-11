using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// Summary description for IOCP.
	/// </summary>
	public sealed class IOCPSocket
	{
		public Socket Socket = null;
        private static BooleanSwitch ShowDebugSpew = new BooleanSwitch("IOCPSocket_ShowDebugSpew", "Show IOCPSocket debug spew");

		public IOCPSocket()
		{
			Socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			DbgW("IOCPSocket instance created");
		}

		public IOCPSocket(Socket socket)
		{
			Socket = socket;
			DbgW("IOCPSocket instance created");
		}

		private void DbgW(string output)
		{
            if (ShowDebugSpew.Enabled)
            {
                System.Diagnostics.Debug.WriteLine("IOCPS[Inst:" + this.GetHashCode().ToString().PadLeft(4, '0') + 
                    "; TID: " + Thread.CurrentThread.ManagedThreadId.ToString().PadLeft(4, '0') +
                    "; Sock: " + Socket.GetHashCode().ToString().PadLeft(4, '0') +
                    "]: " + output);
            }
		}

		//
		// BIND & LISTEN
		//
		public void Bind(EndPoint localEP)
		{
			Socket.Bind(localEP);
		}

		public void Listen(int backlog)
		{
			Socket.Listen(backlog);
		}

		//
		// CONNECT
		//
		public delegate void ConnectHandler(object extraContext);
		private ConnectHandler OnConnect = null;

		public void Connect(EndPoint remoteEp, ConnectHandler onConnect, object extraContext)
		{
			OnConnect = onConnect;
			Socket.BeginConnect(remoteEp, new AsyncCallback(ConnectCallback), extraContext);
		}

		private void ConnectCallback(IAsyncResult ar)
		{
			DbgW("Entered ConnectCallback()");
			try
			{
				object extraContext = ar.AsyncState;
				try
				{
					DbgW("Calling EndConnect on socket " + Socket.GetHashCode());
					Socket.EndConnect(ar);
				}
				catch(ObjectDisposedException)
				{
					// We're shutting down
				}
				DbgW("Calling OnConnect");
				OnConnect(extraContext);
			}
			finally
			{
				DbgW("Exiting ConnectCallback()");
			}
		}


		//
		// ACCEPT
		//
		public delegate void AcceptHandler(IOCPSocket acceptedSocket, object extraContext);
		private AcceptHandler OnAccept = null;

		public void Accept(AcceptHandler onAccept, object extraContext)
		{
			DbgW("Entered Accept; storing OnAccept delagate reference " + onAccept.GetHashCode());
			OnAccept = onAccept;
			DbgW("Calling BeginAccept on socket " + Socket.GetHashCode());
			Socket.BeginAccept(new AsyncCallback(AcceptCallback), extraContext);
			DbgW("Exiting Accept");
		}

		private void AcceptCallback(IAsyncResult ar)
		{
			DbgW("Entered AcceptCallback()");
			try
			{
				object extraContext = ar.AsyncState;
				IOCPSocket newSocket = null;
				try
				{
					DbgW("Calling EndAccept on socket " + Socket.GetHashCode());
					newSocket = new IOCPSocket(Socket.EndAccept(ar));
					DbgW("Got new IOCPSocket instance " + newSocket.GetHashCode() + " using socket " + newSocket.Socket.GetHashCode());
				}
				catch(ObjectDisposedException)
				{
					// We're shutting down
				}
				if (newSocket != null)
				{
					DbgW("Calling OnAccept with socket " + newSocket.Socket.GetHashCode());
					OnAccept(newSocket, extraContext);
				}
			}
			finally
			{
				DbgW("Exiting AcceptCallback()");
			}
		}


		//
		// SEND
		//
		public delegate void SendHandler(IOCPSocket iocpSocket, int sentSize, object extraContext);
		private SendHandler OnSend = null;

		public void Send(byte[] SendBuffer, SendHandler onSend, object extraContext)
		{
			DbgW("Entered Send; storing OnSend delagate reference " + onSend.GetHashCode());
			OnSend = onSend;
			DbgW("Calling BeginSend on socket " + Socket.GetHashCode());
            Socket.BeginSend(SendBuffer, 0, SendBuffer.Length, 0, new AsyncCallback(SendCallback), extraContext);
			DbgW("Exiting Send");
		}

		private void SendCallback(IAsyncResult ar)
		{
			DbgW("Entered SendCallback()");
			try
			{
				object extraContext = ar.AsyncState;
				DbgW("Calling EndSend on socket " + Socket.GetHashCode());
				int sentSize = Socket.EndSend(ar);
				OnSend(this, sentSize, extraContext);
			}
			finally
			{
				DbgW("Exiting SendCallback()");
			}
		}


		//
		// RECEIVE
		//
		public delegate void ReceiveHandler(IOCPSocket socket, ReceiveContext recvContext, object extraContext);
		private ReceiveHandler OnReceive = null;

		public class ReceiveContext
		{
			private int InitialSize = 4096;
			public byte[] Buffer = null;
			public int Offset = 0;
			public int LastRead = 0;

			public ReceiveContext()
			{
				Buffer = new byte[InitialSize];
			}

			public ReceiveContext(int initialBufSize)
			{
				InitialSize = initialBufSize;
				Buffer = new byte[InitialSize];
			}

			public void GrowBuffer(uint sizeIncrease)
			{
				byte[] tempBuffer = new byte[Buffer.Length + sizeIncrease];
				Buffer.CopyTo(tempBuffer, 0);
				Buffer = tempBuffer;
			}
		}
		private ReceiveContext recvContext = null;

		public void Receive(ReceiveContext recvBuffer, ReceiveHandler onReceive, object extraContext)
		{
			DbgW("Entered Receive; storing OnReceive delagate reference " + onReceive.GetHashCode());
			OnReceive = onReceive;
			recvContext = recvBuffer;
			DbgW("Calling BeginReceive on socket " + Socket.GetHashCode());
            try
            {
                Socket.BeginReceive(recvContext.Buffer, recvContext.Offset, recvContext.Buffer.Length - recvContext.Offset, 0, new AsyncCallback(ReceiveCallback), extraContext);
            }
            catch (System.Net.Sockets.SocketException sockEx)
            {
                CoreGlobal.RO.Error("IOCPSocket::Receive: BeginReceive threw exception: (" + sockEx.ErrorCode + ") " + sockEx.Message);
                CoreGlobal.RO.Warn("IOCPSocket::Receive: Closing socket.");
                CleanDisconnect();
            }
			DbgW("Exiting Receive");
		}

		private void ReceiveCallback(IAsyncResult ar)
		{
			DbgW("Entered ReceiveCallback()");

			try
			{
				object extraContext = ar.AsyncState;
				int read = 0;
				try
				{
					DbgW("Calling EndReceive on socket " + Socket.GetHashCode());
					read = Socket.EndReceive(ar);
					recvContext.LastRead = read;
					recvContext.Offset += recvContext.LastRead;
				}
				catch(SocketException e)
				{
					if (e.ErrorCode == 10054)	// An existing connection was forcibly closed by the remote host
					{
						// Server closed this socket, cleanup and bail
						CleanDisconnect();
						return;
					}
					else
					{
						Console.WriteLine("ReceiveCallback: EndReceive() threw exception (" + e.ErrorCode.ToString() + "):\n" + e.ToString());
						throw;
					}
				}
				DbgW("Calling OnReceive delagate reference " + OnReceive.GetHashCode() + " with socket " + Socket.GetHashCode());
				OnReceive(this, recvContext, extraContext);
			}
			finally
			{
				DbgW("Exiting ReceiveCallback()");
			}
		}

		//
		// SHUTDOWN & CLOSE
		//
		public void Shutdown(SocketShutdown how)
		{
			if (Socket != null)
			{
				if (Socket.Connected == true)
				{
					Socket.Shutdown(how);
				}
			}		
		}

        public void Close()
		{
			if (Socket != null)
			{
				Socket.Close();
				if (Socket.Connected) 
				{
					// Not thread-safe, best-effort basis only
					CoreGlobal.RO.Error("IOCPSocket::Close: Winsock error: " + 
                        Convert.ToString(System.Runtime.InteropServices.Marshal.GetLastWin32Error()));
				}
			}
		}

		public void CleanDisconnect()
		{
			Shutdown(SocketShutdown.Both);
			Close();
		}
	}
}
