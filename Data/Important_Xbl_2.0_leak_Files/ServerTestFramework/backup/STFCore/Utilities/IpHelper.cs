using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace ServerTestFramework.Utilities
{
    public static class IpHelper
    {
        [DllImport("iphlpapi.dll")]
        private static extern UInt32 GetBestInterface (UInt32 dwDestAddr, out UInt32 pdwBestIfIndex);

        /// <summary>
        /// Determines the interface out which packets will be routed, given a destination address.
        /// </summary>
        /// <param name="destAddr">The destination address to route.</param>
        /// <returns>The IPAddress of the interface chosen as the routing target.</returns>
        public static IPAddress GetBestInterface (IPAddress destAddr)
        {
            // make a uint from bytes
            UInt32 saddr = BitConverter.ToUInt32(destAddr.GetAddressBytes(), 0);
            UInt32 index;

            UInt32 result = GetBestInterface(saddr, out index);

            if (result != 0)
            {
                throw new IpHelperException("GetBestInterface returned unexpected result: " + result);
            }

            // we are going to shortcut iphlpapi.dll here and grab this .net stuff (hopefully its the same)
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

            for (int i = 0; i < interfaces.Length; ++i)
            {
                NetworkInterface ni = interfaces[i];
                IPInterfaceProperties ipip = ni.GetIPProperties();
                IPv4InterfaceProperties ipv4ip = ipip.GetIPv4Properties();

                if (ipv4ip != null && ipv4ip.Index == index)
                {
                    foreach (UnicastIPAddressInformation uipai in ipip.UnicastAddresses)
                    {
                        if (uipai.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            return uipai.Address;
                        }
                    }
                }
            }

            return null;
        }
    }

    /// <summary>
    /// An exception that is thrown by the IpHelper class.
    /// </summary>
    public class IpHelperException : Exception
    {
        public IpHelperException (string message) : base(message) { }
    }
}
