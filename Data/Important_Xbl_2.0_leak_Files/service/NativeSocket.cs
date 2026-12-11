using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;

namespace xonline.common.service
{
    // NOTE: This class is incomplete!  Add any additional api wrappers as needed.
    public sealed class NativeSocket : IDisposable
    {
        static NativeSocket()
        {
            // NOTE: There is no matching call to WSACleanup().  If this is a problem, implement and find a good place to call it.
            Int32 iRet = WinApiWSAStartup((UInt16)0x0002, ref _wsaData);
            if (iRet != 0)
            {
                throw new Exception("NativeSocket static constructor: WSAStartup returned " + iRet.ToString());
            }
        }

        public NativeSocket(AddressFamily addressFamily, SocketType socketType, ProtocolType protocolType)
        {
            // it looks like these enums match up to the winsock constants when casted to ints.
            _socket = WinApiSocket((Int32)addressFamily, (Int32)socketType, (Int32)protocolType);
            if (_socket.ToInt32() == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("WinApiSocket() returned INVALID_SOCKET.  WSAGetLastError = " + iError.ToString());
            }
        }

        ~NativeSocket()
        {
            Dispose();
        }

        public void Bind(IPEndPoint localEP)
        {
            byte[] sockaddr_in = BuildSockAddr(localEP);

            Int32 iRet = WinApiBind(_socket, sockaddr_in, (Int32)(sockaddr_in.Length));
            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("Bind() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }
        }

        public int SendTo(byte[] buffer, IPEndPoint remoteEP)
        {
            byte[] sockaddr_in = BuildSockAddr(remoteEP);
            Int32 iRet = WinApiSendTo(_socket, buffer, (Int32)(buffer.Length), SocketFlags.None, sockaddr_in, (Int32)(sockaddr_in.Length));

            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("SendTo() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }

            return (int)iRet;
        }

        public int ReceiveFrom(byte[] buffer, ref IPEndPoint remoteEP)
        {
            Int32 fromlen = 16;
            byte[] sockaddr_in = new byte[(int)fromlen];
            Int32 iRet = WinApiRecvFrom(_socket, buffer, (Int32)(buffer.Length), SocketFlags.None, sockaddr_in, ref fromlen);

            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("ReceiveFrom() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }

            if (fromlen != (Int32)16)
            {
                throw new Exception("ReceiveFrom() unsupported 'from' length.");
            }

            BuildIPEndpoint(sockaddr_in, ref remoteEP);

            return (int)iRet;
        }

        public bool Select(int microseconds, SelectMode mode)
        {
            FileDescriptorSet fd_set = new FileDescriptorSet(1);
            FileDescriptorSet fd_set_empty = new FileDescriptorSet(0);

            fd_set.Array[0] = (IntPtr)_socket.ToInt32();

            // ... but it doesn't JIT
            TimeValue timeval = new TimeValue();

            timeval.Seconds = 0;
            timeval.Microseconds = microseconds;

            Int32 iRet = (Int32)(-1);

            switch (mode)
            {
                case SelectMode.SelectRead:
                    iRet = WinApiSelect((Int32)1, ref fd_set, ref fd_set_empty, ref fd_set_empty, ref timeval);
                    break;

                case SelectMode.SelectWrite:
                    iRet = WinApiSelect((Int32)1, ref fd_set_empty, ref fd_set, ref fd_set_empty, ref timeval);
                    break;

                case SelectMode.SelectError:
                    iRet = WinApiSelect((Int32)1, ref fd_set_empty, ref fd_set_empty, ref fd_set, ref timeval);
                    break;
            }

            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("Select() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }

            return (iRet != (Int32)0);
        }

        public void Shutdown(SocketShutdown how)
        {
            Int32 iRet = WinApiShutdown(_socket, (Int32)how);
            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("Shutdown() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }
        }

        public void Close()
        {
            Int32 iRet = WinApiCloseSocket(_socket);
            if (iRet == (Int32)(-1))
            {
                Int32 iError = WinApiWSAGetLastError();
                throw new Exception("Close() returned SOCKET_ERROR.  WSAGetLastError = " + iError.ToString());
            }

            _socket = IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_socket != IntPtr.Zero)
            {
                Shutdown(SocketShutdown.Both);
                Close();
            }
        }

        static private void BuildIPEndpoint(byte[] sockaddr_in, ref IPEndPoint ep)
        {
            Int16 sin_family = (Int16)(sockaddr_in[0] + (sockaddr_in[1] << 8));
            UInt16 sin_port = (UInt16)((sockaddr_in[2] << 8) + sockaddr_in[3]);
            string sin_addr =
                sockaddr_in[4].ToString() + "." +
                sockaddr_in[5].ToString() + "." +
                sockaddr_in[6].ToString() + "." +
                sockaddr_in[7].ToString();

            ep.Port = sin_port;
            ep.Address = IPAddress.Parse(sin_addr);
        }

        static private byte[] BuildSockAddr(IPEndPoint ep)
        {
            if (ep.AddressFamily != AddressFamily.InterNetwork)
            {
                throw new Exception("BuildSockAddr(): unsupported Address Family.");
            }

            byte[] sockaddr_in = new byte[16];

            Int16 sin_family = (Int16)ep.AddressFamily;
            UInt16 sin_port = (UInt16)ep.Port;
            byte[] sin_addr = ep.Address.GetAddressBytes();

            sockaddr_in[0] = (byte)(sin_family & 0xFF);
            sockaddr_in[1] = (byte)((sin_family >> 8) & 0xFF);

            sockaddr_in[2] = (byte)((sin_port >> 8) & 0xFF);
            sockaddr_in[3] = (byte)(sin_port & 0xFF);

            for (int i = 0; i < 4; i++)
            {
                sockaddr_in[4 + i] = sin_addr[i];
            }

            // sin_zero
            for (int i = 8; i < 16; i++)
            {
                sockaddr_in[i] = 0;
            }

            return sockaddr_in;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WSAData
        {
            public Int16 wVersion;
            public Int16 wHighVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)]
            public String szDescription;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 129)]
            public String szSystemStatus;
            public Int16 iMaxSockets;
            public Int16 iMaxUdpDg;
            public IntPtr lpVendorInfo;
        }


        [Flags]
        private enum SocketFlags
        {
            None                = 0x0000,
            OutOfBand           = 0x0001,
            Peek                = 0x0002,
            DontRoute           = 0x0004,
            // see: http://as400bks.rochester.ibm.com/pubs/html/as400/v4r5/ic2978/info/apis/recvms.htm
            MaxIOVectorLength   = 0x0010,
            Partial             = 0x8000,
        }; // enum SocketFlags


        // Structure used in select() call, taken from the BSD file sys/time.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct TimeValue
        {
            public int Seconds;
            public int Microseconds;
        } // struct TimeValue


        [StructLayout(LayoutKind.Sequential)]
        private struct FileDescriptorSet
        {
            //
            // how many are set?
            //
            public int Count;
            //
            // an array of Socket handles
            //
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxCount)]
            public IntPtr[] Array;

