using System;
using System.Net;
using System.Net.Sockets;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// Helper methods for LocalInterface.
	/// </summary>
	public class LocalInterface
	{
		/// <summary>
		/// This is where we attempt to divine which of our IPs (many clients are multihomed) the server will attempt to communicate with us on.
		/// </summary>
		/// <param name="localIp"></param>
		/// <returns></returns>
		public static bool GetBestMatch(IPEndPoint ep, out IPAddress localIp)
		{
			localIp=null;
			IPHostEntry iphe= Dns.GetHostEntry(Dns.GetHostName());
            ServerTestFramework.CoreGlobal.RO.Info("Found " + iphe.AddressList.Length + " IP host entries for hostname \"" + iphe.HostName + "\"");

			//Try to match on class c
			for (int i=0;i<iphe.AddressList.GetLength(0);i++)
			{
				localIp = iphe.AddressList[i];
				if ((ep.Address.GetAddressBytes()[0]==localIp.GetAddressBytes()[0])&&
					(ep.Address.GetAddressBytes()[1]==localIp.GetAddressBytes()[1])&&
					(ep.Address.GetAddressBytes()[2]==localIp.GetAddressBytes()[2]))
				{
					return true;
				}	
			}

			//Try to match on class B
			for (int i=0;i<iphe.AddressList.GetLength(0);i++)
			{
				localIp = iphe.AddressList[i];
				if ((ep.Address.GetAddressBytes()[0]==localIp.GetAddressBytes()[0])&&
					(ep.Address.GetAddressBytes()[1]==localIp.GetAddressBytes()[1]))
				{
					return true;
				}	
			}

			//Try to match on class A
			for (int i=0;i<iphe.AddressList.GetLength(0);i++)
			{
				localIp = iphe.AddressList[i];
				if ((ep.Address.GetAddressBytes()[0]==localIp.GetAddressBytes()[0]))
				{
					return true;
				}	
			}

			//Not even a class A match; Fail
			localIp=null;
			return false;
		}

        public static IPAddress EndPointToIPAddress(EndPoint endpoint)
        {
            string ip = endpoint.ToString().Split(':')[0];
            string[] strQuads = ip.Split('.');
            byte[] quads = new byte[4];
            int i = 0;

            foreach (string quad in strQuads)
            {
                quads[i++] = byte.Parse(quad);
            }

            return new IPAddress(quads);
        }

        /// <summary>
        /// This is where we attempt to divine which of our IPs (many clients are multihomed) the server will attempt to communicate with us on.
        /// </summary>
        /// <param name="localIp"></param>
        /// <returns></returns>
        public static bool GetBestMatchByConnecting(IPEndPoint ep, out IPAddress localIp)
        {
            localIp = null;

            try
            {
                Socket socket = new Socket(AddressFamily.InterNetwork,
                    SocketType.Stream, ProtocolType.Tcp);
                socket.Connect(ep);
                if (socket.Connected)
                {
                    localIp = EndPointToIPAddress(socket.LocalEndPoint);
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }
    }
}
