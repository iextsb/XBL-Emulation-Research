using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace ServerTestFramework.LiveService
{
	public class XmgmtC
	{
		public static string SendReceiveSingle(string send, IPAddress ip)
		{
			TcpClient tcpClient = new TcpClient();
			tcpClient.ReceiveTimeout = 4000;
			tcpClient.SendTimeout = 2000;
			tcpClient.Connect(new IPEndPoint(ip, 4100));

			using (NetworkStream stream = tcpClient.GetStream())
			{
				byte[] data;
				data = Encoding.ASCII.GetBytes(send + "\n");
				stream.Write(data, 0, data.Length);

				try
				{
					data = new byte[tcpClient.ReceiveBufferSize];
					stream.Read(data, 0, data.Length);
				}
				catch (System.IO.IOException e)
				{
					throw new ApplicationException("Xmgmt error: can not retrieve response from server.", e);
				}

				string response = GetResponse(data);

				stream.Read(data, 0, data.Length);

				uint result = GetResult(data);
				if (result != 0)
					throw new ApplicationException("Xmgmt error: " + result.ToString() + ".");

				data = Encoding.ASCII.GetBytes("q\n");
				stream.Write(data, 0, data.Length);
				
				return response;
			}
		}

		static string GetResponse(byte[] data)
		{
			//Size=38
			//Reload successful for XKDC provider.
			string s = Encoding.ASCII.GetString(data);

			Match match = new Regex(@"^Size=(\d+)\r\n([^\0]+)").Match(s);
			if (!match.Success)
				throw new Exception("Xmgmt error: Not a validly formatted response.");

			return match.Groups[2].Value;
		}

		static uint GetResult(byte[] data)
		{
			//Result=0
			string s = Encoding.ASCII.GetString(data);

			Match match = new Regex(@"Result=(\d+)\r\n").Match(s);
			if (!match.Success)
				throw new Exception("Xmgmt error: Not a validly formatted response.");

			return Convert.ToUInt32(match.Groups[1].Value);
		}
	}
}