            public static readonly int Size = Marshal.SizeOf(typeof(FileDescriptorSet));
            public static readonly FileDescriptorSet Empty = new FileDescriptorSet(0);
            public const int MaxCount = 64;

            public FileDescriptorSet(int count)
            {
                Count = count;
                Array = count == 0 ? null : new IntPtr[MaxCount];
            }
        }   // class FileDescriptorSet


        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="WSAStartup",
         SetLastError=true,
         CharSet=CharSet.Auto)]
        static private extern Int32 WinApiWSAStartup(UInt16 wVersion, ref WSAData wsaData);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="socket",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern IntPtr WinApiSocket(Int32 af, Int32 type, Int32 protocol);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="bind",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern Int32 WinApiBind(IntPtr socket, byte[] name, Int32 namelen);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="sendto",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern Int32 WinApiSendTo(IntPtr socket, byte[] buf, Int32 len, SocketFlags flags, byte[] to, Int32 tolen);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="recvfrom",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern Int32 WinApiRecvFrom(IntPtr socket, byte[] buf, Int32 len, SocketFlags flags, byte[] from, ref Int32 fromlen);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="select",
         SetLastError=true,
         CharSet = CharSet.Ansi)]
        static private extern Int32 WinApiSelect(Int32 nfds, ref FileDescriptorSet readfds, ref FileDescriptorSet writefds, ref FileDescriptorSet exceptfds, ref TimeValue timeout);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="shutdown",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern Int32 WinApiShutdown(IntPtr socket, Int32 how);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="closesocket",
         SetLastError=true,
         CharSet=CharSet.Ansi)]
        static private extern Int32 WinApiCloseSocket(IntPtr socket);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [SuppressUnmanagedCodeSecurityAttribute]
        [DllImport("ws2_32.dll",
         EntryPoint="WSAGetLastError",
         SetLastError=true,
         CharSet=CharSet.Auto)]
        static private extern Int32 WinApiWSAGetLastError();

        static private WSAData _wsaData = new WSAData();

        private IntPtr _socket = IntPtr.Zero;
    }
}

