using System;
using System.Net;
using System.IO;
using System.Text;

namespace ServerTestFramework.LiveService.Auth
{

    // XkdcResult
    // TgtContext
    // XeTitleInfo
    // XonlinepUser
    // XoKerbInfo
    // ServiceContextXe
    // ServiceContextXbox
    #region Structure defs

    public class XkdcResult
    {
        public int              NumServices         = 0;
        public int              NumValidServices    = 0;
        public uint             ServiceHR           = 0;
        public uint[]           ServiceHRs          = new uint[128+4];
        public uint[]           ServiceIDs          = new uint[128+4];
        public uint[]           ServicePorts        = new uint[128+4];
        public uint[,]          Privileges          = new uint[4,8];
        public uint[]           UserHRs             = new uint[4];
        public uint[]           UserFlags           = new uint[4];
        public Authdata_Base    authData            = null;
        public ulong            MachinePuid         = 0;
        public bool             MachineOnly         = true;
        public uint             ServiceAddressPreauthVersion = 0;
        public ulong            ConsoleBanExpireTime=0;
        public ulong[]          UserBanExpireTime   = new ulong[4];

        public override string ToString()
        {
            return ToString(false);
        }

        public string ToString(bool bVerbose)
        {
            int i;
            StringBuilder sb = new StringBuilder(1024);
            sb.Append("XKDC Result:\n");
            sb.AppendFormat("      NumServices: {0}\n", NumServices);
            sb.AppendFormat(" NumValidServices: {0}\n", NumValidServices);
            sb.AppendFormat("        ServiceHR: 0x{0:X}\n", ServiceHR);
            sb.AppendFormat("      MachinePuid: 0x{0:X}\n", MachinePuid);
            sb.AppendFormat("    Services HR 0: ");
            for (i = 0; i < ServiceHRs.Length; i++)
            {
                if (ServiceHRs[i] == 0 && ServiceIDs[i] != 0)
                    sb.AppendFormat("{0} ", ServiceIDs[i]);
            }
            sb.AppendFormat("\n    Services HR 1: ");
            for (i = 0; i < ServiceHRs.Length; i++)
            {
                if (ServiceHRs[i] == 1 && ServiceIDs[i] != 0)
                    sb.AppendFormat("{0} ", ServiceIDs[i]);
            }
            sb.AppendFormat("\n   Services Other: ");
            for (i = 0; i < ServiceHRs.Length; i++)
            {
                if (ServiceHRs[i] != 0 && ServiceHRs[i] != 1 && ServiceIDs[i] != 0)
                    sb.AppendFormat("[{0},{1}] ", ServiceIDs[i], ServiceHRs[i]);
            }
            for (i = 0; i < UserHRs.Length; i++)
            {
                sb.AppendFormat("\n U{0}: HR=0x{1:X} Flags=0x{2:X} ServBits:0x{3:X} PrivBits:0x{4:X}", i, UserHRs[i], UserFlags[i], Privileges[i,0], Privileges[i,7]);
            }
            sb.AppendFormat("\n");

            if (bVerbose)
            {
                sb.AppendFormat(authData != null ? authData.ToString() : "No authdata.");
            }


            return sb.ToString();
        }

        //Helper to check whether a specific privilege bit is set
        public bool HasPrivilege(int userIndex, int privilege)
        {
            int whichDword=privilege/32;
            int whichBit=privilege%32;
            return (Privileges[userIndex, whichDword] & (1<<whichBit)) != 0;
        }
    }

    public class TgtContext : IDisposable
    {
        // TODO: update this to be a real struct that we can WireData. Use tokens for now.

        private IntPtr                   _tgtToken    = IntPtr.Zero;

        public IntPtr tgtToken
        {
            get
            {
                return _tgtToken;
            }
        }

        public TgtContext()
        {
            AuthClientBase.DLL_CreateToken((uint)AuthClientBase.TokenType.TgtContext, out _tgtToken, null, 0, 0);
            if (_tgtToken == IntPtr.Zero)
            {
                throw new OutOfMemoryException("Error creating TgtContext token");
            }
        }

