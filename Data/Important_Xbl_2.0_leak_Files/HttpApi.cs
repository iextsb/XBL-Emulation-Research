using System;
using System.Text;
using System.Net;
using System.Runtime.InteropServices;

namespace xonline.common.installer 
{

public class HttpApi : IDisposable
{
    // A note on memory usage by kgoodier:
    // 
    // The HTTP_SERVICE_CONFIG_SSL_KEY structure contains a *pointer* to a SOCKADDR_IN 
    // structure. This is complicating the marshalling and the memory management. I can't 
    // find a way to avoid the Marshal.Alloc call for this -- I don't know how to marshal 
    // a pointer inside of another structure being marshalled without allocating that 
    // memory.
    //
    // What this means is, if we free a HTTP_SERVICE_CONFIG_SSL_KEY structure, then we end 
    // up freeing this pointer. We really need to free the pointer before freeing the 
    // outer structure. 
    //
    // It also gets complicated, because the Query method returns us a 
    // HTTP_SERVICE_CONFIG_SSL_SET structure containing that bloody pointer, so we can't 
    // really free anything while we are still using that structure.
    //
    // That means the public methods *should* be safe to call and will clean up after 
    // themselves. It's a bit delicate, though, so be careful touching this code.
    // 

    // DllImports
    // {{{
    [DllImport("httpapi.dll", SetLastError = true)]
        static extern uint HttpInitialize(
            HTTPAPI_VERSION Version,
            uint Flags,
            IntPtr pReserved);

    [DllImport("httpapi.dll", SetLastError = true)]
        internal static extern uint HttpTerminate(
            uint Flags,
            IntPtr pReserved);

    [DllImport("httpapi.dll", SetLastError = true)]
        static extern uint HttpSetServiceConfiguration(
            IntPtr ServiceIntPtr,
            HTTP_SERVICE_CONFIG_ID ConfigId,
            IntPtr pConfigInformation,
            int ConfigInformationLength,
            IntPtr pOverlapped);

    [DllImport("httpapi.dll", SetLastError = true)]
        static extern uint HttpDeleteServiceConfiguration(
            IntPtr ServiceIntPtr,
            HTTP_SERVICE_CONFIG_ID ConfigId,
            IntPtr pConfigInformation,
            int ConfigInformationLength,
            IntPtr pOverlapped);

    [DllImport("httpapi.dll", SetLastError = true)]
        static extern uint HttpQueryServiceConfiguration(
            IntPtr ServiceIntPtr,
            HTTP_SERVICE_CONFIG_ID ConfigId,
            IntPtr pInputConfigInfo,
            int InputConfigInfoLength,
            IntPtr pOutputConfigInfo,
            int OutputConfigInfoLength,
            [Optional()]
            out int pReturnLength,
            IntPtr pOverlapped);

    // }}}

