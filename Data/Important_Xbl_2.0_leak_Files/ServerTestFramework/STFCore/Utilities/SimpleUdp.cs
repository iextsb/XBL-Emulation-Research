using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;

namespace ServerTestFramework.Utilities
{
	public class SimpleUdp
	{
		[ThreadStatic]
		private static Socket udpSocket;
		[ThreadStatic]
		private static byte[] recvBuffer;

		public static byte[] SendRecv(byte[] pb, string IP, ushort port, int timeOut) {return SendRecv(pb, new IPEndPoint(IPAddress.Parse(IP), port), timeOut);}
		public static byte[] SendRecv(byte[] pb, IPEndPoint host, int timeOut)
		{
			Debug.Assert((udpSocket == null) == (recvBuffer == null));
			if (udpSocket == null)
			{
				udpSocket = new Socket(host.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
				recvBuffer = new byte[1500];
			}

			int sentBytes = udpSocket.SendTo(pb, host);
			if (sentBytes != pb.Length)
				throw new Exception("UDP send failed.");

			byte[] recv = null;
			if (udpSocket.Poll(timeOut * 1000, SelectMode.SelectRead))
			{
				int cb = udpSocket.Receive(recvBuffer);
				recv = new byte[cb];
				Array.Copy(recvBuffer, recv, cb);
			}
			else
			{
				// If we time out we want to get a brand new socket so that if the response comes in late it will come into the old port and not bother us.
				udpSocket.Close();
				udpSocket = new Socket(host.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
			}

			return recv;
		}
	}

	public class TimeoutException : Exception
	{
		public TimeoutException() : base() {}
		public TimeoutException(string message) : base(message) {}
		public TimeoutException(string message, Exception inner) : base(message, inner) {}
	}
}
