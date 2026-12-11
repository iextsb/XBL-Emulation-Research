using System;
using System.Net;
using System.Runtime.InteropServices;
using ServerTestFramework;

namespace ServerTestFramework.LiveService.Auth
{
    public class NetConstants
    {
        public const int    ENET_MAX_FRAME      = 1514;
        public const int    ENET_HDR_SIZE       = 14;
        public const int    IP_HDR_SIZE         = 20;
        public const int    UDP_HDR_SIZE        = 8;
        public const byte   UDP_PROTOCOL        = 0x11;
        public const ushort ENET_TYPE_IP        = 0x0008;
        public const ushort ENET_TYPE_ARP       = 0x0608;
        public const ushort ARP_OP_REQUEST      = 0x0100;
        public const ushort ARP_OP_REPLY        = 0x0200;
        public const ushort ARP_HWTYPE_ENET     = 0x0100;
        public const int    ARP_PACKET_SIZE     = 42;
        public const int    ICMP_HDR_SIZE       = 8;
        public const byte   ICMP_PROTOCOL       = 0x1;

        public static ushort HTONS(ushort us)
        {
            return (ushort)(((us >> 8) & 0x00FF) | ((us << 8) & 0xFF00));
        }
        
        public static ulong HTONUL(ulong ul)
        {
            return (ulong)(
                ((ul >> 56) & 0xFF) |
                ((ul >> 40) & 0xFF00) |
                ((ul >> 24) & 0xFF0000) |
                ((ul >> 8)  & 0xFF000000) |
                ((ul << 8)  & 0xFF00000000) |
                ((ul << 24) & 0xFF0000000000) |
                ((ul << 40) & 0xFF000000000000) |
                ((ul << 56) & 0xFF00000000000000));
        }

        public static uint HTONUI (uint ui)
        {
            return (uint) (((ui & 0x000000ff) << 24) | ((ui & 0x0000ff00) << 8) |
                ((ui & 0x00ff0000) >> 8) | ((ui & 0xff000000) >> 24));
        }
    }

    public class IpMacPair
    {
        public IpAddr ip;
        public EnetAddr mac;
        public ushort port;

        public IpMacPair(string ipAddr, string enetAddr)
        {
            ip = new IpAddr(ipAddr);
            mac = new EnetAddr(enetAddr);
            port = 0;
        }

        public IpMacPair(string ipAddr, string enetAddr, ushort port)
        {
            ip = new IpAddr(ipAddr);
            mac = new EnetAddr(enetAddr);
            this.port = port;
        }