        ~TgtContext()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_tgtToken != IntPtr.Zero)
            {
                AuthClientBase.DLL_DeleteToken(_tgtToken);
                _tgtToken = IntPtr.Zero;
            }
            GC.SuppressFinalize(this);
        }
    }

    public class XeTitleInfo : WireData
    {
        public uint                     TitleId;
        public uint                     TitleVersion;
        public uint                     TitleGameRegion;
        [WireInfo(ArraySize=16)]
        public byte[]                   XboxVersion = new byte[16];
        public ushort                   MajorVersion;
        public ushort                   MinorVersion;
        public ushort                   BuildNumber;
        public ushort                   QFENumber;
        public uint                     FlashVersion;
        public ushort                   OverrideDefaultServiceRequest;
        public ushort                   OverrideDefaultServiceRequestVersion;

        public XeTitleInfo()
        {
            Initialize();
        }

        public XeTitleInfo(uint TitleId, uint TitleVersion, uint TitleGameRegion)
        {
            Initialize();
            this.TitleId = TitleId;
            this.TitleVersion = TitleVersion;
            this.TitleGameRegion = TitleGameRegion;
        }

        public void Initialize()
        {
            TitleId = 0xC0FE0800;   // This is a Xenon title, eventually it won't work for Xbox TGS requests.
            TitleVersion = 1;
            TitleGameRegion = 1;
            MajorVersion = 0xF;
            MinorVersion = 0xF;
            BuildNumber = 0xFFFF;
            QFENumber = 0x0;
            FlashVersion = 0xFFFFFF00;
            OverrideDefaultServiceRequest = 0;
            OverrideDefaultServiceRequestVersion = 5;
        }

        /// <summary>
        /// Get TitleInfo struct, for backwards compatibility
        /// </summary>
        /// <returns></returns>
        public TitleInfo GetTitleInfo()
        {
            TitleInfo ti = new TitleInfo(TitleId, TitleVersion, TitleGameRegion);
            return ti;
        }

        /// <summary>
        /// Sets members based on TitleInfo object, for backwards compatibility
        /// </summary>
        /// <param name="ti"></param>
        public void SetTitleInfo(TitleInfo ti)
        {
            this.TitleId = (uint)ti.TitleId;
            this.TitleVersion = (uint)ti.Version;
            this.TitleGameRegion = (uint)ti.Region;
        }
    }

    //extra info passed to native code to build the as request with
    public class AsRequestInfo: WireData
    {
        public const int XONLINE_MAX_TICKET_LENGTH = 1024;

        [WireInfo(Serialize=false)]
        public bool   AutoComputeCertificateHash = true;
        [WireInfo(ArraySize=20)]
        public byte[] CertificateHash = new byte[20];

        public uint   PassportTicketLength; //automatically set from authcontext
        [WireInfo(ArraySize=XONLINE_MAX_TICKET_LENGTH)]
        public byte[] PassportTicket = new byte[XONLINE_MAX_TICKET_LENGTH]; //automatically set from authcontext
        public uint   PassportSessionKeyLength; //automatically set from authcontext
        [WireInfo(ArraySize=64)]
        public byte[] PassportSessionKey; //automatically set from authcontext

        [WireInfo(Serialize=false)]
        public bool   AutoRandomizePcNonce = true;
        public ulong  PcNonce;
        public uint   UsePcNonceKey; //automatically set from authcontext
    }

    public class XonlinepUser : WireData, ICloneable
    {
        public XUserID                  xuid = new XUserID();
        [WireInfo(ArraySize=16)]
        public byte[]                   Gamertag = new byte[16];
        public uint                     UserOptions;
        [WireInfo(ArraySize=4)]
        public byte[]                   Passcode = new byte[4];
        [WireInfo(ArraySize=20)]
        public byte[]                   Domain = new byte[20];
        [WireInfo(ArraySize=24)]
        public byte[]                   KerberosRealm = new byte[24];
        [WireInfo(ArraySize=16)]
        public byte[]                   Key = new byte[16];
        public uint                     SignatureTime;
        [WireInfo(ArraySize=8)]
        public byte[]                   Signature = new byte[8];
        public uint                     hr;

        public const int SIZE = 112;

        public XonlinepUser()
        {
            Initialize();
        }

        public void Initialize()
        {
            xuid.qwUserID = 0;
            xuid.dwUserFlags = 0;
            UserOptions = 0;
            SignatureTime = 0;
            hr = 0;
        }

        public void SetGamertag(string tag)
        {
            AuthClientBase.StringToBytes(Gamertag, tag);
        }

        public string GetGamertag()
        {
            return AuthClientBase.BytesToString(Gamertag);
        }

        public void SetRealm(string realm)
        {
            AuthClientBase.StringToBytes(KerberosRealm, realm);
        }

        #region ICloneable Members

            public object Clone()
            {
                XonlinepUser u = new XonlinepUser();

                // We're going to cheat a little by taking advantage of WireData
                byte[] b = (byte[])this;
                u.ReadBytes(b);
                return u;
            }

        #endregion
    }

    public class XoKerbInfo : WireData
    {
        [WireInfo(ArraySize=96)]
        public byte[]       DhX = new byte[96];         // Diffie-hellman X
        [WireInfo(ArraySize=96)]
        public byte[]       DhGX = new byte[96];        // Diffie-hellman g^X
        [WireInfo(ArraySize=16)]
        public byte[]       Key = new byte[16];         // Session key from ticket
        public uint         TicketId;                   // Ticket identifier
        public uint         ApReqMax;                   // Maximum size of AP request
        public int          UserPerm;                   // User permutation and guest bits
    }

    public class ServiceContextXe : WireData
    {
        public const int    XENON_SERVICE_CONTEXT_FLAG          = 0x12345678;
        public const int    XONLINE_XE_MAX_BYTE_SERVICEIDS      = 32;
        public const int    XONLINE_XE_MAX_BYTE_SERVICEIDS_2    = 128;
        public const int    XONLINE_MAX_DWORD_SERVICEIDS        = 4;
        public const int    XONLINE_MAX_LOGON_USERS             = 4;
        public const int    KERBEROS_MAX_PRINCIPLE_NAME_SIZE    = 4 + 16 + 20 + 24 + 20;
        public const int    XONLINE_KERBEROSREALM_SIZE          = 24;
        public const int    XONLINE_USERDOMAIN_SIZE             = 20;
        public const int    XC_SERVICE_DIGEST_SIZE              = 20;
        public const int    XONLINE_MAX_TICKET_LENGTH           = 1024;
        public const int    XONLINE_NUM_PRIVILEGE_DWORDS        = 8;
        public const int    XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID = 4;

        public ulong        MachineID;
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public ulong[]      UserID = new ulong[XONLINE_MAX_LOGON_USERS];
        public uint         dwTitleID;
        public uint         dwTitleVersion;
        public uint         dwNumServices;
        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public byte[]       bServiceID3 = new byte[XONLINE_XE_MAX_BYTE_SERVICEIDS];  // 32 of them (the other 96 are later)
        [WireInfo(ArraySize=XONLINE_MAX_DWORD_SERVICEIDS)]
        public uint[]       dwServiceID3 = new uint[XONLINE_MAX_DWORD_SERVICEIDS];  // 4 of them
        public ulong        StartTime;                  // TimeStamp
        public ulong        ExpirationTime;             // TimeStamp
        public uint         ctNumNonces;
        [WireInfo(ArraySize=8)]
        public uint[]       Nonce = new uint[8];
        [WireInfo(ArraySize=8)]
        public ulong[]      AuthenticatorTime = new ulong[8];       // TimeStamp
        public uint         hr;
        public XoKerbInfo   xoKerbInfo = new XoKerbInfo();
        public IpAddr       siteIPAddress = new IpAddr();
        public uint         dwBwLimit;
        public uint         dwXenonFlag = XENON_SERVICE_CONTEXT_FLAG;  // set to XENON_SERVICE_CONTEXT_FLAG to indicate struct type, kind of a hack, but this struct IS larger than the others
        public uint         dwConsoleRegion;
        public uint         dwMediaID;
        public ushort       wLanguageID;
        public ushort       wAutoDiscoverServices;
        [WireInfo(ArraySize=4)]
        public uint[]       dwReserved3 = new uint[4];  // size chosen to maintain field offsets
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public uint[]       hrUser = new uint[XONLINE_MAX_LOGON_USERS];
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public uint[]       dwUserFlags = new uint[XONLINE_MAX_LOGON_USERS];
        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public ushort[]     wServicePortBytes3 = new ushort[XONLINE_XE_MAX_BYTE_SERVICEIDS]; // for the service id bytes (32)
        [WireInfo(ArraySize=XONLINE_MAX_DWORD_SERVICEIDS)]
        public ushort[]     wServicePortDwords3 = new ushort[XONLINE_MAX_DWORD_SERVICEIDS]; // for the service id dwords (4)
        [WireInfo(ArraySize=KERBEROS_MAX_PRINCIPLE_NAME_SIZE)]
        public byte[]       ClientName = new byte[KERBEROS_MAX_PRINCIPLE_NAME_SIZE];
        [WireInfo(ArraySize=XONLINE_KERBEROSREALM_SIZE)]
        public byte[]       ClientRealm = new byte[XONLINE_KERBEROSREALM_SIZE];
        [WireInfo(ArraySize=XONLINE_KERBEROSREALM_SIZE)]
        public byte[]       ServiceRealm = new byte[XONLINE_KERBEROSREALM_SIZE];
        [WireInfo(ArraySize=16)]
        public byte[]       SessionKey = new byte[16];
        [WireInfo(ArraySize=XC_SERVICE_DIGEST_SIZE)]
        public byte[]       RawKeySignature = new byte[XC_SERVICE_DIGEST_SIZE];
        public uint         dwTicketLength;
        [WireInfo(ArraySize=XONLINE_MAX_TICKET_LENGTH)]
        public byte[]       Ticket = new byte[XONLINE_MAX_TICKET_LENGTH];
        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public uint[]       hrServiceBytes3 = new uint[XONLINE_XE_MAX_BYTE_SERVICEIDS]; // for the service id bytes (the first 32, the other 96 are later)
        [WireInfo(ArraySize=XONLINE_MAX_DWORD_SERVICEIDS)]
        public uint[]       hrServiceDwords3 = new uint[XONLINE_MAX_DWORD_SERVICEIDS]; // for the service id dwords (4)
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS*XONLINE_NUM_PRIVILEGE_DWORDS)]
        public uint[]       dwUserPrivileges = new uint[XONLINE_MAX_LOGON_USERS*XONLINE_NUM_PRIVILEGE_DWORDS];  // 4*8*4 bytes
        public uint         dwLiveTitleId;
        [WireInfo(ArraySize=XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID)]
        public byte[]       bAltServiceIds = new byte[XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID];
        [WireInfo(ArraySize=XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID)]
        public uint[]       dwAltServiceTitleIds = new uint[XONLINE_MAX_LIVE_ALTERNATE_TITLE_ID];

        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public byte[]       bServiceID4 = new byte[XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS];  //the last 96 of them
        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public uint[]       hrServiceBytes4 = new uint[XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS]; //the last 96 of them
        [WireInfo(ArraySize=XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS)]
        public ushort[]     wServicePortBytes4 = new ushort[XONLINE_XE_MAX_BYTE_SERVICEIDS_2-XONLINE_XE_MAX_BYTE_SERVICEIDS]; //the last 96
        [WireInfo(ArraySize=4)]
        public uint[]       UserPins = new uint[4];
        public ulong        FlowToken;
        public uint         ServiceAddressPreauthVersion;

        public ulong        ConsoleBanExpireTime;
        [WireInfo(ArraySize=4)]
        public ulong[]      UserBanExpireTime = new ulong[4];

        /// <summary>
        /// Helper function for compatibility
        /// </summary>
        /// <returns></returns>
        public XkdcResult GetXkdcResult()
        {
            int i = 0;
            int j = 0;

            XkdcResult sr = new XkdcResult();
            sr.ServiceHR = this.hr;
            sr.MachinePuid = this.MachineID;

            // Set user stuff
            Array.Copy(this.hrUser, sr.UserHRs, sr.UserHRs.Length);
            Array.Copy(this.dwUserFlags, sr.UserFlags, sr.UserFlags.Length);

            // Set service stuff
            sr.NumValidServices = 0;
            for (i = 0; i < XONLINE_XE_MAX_BYTE_SERVICEIDS_2; i++)
            {
                if (i<XONLINE_XE_MAX_BYTE_SERVICEIDS) //the first 32
                {
                    if (this.bServiceID3[i] != 0)
                    {
                        sr.ServiceHRs[j] = this.hrServiceBytes3[i];
                        sr.ServiceIDs[j] = this.bServiceID3[i];
                        sr.ServicePorts[j] = this.wServicePortBytes3[i];
                        if (sr.ServiceHRs[j] == 0)
                            sr.NumValidServices++;
                        j++;
                    }
                }
                else //the last 96
                {
                    if (this.bServiceID4[i-XONLINE_XE_MAX_BYTE_SERVICEIDS] != 0)
                    {
                        sr.ServiceHRs[j] = this.hrServiceBytes4[i-XONLINE_XE_MAX_BYTE_SERVICEIDS];
                        sr.ServiceIDs[j] = this.bServiceID4[i-XONLINE_XE_MAX_BYTE_SERVICEIDS];
                        sr.ServicePorts[j] = this.wServicePortBytes4[i-XONLINE_XE_MAX_BYTE_SERVICEIDS];
                        if (sr.ServiceHRs[j] == 0)
                            sr.NumValidServices++;
                        j++;
                    }
                }
            }
            for (i = 0; i < XONLINE_MAX_DWORD_SERVICEIDS; i++)
            {
                if (this.dwServiceID3[i] != 0)
                {
                    sr.ServiceHRs[j] = this.hrServiceDwords3[i];
                    sr.ServiceIDs[j] = this.dwServiceID3[i];
                    sr.ServicePorts[j] = this.wServicePortDwords3[i];
                    if (sr.ServiceHRs[j] == 0)
                        sr.NumValidServices++;
                    j++;
                }
            }
            // We can't use this.dwNumServices since it is for the request. The Xkdc doesn't actually
            // tell us how many services we got back (afaik), so we have to count them.
            sr.NumServices = j;

            // Set privilege stuff
            for (i = 0; i < XONLINE_MAX_LOGON_USERS; i++)
            {
                for (j = 0; j < XONLINE_NUM_PRIVILEGE_DWORDS; j++)
                {
                    sr.Privileges[i,j] = this.dwUserPrivileges[i*XONLINE_NUM_PRIVILEGE_DWORDS + j];
                }
            }

            //
            sr.ServiceAddressPreauthVersion=ServiceAddressPreauthVersion;

            sr.ConsoleBanExpireTime=ConsoleBanExpireTime;
            for (i=0; i<4; ++i)
            {
                sr.UserBanExpireTime[i]=UserBanExpireTime[i];
            }

            return sr;
        }
    }

    public class ServiceContextXbox : WireData
    {
        public const int    XONLINE_MAX_LOGON_USERS             = 4;
        public const int    XONLINE_LEGACY_MAX_NUMBER_SERVICE   = 12;
        public const int    RESERVED_DWORDS_IN_XBOX_PA          = 8;
        public const int    KERBEROS_MAX_PRINCIPLE_NAME_SIZE    = 4 + 16 + 20 + 24 + 20;
        public const int    XONLINE_KERBEROSREALM_SIZE          = 24;
        public const int    XONLINE_USERDOMAIN_SIZE             = 20;
        public const int    XC_SERVICE_DIGEST_SIZE              = 20;
        public const int    XONLINE_MAX_TICKET_LENGTH           = 1024;

        public ulong        MachineID;
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public ulong[]      UserID = new ulong[XONLINE_MAX_LOGON_USERS];
        public uint         dwTitleID;
        public uint         dwTitleVersion;
        public uint         dwNumServices;
        [WireInfo(ArraySize=XONLINE_LEGACY_MAX_NUMBER_SERVICE)]
        public uint[]       dwServiceID1 = new uint[XONLINE_LEGACY_MAX_NUMBER_SERVICE];
        public ulong        StartTime;                  // TimeStamp
        public ulong        ExpirationTime;             // TimeStamp
        public uint         ctNumNonces;
        [WireInfo(ArraySize=8)]
        public uint[]       Nonce = new uint[8];
        [WireInfo(ArraySize=8)]
        public ulong[]      AuthenticatorTime = new ulong[8];       // TimeStamp
        public uint         hr;
        public XoKerbInfo   xoKerbInfo = new XoKerbInfo();
        public IpAddr       siteIPAddress = new IpAddr();
        public uint         dwBwLimit;
        [WireInfo(ArraySize=RESERVED_DWORDS_IN_XBOX_PA)]
        public uint[]       dwReserved = new uint[RESERVED_DWORDS_IN_XBOX_PA];
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public uint[]       hrUser = new uint[XONLINE_MAX_LOGON_USERS];
        [WireInfo(ArraySize=XONLINE_MAX_LOGON_USERS)]
        public uint[]       dwUserFlags = new uint[XONLINE_MAX_LOGON_USERS];
        [WireInfo(ArraySize=XONLINE_LEGACY_MAX_NUMBER_SERVICE)]            
        public uint[]       hrService1 = new uint[XONLINE_LEGACY_MAX_NUMBER_SERVICE];
        [WireInfo(ArraySize=XONLINE_LEGACY_MAX_NUMBER_SERVICE)]
        public ushort[]     wServicePort1 = new ushort[XONLINE_LEGACY_MAX_NUMBER_SERVICE];
        [WireInfo(ArraySize=KERBEROS_MAX_PRINCIPLE_NAME_SIZE)]
        public byte[]       ClientName = new byte[KERBEROS_MAX_PRINCIPLE_NAME_SIZE];
        [WireInfo(ArraySize=XONLINE_KERBEROSREALM_SIZE)]
        public byte[]       ClientRealm = new byte[XONLINE_KERBEROSREALM_SIZE];
        [WireInfo(ArraySize=XONLINE_KERBEROSREALM_SIZE)]
        public byte[]       ServiceRealm = new byte[XONLINE_KERBEROSREALM_SIZE];
        [WireInfo(ArraySize=16)]
        public byte[]       SessionKey = new byte[16];
        [WireInfo(ArraySize=XC_SERVICE_DIGEST_SIZE)]
        public byte[]       RawKeySignature = new byte[XC_SERVICE_DIGEST_SIZE];
        public uint         dwTicketLength;
        [WireInfo(ArraySize=XONLINE_MAX_TICKET_LENGTH)]
        public byte[]       Ticket = new byte[XONLINE_MAX_TICKET_LENGTH];

        /// <summary>
        /// Helper function for backwards compatibility
        /// </summary>
        /// <returns></returns>
        public XkdcResult GetXkdcResult()
        {
            int i = 0;

            XkdcResult sr = new XkdcResult();
            sr.ServiceHR = this.hr;
            sr.MachinePuid = this.MachineID;

            // Set user stuff
            Array.Copy(this.hrUser, sr.UserHRs, sr.UserHRs.Length);
            Array.Copy(this.dwUserFlags, sr.UserFlags, sr.UserFlags.Length);

            // Set service stuff
            for (i = 0; i < this.dwNumServices; i++)
            {
                sr.ServiceHRs[i] = this.hrService1[i];
                sr.ServiceIDs[i] = this.dwServiceID1[i];
                sr.ServicePorts[i] = this.wServicePort1[i];
                if (sr.ServiceHRs[i] == 0)
                    sr.NumValidServices++;
            }
            // this.dwNumServices is actually for the request, but since Xbox logins require
            // explicitly requesting services, this number should match what was returned.
            sr.NumServices = (int)this.dwNumServices;
            
            // No privileges for Xbox sign in

            return sr;
        }

    }

    #endregion

    // ConsolePublicKey
    // ConsoleCertificate
    #region Console certificates

    public class ConsolePublicKey : WireData
    {
        public const int    CONSOLE_PUBLIC_KEY_EXPONENT_SIZE   = 4;
        public const int    CONSOLE_PUBLIC_KEY_MODULUS_SIZE    = 128;

        //The public key
        [WireInfo(ArraySize=CONSOLE_PUBLIC_KEY_EXPONENT_SIZE)]
        public byte[]       PublicExp;
        [WireInfo(ArraySize=CONSOLE_PUBLIC_KEY_MODULUS_SIZE)]
        public byte[]       Modulus;

        //The csp blob representing both the private and public key pair.  If this is null then the public key is the default test console key.
        [WireInfo(Serialize=false)]
        public byte[]       CspBlob=null;

        //by default we use the same console test key pair always
        public ConsolePublicKey()
        {
            Initialize();
        }

        private ConsolePublicKey(bool init)
        {
            if (init)
            {
                Initialize();
            }
        }

        public void Initialize()
        {
            PublicExp = new byte[CONSOLE_PUBLIC_KEY_EXPONENT_SIZE]
                {
                    0x00,0x00,0x00,0x03
                };
            Modulus = new byte[CONSOLE_PUBLIC_KEY_MODULUS_SIZE]
                {
                    0x96,0x73,0x76,0xe4,0x6a,0xfd,0x3c,0x39,
                    0x58,0xad,0x2d,0xe6,0xc3,0x2b,0x96,0xb5,
                    0x97,0x05,0xdc,0x49,0x83,0x7e,0xe2,0xc8,
                    0xcc,0x45,0xd7,0x0d,0xd2,0x91,0x2d,0x2a,
                    0xdd,0x6c,0xee,0x4e,0x5c,0xc3,0xa4,0x19,
                    0xa7,0xc8,0xe0,0xa4,0x0a,0xf6,0xe9,0x4c,
                    0xce,0xbc,0xa7,0x1d,0xbb,0x0d,0x71,0x60,
                    0x5e,0xa5,0x96,0x26,0xa5,0x96,0x77,0x5b,
                    0x1f,0x12,0x3c,0x1f,0x93,0xef,0xde,0x66,
                    0xf0,0x6c,0x38,0x6c,0xbd,0xb3,0xcb,0x93,
                    0xac,0xab,0x76,0x78,0xfb,0x90,0xe9,0x84,
                    0x16,0x50,0x7a,0x8b,0x10,0xce,0x37,0xa2,
                    0x21,0xa6,0x22,0x06,0xde,0x31,0xaa,0x86,
                    0xd0,0x45,0x54,0x56,0x50,0x1c,0x3e,0x77,
                    0xf1,0xdf,0xa7,0xc8,0x7b,0xd8,0x45,0x51,
                    0xca,0x00,0x32,0x8a,0x9d,0x39,0x8f,0xf9
                };
        }

        //Generate a new random key.  NOTE: KerbClient can not handle any key except for default.  KdcClient does.
        public void GenerateRandomKey()
        {
            CspBlob=ConsoleKeys.GenerateConsoleKeyPairCspBlob(out PublicExp, out Modulus);

            //We have some weird endianness issues
            PublicExp=BYTESWAP32(PublicExp);
            Modulus=CopyAndByteSwap64(Modulus);
        }

        public byte[] CopyAndByteSwap64(byte []srcData)
        {
            if (srcData.Length%8!=0)
            {
                throw new System.Exception("srcData must be divisible by 8");
            }

            int qwordCount=srcData.Length/8;

            ulong []newData64=new ulong[qwordCount];
            System.Buffer.BlockCopy(srcData, 0, newData64, 0, srcData.Length);

            for(int i=0; i<qwordCount; ++i)
            {
                newData64[i]=BYTESWAP64(newData64[i]);
            }

            byte []newData8=new byte[qwordCount*8];
            System.Buffer.BlockCopy(newData64, 0, newData8, 0, qwordCount*8);
            return newData8;
        }

        public static byte[] BYTESWAP32(byte []srcData)
        {
            if (srcData.Length!=4)
            {
                throw new System.Exception("srcData must be length 4");
            }

            uint []data32=new uint[1];
            System.Buffer.BlockCopy(srcData, 0, data32, 0, 4);

            uint ret=ConsoleCertificate.BYTESWAP32(data32[0]);

            byte []data8=new byte[4];
            System.Buffer.BlockCopy(new uint[1]{ret}, 0, data8, 0, 4);
            return data8;
        }

        ulong BYTESWAP64(ulong data)
        {
            uint halfA=(uint)(data&0x00000000ffffffff);
            uint halfB=(uint)(data>>32);

            halfA=ConsoleCertificate.BYTESWAP32(halfA);
            halfB=ConsoleCertificate.BYTESWAP32(halfB);

            return (((ulong)halfA)<<32) | ((ulong)halfB);
        }

        //
        public ConsolePublicKey Clone()
        {
            ConsolePublicKey copy=new ConsolePublicKey(false);
            copy.PublicExp=(byte[])PublicExp.Clone();
            copy.Modulus=(byte[])Modulus.Clone();
            copy.CspBlob=(byte[])CspBlob.Clone();

            return copy;
        }

        public override string ToString()
        {
            return "ConsolePublicKey(PublicExp=0x"+ServerTestFramework.Utilities.Hexer.tohex(PublicExp)+" Modulus=0x"+ServerTestFramework.Utilities.Hexer.tohex(Modulus)+")";
        }
    }

    public class ConsoleCertificate : WireData
    {
        public const int    CONSOLE_ID_SIZE                     = 5;
        public const int    CONSOLE_CERT_PART_NUMBER_SIZE       = 11;
        public const int    CONSOLE_CERTIFICATE_RESERVED_SIZE   = 6;
        public const int    CONSOLE_CERTIFICATE_SIGNATURE_SIZE  = 256;

        // Devkits will have this bit set in the console type field
        public const uint   CONSOLE_TYPE_DEV                    = 0x00000001;

        // Retail boxes will have this bit set in the console type field
        public const uint   CONSOLE_TYPE_RETAIL                 = 0x00000002;

        // Testkits will have the 2nd most significant bit set. A testkit can be either
        // a dev or a retail box.
        public const uint   CONSOLE_TYPE_TESTKIT                = 0x40000000;

        // Test certificates (signed with the test master signing key) will have this bit
        // set in the console type field in the console certificate. The server doesn't 
        // really do much with this, though. If it can't use the real key, then it falls 
        // back to the test key anyway.
        public const uint   CONSOLE_TYPE_TEST_CERTIFICATE       = 0x80000000;

        //Types used for PC - there are only internal to the kdc, and aren't part of the request or response.
        public const uint PC_MACHINE_TYPE_NORMAL                = 0x00000000;  //default for normal PC machine accounts
        public const uint PC_MACHINE_TYPE_LIMITED               = 0x00000001;

        // Begin structure layout
        public ushort                   CertSize;               // Size of this structure (424, 0x01A8)
        [WireInfo(ArraySize=CONSOLE_ID_SIZE)]
        public byte[]                   ConsoleId;              // Uniquely ids console
        [WireInfo(ArraySize=CONSOLE_CERT_PART_NUMBER_SIZE)]
        public byte[]                   ConsolePartNumber;      // Identifies mfg part number
        [WireInfo(ArraySize=CONSOLE_CERTIFICATE_RESERVED_SIZE)]
        public byte[]                   Reserved;
        public uint                     ConsoleType;            // States whether console is a retail or dev/test kit
        public ulong                    ManufacturingDate;      // Date of mfg for console
        public ConsolePublicKey         ConsolePublicKey;       // Console's Public Key
        [WireInfo(ArraySize=CONSOLE_CERTIFICATE_SIGNATURE_SIZE)]
        public byte[]                   Signature; // RsaSign(MasterKey.Private, CertSize thru ConsolePublicKey)

        public static ushort BYTESWAP16(ushort us)
        {
            return (ushort)(((us >> 8) & 0x00FF) | ((us << 8) & 0xFF00));
        }

        public static uint BYTESWAP32(uint ui)
        {
            return (uint)(
                ((ui >> 24) & 0x000000FF) |
                ((ui >> 8)  & 0x0000FF00) |
                ((ui << 8)  & 0x00FF0000) |
                ((ui << 24) & 0xFF000000));
        }

        public bool IsTestkit
        {
            get { return (BYTESWAP32(ConsoleType) & CONSOLE_TYPE_TESTKIT) > 0; }
        }

        public bool IsDev
        {
            get { return (BYTESWAP32(ConsoleType) & CONSOLE_TYPE_DEV) > 0; }
        }

        public bool IsRetail
        {
            get { return (BYTESWAP32(ConsoleType) & CONSOLE_TYPE_RETAIL) > 0; }
        }

        public ConsoleCertificate()
        {
            Initialize();
        }

        public bool SetConsoleIdFromGamertag(string gamertag)
        {
            string gt = gamertag.ToLower();
            if (!gt.StartsWith("xe."))
                return false;
            if (gt.Length == 16 && !gt.EndsWith("\0"))
                return false;
            if (gt.Length < 15 || gt.Length > 16)
                return false;

            int chksum = 0;
            int digit = 0;
            long cid = 0;
            int i = 0;
            for (i = 3; i < gt.Length - 1; i++)
            {
                digit = gt[i] - '0';
                chksum += digit;
                cid = (cid * 10) + digit;
            }
            // Verify checksum
            digit = gt[i] - '0';
            if (digit != chksum % 10)
                return false;
            cid = (cid << 4) + digit;

            // Convert to 5-byte array
            byte[] bytes = BitConverter.GetBytes(cid);
            for (i = 0; i < this.ConsoleId.Length; i++)
            {
                this.ConsoleId[this.ConsoleId.Length - i - 1] = bytes[i];
            }

            return true;
        }

        public void SetConsoleType(uint type)
        {
            this.ConsoleType = BYTESWAP32(type);
        }

        public void SetConsoleTypeTest(uint type)
        {
            // OR with 0x80000000 to indicate a test certficate.  The difference:
            //   Real cert: everything is signed, including Signature field (all zeroes)
            //   Test cert: sign everything but the Signature field
            //this.ConsoleType = BYTESWAP32(type | CONSOLE_TYPE_TEST_CERTIFICATE);
            this.ConsoleType = BYTESWAP32(type);
        }

        public void Initialize()
        {
            // Defaults, from Xetestkeys.cpp in common\crypto\helperlib\
            // Don't forget to byteswap this.
            CertSize = BYTESWAP16(0x01A8);

            // Translates to XE.123456789016
            ConsoleId = new byte[CONSOLE_ID_SIZE]
                { 
                    0x2d,0xfd,0xc1,0xc3,0x56 
                };

            ConsolePartNumber = new byte[CONSOLE_CERT_PART_NUMBER_SIZE]
                {
                    0x01,0x02,0x03,0x04,0x05,0x06,0x07,0x08,0x00,0x00,0x00
                };

            Reserved = new byte[CONSOLE_CERTIFICATE_RESERVED_SIZE];

            // 1=devkit, 2=retail
            SetConsoleType(CONSOLE_TYPE_RETAIL);

            ManufacturingDate = 0x1c50a67ba37af69;
            ConsolePublicKey = new ConsolePublicKey();

            //If you want it signed correctly, call Sign yourself (kerbclient will normally sign it internally if you are using it)
            Signature = new byte[CONSOLE_CERTIFICATE_SIGNATURE_SIZE];
        }

        /// <summary> Computes the 20 byte SHA1 hash of the certificate, which is used as a secondary identifier along with console ID to uniquely identify an xbox360. </summary>
        public byte[] ComputeHash()
        {
            MemoryStream certBytesWithSignature=new MemoryStream();
            this.WriteStream(certBytesWithSignature);

            byte []certBytesNoSignature=certBytesWithSignature.ToArray();
            System.Array.Resize(ref certBytesNoSignature, certBytesNoSignature.Length-ConsoleCertificate.CONSOLE_CERTIFICATE_SIGNATURE_SIZE);

            System.Security.Cryptography.SHA1 sha=new System.Security.Cryptography.SHA1Managed();
            return sha.ComputeHash(certBytesNoSignature);
        }

        public void Sign()
        {
            //Sign it with the test master key.  Note that this process is slightly different than signing with the retail key.
            MemoryStream ms=new MemoryStream();
            WriteStream(ms);
            byte []bytes=ms.ToArray();
            System.Array.Resize(ref bytes, bytes.Length-CONSOLE_CERTIFICATE_SIGNATURE_SIZE);

            Signature=ConsoleKeys.GenerateCertificateSignature(bytes);
        }

        public override string ToString()
        {
            string s="";
            s+="ConsoleCertificate CertSize="+BYTESWAP16(CertSize);
            s+="\nConsoleCertificate ConsoleId(Compact)=0x"+ServerTestFramework.Utilities.Hexer.tohex(ConsoleId);
            s+="\nConsoleCertificate ConsolePartNumber=0x"+ServerTestFramework.Utilities.Hexer.tohex(ConsolePartNumber);
            s+="\nConsoleCertificate ReservedBytes=0x"+ServerTestFramework.Utilities.Hexer.tohex(Reserved);
            s+="\nConsoleCertificate ConsoleType=0x"+ServerTestFramework.Utilities.Hexer.tohex(ConsoleType);
            s+="\nConsoleCertificate ManufacturingDate="+ManufacturingDate+" ("+System.DateTime.FromFileTimeUtc((long)ManufacturingDate)+")";
            s+="\nConsoleCertificate ConsolePublicKey="+ConsolePublicKey;
            s+="\nConsoleCertificate Signature=0x"+ServerTestFramework.Utilities.Hexer.tohex(Signature);
            return s;
        }
    }

    #endregion

   
    // Needed for old XKDC tests, don't use this class for anything new.  See XeTitleInfo 
    // instead.
    public class TitleInfo
    {
        public TitleInfo(int ID, int ver, int reg)
        {
            TitleId = ID;
            Version = ver;
            Region = reg;
        }

        public TitleInfo(uint ID, uint ver, uint reg)
        {
            unchecked 
            {
                TitleId = (int)ID;
                Version = (int)ver;
                Region = (int)reg;
            }
        }

        public int TitleId = 0;
        public int Version = 0;
        public int Region = 0;
    }


    // -------------------------------------------------------------------------------- 
    // SecReg
    //
    // Stores keys related to XSP packets. Builds said keys from the key exchange 
    // information, and also provides the encryption & decryption routines.
    //
    // -------------------------------------------------------------------------------- 
    public class SecReg
    {
        public enum CipherType : uint
        {
            // Must match values in xcrypt.h for XC_SERVICE_*_CIPHER
            DES     = 0,
            DES3    = 1,
            AES     = 2,
            NULL    = 3
        }

        // Trim these to save memory?
        public uint         SpiRecv;        
        public uint         SpiXmit;     
        public byte[]       NonceInit;      // 8 bytes
        public byte[]       NonceResp;      // 8 bytes

        public byte[]       KeyShaRecv;     // 16 bytes
        public byte[]       KeyCryptRecv;   // up to 24 bytes
        public byte[]       IvRecv;         // 16 bytes
        
        public byte[]       KeyShaXmit;     // 16 bytes
        public byte[]       KeyCryptXmit;   // up to 24 bytes
        public byte[]       IvXmit;         // 16 bytes

        // Optional, but using pre-computed key tables will speed things up considerably 
        // for smaller packets, like 10%-30%.. but it takes up more memory if you are 
        // storing a lot of SecReg objects.
        public byte[]       KeyTableShaRecv;
        public byte[]       KeyTableShaXmit;
        public byte[]       KeyTableCryptRecv;
        public byte[]       KeyTableCryptXmit;

        public uint         KeyLength;
        
        public CipherType   Cipher
        {
            get 
            {
                return _Cipher;
            }
            set
            {
                _Cipher = value;
                KeyLength = GetKeyLengthFromCipher(_Cipher);
            }
        }

        public uint BlockSize
        {
            get
            {
                switch (_Cipher)
                {
                case CipherType.AES:
                case CipherType.NULL:
                    return 16;
                case CipherType.DES:
                case CipherType.DES3:
                default:
                    return 8;
                }
            }
        }

        public uint KeyTableSize
        {
            get 
            {
                switch (_Cipher)
                {
                case CipherType.AES:
                    return 364;
                case CipherType.NULL:
                    return 0;
                case CipherType.DES:
                    return 128;
                case CipherType.DES3:
                    return 384;
                default:
                    return 0;
                }
            }
        }


        private CipherType  _Cipher;

        public SecReg(bool fUseKeyTable)
        {
            Cipher = CipherType.DES3;
        }

        public SecReg(
            bool fUseKeyTable, 
            KeyExchangeResponsePacket Result, 
            byte[] ticketKey)
        {
            // Shortcuts
            KeyExchangeInitResponse Response = Result.keyexResp;
            
            Cipher = GetCipherTypeFromFlags(Response.Flags);

            BuildKeys(
                fUseKeyTable,
                Response.NonceInit, 
                Response.NonceResp, 
                (uint)Response.SpiInit, 
                (uint)Response.SpiResp,
                Result.keyexDhgy.DHGy, 
                ticketKey);
        }

        public SecReg(
            bool fUseKeyTable, 
            KeyExchangeTsResponsePacket Result, 
            byte[] ticketKey, 
            byte[] keyExchangeKey)
        {
            // Shortcuts
            KeyExchangeTsInitResponse Response = Result.keyexResp;

            Cipher = GetCipherTypeFromFlags(Response.Flags);

            BuildKeysTs(
                fUseKeyTable,
                Response.NonceInit, 
                Response.NonceResp, 
                (uint)Response.SpiInit, 
                (uint)Response.SpiResp,
                keyExchangeKey, 
                ticketKey);
        }

        public static CipherType GetCipherTypeFromFlags(short flags)
        {
            int bit_count = 0;
            CipherType ans = CipherType.DES3;

            // Get cipher from response
            if ((flags & KeyExchangeInitResponse.SXRF_ENCRYPT_AES) != 0)
            {
                ++bit_count;
                ans = CipherType.AES;
            }
            if ((flags & KeyExchangeInitResponse.SXRF_ENCRYPT_3DES) != 0)
            {
                ++bit_count;
                ans = CipherType.DES3;
            }
            if ((flags & KeyExchangeInitResponse.SXRF_ENCRYPT_DES) != 0)
            {
                ++bit_count;
                ans = CipherType.DES;
            }
            if ((flags & KeyExchangeInitResponse.SXRF_ENCRYPT_NULL) != 0)
            {
                ++bit_count;
                ans = CipherType.NULL;
            }
            
            if (bit_count == 0)
            {
                throw new Exception("Unknown encryption type in Flags in KeyExchangeResponse. Flags=0x" +
                                    flags.ToString("X4"));
            }

            if (bit_count > 1)
            {
                throw new Exception("Multiple encryption type bits set. Flags=0x" + flags.ToString("X4"));
            }

            return ans;
        }

        public static uint GetKeyLengthFromCipher(CipherType cipher)
        {
            switch (cipher)
            {
            case CipherType.DES:
                return 8;
            case CipherType.DES3:
                return 24;
            case CipherType.AES:
                return 16;
            case CipherType.NULL:
                return 0;
            }
            return 24;
        }

        private static string a2s(byte[] data)
        {
            if (data == null) 
                return "";
            StringBuilder sb = new StringBuilder(data.Length*2);
            for (int i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString("X2"));
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendFormat("\nSecReg Xmit:\n");
            sb.AppendFormat("   NonceInit: 0x{0}\n", a2s(NonceInit));
            sb.AppendFormat("         Spi: 0x{0:X8}\n", SpiXmit);
            sb.AppendFormat("      KeySha: 0x{0}\n", a2s(KeyShaXmit));
            sb.AppendFormat("      KeyDes: 0x{0}\n", a2s(KeyCryptXmit));
            sb.AppendFormat("          Iv: 0x{0}\n", a2s(IvXmit));
            sb.AppendFormat("SecReg Recv:\n");
            sb.AppendFormat("   NonceResp: 0x{0}\n", a2s(NonceResp));
            sb.AppendFormat("         Spi: 0x{0:X8}\n", SpiRecv);
            sb.AppendFormat("      KeySha: 0x{0}\n", a2s(KeyShaRecv));
            sb.AppendFormat("      KeyDes: 0x{0}\n", a2s(KeyCryptRecv));
            sb.AppendFormat("          Iv: 0x{0}\n", a2s(IvRecv));
            sb.AppendFormat("Cipher    : {0}\n", Cipher);
            sb.AppendFormat("KeyLength : {0}\n", KeyLength);
            return sb.ToString();
        }


        private void BuildKeys(
            bool fUseKeyTable,
            byte[] nonceInit, 
            byte[] nonceResp, 
            uint spiInit, 
            uint spiResp,
            byte[] DHGy, 
            byte[] ticketKey)
        {
            this.NonceInit  = (byte[])nonceInit.Clone();
            this.NonceResp  = (byte[])nonceResp.Clone();
            this.SpiRecv    = spiResp;
            this.SpiXmit    = spiInit;
            
            if(NonceInit.Length != 8 || NonceResp.Length != 8)
                throw new Exception("Assert failed: (NonceInit.Length != 8 || NonceResp.Length != 8)");
            
            //our X would be 0x01010101....
            byte[] DHx = new byte[KC.k_dwDHKeySize];
            for (int i = 0; i < DHx.Length; i++)
            {
                DHx[i] = 1;
            }
 
            byte[] DHGxy = new byte[KC.k_dwDHKeySize];
            AuthClientBase.ComputeDHGXY(DHGxy, DHGy, DHx);

            MemoryStream keyStream = new MemoryStream(100);
            byte[] keyBlock = new byte[20];

            for(int i=0; i < 5; i++)
            {
                AuthClientBase.XcHmac4(ticketKey,       ticketKey.Length,
                                       DHGxy,           DHGxy.Length,
                                       NonceInit,       NonceInit.Length,
                                       NonceResp,       NonceResp.Length,
                                       null,            0,
                                       keyBlock,        keyBlock.Length);

                keyStream.Write(keyBlock, 0, keyBlock.Length);

                DHGxy[0] += 1;
            }

            keyStream.Seek(0, SeekOrigin.Begin);
            BinaryReader keyReader = new BinaryReader(keyStream);

            // Reverse Recv/Xmit order from SG
            if (BlockSize == 16)
            {
                KeyShaXmit   = keyReader.ReadBytes(16);
                KeyCryptXmit = keyReader.ReadBytes(16);
                KeyShaRecv   = keyReader.ReadBytes(16);
                KeyCryptRecv = keyReader.ReadBytes(16);
                IvXmit       = keyReader.ReadBytes(16);
                IvRecv       = keyReader.ReadBytes(16);
            }
            else
            {
                KeyShaXmit   = keyReader.ReadBytes(16);
                KeyCryptXmit = keyReader.ReadBytes(24);
                KeyShaRecv   = keyReader.ReadBytes(16);
                KeyCryptRecv = keyReader.ReadBytes(24);
                IvXmit       = keyReader.ReadBytes(8);
                IvRecv       = keyReader.ReadBytes(8);
            }

            if (Cipher == CipherType.DES || Cipher == CipherType.DES3)
            {
                AuthClientBase.XcDESKeyParity(KeyCryptXmit, KeyLength);
                AuthClientBase.XcDESKeyParity(KeyCryptRecv, KeyLength);
            }
        
            if (fUseKeyTable)
            {
                BuildKeyTables();
            }
        }
        
        private void BuildKeysTs(
            bool fUseKeyTable,
            byte[] nonceInit, 
            byte[] nonceResp, 
            uint spiInit, 
            uint spiResp,
            byte[] keyExchangeKey,
            byte[] ticketKey)
        {
            this.NonceInit = (byte[])nonceInit.Clone();
            this.NonceResp = (byte[])nonceResp.Clone();
            this.SpiRecv = spiResp;
            this.SpiXmit = spiInit;

            // set up title server keys
            // Hmac-Sha(Key-Exchange-Key, ticket-key | NonceInit | NonceResp)
            
            if(keyExchangeKey.Length != 16)
                throw new Exception("Assert failed: keyExchangeKey.Length != 16");

            if (NonceInit.Length != 8 || NonceResp.Length != 8)
                throw new Exception("Assert failed: (NonceInit.Length != 8 || NonceResp.Length != 8)");
            
            MemoryStream keyStream = new MemoryStream(100);
            byte[] keyBlock = new byte[20];
            byte[] clonedTicketKey = (byte[])ticketKey.Clone();
            byte clonedTickeKeyB0 = clonedTicketKey[0];

            for(int i=0; i < 5; i++)
            {
                AuthClientBase.XcHmac4(keyExchangeKey,  keyExchangeKey.Length,
                                       clonedTicketKey, clonedTicketKey.Length,
                                       NonceInit,       NonceInit.Length,
                                       NonceResp,       NonceResp.Length,
                                       null,            0,
                                       keyBlock,        keyBlock.Length);

                keyStream.Write(keyBlock, 0, keyBlock.Length);

                clonedTicketKey[0] += 1;
            }
            clonedTicketKey[0] = clonedTickeKeyB0;

            keyStream.Seek(0, SeekOrigin.Begin);
            BinaryReader keyReader = new BinaryReader(keyStream);

            // Reverse Recv/Xmit order from SG
            if (BlockSize == 16)
            {
                KeyShaXmit   = keyReader.ReadBytes(16);
                KeyCryptXmit = keyReader.ReadBytes(16);
                KeyShaRecv   = keyReader.ReadBytes(16);
                KeyCryptRecv = keyReader.ReadBytes(16);
                IvXmit       = keyReader.ReadBytes(16);
                IvRecv       = keyReader.ReadBytes(16);
            }
            else
            {
                KeyShaXmit   = keyReader.ReadBytes(16);
                KeyCryptXmit = keyReader.ReadBytes(24);
                KeyShaRecv   = keyReader.ReadBytes(16);
                KeyCryptRecv = keyReader.ReadBytes(24);
                IvXmit       = keyReader.ReadBytes(8);
                IvRecv       = keyReader.ReadBytes(8);
            }

            if (Cipher == CipherType.DES || Cipher == CipherType.DES3)
            {
                AuthClientBase.XcDESKeyParity(KeyCryptXmit, KeyLength);
                AuthClientBase.XcDESKeyParity(KeyCryptRecv, KeyLength);
            }
            
            if (fUseKeyTable)
            {
                BuildKeyTables();
            }
        }

        private void BuildKeyTables()
        {
            KeyTableShaXmit   = new byte[232];
            KeyTableShaRecv   = new byte[232];
            KeyTableCryptXmit = new byte[KeyTableSize];
            KeyTableCryptRecv = new byte[KeyTableSize];

            AuthClientBase.XcHMACMakeKeyTable(
                KeyShaXmit,
                (uint)KeyShaXmit.Length,
                KeyTableShaXmit);
            AuthClientBase.XcHMACMakeKeyTable(
                KeyShaRecv,
                (uint)KeyShaRecv.Length,
                KeyTableShaRecv);
            AuthClientBase.XcKeyTable(
                (uint)Cipher,
                KeyTableCryptXmit,
                KeyCryptXmit);
            AuthClientBase.XcKeyTable(
                (uint)Cipher,
                KeyTableCryptRecv,
                KeyCryptRecv);
        }

        // -------------------------------------------------------------------------------- 
        // CalcIvAtSeq
        //
        // Given an intial IV and a sequence numer, calculate a new IV. This will work for 
        // either DES (8 byte IV) or AES (16 byte IV) depending on the configured cipher 
        // type.
        // -------------------------------------------------------------------------------- 
        public byte[] CalcIvAtSeq(
            byte[]  ivInit,
            uint    seqNum)
        {
            byte[] ivCalc = new byte[BlockSize];
            CalcIvAtSeq_Helper(ivInit, 0, seqNum, ivCalc);

            if (BlockSize == 16)
            {
                CalcIvAtSeq_Helper(ivInit, 8, seqNum, ivCalc);
            }

            return ivCalc;
        }

        private void CalcIvAtSeq_Helper(
            byte[]  ivInit,
            uint    ivInitIndex,
            uint    seqNum,
            byte[]  ivCalc)
        {
            ulong ivInit1 = (ulong)BitConverter.ToUInt32(ivInit, (int)ivInitIndex);
            ulong ivInit2 = (ulong)BitConverter.ToUInt32(ivInit, (int)ivInitIndex + 4);
            ulong qw1 = ivInit1 * (ulong)seqNum;
            ulong qw2 = ivInit2 * (ulong)seqNum;
            byte[] qw1Bytes = BitConverter.GetBytes(qw1);
            byte[] qw2Bytes = BitConverter.GetBytes(qw2);

            uint ivCalc1 = BitConverter.ToUInt32(qw1Bytes, 0) ^ BitConverter.ToUInt32(qw2Bytes, 4);
            uint ivCalc2 = BitConverter.ToUInt32(qw1Bytes, 4) ^ BitConverter.ToUInt32(qw2Bytes, 0);

            BinaryWriter bw = new BinaryWriter(new MemoryStream(ivCalc));
            bw.BaseStream.Position = ivInitIndex;
            bw.Write(ivCalc1);
            bw.Write(ivCalc2);
        }
            

        // -------------------------------------------------------------------------------- 
        // Crypt
        //
        // Mainline wrapper.
        // -------------------------------------------------------------------------------- 
        public void Crypt(
            bool    fXmit,
            byte[]  iv,
            byte[]  pb1, int cb1)
        {
            Crypt(fXmit, iv, pb1, (uint)cb1, null, 0);
        }


        // ------------------------------------------------------------------------------- 
        // Crypt 
        //
        // Uses appropriate cipher to encrypt 1 or 2 chunks of data. pb2 may be null. If 
        // fXmit is true, use xmit keys and encrypt operation. If fXmit is false, use recv 
        // keys and decrypt operation.
        // -------------------------------------------------------------------------------- 
        public void Crypt(
            bool    fXmit,
            byte[]  iv,
            byte[]  pb1, uint    cb1,
            byte[]  pb2, uint    cb2)
        {
            byte[] keys = (fXmit) ? KeyTableCryptXmit : KeyTableCryptRecv;
            uint op = (fXmit) ? AuthClientBase.XC_SERVICE_ENCRYPT : AuthClientBase.XC_SERVICE_DECRYPT;

            if (keys != null)
            {
                AuthClientBase.XcCryptWithKeyTable(
                    op,
                    keys, KeyLength, 
                    iv, 
                    pb1, cb1,
                    pb2, cb2);
            }
            else
            {
                // slower
                keys = (fXmit) ? KeyCryptXmit : KeyCryptRecv;
                AuthClientBase.XcCrypt(
                    op,
                    keys, KeyLength, 
                    iv, 
                    pb1, cb1,
                    pb2, cb2);
            }
        }

        // ------------------------------------------------------------------------------- 
        // CryptUnsafe
        //
        // Uses appropriate cipher to encrypt 1 or 2 chunks of data. pb2 may be null. If 
        // fXmit is true, use xmit keys and encrypt operation. If fXmit is false, use recv 
        // keys and decrypt operation.
        // -------------------------------------------------------------------------------- 
        unsafe public void CryptUnsafe(
            bool    fXmit,
            byte[]  iv,
            byte *  pb1, uint    cb1,
            byte *  pb2, uint    cb2)
        {
            byte[] keys = (fXmit) ? KeyTableCryptXmit : KeyTableCryptRecv;
            uint op = (fXmit) ? AuthClientBase.XC_SERVICE_ENCRYPT : AuthClientBase.XC_SERVICE_DECRYPT;

            if (keys != null)
            {
                AuthClientBase.XcCryptWithKeyTableUnsafe(
                    op,
                    keys, KeyLength, 
                    iv, 
                    pb1, cb1,
                    pb2, cb2);
            }
            else
            {
                // slower
                keys = (fXmit) ? KeyCryptXmit : KeyCryptRecv;
                AuthClientBase.XcCryptUnsafe(
                    op,
                    keys, KeyLength, 
                    iv, 
                    pb1, cb1,
                    pb2, cb2);
            }
        }


        // ------------------------------------------------------------------------------- 
        // CryptWithCipher 
        //
        // Uses appropriate cipher to encrypt 1 or 2 chunks of data. pb2 may be null. If 
        // fXmit is true, use xmit keys and encrypt operation. If fXmit is false, use recv 
        // keys and decrypt operation.
        //
        // This is sort of an "out of band" operation, so don't use any precomputed key 
        // tables.
        // -------------------------------------------------------------------------------- 
        public void CryptWithCipher(
            bool        fXmit,
            CipherType  cipher,
            byte[]      iv,
            byte[]      pb1, uint    cb1,
            byte[]      pb2, uint    cb2)
        {
            uint   keyLen = GetKeyLengthFromCipher(cipher);
            byte[] keys = (fXmit) ? KeyCryptXmit : KeyCryptRecv;
            uint   op = (fXmit) ? AuthClientBase.XC_SERVICE_ENCRYPT : AuthClientBase.XC_SERVICE_DECRYPT;

            AuthClientBase.XcCrypt(
                op,
                keys, keyLen,  // override
                iv, 
                pb1, cb1,
                pb2, cb2);
        }


        // -------------------------------------------------------------------------------- 
        // Hmac 
        //
        // Generates a digest for up to 4 inputs. If fXmit is true, use xmit keys. If 
        // fXmit is false, use recv keys.
        // -------------------------------------------------------------------------------- 
        public void Hmac(
            bool   fXmit,
            byte[] pb1, uint cb1,
            byte[] pb2, uint cb2,
            byte[] pb3, uint cb3,
            byte[] pb4, uint cb4,
            byte[] hmac, uint cbHmac)
        {
            byte[] keys = (fXmit) ? KeyTableShaXmit : KeyTableShaRecv;
            if (keys != null)
            {
                AuthClientBase.XcHmac4WithKeyTable(
                    keys,
                    pb1, (int)cb1,
                    pb2, (int)cb2,
                    pb3, (int)cb3,
                    pb4, (int)cb4,
                    hmac, (int)cbHmac);
            }
            else
            {
                keys = (fXmit) ? KeyShaXmit : KeyShaRecv;
                AuthClientBase.XcHmac4(
                    keys, keys.Length,
                    pb1, (int)cb1,
                    pb2, (int)cb2,
                    pb3, (int)cb3,
                    pb4, (int)cb4,
                    hmac, (int)cbHmac);
            }
        }


        // -------------------------------------------------------------------------------- 
        // HmacUnsafe 
        //
        // Generates a digest for up to 4 inputs. If fXmit is true, use xmit keys. If 
        // fXmit is false, use recv keys.
        // -------------------------------------------------------------------------------- 
        unsafe public void HmacUnsafe(
            bool   fXmit,
            byte * pb1, uint cb1,
            byte * pb2, uint cb2,
            byte * pb3, uint cb3,
            byte * pb4, uint cb4,
            byte[] hmac, uint cbHmac)
        {
            byte[] keys = (fXmit) ? KeyTableShaXmit : KeyTableShaRecv;
            if (keys != null)
            {
                AuthClientBase.XcHmac4WithKeyTableUnsafe(
                    keys,
                    pb1, (int)cb1,
                    pb2, (int)cb2,
                    pb3, (int)cb3,
                    pb4, (int)cb4,
                    hmac, (int)cbHmac);
            }
            else
            {
                keys = (fXmit) ? KeyShaXmit : KeyShaRecv;
                AuthClientBase.XcHmac4Unsafe(
                    keys, keys.Length,
                    pb1, (int)cb1,
                    pb2, (int)cb2,
                    pb3, (int)cb3,
                    pb4, (int)cb4,
                    hmac, (int)cbHmac);
            }
        }



    };

    //kdc preauth types
    public class PreAuthType
    {
        //from kerbclient.h
        public const uint KRB5_PADATA_NONE                = 0;
        public const uint KRB5_PADATA_AP_REQ              = 1;
        public const uint KRB5_PADATA_TGS_REQ             = KRB5_PADATA_AP_REQ;
        public const uint KRB5_PADATA_ENC_TIMESTAMP       = 2;
        public const uint KRB5_PADATA_PW_SALT             = 3;
        public const uint KRB5_PADATA_ENC_UNIX_TIME       = 5;  // timestamp encrypted in key
        public const uint KRB5_PADATA_ENC_SANDIA_SECURID  = 6;  // SecurId passcode
        public const uint KRB5_PADATA_SESAME              = 7;  // Sesame project
        public const uint KRB5_PADATA_OSF_DCE             = 8;  // OSF DCE
        public const uint KRB5_CYBERSAFE_SECUREID         = 9;  // Cybersafe
        public const uint KRB5_PADATA_AFS3_SALT           = 10; // Cygnus
        public const uint KRB5_PADATA_ETYPE_INFO          = 11; // Etype info for preauth
        public const uint KRB5_PADATA_SAM_CHALLENGE       = 12; // draft challenge system
        public const uint KRB5_PADATA_SAM_RESPONSE        = 13; // draft challenge system response
        public const uint KRB5_PADATA_PK_AS_REQ           = 14; // pkinit
        public const uint KRB5_PADATA_PK_AS_REP           = 15; // pkinit
        public const uint KRB5_PADATA_PK_AS_SIGN          = 16; // pkinit
        public const uint KRB5_PADATA_PK_KEY_REQ          = 17; // pkinit
        public const uint KRB5_PADATA_PK_KEY_REP          = 18; // pkinit
        public const uint KRB5_PADATA_REFERRAL_INFO       = 20; // referral names for canonicalization
        public const uint KRB5_PADATA_PAC_REQUEST         = 128; // allow client to request or ignore PAC
        public const uint KRB5_PADATA_S4U                 = 129; // S4U
        public const uint KRB5_PADATA_COMPOUND_IDENTITY   = 130; // authenticate multiple identities
        public const uint KRB5_PADATA_PAC_REQUEST_EX      = 131; // allow client to request or ignore PAC or specify what sections
        public const uint KRB5_PADATA_CLIENT_VERSION      = 132; // allow client to report version info

        //from Xonlinep.h
        public const uint KRB5_PADATA_XBOX_SERVICE_REQUEST    = 201; // contains both versions (v1 and v2) of an xbox1 xkdc request
        public const uint KRB5_PADATA_XBOX_SERVICE_ADDRESS    = 202; // containts both versions (v1 and v2) of on xbox1 xkdc reply
        public const uint KRB5_PADATA_XBOX_ACCOUNT_CREATION   = 203; // xbox1 machine account creation
        public const uint KRB5_PADATA_XBOX_PPA                = 204; // some hashes used for early anti-dos protection
        public const uint KRB5_PADATA_XBOX_ECHO               = 205; // forces a client to retry to prove they originate at the IP the request came from
        public const uint KRB5_PADATA_XBOX_CLIENT_VERSION     = 206; // signed client version info (not currently used)
        public const uint KRB5_PADATA_XENON_MAC_REQUEST       = 209; // xbox360 machine account creation
        public const uint KRB5_PADATA_XENON_SERVICE_REQUEST2  = 210; // contains an xbox360 xkdc request (v4 only)
        public const uint KRB5_PADATA_XENON_SERVICE_ADDRESS2  = 211; // contains an xbox360 xkdc reply (v4 only)
        public const uint KRB5_PADATA_PC_ACCOUNT_CREATION     = 212; // pc machine account creation
        public const uint KRB5_PADATA_PASSPORT_AUTHENTICATION = 213; // passport user authentication
        public const uint KRB5_PADATA_XENON_SERVICE_REQUEST3  = 214; // contains an xbox360 xkdc request (v5 only), introduced in 2010
        public const uint KRB5_PADATA_XENON_SERVICE_ADDRESS3  = 215; // contains an xbox360 xkdc request (v5 only), introduced in 2010
        public const uint KRB5_PADATA_XENON_PPA               = 216; // used for duplicate console id separation in xmacs/askdc
        public const uint KRB5_PADATA_XENON_SERVICE_ADDRESS_FAILURE = 217; //when a service request 3 with version 6 or higher is sent up, this will be returned instead of service address in the case of a failed hr
        public const uint KRB5_PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION = 218; //similar to KRB5_PADATA_PASSPORT_AUTHENTICATION except the ticket is encrypted with the user's key
        public const uint KRB5_PADATA_XENON_MAC_REQUEST2      = 219; // updated xbox360 machine account creation (with Serial Number)
        public const uint KRB5_PADATA_PC_ACCOUNT_CREATION2    = 220; // pc2 machine account creation

    };
}