    // Structs
    // {{{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct SOCKADDR_IN
    {
        public Int16 _family;
        public Int16 _port;
        public Byte _addr0;
        public Byte _addr1;
        public Byte _addr2;
        public Byte _addr3;
        public Int32 _nothing;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct HTTPAPI_VERSION
    {
        public ushort HttpApiMajorVersion;
        public ushort HttpApiMinorVersion;

        public HTTPAPI_VERSION(ushort majorVersion, ushort minorVersion)
        {
            HttpApiMajorVersion = majorVersion;
            HttpApiMinorVersion = minorVersion;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    class HTTP_SERVICE_CONFIG_SSL_SET : IDisposable
    {
        public HTTP_SERVICE_CONFIG_SSL_KEY KeyDesc;
        public HTTP_SERVICE_CONFIG_SSL_PARAM ParamDesc;

        public HTTP_SERVICE_CONFIG_SSL_SET()
        {
            KeyDesc = null;
            ParamDesc = null;
        }

        public HTTP_SERVICE_CONFIG_SSL_SET(HTTP_SERVICE_CONFIG_SSL_KEY sslKey, HTTP_SERVICE_CONFIG_SSL_PARAM sslParam)
        {
            KeyDesc = sslKey;
            ParamDesc = sslParam;
        }

        public override string ToString()
        {
            return KeyDesc.ToString() + "\r\n" + ParamDesc.ToString(); 
        }

        public void Dispose()
        {
            if (KeyDesc != null)
            {
                KeyDesc.Dispose();
            }
            if (ParamDesc != null)
            {
                ParamDesc.Dispose();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    class HTTP_SERVICE_CONFIG_SSL_KEY : IDisposable
    {
        public IntPtr pIpPort = IntPtr.Zero;

        public HTTP_SERVICE_CONFIG_SSL_KEY(IPAddress source, short port)
        {
            byte[] addr = source.GetAddressBytes();

            SOCKADDR_IN sock = new SOCKADDR_IN();
            sock._family = 2;
            sock._port = IPAddress.HostToNetworkOrder(port);
            sock._addr0 = addr[0];
            sock._addr1 = addr[1];
            sock._addr2 = addr[2];
            sock._addr3 = addr[3];
            sock._nothing = 0;

            // @@@ We're going to leak this
            pIpPort = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(SOCKADDR_IN)));
            Marshal.StructureToPtr(sock, pIpPort, false);
        }

        public override string ToString()
        {
            SOCKADDR_IN sock = (SOCKADDR_IN)Marshal.PtrToStructure(pIpPort, typeof(SOCKADDR_IN));
            return String.Format("IP:port                      : {0}.{1}.{2}.{3}:{4}",
                                 sock._addr0,
                                 sock._addr1,
                                 sock._addr2,
                                 sock._addr3,
                                 IPAddress.NetworkToHostOrder(sock._port));
        }

        public void Dispose()
        {
            Marshal.FreeCoTaskMem(pIpPort);
            pIpPort = IntPtr.Zero;
        }

    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class HTTP_SERVICE_CONFIG_SSL_PARAM : IDisposable
    {
        public int SslHashLength;
        public IntPtr pSslHash = IntPtr.Zero;
        public Guid AppId;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pSslCertStoreName;
        public uint DefaultCertCheckMode;
        public int DefaultRevocationFreshnessTime;
        public int DefaultRevocationUrlRetrievalTimeout;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pDefaultSslCtlIdentifier;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pDefaultSslCtlStoreName;
        public uint DefaultFlags;

        public HTTP_SERVICE_CONFIG_SSL_PARAM(byte[] certHash, string guid, bool enableCrlCheck)
        {
            if (certHash != null)
            {
                pSslHash = Marshal.AllocHGlobal(certHash.Length); 
                Marshal.Copy(certHash, 0, pSslHash, certHash.Length); 
                SslHashLength = certHash.Length;
            }
            else
            {
                pSslHash = IntPtr.Zero;
                SslHashLength = 0;
            }

            AppId = new Guid(guid);
            pSslCertStoreName = "My";
            DefaultCertCheckMode = enableCrlCheck ? (uint)0 : (uint)1;
            DefaultRevocationFreshnessTime = 0;
            DefaultRevocationUrlRetrievalTimeout = 0;
            pDefaultSslCtlIdentifier = null;
            pDefaultSslCtlStoreName = null;
            DefaultFlags = 0;
        }

        public override string ToString()
        {
            byte[] certHash = new byte[SslHashLength];
            Marshal.Copy(pSslHash, certHash, 0, SslHashLength);
            StringBuilder sbCertHash = new StringBuilder();
            foreach (byte b in certHash)
            {
                sbCertHash.Append(b.ToString("x2"));
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendFormat("Certificate Hash             : {0}\r\n", sbCertHash.ToString());
            sb.AppendFormat("Application ID               : {0}\r\n", AppId);
            sb.AppendFormat("Certificate Store Name       : {0}\r\n", pSslCertStoreName);
            sb.AppendFormat("Verify Client Certificate Revocation : {0}\r\n", 
                            (DefaultCertCheckMode & 1) > 0 ? "Disabled" : "Enabled");
            sb.AppendFormat("Verify Revocation Using Cached Client Certificate Only : {0}\r\n",
                            (DefaultCertCheckMode & 2)  > 0? "Enabled" : "Disabled");
            sb.AppendFormat("Usage Check                  : {0}\r\n",
                            (DefaultCertCheckMode & 0x10000)  > 0? "Disabled" : "Enabled");
            sb.AppendFormat("Revocation Freshness Time    : {0}\r\n", DefaultRevocationFreshnessTime);
            sb.AppendFormat("URL Retrieval Timeout        : {0}\r\n", DefaultRevocationUrlRetrievalTimeout);
            sb.AppendFormat("Ctl Identifier               : {0}\r\n", pDefaultSslCtlIdentifier);
            sb.AppendFormat("Ctl Store Name               : {0}\r\n", pDefaultSslCtlStoreName);
            sb.AppendFormat("DS Mapper Usage              : {0}\r\n", (DefaultFlags & 1) > 0 ? "Enabled" : "Disabled");
            sb.AppendFormat("Negotiate Client Certificate : {0}\r\n", (DefaultFlags & 2) > 0 ? "Enabled" : "Disabled");

            return sb.ToString();
        }

        public void Dispose()
        {
            Marshal.FreeHGlobal(pSslHash);
            pSslHash = IntPtr.Zero;
        }

    }

    [StructLayout(LayoutKind.Sequential)]
    class HTTP_SERVICE_CONFIG_SSL_QUERY 
    {
        public HTTP_SERVICE_CONFIG_QUERY_TYPE QueryDesc;
        public HTTP_SERVICE_CONFIG_SSL_KEY KeyDesc;
        public uint dwToken;

        public HTTP_SERVICE_CONFIG_SSL_QUERY(IPAddress source, short port)
        {
            // Look up a single item
            QueryDesc = HTTP_SERVICE_CONFIG_QUERY_TYPE.HttpServiceConfigQueryExact;
            KeyDesc = new HTTP_SERVICE_CONFIG_SSL_KEY(source, port);
            dwToken = 0;
        }
    }


    // }}}

    // Flags
    // {{{{

    static readonly HTTPAPI_VERSION HTTPAPI_VERSION_1 = new HTTPAPI_VERSION(1, 0);
    const uint HTTP_INITIALIZE_SERVER = 0x00000001;
    const uint HTTP_INITIALIZE_CONFIG = 0x00000002;

    // }}}

    // Enums
    // {{{

    enum HTTP_SERVICE_CONFIG_ID
    {
        HttpServiceConfigIPListenList = 0,
        HttpServiceConfigSSLCertInfo,
        HttpServiceConfigUrlAclInfo,
        HttpServiceConfigMax
    }

    public enum HTTP_SERVICE_CONFIG_QUERY_TYPE
    {
        HttpServiceConfigQueryExact = 0,
        HttpServiceConfigQueryNext,
        HttpServiceConfigQueryMax
    }

    // }}}

    // HttpApiException and HttpApiNoCertificateException
    // {{{

    public class HttpApiException : Exception
    {
        public uint ErrorCode;

        public HttpApiException(uint win32error, string fmt, params object[] args)
            : base(String.Format(fmt, args))
        {
            ErrorCode = win32error;
        }
    }

    public class HttpApiNoCertificateException : HttpApiException
    {
        public HttpApiNoCertificateException(uint win32error, string fmt, params object[] args)
            : base(win32error, fmt, args)
        {
        }
    }

    // }}}

    public HttpApi()
    {
        uint retval;

        retval = HttpInitialize(HTTPAPI_VERSION_1, HTTP_INITIALIZE_CONFIG, IntPtr.Zero);
        if (retval != 0)
        {
            throw new HttpApiException(retval, "HttpInitialize failed");
        }
    }

    ~HttpApi()
    {
        Dispose();
    }

    public void Dispose()
    {
        HttpTerminate(HTTP_INITIALIZE_CONFIG, IntPtr.Zero);
    }

    public void SetSsl(IPAddress ip, short port, byte[] certHash, string guid, bool enableCrlCheck, StringBuilder strLog)
    {
        HTTP_SERVICE_CONFIG_SSL_KEY sslKey = new HTTP_SERVICE_CONFIG_SSL_KEY(ip, port);
        HTTP_SERVICE_CONFIG_SSL_PARAM sslParam = new HTTP_SERVICE_CONFIG_SSL_PARAM(certHash, guid, enableCrlCheck);
        using (HTTP_SERVICE_CONFIG_SSL_SET sslSet = new HTTP_SERVICE_CONFIG_SSL_SET(
                new HTTP_SERVICE_CONFIG_SSL_KEY(ip, port),
                new HTTP_SERVICE_CONFIG_SSL_PARAM(certHash, guid, enableCrlCheck)))
        {
            if (strLog != null)
            {
                strLog.Append("\r\nSSL Certficate bindings before HttpSetServiceConfiguration:\r\n");
                strLog.Append("------------------------\r\n");
                strLog.Append(sslSet.ToString() + "\r\n");
            }

            SetSsl(sslSet, strLog);
        }
    }

    public void ChangeCrlChecking(IPAddress ip, short port, bool enableCrlCheck, StringBuilder strLog)
    {
        HTTP_SERVICE_CONFIG_SSL_SET sslSet = null;
        HTTP_SERVICE_CONFIG_SSL_SET sslSetAfter = null;
        IntPtr pSslSet = IntPtr.Zero;
        IntPtr pSslSetAfter = IntPtr.Zero;
        try
        {
            if (strLog != null)
            {
                strLog.AppendFormat("Querying certificate for {0}:{1}\r\n", ip, port);
            }

            // Get existing one. Will throw exception if not found.
            QuerySsl(ip, port, out sslSet, out pSslSet, strLog);

            if (strLog != null)
            {
                strLog.Append("\r\nSSL Certficate bindings:\r\n");
                strLog.Append("------------------------\r\n");
                strLog.Append(sslSet.ToString() + "\r\n");
            }

            if (strLog != null)
            {
                strLog.AppendFormat("ChangeCrlChecking: DefaultCertCheckMode was {0}\r\n", sslSet.ParamDesc.DefaultCertCheckMode);
            }

            // Remove bit, then add ours
            sslSet.ParamDesc.DefaultCertCheckMode &= (uint)(~(uint)1);
            sslSet.ParamDesc.DefaultCertCheckMode |= enableCrlCheck ? (uint)0 : (uint)1;

            if (strLog != null)
            {
                strLog.AppendFormat("ChangeCrlChecking: DefaultCertCheckMode is now {0}\r\n", sslSet.ParamDesc.DefaultCertCheckMode);
            }

            // Now set it (actually delete then set)
            SetSsl(sslSet, strLog);

            // Query again to verify
            if (strLog != null)
            {
                QuerySsl(ip, port, out sslSetAfter, out pSslSetAfter, strLog);
                strLog.Append("\r\nSSL Certficate bindings after changing CRL checking:\r\n");
                strLog.Append("------------------------\r\n");
                strLog.Append(sslSetAfter.ToString() + "\r\n");
            }
        }
        finally
        {
            // Don't dispose sslSet, it will be taken care of when we free the pSslSet 
            // memory.
            Marshal.FreeCoTaskMem(pSslSet);
            Marshal.FreeCoTaskMem(pSslSetAfter);
            pSslSet = IntPtr.Zero;
            pSslSetAfter = IntPtr.Zero;
        }

    }

    //
    // Private functions
    // {{{

    private void SetSsl(HTTP_SERVICE_CONFIG_SSL_SET inputConfigInfo, StringBuilder strLog)
    {
        uint retval;
        IntPtr pInputConfigInfo = IntPtr.Zero;

        try
        {
            // @@@ We're going to leak this
            pInputConfigInfo = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(HTTP_SERVICE_CONFIG_SSL_SET)));
            Marshal.StructureToPtr(inputConfigInfo, pInputConfigInfo, false);

            if (strLog != null)
            {
                strLog.Append("Calling HttpSetServiceConfiguration\r\n");
            }

            retval = HttpSetServiceConfiguration(
                IntPtr.Zero,
                HTTP_SERVICE_CONFIG_ID.HttpServiceConfigSSLCertInfo,
                pInputConfigInfo,
                Marshal.SizeOf(inputConfigInfo),
                IntPtr.Zero);

            if (183 == retval)  // ERROR_ALREADY_EXISTS
            {
                if (strLog != null)
                {
                    strLog.Append("Certificate exists, calling HttpDeleteServiceConfiguration\r\n");
                }

                // Delete it
                retval = HttpDeleteServiceConfiguration(
                    IntPtr.Zero,
                    HTTP_SERVICE_CONFIG_ID.HttpServiceConfigSSLCertInfo,
                    pInputConfigInfo,
                    Marshal.SizeOf(inputConfigInfo),
                    IntPtr.Zero);
                if (retval != 0)
                {
                    throw new HttpApiException(retval, "HttpDeleteServiceConfiguration failed");
                }

                if (strLog != null)
                {
                    strLog.Append("Calling HttpSetServiceConfiguration again\r\n");
                }

                // Try to set it again
                retval = HttpSetServiceConfiguration(
                    IntPtr.Zero,
                    HTTP_SERVICE_CONFIG_ID.HttpServiceConfigSSLCertInfo,
                    pInputConfigInfo,
                    Marshal.SizeOf(inputConfigInfo),
                    IntPtr.Zero);
            }

            if (strLog != null)
            {
                strLog.AppendFormat("Final HttpSetServiceConfiguration Win32 return value is {0}\r\n", retval);
            }

            if (1312 == retval) // ERROR_NO_SUCH_LOGON_SESSION
            {
                // Maybe this is true:
                // Check for ERROR_NO_SUCH_LOGON_SESSION.  According to MSDN in documentation for 
                // HttpSetServiceConfiguration, it fails with this error message when the certificate
                // is invalid.  Would be nice to have a more descriptive error 
                // message, though.
                throw new HttpApiException(retval, "HttpSetServiceConfiguration failed with ERROR_NO_SUCH_LOGON_SESSION. This may mean the certificate is invalid... maybe.");
            }
            else if (retval != 0)
            {
                throw new HttpApiException(retval, "HttpSetServiceConfiguration failed");
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(pInputConfigInfo);
            pInputConfigInfo = IntPtr.Zero;
        }

    }

    private void QuerySsl(IPAddress ip, short port, out HTTP_SERVICE_CONFIG_SSL_SET outputConfigInfo, out IntPtr pOutputConfigInfo, StringBuilder strLog)
    {
        uint retval;
        IntPtr pInputConfigInfo = IntPtr.Zero;

        try
        {
            HTTP_SERVICE_CONFIG_SSL_QUERY inputConfigInfo = new HTTP_SERVICE_CONFIG_SSL_QUERY(ip, port);
            pInputConfigInfo = Marshal.AllocCoTaskMem(Marshal.SizeOf(inputConfigInfo));
            Marshal.StructureToPtr(inputConfigInfo, pInputConfigInfo, false);

            pOutputConfigInfo = Marshal.AllocCoTaskMem(0);
            int returnLength = 0;

            if (strLog != null)
            {
                strLog.Append("Calling HttpQueryServiceConfiguration\r\n");
            }

            retval = HttpQueryServiceConfiguration(
                IntPtr.Zero,
                HTTP_SERVICE_CONFIG_ID.HttpServiceConfigSSLCertInfo,
                pInputConfigInfo,
                Marshal.SizeOf(inputConfigInfo),
                pOutputConfigInfo,
                returnLength,
                out returnLength,
                IntPtr.Zero);

            if (retval == 122)  // ERROR_INSUFFICIENT_BUFFER
            {
                // Try again with a large enough buffer
                Marshal.FreeCoTaskMem(pOutputConfigInfo);
                // @@@ We're going to leak this
                pOutputConfigInfo = Marshal.AllocCoTaskMem(Convert.ToInt32(returnLength));

                if (strLog != null)
                {
                    strLog.AppendFormat("Calling HttpQueryServiceConfiguration again using a buffer of size {0}\r\n", returnLength);
                }

                retval = HttpQueryServiceConfiguration(
                    IntPtr.Zero,
                    HTTP_SERVICE_CONFIG_ID.HttpServiceConfigSSLCertInfo,
                    pInputConfigInfo,
                    Marshal.SizeOf(inputConfigInfo),
                    pOutputConfigInfo,
                    returnLength,
                    out returnLength,
                    IntPtr.Zero);
            }

            if (strLog != null)
            {
                strLog.AppendFormat("Final HttpQueryServiceConfiguration Win32 return value is {0}\r\n", retval);
            }

            if (retval == 2)  // ERROR_FILE_NOT_FOUND
            {
                throw new HttpApiNoCertificateException(retval, "HttpQueryServiceConfiguration could not find a certificate for " +
                                    ip.ToString() + ":" + port);
            }
            else if (retval != 0)
            {
                throw new HttpApiException(retval, "HttpQueryServiceConfiguration failed");
            }


            outputConfigInfo = (HTTP_SERVICE_CONFIG_SSL_SET)Marshal.PtrToStructure(pOutputConfigInfo, typeof(HTTP_SERVICE_CONFIG_SSL_SET));
        }
        finally
        {
             Marshal.FreeCoTaskMem(pInputConfigInfo);
        }
    }

    // }}}

}



}
