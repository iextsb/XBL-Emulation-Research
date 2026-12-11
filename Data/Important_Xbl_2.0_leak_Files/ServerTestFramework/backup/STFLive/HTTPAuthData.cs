using System;
using System.Net;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Text;

namespace ServerTestFramework.LiveService
{
	/// <summary>
	/// Taken from private\common\service\SGInfo.cs
	/// Storage datacenter request needs these httpHeader
	/// 
	/// This is a stripped down copy of the service SGInfo.cs.  This is unfortunate, as we
	/// also have a test version of SGInfo.cs (in ServerTestFramework\Liveservice\FakeSG\SGInfo.cs, 
	/// its object is CSGInfo.  CSGInfo is optimized for FakeSG, which requires an explicitly laid
	/// out struct so it can easily map to the memory-mapped file (MMF).  It is also a struct instead
	/// of a class.  When we get some down time, it might be nice to consolidate this and that. 
	/// 
	/// This does support AuthData3 now.
	/// 
	/// kgoodier
	/// 
	/// </summary>
	public class HTTPAuthData : SGInfo
	{
		public const string HTTP_HEADER_AUTH_DATA = "HTTPAuthData";
		public const ushort HTTP_HEADER_AUTH_DATA_VERSION = 3;

        //use this ONLY if you are using XRL common code and won't have SGInfo available (like for tools)
        public HTTPAuthData( ) : this( 0, 0, 0, 0, 0, 0, 0 )
        {
        }

        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong userID, uint titleID, uint serviceId1, uint serviceId2) : base(port, ip, requestId)
        {
            wAuthDataSize    = 0;
            wMajorVersion    = 0;
            wMinorVersion    = 0;
            wBuildNumber     = 0;
            wQFENumber       = 0;
            dwTitleID        = titleID;
            dwTitleVersion   = 0;
            dwTitleRegion    = 0;
            dwConsoleRegion  = 0;
            dwMediaID        = 0;
            wLanguageID      = 0;
            dwAuthDataFlags  = 0;

            qwXboxID         = 0;

            // users (XUIDAndTrust)
            xUsers = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            xUsers[0] = new XUIDAndTrust(userID, 0, 0.0F);
            for( int i = 1; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(0, 0, 0.0F);
            }

            // privileges
            wNumPrivileges = 0;
            dwPrivileges = new uint[XONLINE_NUM_PRIVILEGE_DWORDS];

            if ( serviceId1 > 0 && serviceId1 < XONLINE_MAX_PRIVILEGE_ID )
            {
                dwPrivileges[0] |= ((uint)1) << (byte)serviceId1;
                wNumPrivileges++;
            }
            if ( serviceId2 > 0 && serviceId2 < XONLINE_MAX_PRIVILEGE_ID )
            {
                dwPrivileges[0] |= ((uint)1) << (byte)serviceId2;
                wNumPrivileges++;
            }

            // services
            wNumDwordServices = 0;
            dwServiceIds = new uint[XONLINE_MAX_DWORD_SERVICEIDS];

            if ( serviceId1 > XONLINE_MAX_PRIVILEGE_ID )
            {
                dwServiceIds[wNumDwordServices++] = serviceId1;
            }

            if ( serviceId2 > XONLINE_MAX_PRIVILEGE_ID )
            {
                dwServiceIds[wNumDwordServices++] = serviceId2;
            }

            dwAltTitleID = new uint[XONLINE_MAX_ALTERNATE_TITLE_ID];
            for( int i = 0; i < XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XONLINE_KEY_LENGTH];
        }

        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong xboxID, XUIDAndTrust[] users, uint titleID, uint serviceId1, uint serviceId2) : base(port, ip, requestId)
        {
            wAuthDataSize    = 0;
            wMajorVersion    = 0;
            wMinorVersion    = 0;
            wBuildNumber     = 0;
            wQFENumber       = 0;
            dwTitleID        = titleID;
            dwTitleVersion   = 0;
            dwTitleRegion    = 0;
            dwConsoleRegion  = 0;
            dwMediaID        = 0;
            wLanguageID      = 0;
            dwAuthDataFlags  = 0;

            wNumPrivileges   = 0;
            dwPrivileges = new uint[XONLINE_NUM_PRIVILEGE_DWORDS];

            qwXboxID         = xboxID;

            // users (XUIDAndTrust)
            xUsers = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                if (i < users.Length)
                {
                    xUsers[i] = users[i];
                }
                else
                {
                    xUsers[i] = new XUIDAndTrust(0, 0, 0.0F);
                }
            }

            // privileges and services
            if ( serviceId1 > 0 && serviceId1 < XONLINE_MAX_PRIVILEGE_ID )
            {
                dwPrivileges[0] |= ((uint)1) << (byte)serviceId1;
                wNumPrivileges++;
            }
            if ( serviceId2 > 0 && serviceId2 < XONLINE_MAX_PRIVILEGE_ID )
            {
                dwPrivileges[0] |= ((uint)1) << (byte)serviceId2;
                wNumPrivileges++;
            }

            wNumDwordServices = 0;
            dwServiceIds = new uint[XONLINE_MAX_DWORD_SERVICEIDS];

            if ( serviceId1 > XONLINE_MAX_PRIVILEGE_ID )
            {
                dwServiceIds[wNumDwordServices++] = serviceId1;
            }

            if ( serviceId2 > XONLINE_MAX_PRIVILEGE_ID )
            {
                dwServiceIds[wNumDwordServices++] = serviceId2;
            }

            dwAltTitleID = new uint[XONLINE_MAX_ALTERNATE_TITLE_ID];
            for( int i = 0; i < XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XONLINE_KEY_LENGTH];
        }

		public string GetBase64EncodedString()
		{
			return ConstructBase64String();
		}
	}
	/// <summary>
	/// taken from SGInfo.cs, but only keeps the parts that HTTPAuthData uses
	/// </summary>
	public class SGInfo 
	{
		// This is a special constructor for HTTPAuthData construction
		public SGInfo(ushort port, uint ip, ulong requestId)
		{
			wAuthDataVersion = XONLINE_XENON_AUTHDATA_VERSION;
			_ipportI = port;
			_ipaI = ip;
			_liNonce = requestId;

			_sgaddr          = null;
			_wVersionKeyEx   = 0;
			_wFlagsKeyEx     = 0;
			_liTimeInit      = (ulong)DateTime.Now.Ticks;
			_fCs             = 0;
            
			dwServiceIds = new uint[XONLINE_MAX_NUMBER_SERVICE_PER_TICKET];
            
			xUsers = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
			for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ ) 
			{   
				xUsers[i] = new XUIDAndTrust(0, 0, 0.0F);
			}

			dwAltTitleID = new uint[XONLINE_MAX_ALTERNATE_TITLE_ID];

			key = new byte[XONLINE_KEY_LENGTH];
		}
        
        protected const int XONLINE_MAX_ALTERNATE_TITLE_ID = 4;
        protected const int XONLINE_MAX_NUMBER_SERVICE_PER_TICKET = 12;
        protected const int XONLINE_MAX_DWORD_SERVICEIDS   = 4;
        protected const int XONLINE_MAX_PRIVILEGE_ID       = 256;
        protected const int XONLINE_NUM_PRIVILEGE_DWORDS   = 8;
        protected const int XONLINE_KEY_LENGTH = 16;
        protected const ushort XONLINE_AUTHDATA_VERSION   = 0x02 ;
        protected const ushort XONLINE_XENON_AUTHDATA_VERSION   = 0x03 ;

        //  the following fields are in the SG Info structure. (XKERB_AD_XENON)
        //

        public ushort    wAuthDataVersion;
        public ushort    wAuthDataSize;        // Size of this struct in bytes

        // XBOX_LIBRARY_VERSION     clientVersion;
        public ushort    wMajorVersion;
        public ushort    wMinorVersion;
        public ushort    wBuildNumber;
        public ushort    wQFENumber;
        //

        public uint      dwTitleID;
        public uint      dwTitleVersion;
        public uint      dwTitleRegion;
        public uint      dwConsoleRegion;
        public uint      dwMediaID;
        public ushort    wLanguageID;

        // authdata flags
        public const uint XONLINE_AUTHDATA_FLAGS_ISXENON_MASK = 0x01;
        public uint      dwAuthDataFlags;

        public ushort    wNumPrivileges;
        public uint[]    dwPrivileges;

        public ulong     qwXboxID;

        //List of alternate title IDs
        //DWORD dwAltTitleID[XONLINE_MAX_ALTERNATE_TITLE_ID]
        public uint[]    dwAltTitleID;

        // Key used for signing data within a session
        public byte[]    key;

        // The high 16 bits of dwUserFlags should come from the UODB User Table.
        public XUIDAndTrust[]   xUsers;

        public uint     dwNumServices;
        public ushort   wNumDwordServices;

        //DWORD dwServiceID[XONLINE_MAX_NUMBER_SERVICE_PER_TICKET];
        public uint[]   dwServiceIds;
        //

    
        // the rest of the spidata structure (CSgMsgSpiData)

        public ushort  _ipportI;                   // IP port of the client on the Internet
        public uint    _ipaI;                      // IP address of the client on the Internet
        public byte[]  _sgaddr;                    // SGADDR of the client
        public ushort  _wVersionKeyEx;             // KeyEx version of the client
        public ushort  _wFlagsKeyEx;               // Flags sent in KeyEx initiator
        public ulong   _liNonce;                   // A random nonce associated with this session
        public ulong   _liTimeInit;                // FILETIME marking session initiation
        public uint    _fCs;                       // TRUE if SG is providing connection services

        // size of the spidata structure
        public const int sizeSpiData = 186;
        public const int sizeSpiData2 = 54;


        // the following is the STATIC request number.  it is initialized to 0, and
        // should only be used with the Interlocked.Increment protection
        //
        public static int staticRequestNumber = 0;

        // the instance reqnum, set when a request is first made.
        public int thisRequestNumber;

        // config settings
        //
        public static int _maxRetries;
        public static int _sgTimeout;

        // SG ip
        public IPAddress _srcIP;

        public byte[] ConstructAuthData()
        {
            int i;
            MemoryStream m = new MemoryStream();
            BinaryWriter w = new BinaryWriter(m);
            w.Write(wAuthDataVersion);
            w.Write(wAuthDataSize);
            w.Write(wMajorVersion);
            w.Write(wMinorVersion);
            w.Write(wBuildNumber);
            w.Write(wQFENumber);
            w.Write(dwTitleID);
            w.Write(dwTitleVersion);
            w.Write(dwTitleRegion);
            w.Write(dwConsoleRegion);
            w.Write(dwMediaID);
            w.Write(wLanguageID);
            w.Write(dwAuthDataFlags);

            w.Write(wNumPrivileges);
            Debug.Assert( dwPrivileges != null && dwPrivileges.Length == XONLINE_NUM_PRIVILEGE_DWORDS );
            for (i=0; i < dwPrivileges.Length; i++)
            {
                w.Write(dwPrivileges[i]);
            }

            w.Write(qwXboxID);
            for (i=0; i < xUsers.Length; i++)
            {
                w.Write(xUsers[i].qwUserID);
                w.Write(xUsers[i].dwUserFlags);
            }

            for (i=0; i < xUsers.Length; i++)
            {
                w.Write(xUsers[i].userTrust);
            }

            w.Write(wNumDwordServices);
            Debug.Assert( dwServiceIds != null && dwServiceIds.Length == XONLINE_MAX_DWORD_SERVICEIDS );
            for (i=0; i < XONLINE_MAX_DWORD_SERVICEIDS; i++)
            {
                w.Write(dwServiceIds[i]);
            }

            for (i=0; i < XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
            {
                w.Write(dwAltTitleID[i]);
            }

            w.Write(key);

            return m.ToArray();
        }

		public string ConstructBase64String()
		{
			MemoryStream m = new MemoryStream(200);
			BinaryWriter w = new BinaryWriter(m);
			w.Write(HTTPAuthData.HTTP_HEADER_AUTH_DATA_VERSION);
			w.Write(_ipportI);
			w.Write(_ipaI);
			w.Write(_liNonce);
			w.Write(ConstructAuthData());

			return Convert.ToBase64String(m.ToArray());
		}
                
	}
}
