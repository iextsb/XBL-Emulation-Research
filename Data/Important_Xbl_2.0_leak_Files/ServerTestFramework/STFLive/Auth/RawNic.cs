using System;
using System.Runtime.InteropServices;
using System.IO;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Provides frame-level access to the NIC. Careful, it's tricky to use.
    /// </summary>
    public class RawNic : IDisposable
    {
        #region DllImports from rawnic.dll

        [DllImport("rawnic.dll", EntryPoint="RawnicDetectDriver", PreserveSig=true)]
        private static extern uint RawDetectDriver();

        [DllImport("rawnic.dll", EntryPoint = "RawnicInstallDriver", PreserveSig = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern uint RawInstallDriver(
            [MarshalAs(UnmanagedType.LPWStr)]
            string pwszProduct,
            out bool pfRebootRequired,
            IntPtr perror);

        [DllImport("rawnic.dll", EntryPoint = "RawnicUninstallDriver", PreserveSig = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern uint RawUninstallDriver(
            [MarshalAs(UnmanagedType.LPWStr)]
            string pwszProduct,
            out bool pfRebootRequired,
            IntPtr perror);
        
        [DllImport("rawnic.dll", EntryPoint="RawAdapterOpen", PreserveSig=true)]
        private static extern uint RawOpen(
            byte[] pbEaNic,        // 6 bytes
            byte[] pbEaVirtual,    // 6 bytes
            uint dwOptions,
            uint dwRecvMaxLatency,      // in microseconds
            uint dwRecvDesiredLatency,  // in microseconds
            out IntPtr pRawnicToken);

        // TODO: RawClose() is not implemented in rawnic, but the old one just called 
        // CloseHandle().  Maybe go directly to Win32 call? It's the same signature after 
        // all.
        [DllImport("kernel32.dll", EntryPoint="CloseHandle", PreserveSig=true, SetLastError=true)]
        private static extern uint RawClose(
            IntPtr pRawnicToken);
            
        [DllImport("rawnic.dll", EntryPoint="RawAdapterQueryStatus", PreserveSig=true)]
        private static extern uint RawQueryStatus(
            IntPtr pRawnicToken);
            
        [DllImport("rawnic.dll", EntryPoint="RawAdapterRecv", PreserveSig=true)]
        private static extern uint RawRecv(
            IntPtr pRawnicToken,
            uint cb,
            byte[] pb,
            IntPtr lpOverlapped,
            out uint cbReceived);

        [DllImport("rawnic.dll", EntryPoint="RawAdapterSend", PreserveSig=true)]
        private static extern uint RawSend(
            IntPtr pRawnicToken,
            uint cb,
            byte[] pb,
            IntPtr lpOverlapped);

        [DllImport("rawnic.dll", EntryPoint="RawAdapterReadCounters", PreserveSig=true)]
        private static extern uint RawReadCounters(
            IntPtr pRawnicToken,
            uint cbCounters,
            uint[] pCounters,  // 5 uints: cReceiveCalls, cSendCalls, cPacketReceived, cPacketDropped, cPacketSent
            IntPtr lpOverlapped);

        #endregion

        public const int RN_OPTION_OVERLAPPED        = 0x00000001;
        public const int RN_OPTION_BROADCAST_ARP     = 0x00000002;
        public const int RN_OPTION_BROADCAST_DHCP    = 0x00000004;
        public const int RN_OPTION_BROADCAST_XBOX    = 0x00000008;
        public const int RN_OPTION_BROADCAST_ANY     = 0x00000010;
        public const int RN_OPTION_PROMISCUOUS       = 0x00000020;

        public class RawNicException : Exception
        {
            public RawNicException(string message) : base("[RawNic] " + message) { }
            public RawNicException(string format, params object[] args) : base(String.Format("[RawNic] " + format, args)) { }
        }

        private IntPtr Token = IntPtr.Zero;
        private string ProductName = "";
        private IpMacPair realIpMac;
        private IpMacPair virtualIpMac;

        /// <summary>
        /// Access to the virtual MAC used to open RawNic.
        /// (12/3/08 this is actually the real MAC of the NIC)
        /// </summary>
        public IpMacPair VirtualIpMacPair { get { return virtualIpMac; } }

        private byte[] buffer = new byte[2000];

        public RawNic()
        {
        }

        ~RawNic()
        {
            Close();
        }

        public void Install() { Install("RawnicWrapper"); }
        public void Install(string productName)
        {
            ProductName = productName;
            bool fRebootRequired;
            uint err = RawInstallDriver(ProductName, out fRebootRequired, IntPtr.Zero);
            // Install returns a bool, true means a good install
            if (err != 1)
            {
                throw new RawNicException("Install driver returned {0} (bool value)", err);
            }
            if (fRebootRequired)
            {
                throw new RawNicException("RawnicInstallDriver says you need to reboot to complete the installation. Sorry.");
            }
        }

        public void Uninstall()
        {
            bool fRebootRequired;
            uint err = RawUninstallDriver(ProductName, out fRebootRequired, IntPtr.Zero);
            if (err != 0)
            {
                throw new RawNicException("Uninstall driver returned {0}", err);
            }
            if (fRebootRequired)
            {
                throw new RawNicException("RawnicUninstallDriver says you need to reboot to complete the uninstallation. Sorry.");
            }
        }

        public void Open()
        {
            realIpMac = AuthUtils.GetMacAddress();
            virtualIpMac = new IpMacPair(
                new IpAddr(realIpMac.ip.S_addr),
                GenerateVirtualMac(realIpMac.mac));
            Open(realIpMac.mac, virtualIpMac.mac, 0);
        }

        /// <summary>
        /// Opend RAWNIC on the MAC that is the closest to the remote IP address.
        /// </summary>
        /// <param name="remoteIP">The remote IP address that we want to connect to.</param>
        public void Open (IpAddr remoteIP)
        {
            Open(remoteIP, true);
        }
        
        /// <summary>
        /// Opend RAWNIC on the MAC that is the closest to the remote IP address.
        /// </summary>
        /// <param name="remoteIP">The remote IP address that we want to connect to.</param>
        /// <param name="installIfNecessary">If true, the driver will be installed if it is not detected.</param>
        public void Open (IpAddr remoteIP, bool installIfNecessary)
        {
            realIpMac = AuthUtils.GetMacAddress(remoteIP);
            virtualIpMac = new IpMacPair(
                new IpAddr(realIpMac.ip.S_addr),
                GenerateVirtualMac(realIpMac.mac));
            Open(realIpMac.mac, virtualIpMac.mac, 0, installIfNecessary);
        }

        public void Open (EnetAddr eaReal, EnetAddr eaVirtual, uint options)
        {
            Open(eaReal, eaVirtual, options, true);
        }

        public void Open (EnetAddr eaReal, EnetAddr eaVirtual, uint options, bool installIfNecessary)
        {
            uint err;
            if (Token != IntPtr.Zero)
            {
                Close();
            }

            err = RawDetectDriver();
            if (err != 0)
            {
                if (installIfNecessary)
                {
                    Install();
                }
                else
                {
                    throw new RawNicException("RawNic was not detected [error 0x{0:X8}]", err);
                }
            }

            err = RawOpen(eaReal._ab, eaVirtual._ab, options, 15000, 20, out Token);
            if (err != 0)
            {
                throw new RawNicException("Open returned {0}", err);
            }
        }

        public void Close()
        {
            uint err;
            if (Token == IntPtr.Zero)
            {
                return;
            }
            err = RawClose(Token);
            Token = IntPtr.Zero;

            // RawClose is currently mapped to CloseHandle, which returns a BOOL (0 is failure)
            // The real error will be from GetLastError, which the default constructor for
            // Win32Exception looks up for us
            if (err == 0)
            {
                throw new System.ComponentModel.Win32Exception();
            }
        }
    
        public void Send(byte[] data)
        {
            uint err;
            // New rawnic takes a 2-byte prefix before the packet that indicates the 
            // length of the packet.
            Array.Copy(data, 0, buffer, 2, data.Length);
            buffer[0] = (byte)((data.Length) & 0xFF);
            buffer[1] = (byte)((data.Length >> 8) & 0xFF);
            err = RawSend(Token, (uint)data.Length + 2, buffer, IntPtr.Zero);
            if (err != 0)
            {
                throw new RawNicException("Send returned {0}", err);
            }
        }

        public byte[] Recv()
        {
            uint err;
            uint cbReceived;
            err = RawRecv(Token, (uint)buffer.Length, buffer, IntPtr.Zero, out cbReceived);
            if (cbReceived <= 2)
            {
                return null;
            }
            int packetsize = buffer[0] + (buffer[1] << 8);
            if (packetsize > cbReceived - 2)
            {
                return null;
            }
            byte[] data = new byte[packetsize];
            Array.Copy(buffer, 2, data, 0, packetsize);
            return data;
        }

        public uint Recv(byte[] buf, out uint cbReceived)
        {
            uint err;
            err = RawRecv(Token, (uint)buffer.Length, buffer, IntPtr.Zero, out cbReceived);
            if (cbReceived <= 2)
            {
                cbReceived = 0;
                return 0;
            }
            int packetsize = buffer[0] + (buffer[1] << 8);
            if (packetsize > cbReceived - 2 || packetsize > buf.Length)
            {
                cbReceived = 0;
                return 0;
            }
            Array.Copy(buffer, 2, buf, 0, packetsize);
            return err;
        }

        protected EnetAddr GenerateVirtualMac(EnetAddr realMac)
        {
            // If we send packets with the same IP address but a different MAC address from
            // our real machine, Windows will throw up its hands and complain about a duplicate
            // IP address on the network.  Using the same IP and MAC seems to work OK, so this
            // function will do nothing right now.
            return new EnetAddr(realMac._ab);
        }

        public IpMacPair LookupMac(IpAddr remoteIp)
        {
            ArpPacket       arpRequest  = new ArpPacket();
            ArpPacket       arpReply    = new ArpPacket();
            IpMacPair       localIpMac  = AuthUtils.GetMacAddress(remoteIp);
            byte[]          recvpacket  = new byte[2000];
            uint            cbReceived  = 0;
            uint            err;
            TimeSpan        timeout     = new TimeSpan(0, 0, 2);  // 2 seconds per try
            int             numRetries  = 4;

            for (int retry = 0; retry < numRetries; retry++)
            {
                // Send it
                arpRequest.Set(localIpMac.mac, localIpMac.ip, remoteIp);
                Send((byte[])arpRequest);

                DateTime startTime = DateTime.Now;
                while (DateTime.Now.Subtract(startTime) < timeout)
                {
                    cbReceived = 0;
                    err = RawRecv(Token, (uint)buffer.Length, buffer, IntPtr.Zero, out cbReceived);
                
                    // Walk through all of the packets embedded in this buffer
                    int cb = 0;
                    int packetsize = 0;
                    for (cb = 0; cb < cbReceived; cb += packetsize)
                    {
                        packetsize = buffer[cb] + (buffer[cb+1] << 8);
                        cb += 2;
                    
                        // Got something approximately the right size?
                        if (packetsize < 42)
                            continue;
                
                        // Arp type?
                        if (buffer[cb + 12] != 0x08 || buffer[cb + 13] != 0x06)
                            continue;

                        // Looks promising. Let's wiredata it.
                        MemoryStream ms = new MemoryStream(buffer, cb, packetsize);
                        arpReply.ReadBytes(ms.ToArray());

                        // Arp reply?
                        if (arpReply.Op != NetConstants.ARP_OP_REPLY)
                            continue;

                        // Sent to us?
                        if (!arpReply.Enet.eaDst.Equals(localIpMac.mac))
                            continue;

                        // This is it!
                        IpMacPair remote = new IpMacPair(arpReply.ipaSender, arpReply.eaSender);
                        return remote;
                    }
                }
            }
            throw new RawNicException("Timed out [{0} seconds, {1} retries] waiting for ARP response", timeout.TotalSeconds, numRetries);
        }
        #region IDisposable Members

        public void Dispose()
        {
            Close();
        }

        #endregion
    }

    public class RawNicSimpleUdp : RawNic
    {
        protected IpMacPair localIpMac = null;
        protected IpMacPair remoteIpMac = null;
        protected static ushort udpId = 0;

        public IpMacPair LocalIpMac { get { return localIpMac; } }

        public void ConnectTo(IpAddr remoteIp, ushort remotePort)
        {
            ConnectTo(remoteIp, remotePort, 2112);
        }
        
        public void ConnectTo(IpAddr remoteIp, ushort remotePort, ushort localPort)
        {
            this.localIpMac = AuthUtils.GetMacAddress(remoteIp);
            this.remoteIpMac = LookupMac(remoteIp);
            this.localIpMac.port = localPort;
            this.remoteIpMac.port = remotePort;
        }

        public UdpPacket ConstructPacket(byte[] payload)
        {
            if (remoteIpMac == null)
                throw new RawNicException("Unable to construct a packet, please call ConnectTo first");
            UdpPacket udp = new UdpPacket();
            udp.Set(localIpMac, remoteIpMac, payload, udpId++);
            return udp;
        }

        public IcmpPacket ConstructIcmpPacket ()
        {
            if (remoteIpMac == null)
                throw new RawNicException("Unable to construct a packet, please call ConnectTo first");
            IcmpPacket icmp = new IcmpPacket();
            icmp.Set(localIpMac, remoteIpMac);
            return icmp;
        }

        public void SendUdp(byte[] payload)
        {
            UdpPacket udp = ConstructPacket(payload);

            MemoryStream stream = new MemoryStream();
            udp.WriteStream(stream);
            stream.Write(payload, 0, payload.Length);
            Send(stream.ToArray());
            
            /*
            byte[] udpBytes = (byte[])udp;
            byte[] totalBytes = new byte[udpBytes.Length + payload.Length];
            udpBytes.CopyTo(totalBytes, 0);
            payload.CopyTo(totalBytes, udpBytes.Length);
            Send(totalBytes);
            */
        }

    }

}