        public IpMacPair(IpAddr ipAddr, EnetAddr enetAddr)
        {
            ip = ipAddr;
            mac = enetAddr;
            port = 0;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class EnetAddr : WireData
    {
        [WireInfo(ArraySize=6)]
        public byte[]                   _ab = new byte[6];

        public static EnetAddr Broadcast()
        {
            return new EnetAddr(new byte[6] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF });
        }

        public static EnetAddr Zero()
        {
            return new EnetAddr(new byte[6] { 0, 0, 0, 0, 0, 0 });
        }

        public EnetAddr() : this(new byte[6]) 
        {}

        public EnetAddr (EnetAddr enetaddr)
        {
            _ab = (byte[]) enetaddr._ab.Clone();
        }

        public EnetAddr(byte[] addr)
        {
            if (addr.Length != 6)
            {
                throw new Exception("Length of MAC address must be 6");
            }
            _ab = addr;
        }

        public EnetAddr(string addr)
        {
            string delim = ":-";
            string[] fields = addr.Split(delim.ToCharArray());
            if (fields.Length != 6)
            {
                throw new Exception("Length of MAC address must be 6, separators can be : or -");
            }
            for (int i = 0; i < fields.Length; i++)
            {
                _ab[i] = byte.Parse(fields[i], System.Globalization.NumberStyles.HexNumber);
            }
        }

        public override bool Equals(Object obj)
        {
            if ((obj == null) || (GetType() != obj.GetType()))
            {
                return false;
            }
            EnetAddr b = (EnetAddr)obj;
            for (int i = 0; i < this._ab.Length; i++)
            {
                if (this._ab[i] != b._ab[i])
                    return false;
            }
            return true;
        }

        public override int GetHashCode()
        {
            return _ab[0] ^ _ab[1] ^ _ab[2] ^ _ab[3] ^ _ab[4] ^ _ab[5];
        }

        public override string ToString()
        {
            return String.Format("{0:X}-{1:X}-{2:X}-{3:X}-{4:X}-{5:X}", _ab[0], _ab[1], _ab[2], _ab[3], _ab[4], _ab[5]);
        }
    }


    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class EnetHdr : WireData
    {
        public EnetAddr             eaDst = new EnetAddr();
        public EnetAddr             eaSrc = new EnetAddr();
        public ushort               Type;

        public override string ToString()
        {
            return String.Format("Dst: {0}, Src: {1}, Type: {2}", eaDst.ToString(), eaSrc.ToString(), Type);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class IpAddr : WireData
    {
        /// <summary>
        /// IpAddr representing 0.0.0.0; Please do not modify!
        /// </summary>
        public static IpAddr Zero = new IpAddr();

        public uint                 S_addr          = 0;

        public IpAddr() : this(0)
        {}

        public IpAddr (IpAddr ipaddr)
        {
            S_addr = ipaddr.S_addr;
        }

        public IpAddr(uint a)
        {
            S_addr = a;
        }

        public IpAddr(byte a, byte b, byte c, byte d)
        {
            // TODO: is this right?  
            // NOTE: yes, pretty sure.
            S_addr = (uint)((d << 24) + (c << 16) + (b << 8) + a);
        }

        public IpAddr(byte[] addr) : this(addr[0], addr[1], addr[2], addr[3])
        {}

        public IpAddr(string addr)
        {
            string delim = ".:";
            string[] fields = addr.Split(delim.ToCharArray());
            if (fields.Length < 4)
            {
                throw new Exception("Length of IP address must at least 4, separators can be . or :");
            }
            for (int i = 0; i < fields.Length; i++)
            {
                byte a = byte.Parse(fields[i]);
                S_addr += (uint)(a << (8 * i));
            }
        }

        public IPEndPoint GetIPEndPoint()
        {
            return new IPEndPoint(S_addr, 0);
        }

        public bool EqualsIp(System.Net.IPAddress ipa)
        {
            IpAddr ip2 = new IpAddr(ipa.GetAddressBytes());
            return (this.S_addr == ip2.S_addr);
        }

        public override bool Equals (object obj)
        {
            IpAddr ipAddr = obj as IpAddr;

            if (ipAddr != null)
            {
                return Equals(ipAddr);
            }

            IPAddress ipAddress = obj as IPAddress;

            if (ipAddress != null)
            {
                return EqualsIp(ipAddress);
            }

            return false;
        }

        public bool Equals (IpAddr ipa)
        {
            return S_addr == ipa.S_addr;
        }

        public override int GetHashCode ()
        {
            return (int)S_addr;
        }

        public override string ToString()
        {
            return GetIPEndPoint().Address.ToString();
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class PseudoIpHdr : WireData
    {
        public IpAddr               ipaSrc;
        public IpAddr               ipaDst;
        public byte                 Zero;
        public byte                 Protocol;
        public ushort               Len;
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class IpHdr : WireData
    {
        public byte                 VerHdr;                 // Version & header length
        public byte                 Tos;                    // Type of service
        public ushort               Len;                    // Total length including IP header
        public ushort               Id;                     // Identification
        public ushort               FragOff;                // Flags and fragment offset
        public byte                 Ttl;                    // Time to live
        public byte                 Protocol;               // Protocol
        public ushort               Checksum;               // Header checksum
        public IpAddr               ipaSrc = new IpAddr();  // Source address
        public IpAddr               ipaDst = new IpAddr();  // Destination address

        public uint GetHdrLen()     
        { 
            return (uint)((VerHdr & 0xF) << 2); 
        }

        public void SetHdrLen(uint cb)  
        { 
            VerHdr = (byte)(0x40 | (cb >> 2)); 
        }

        public void DoChecksum()
        {
            Checksum = 0;
            Checksum = ComputeIPChecksum((byte[])this);
        }

        /// <summary>
        /// Computes the IP checksum for the given array.
        /// </summary>
        /// <param name="data">The data to checksum.</param>
        /// <returns>The checksum value for the given data.  !!!In network order!!!</returns>
        public static ushort ComputeIPChecksum (byte[] data)
        {
            uint tempChecksum = 0;

            for (int i = 0; i < data.Length; i += 2)
            {
                ushort s = BitConverter.ToUInt16(data, i);
                tempChecksum += (uint) NetConstants.HTONS(s);
            }

            while ((tempChecksum & 0xFFFF0000) != 0)
            {
                tempChecksum = (tempChecksum & 0xFFFF) + (tempChecksum >> 16);
            }

            return NetConstants.HTONS((ushort) (~(tempChecksum & 0xFFFF)));
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public class IcmpHdr : WireData
    {
        public byte Type;
        public byte Code;
        public ushort Checksum;
        public ushort ID;
        public ushort Sequence;

        // Constants
        public const byte ECHO_REPLY = 0;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public class IcmpPacket : WireData
    {
        public EnetHdr Enet = new EnetHdr();
        public IpHdr Ip = new IpHdr();
        public IcmpHdr Icmp = new IcmpHdr();

        public IcmpPacket () { }

        public void Set (IpMacPair local, IpMacPair remote)
        {
            // Set constants
            Enet.Type = NetConstants.ENET_TYPE_IP;
            Ip.VerHdr = 0x45;
            Ip.Tos = 0x00;
            Ip.Id = 0;
            Ip.FragOff = 0;
            Ip.Ttl = 0x40;
            Ip.Protocol = NetConstants.ICMP_PROTOCOL;
            Ip.Checksum = 0;

            // Set parameters
            Enet.eaSrc = new EnetAddr(local.mac);
            Enet.eaDst = new EnetAddr(remote.mac);
            Ip.Len = NetConstants.HTONS((ushort) (NetConstants.IP_HDR_SIZE + NetConstants.ICMP_HDR_SIZE));
            Ip.ipaSrc = new IpAddr(local.ip);
            Ip.ipaDst = new IpAddr(remote.ip);
            Ip.DoChecksum();

            DoIcmpChecksum();
        }

        public void DoIcmpChecksum ()
        {
            Icmp.Checksum = 0;
            Icmp.Checksum = IpHdr.ComputeIPChecksum((byte[]) Icmp);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class UdpHdr : WireData
    {
        public ushort               portSrc;
        public ushort               portDst;
        public ushort               Len;
        public ushort               Checksum;
    }

    
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class UdpPacket : WireData
    {
        public EnetHdr              Enet = new EnetHdr();
        public IpHdr                Ip = new IpHdr();
        public UdpHdr               Udp = new UdpHdr();
        [WireInfo(WriteOnlyVarLenString=true)]
        public byte[] Payload = null;

        public UdpPacket()
        {
        }

        public void Set(IpMacPair local, IpMacPair remote, byte[] payload, ushort id)
        {
            // Set constants
            Enet.Type = NetConstants.ENET_TYPE_IP;
            Ip.VerHdr = 0x45;
            Ip.Tos = 0x00;
            Ip.Id = 0;
            Ip.FragOff = 0;
            Ip.Ttl = 0x40;
            Ip.Protocol = NetConstants.UDP_PROTOCOL;
            Ip.Checksum = 0;

            // Set parameters
            Enet.eaSrc = new EnetAddr(local.mac);
            Enet.eaDst = new EnetAddr(remote.mac);
            Ip.Len = NetConstants.HTONS((ushort)(NetConstants.IP_HDR_SIZE + NetConstants.UDP_HDR_SIZE + payload.Length));
            Ip.ipaSrc = new IpAddr(local.ip);
            Ip.ipaDst = new IpAddr(remote.ip);
            Ip.DoChecksum();
            Udp.portSrc = NetConstants.HTONS(local.port);
            Udp.portDst = NetConstants.HTONS(remote.port);
            Udp.Len = NetConstants.HTONS((ushort)(NetConstants.UDP_HDR_SIZE + payload.Length));
            DoUdpChecksum(payload);

            Payload = payload;
        }

        public void DoUdpChecksum(byte[] payload)
        {
            // We need an array consisting of:
            //   PseudoHdr
            //   UdpHdr
            //   Payload
            //   [1 byte pad if Payload length is odd]

            PseudoIpHdr pseudo = new PseudoIpHdr();
            pseudo.ipaSrc = Ip.ipaSrc;
            pseudo.ipaDst = Ip.ipaDst;
            pseudo.Zero = 0;
            pseudo.Protocol = NetConstants.UDP_PROTOCOL;
            pseudo.Len = Udp.Len;

            // Construct final array totalBytes on which to compute the checksum
            byte[] pseudoBytes = (byte[])pseudo;
            byte[] udpBytes = (byte[])this.Udp;
            int totalBytesLength = pseudoBytes.Length + udpBytes.Length + payload.Length;
            if ((totalBytesLength % 2) != 0)
                totalBytesLength++;
            byte[] totalBytes = new byte[totalBytesLength];
            pseudoBytes.CopyTo(totalBytes, 0);
            udpBytes.CopyTo(totalBytes, pseudoBytes.Length);
            payload.CopyTo(totalBytes, pseudoBytes.Length + udpBytes.Length);            

            // wChecksum has to be on the stack
            // If we use the member variable, it will change
            // the IP header when the checksum is being evaluated
            // and result in an invalid checksum
            Udp.Checksum = 0;
            ushort tempChecksum = 0;
            ushort prevChecksum = 0;
            ushort Overflow = 0;

            for(int i = 0; i < totalBytes.Length; i += 2)
            {
                ushort s = (ushort)BitConverter.ToInt16(totalBytes, i);
                tempChecksum += NetConstants.HTONS(s);

                if(tempChecksum < prevChecksum)
                    Overflow++;

                prevChecksum = tempChecksum;
            }

            tempChecksum = (ushort)(~tempChecksum);
            tempChecksum = (ushort)(tempChecksum - Overflow);
            if (tempChecksum == 0)
                tempChecksum = 0xFFFF;
            Udp.Checksum = NetConstants.HTONS(tempChecksum);
        }

    }
            
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public class ArpPacket : WireData
    {
        public EnetHdr              Enet = new EnetHdr();
        public ushort               Hrd;                        // hardware address space
        public ushort               Pro;                        // protocol address space (ENET_TYPE_IP)
        public byte                 Hln;                        // hardware address length (6)
        public byte                 Pln;                        // protocol address length (4)
        public ushort               Op;                         // opcode
        public EnetAddr             eaSender = new EnetAddr();  // sender's hardware address
        public IpAddr               ipaSender = new IpAddr();   // sender's protocol address
        public EnetAddr             eaTarget = new EnetAddr();  // target's hardware address
        public IpAddr               ipaTarget = new IpAddr();   // target's protocol address

        public void Set(EnetAddr eaSelf, IpAddr ipSelf, IpAddr ipTarget)
        {
            Enet.eaDst = EnetAddr.Broadcast();
            Enet.eaSrc = eaSelf;
            Enet.Type = NetConstants.ENET_TYPE_ARP;
            Hrd = NetConstants.ARP_HWTYPE_ENET;
            Pro = NetConstants.ENET_TYPE_IP;
            Hln = 6;
            Pln = 4;
            Op = NetConstants.ARP_OP_REQUEST;
            eaSender = eaSelf;
            ipaSender = ipSelf;
            eaTarget = EnetAddr.Zero();
            ipaTarget = ipTarget;
        }

        /// <summary>
        /// Creates an ARP probe packet from the given MAC for the given IP.
        /// </summary>
        /// <param name="eaSelf">The MAC of the prober.</param>
        /// <param name="ipTarget">The IP being probed for.</param>
        public void SetProbe (EnetAddr eaSelf, IpAddr ipTarget)
        {
            Set(eaSelf, IpAddr.Zero, ipTarget);
        }
    }


}
